using System;
using System.IO;
using UnityEngine;

public class FileDataHandler
{
    private string dataDirPath = "";
    private string dataFileName = "";
    private bool useEncryption = false;
    private readonly string encryptionCodeWord = "word";

    public bool SaveFileExists { get; private set; }
    public bool LastLoadFailed { get; private set; }
    public string BackupPath { get; private set; }
    public string SavePath => Path.Combine(dataDirPath, dataFileName);

    public FileDataHandler(string dataDirPath, string dataFileName, bool useEncryption)
    {
        this.dataDirPath = dataDirPath;
        this.dataFileName = dataFileName;
        this.useEncryption = useEncryption;
    }

    public GameData Load()
    {
        // use Path.Combine to account for different OS's having different path separators
        string fullPath = Path.Combine(dataDirPath, dataFileName);
        SaveFileExists = File.Exists(fullPath);
        LastLoadFailed = false;
        BackupPath = null;
        if (!SaveFileExists)
            return null;

        try
        {
            string dataToLoad;
            using (FileStream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (StreamReader reader = new StreamReader(stream))
            {
                dataToLoad = reader.ReadToEnd();
            }

            if (useEncryption)
                dataToLoad = EncryptDecrypt(dataToLoad);
            if (string.IsNullOrWhiteSpace(dataToLoad) || !IsValidJsonObject(dataToLoad))
                throw new InvalidDataException("Save contents are not a JSON object.");

            GameData loadedData = JsonUtility.FromJson<GameData>(dataToLoad);
            if (loadedData == null)
                throw new InvalidDataException("Save data deserialized to null.");
            return loadedData;
        }
        catch (Exception e)
        {
            LastLoadFailed = true;
            try
            {
                string backupName = dataFileName + ".bak-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
                string backupPath = Path.Combine(dataDirPath, backupName);
                int suffix = 1;
                while (File.Exists(backupPath))
                {
                    backupPath = Path.Combine(dataDirPath, backupName + "-" + suffix.ToString("D2", System.Globalization.CultureInfo.InvariantCulture));
                    suffix++;
                }
                File.Copy(fullPath, backupPath, false);
                BackupPath = backupPath;
            }
            catch (Exception backupError)
            {
                Debug.LogError("Failed to back up unreadable save at " + fullPath + ". Load error: " + e.Message + ". Backup error: " + backupError.Message);
                return null;
            }
            Debug.LogError("Unreadable save at " + fullPath + " was preserved; backup created at " + BackupPath + ". Reason: " + e.Message);
        }
        return null;
    }

    private static bool IsValidJsonObject(string json)
    {
        int index = 0;
        SkipWhitespace(json, ref index);
        if (!ConsumeObject(json, ref index))
            return false;
        SkipWhitespace(json, ref index);
        return index == json.Length;
    }

    private static bool ConsumeObject(string json, ref int index)
    {
        if (!ConsumeCharacter(json, ref index, '{'))
            return false;
        SkipWhitespace(json, ref index);
        if (ConsumeCharacter(json, ref index, '}'))
            return true;
        while (true)
        {
            if (!ConsumeString(json, ref index) || !ConsumeCharacterAfterWhitespace(json, ref index, ':') || !ConsumeValue(json, ref index))
                return false;
            SkipWhitespace(json, ref index);
            if (ConsumeCharacter(json, ref index, '}'))
                return true;
            if (!ConsumeCharacter(json, ref index, ','))
                return false;
            SkipWhitespace(json, ref index);
        }
    }

    private static bool ConsumeArray(string json, ref int index)
    {
        if (!ConsumeCharacter(json, ref index, '['))
            return false;
        SkipWhitespace(json, ref index);
        if (ConsumeCharacter(json, ref index, ']'))
            return true;
        while (true)
        {
            if (!ConsumeValue(json, ref index))
                return false;
            SkipWhitespace(json, ref index);
            if (ConsumeCharacter(json, ref index, ']'))
                return true;
            if (!ConsumeCharacter(json, ref index, ','))
                return false;
        }
    }

    private static bool ConsumeValue(string json, ref int index)
    {
        SkipWhitespace(json, ref index);
        if (index >= json.Length)
            return false;
        if (json[index] == '{')
            return ConsumeObject(json, ref index);
        if (json[index] == '[')
            return ConsumeArray(json, ref index);
        if (json[index] == '"')
            return ConsumeString(json, ref index);
        int start = index;
        while (index < json.Length && json[index] != ',' && json[index] != ']' && json[index] != '}' && !char.IsWhiteSpace(json[index]))
            index++;
        string token = json.Substring(start, index - start);
        return token == "true" || token == "false" || token == "null"
            || double.TryParse(token, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _);
    }

    private static bool ConsumeString(string json, ref int index)
    {
        if (!ConsumeCharacter(json, ref index, '"'))
            return false;
        while (index < json.Length)
        {
            char current = json[index++];
            if (current == '"')
                return true;
            if (current == '\\')
            {
                if (index >= json.Length)
                    return false;
                char escape = json[index++];
                if (escape == 'u')
                {
                    if (index + 4 > json.Length || !int.TryParse(json.Substring(index, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out _))
                        return false;
                    index += 4;
                }
                else if (escape != '"' && escape != '\\' && escape != '/' && escape != 'b' && escape != 'f' && escape != 'n' && escape != 'r' && escape != 't')
                    return false;
            }
            else if (current < 0x20)
                return false;
        }
        return false;
    }

    private static bool ConsumeCharacterAfterWhitespace(string json, ref int index, char expected)
    {
        SkipWhitespace(json, ref index);
        return ConsumeCharacter(json, ref index, expected);
    }

    private static bool ConsumeCharacter(string json, ref int index, char expected)
    {
        if (index >= json.Length || json[index] != expected)
            return false;
        index++;
        return true;
    }

    private static void SkipWhitespace(string json, ref int index)
    {
        while (index < json.Length && char.IsWhiteSpace(json[index]))
            index++;
    }

    public bool Save(GameData data)
    {
        // use Path.Combine to account for different OS's having different path separators
        string fullPath = Path.Combine(dataDirPath, dataFileName);
        try
        {
            // create the directory the file will be written to if it doesn't already exist
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            // serialize the C# game data object into Json
            string dataToStore = JsonUtility.ToJson(data, true);

            // optionally encrypt the data
            if (useEncryption)
            {
                dataToStore = EncryptDecrypt(dataToStore);
            }

            // write the serialized data to the file
            string temporaryPath = fullPath + ".tmp";
            using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (StreamWriter writer = new StreamWriter(stream))
                {
                    writer.Write(dataToStore);
                }
            }
            if (File.Exists(fullPath))
                File.Replace(temporaryPath, fullPath, null);
            else
                File.Move(temporaryPath, fullPath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Error occured when trying to save data to file: " + fullPath + "\n" + e);
            return false;
        }
    }

    // the below is a simple implementation of XOR encryption
    private string EncryptDecrypt(string data)
    {
        string modifiedData = "";
        for (int i = 0; i < data.Length; i++)
        {
            modifiedData += (char)(data[i] ^ encryptionCodeWord[i % encryptionCodeWord.Length]);
        }
        return modifiedData;
    }
}

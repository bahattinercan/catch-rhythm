using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PersistenceEditModeTests
{
    private string temporaryDirectory;
    private GameObject managerObject;

    [SetUp]
    public void SetUp()
    {
        temporaryDirectory = Path.Combine(Path.GetTempPath(), "CatchRhythmTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(temporaryDirectory))
            Directory.Delete(temporaryDirectory, true);
        if (managerObject != null)
            UnityEngine.Object.DestroyImmediate(managerObject);
    }

    [Test]
    public void MissingSaveReturnsNull()
    {
        object handler = CreateFileDataHandler("missing.game");
        Assert.IsNull(handler.GetType().GetMethod("Load").Invoke(handler, null));
    }

    [Test]
    public void MalformedSaveDoesNotLoadAsGameData()
    {
        File.WriteAllText(Path.Combine(temporaryDirectory, "corrupt.game"), "{not valid json");
        object handler = CreateFileDataHandler("corrupt.game");
        LogAssert.Expect(LogType.Error, new Regex("Error occured when trying to load data from file:.*corrupt\\.game", RegexOptions.Singleline));
        Assert.IsNull(handler.GetType().GetMethod("Load").Invoke(handler, null));
    }

    [Test, Ignore("blocked by #3: An unreadable existing save must not be replaced with default GameData.")]
    public void MalformedSaveIsNotReplacedWithDefaults()
    {
        File.WriteAllText(Path.Combine(temporaryDirectory, "corrupt.game"), "{not valid json");
        Type managerType = FindProjectType("DataPersistenceManager");
        managerObject = new GameObject("DataPersistenceManagerTest");
        Component manager = managerObject.AddComponent(managerType);
        SetPrivateField(manager, "dataHandler", CreateFileDataHandler("corrupt.game"));
        FieldInfo persistenceObjectsField = managerType.GetField("dataPersistenceObjects");
        persistenceObjectsField.SetValue(manager, Activator.CreateInstance(persistenceObjectsField.FieldType));

        managerType.GetMethod("LoadGame").Invoke(manager, null);

        Assert.IsNull(managerType.GetField("gameData").GetValue(manager));
    }

    [Test, Ignore("blocked by #3: Missing and unreadable saves must produce distinguishable load results.")]
    public void MissingAndMalformedSavesAreDistinguishable()
    {
        object missing = CreateFileDataHandler("missing.game");
        File.WriteAllText(Path.Combine(temporaryDirectory, "corrupt.game"), "{not valid json");
        object malformed = CreateFileDataHandler("corrupt.game");

        object missingResult = missing.GetType().GetMethod("Load").Invoke(missing, null);
        object malformedResult = malformed.GetType().GetMethod("Load").Invoke(malformed, null);
        Assert.AreNotEqual(missingResult, malformedResult);
    }

    private object CreateFileDataHandler(string fileName)
    {
        Type handlerType = FindProjectType("FileDataHandler");
        return Activator.CreateInstance(handlerType, temporaryDirectory, fileName, false);
    }

    private static Type FindProjectType(string typeName)
    {
        Type type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(typeName)).FirstOrDefault(found => found != null);
        Assert.IsNotNull(type, "Project type was not loaded: " + typeName);
        return type;
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Expected test seam field was not found: " + fieldName);
        field.SetValue(target, value);
    }
}




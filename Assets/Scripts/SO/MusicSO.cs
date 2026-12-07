using UnityEngine;
using System.Text.RegularExpressions;
using System.Globalization;

[CreateAssetMenu(menuName = "ScriptableObjects/MusicSO")]
public class MusicSO : ScriptableObject
{
    public int id;
    public bool canPlay;
    public AudioClip clip;
    public int score;
    public int star;
    public Sprite image;

    public string GetStableSongId()
    {
        string title = clip != null ? clip.name : string.Empty;
        string artist = "Catch Rhythm";
        string[] parts = title.Split('-');
        if (parts.Length >= 3)
        {
            title = parts[1];
            artist = parts[2];
        }
        else if (parts.Length == 2)
        {
            title = parts[0];
            artist = parts[1];
        }
        // Stable IDs use title and artist trimmed, lowercased invariantly, and internal whitespace collapsed to one space.
        return NormalizeSongPart(title) + "|" + NormalizeSongPart(artist);
    }

    private static string NormalizeSongPart(string value)
    {
        return Regex.Replace(value.Trim().ToLower(CultureInfo.InvariantCulture), @"\s+", " ");
    }

    /// <summary>
    /// 1 easy, 2 normal, 3 hard, 4 veteran
    /// </summary>
    public byte easyLevel = 1;

    // image, music name, music artist name, stars, isLocked, easy level, music price
    public void SetMusic(SerializableMusic music)
    {
        canPlay = music.canPlay;
        score = music.score;
        star = music.star;
    }

    public SerializableMusic GetSerializable()
    {
        return new SerializableMusic(this);
    }
}

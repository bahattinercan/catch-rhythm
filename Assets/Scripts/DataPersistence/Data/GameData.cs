using System.Collections.Generic;
using System;

[System.Serializable]
public class GameData
{
    public List<SerializableMusic> musics;
    public List<SerializableMusic> musicProgress;
    public int stars;
    public int cristal;
    public bool hasCompletedTutorial;

    // the values defined in this constructor will be the default values
    // the game starts with when there's no data to load
    public GameData()
    {
        musics = new List<SerializableMusic>();
        musicProgress = new List<SerializableMusic>();
        stars = 0;
        cristal = 250;
        hasCompletedTutorial = false;
    }

    public bool MigrateTutorialCompletion()
    {
        if (hasCompletedTutorial)
            return false;

        bool hasProgress = stars > 0;
        if (!hasProgress)
            hasProgress = HasPositiveTrackScore(musicProgress) || HasPositiveTrackScore(musics);

        hasCompletedTutorial = hasProgress;
        return hasProgress;
    }

    private static bool HasPositiveTrackScore(List<SerializableMusic> tracks)
    {
        if (tracks == null)
            return false;
        foreach (SerializableMusic music in tracks)
        {
            if (music != null && music.score > 0)
                return true;
        }
        return false;
    }

    public bool MigrateMusicProgress(IList<MusicSO> catalog)
    {
        if (musicProgress == null)
            musicProgress = new List<SerializableMusic>();
        if (musics == null)
            musics = new List<SerializableMusic>();

        bool changed = false;
        List<SerializableMusic> migrated = new List<SerializableMusic>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        IEnumerable<SerializableMusic> source = musicProgress.Count > 0 ? musicProgress : musics;
        foreach (SerializableMusic saved in source)
        {
            if (saved == null)
                continue;
            MusicSO target = null;
            if (string.IsNullOrWhiteSpace(saved.songId))
            {
                // Legacy id values are catalog positions; resolve each position to the catalog entry exactly once.
                if (saved.id >= 0 && saved.id < catalog.Count)
                    target = catalog[saved.id];
                changed = true;
            }
            else
            {
                string normalized = NormalizeId(saved.songId);
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog[i].GetStableSongId() == normalized)
                    {
                        target = catalog[i];
                        break;
                    }
                }
            }
            if (target == null)
            {
                changed = true;
                continue;
            }
            string id = target.GetStableSongId();
            if (!seen.Add(id))
            {
                changed = true;
                continue;
            }
            SerializableMusic normalizedRecord = new SerializableMusic(target);
            normalizedRecord.canPlay = saved.canPlay;
            normalizedRecord.score = saved.score;
            normalizedRecord.star = saved.star;
            normalizedRecord.songId = id;
            normalizedRecord.id = target.id;
            migrated.Add(normalizedRecord);
            if (saved.songId != id || musicProgress.Count == 0)
                changed = true;
        }
        musicProgress = migrated;
        musics = new List<SerializableMusic>(migrated);
        return changed;
    }

    private static string NormalizeId(string value)
    {
        return System.Text.RegularExpressions.Regex.Replace(value.Trim().ToLower(System.Globalization.CultureInfo.InvariantCulture), @"\s+", " ")
            .Replace(" |", "|").Replace("| ", "|");
    }
}

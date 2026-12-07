using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Catch Rhythm/Localization Table")]
public class LocalizationTableSO : ScriptableObject
{
    [Serializable]
    public class Row
    {
        public string key;
        [TextArea] public string en;
        [TextArea] public string tr;
    }

    public List<Row> rows = new List<Row>();

    // Fallback order: requested language, English, then the key itself.
    public bool TryGet(string key, string lang, out string text)
    {
        Row row = rows.Find(candidate => candidate.key == key);
        if (row != null)
        {
            string requested = lang == "tr" ? row.tr : row.en;
            if (!string.IsNullOrEmpty(requested)) { text = requested; return true; }
            if (!string.IsNullOrEmpty(row.en)) { text = row.en; return true; }
        }
        text = key;
        return false;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class LocalizationManager
{
    public static event Action LanguageChanged;
    private static LocalizationTableSO table;
    private static readonly HashSet<string> loggedFormattingErrors = new HashSet<string>();
    public static string CurrentLanguage => Prefs.GetLanguage();

    public static void SetLanguage(string language)
    {
        string normalized = language == "tr" ? "tr" : "en";
        if (Prefs.GetLanguage() == normalized) return;
        Prefs.SetLanguage(normalized);
        LanguageChanged?.Invoke();
    }

    public static string Get(string key)
    {
        string text = GetTemplate(key);
        return text;
    }

    public static string Get(string key, params object[] args)
    {
        string template = GetTemplate(key);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, args ?? Array.Empty<object>());
        }
        catch (FormatException exception)
        {
            LogFormattingErrorOnce(key, template, exception);
            return template;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            LogFormattingErrorOnce(key, template, exception);
            return template;
        }
    }

    private static string GetTemplate(string key)
    {
        if (table == null) table = Resources.Load<LocalizationTableSO>(typeof(LocalizationTableSO).Name);
        if (table == null) throw new InvalidOperationException("LocalizationTableSO is missing from Resources.");
        table.TryGet(key, CurrentLanguage, out string text);
        return text ?? key ?? string.Empty;
    }

    private static void LogFormattingErrorOnce(string key, string template, Exception exception)
    {
        string errorId = key + "\0" + template;
        if (loggedFormattingErrors.Add(errorId))
            Debug.LogError("Localization format failed for key '" + key + "' and template '" + template + "': " + exception.Message);
    }

    public static void SetTableForTests(LocalizationTableSO value) { table = value; }
}

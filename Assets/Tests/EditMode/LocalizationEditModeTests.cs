using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class LocalizationEditModeTests
{
    private ScriptableObject table;
    private System.Type tableType;
    private System.Type managerType;
    private string languageKey;

    [SetUp]
    public void SetUp()
    {
        tableType = FindProjectType("LocalizationTableSO");
        managerType = FindProjectType("LocalizationManager");
        table = Resources.Load<ScriptableObject>(tableType.Name);
        Assert.IsNotNull(table, "Localization table must load from Resources/LocalizationTableSO.");
        languageKey = (string)FindProjectType("Prefs").GetField("LanguageKey").GetValue(null);
        PlayerPrefs.DeleteKey(languageKey);
        managerType.GetMethod("SetTableForTests").Invoke(null, new object[] { table });
    }

    [TearDown]
    public void TearDown() { PlayerPrefs.DeleteKey(languageKey); }

    [Test]
    public void EveryTableKeyResolvesInBothSupportedLanguages()
    {
        IList rows = (IList)tableType.GetField("rows").GetValue(table);
        MethodInfo tryGet = tableType.GetMethod("TryGet");
        foreach (object row in rows)
        {
            string key = (string)row.GetType().GetField("key").GetValue(row);
            AssertResolved(table, tryGet, key, "en");
            AssertResolved(table, tryGet, key, "tr");
        }
    }

    [Test]
    public void UnknownKeyFallsBackToKey()
    {
        object[] args = { "missing.key", "tr", null };
        Assert.IsFalse((bool)tableType.GetMethod("TryGet").Invoke(table, args));
        Assert.AreEqual("missing.key", args[2]);
    }

    [Test]
    public void LanguageSwitchPersistsAndChangesLookup()
    {
        managerType.GetMethod("SetLanguage").Invoke(null, new object[] { "en" });
        string english = GetLocalizedString("settings.title");
        managerType.GetMethod("SetLanguage").Invoke(null, new object[] { "tr" });
        Assert.AreEqual("tr", PlayerPrefs.GetString(languageKey));
        Assert.AreEqual("AYARLAR", GetLocalizedString("settings.title"));
        Assert.AreNotEqual(english, GetLocalizedString("settings.title"));
    }

    [Test]
    public void EveryParameterizedTableKeyFormatsInBothLanguages()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            IList rows = (IList)tableType.GetField("rows").GetValue(table);
            foreach (object row in rows)
            {
                string key = (string)row.GetType().GetField("key").GetValue(row);
                foreach (string language in new[] { "en", "tr" })
                {
                    string template = (string)row.GetType().GetField(language).GetValue(row);
                    MatchCollection placeholders = Regex.Matches(template, @"\{(\d+)(?:,[^}]*)?(?::[^}]*)?\}");
                    if (placeholders.Count == 0) continue;
                    int argumentCount = 0;
                    foreach (Match placeholder in placeholders)
                        argumentCount = System.Math.Max(argumentCount, int.Parse(placeholder.Groups[1].Value) + 1);
                    object[] args = CreateSampleArguments(key, argumentCount);
                    managerType.GetMethod("SetLanguage").Invoke(null, new object[] { language });
                    string formatted = GetLocalizedString(key, args);
                    Assert.IsFalse(Regex.IsMatch(formatted, @"[{}]"), key + " " + language + " left unresolved placeholders: " + formatted);
                    if (key == "combo.active")
                    {
                        StringAssert.Contains("12345", formatted);
                        StringAssert.Contains("12346", formatted);
                        StringAssert.DoesNotContain("12.345", formatted);
                        StringAssert.DoesNotContain("12,345", formatted);
                    }
                }
            }
        }
        finally { CultureInfo.CurrentCulture = originalCulture; }
    }

    [Test]
    public void BrokenTemplateReturnsRawTextAndLogsOnlyOnce()
    {
        IList rows = (IList)tableType.GetField("rows").GetValue(table);
        object row = null;
        foreach (object candidate in rows)
            if ((string)candidate.GetType().GetField("key").GetValue(candidate) == "health.count") row = candidate;
        Assert.IsNotNull(row);
        FieldInfo englishField = row.GetType().GetField("en");
        FieldInfo turkishField = row.GetType().GetField("tr");
        string originalEnglish = (string)englishField.GetValue(row);
        string originalTurkish = (string)turkishField.GetValue(row);
        string brokenTemplate = "{1} broken " + System.Guid.NewGuid().ToString("N");
        try
        {
            englishField.SetValue(row, brokenTemplate);
            turkishField.SetValue(row, brokenTemplate);
            managerType.GetMethod("SetLanguage").Invoke(null, new object[] { "en" });
            LogAssert.Expect(LogType.Error, new Regex("Localization format failed for key 'health.count'.*template '" + Regex.Escape(brokenTemplate) + "'"));
            Assert.AreEqual(brokenTemplate, GetLocalizedString("health.count", 12345));
            Assert.AreEqual(brokenTemplate, GetLocalizedString("health.count", 12345));
        }
        finally
        {
            englishField.SetValue(row, originalEnglish);
            turkishField.SetValue(row, originalTurkish);
        }
    }

    [Test]
    public void ExistingHazardRowAndGateMeshAreActiveForTheirCueStates()
    {
        GameObject hazard = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Obs/xObs.prefab");
        Assert.IsNotNull(hazard);
        Assert.IsTrue(hazard.activeSelf);
        Assert.Greater(hazard.transform.childCount, 0);
        foreach (Transform lane in hazard.transform) Assert.IsTrue(lane.gameObject.activeSelf);

        ScriptableObject meshList = Resources.Load<ScriptableObject>("Player_MeshListSO");
        Assert.IsNotNull(meshList);
        IList meshes = (IList)meshList.GetType().GetField("list").GetValue(meshList);
        Assert.AreEqual(4, meshes.Count);
        GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Obs/Change Color Obs.prefab");
        Assert.IsNotNull(gatePrefab);
        GameObject gatePreview = Object.Instantiate(gatePrefab);
        try
        {
            System.Type cueType = FindProjectType("ChangeColorObs");
            Component gateCue = gatePreview.GetComponentInChildren(cueType);
            Assert.IsNotNull(gateCue);
            cueType.GetField("eShape").SetValue(gateCue, System.Enum.Parse(FindProjectType("EShape"), "hexagon"));
            cueType.GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gateCue, null);
            Assert.IsTrue(gatePreview.activeSelf);
            Assert.AreSame(meshes[2], ((Component)gateCue).GetComponentInChildren<MeshFilter>().sharedMesh);
        }
        finally { Object.DestroyImmediate(gatePreview); }
    }

    private static void AssertResolved(object target, MethodInfo tryGet, string key, string language)
    {
        object[] args = { key, language, null };
        Assert.IsTrue((bool)tryGet.Invoke(target, args), key + " " + language);
        Assert.IsNotEmpty((string)args[2]);
    }

    private string GetLocalizedString(string key, params object[] args)
    {
        System.Type[] signature = args.Length == 0 ? new[] { typeof(string) } : new[] { typeof(string), typeof(object[]) };
        MethodInfo method = managerType.GetMethod("Get", signature);
        object[] invocationArgs = args.Length == 0 ? new object[] { key } : new object[] { key, args };
        return (string)method.Invoke(null, invocationArgs);
    }

    private static object[] CreateSampleArguments(string key, int count)
    {
        object[] args = new object[count];
        for (int i = 0; i < count; i++) args[i] = 12345 + i;
        if (key == "purchase.prompt" && count > 0) args[0] = "Rhythm Song";
        return args;
    }

    private static System.Type FindProjectType(string typeName)
    {
        foreach (System.Reflection.Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type type = assembly.GetType(typeName);
            if (type != null) return type;
        }
        Assert.Fail("Project type not found: " + typeName);
        return null;
    }
}

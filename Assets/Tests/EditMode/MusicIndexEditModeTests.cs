using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;

public class MusicIndexEditModeTests
{
    private ScriptableObject musicList;
    private IList catalog;
    private Type musicListType;

    [SetUp]
    public void SetUp()
    {
        musicListType = FindType("MusicListSO");
        Type musicType = FindType("MusicSO");
        musicList = ScriptableObject.CreateInstance(musicListType);
        catalog = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(musicType));
        catalog.Add(ScriptableObject.CreateInstance(musicType));
        musicListType.GetField("musics").SetValue(musicList, catalog);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (UnityEngine.Object item in catalog)
            UnityEngine.Object.DestroyImmediate(item);
        UnityEngine.Object.DestroyImmediate(musicList);
    }

    [TestCase(-1)]
    [TestCase(1)]
    [Ignore("blocked by #4: An out-of-range or negative selected music index must fall back to the first entry.")]
    public void InvalidSelectedMusicIndexFallsBackToFirstEntry(int selectedMusicIndex)
    {
        Assert.DoesNotThrow(() => musicListType.GetMethod("SetClip").Invoke(musicList, new object[] { selectedMusicIndex }));
        Assert.AreEqual(0, musicListType.GetField("clipIndex").GetValue(musicList));
    }

    [Test, Ignore("blocked by #4: Selecting a default music from an empty catalog must fail safely.")]
    public void EmptyMusicCatalogDoesNotThrowWhenSelectingDefault()
    {
        foreach (UnityEngine.Object item in catalog)
            UnityEngine.Object.DestroyImmediate(item);
        catalog.Clear();

        Assert.DoesNotThrow(() => musicListType.GetMethod("SetClip").Invoke(musicList, new object[] { 0 }));
    }

    private static Type FindType(string typeName)
    {
        foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type found = assembly.GetType(typeName);
            if (found != null)
                return found;
        }
        Assert.Fail("Project type was not loaded: " + typeName);
        return null;
    }
}

using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class AudioSpawnerEditModeTests
{
    [Test]
    public void SpectrumSamplingKeepsNormalizedBandsFiniteForNaNAndInfinitySamples()
    {
        GameObject audioObject = new GameObject("NonFiniteSpectrumTest");
        try
        {
            Component peer = audioObject.AddComponent(FindType("AudioPeer"));
            float[] samples = new float[512];
            samples[0] = float.NaN;
            samples[1] = float.PositiveInfinity;
            SetField(peer, "samples", samples);
            SetField(peer, "freqBandHighest", EnumerableFilled(8, 1f));
            SetField(peer, "freqBands", new float[8]);
            SetField(peer, "bandBuffer", new float[8]);
            SetField(peer, "audioBand", new float[8]);
            SetField(peer, "audioBandBuffer", new float[8]);

            Invoke(peer, "MakeFrequencyBands");
            Invoke(peer, "BandBuffer");
            Invoke(peer, "CreateAudioBands");

            AssertAllFinite((float[])GetField(peer, "audioBand"));
            AssertAllFinite((float[])GetField(peer, "audioBandBuffer"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(audioObject);
        }
    }

    [Test]
    public void FrequencyPeakDecayRemainsFiniteAndDoesNotGrow()
    {
        GameObject audioObject = new GameObject("FrequencyPeakDecayTest");
        try
        {
            Component peer = audioObject.AddComponent(FindType("AudioPeer"));
            SetField(peer, "freqBands", new float[8]);
            SetField(peer, "freqBandHighest", EnumerableFilled(8, 4f));
            SetField(peer, "bandBuffer", new float[8]);
            SetField(peer, "audioBand", new float[8]);
            SetField(peer, "audioBandBuffer", new float[8]);
            MethodInfo createBands = GetMethod(peer, "CreateAudioBands");

            for (int i = 0; i < 10000; i++)
                createBands.Invoke(peer, null);

            float[] peaks = (float[])GetField(peer, "freqBandHighest");
            AssertAllFinite(peaks);
            foreach (float peak in peaks)
                Assert.That(peak, Is.InRange(0.2f, 4f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(audioObject);
        }
    }

    [Test]
    public void PoolReturnsValidObstacleRowAndReusesItAfterReturn()
    {
        GameObject poolObject = new GameObject("ObstacleRowPoolTest");
        GameObject prefab = new GameObject("ObstacleRowPrefab");
        try
        {
            Component pool = poolObject.AddComponent(FindType("ObjectPooler"));
            MethodInfo trySpawn = GetMethod(pool, "TrySpawnFromPool");
            object[] args = { prefab, Vector3.one, Quaternion.identity, null, null };
            Assert.IsTrue((bool)trySpawn.Invoke(pool, args));
            GameObject firstRow = (GameObject)args[3];
            Assert.IsNotNull(firstRow);
            Assert.IsTrue((bool)GetMethod(pool, "IsPooled").Invoke(pool, new object[] { firstRow }));

            GetMethod(pool, "ReturnToPool").Invoke(pool, new object[] { firstRow });
            args = new object[] { prefab, Vector3.right, Quaternion.identity, null, null };
            Assert.IsTrue((bool)trySpawn.Invoke(pool, args));
            Assert.AreSame(firstRow, args[3], "Returned obstacle row should be reused.");
            Assert.IsTrue(firstRow.activeSelf);
            Assert.AreEqual(Vector3.right, firstRow.transform.position);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(poolObject);
            UnityEngine.Object.DestroyImmediate(prefab);
        }
    }

    [Test]
    public void MissingObstaclePrefabDisablesSpawnerWithOneDiagnostic()
    {
        GameObject spawnerObject = new GameObject("MissingObstaclePrefabSpawnerTest");
        try
        {
            Component spawner = spawnerObject.AddComponent(FindType("SpawnerWithAudio"));
            MethodInfo spawnCube = GetMethod(spawner, "SpawnCube");
            LogAssert.Expect(LogType.Error, new Regex("missing required obstacle prefab reference 'obsPrefab'.*Spawning is disabled"));
            Assert.DoesNotThrow(() => spawnCube.Invoke(spawner, null));
            Assert.DoesNotThrow(() => spawnCube.Invoke(spawner, null));
            Assert.IsFalse((bool)GetField(spawner, "canSpawn"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(spawnerObject);
        }
    }

    private static void AssertAllFinite(float[] values)
    {
        foreach (float value in values)
            Assert.IsFalse(float.IsNaN(value) || float.IsInfinity(value));
    }

    private static float[] EnumerableFilled(int count, float value)
    {
        float[] values = new float[count];
        for (int i = 0; i < count; i++) values[i] = value;
        return values;
    }

    private static Type FindType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        Assert.Fail("Project type was not loaded: " + name);
        return null;
    }

    private static MethodInfo GetMethod(object target, string name)
    {
        MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(method, "Expected reflection seam: " + target.GetType().Name + "." + name);
        return method;
    }

    private static object GetField(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Expected reflection seam field: " + name);
        return field.GetValue(target);
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Expected reflection seam field: " + name);
        field.SetValue(target, value);
    }

    private static void Invoke(object target, string name)
    {
        GetMethod(target, name).Invoke(target, null);
    }
}

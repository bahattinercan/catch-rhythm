using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class RuntimeSafetyEditModeTests
{
    [TestCase(float.NaN, 1f)]
    [TestCase(1f, float.NaN)]
    [TestCase(float.PositiveInfinity, 1f)]
    public void PlayerMovementKeepsXFiniteAndWithinLaneBounds(float movementDelta, float sensitivity)
    {
        Type movementType = FindType("PlayerMovement");
        MethodInfo calculateSafeX = movementType.GetMethod("CalculateSafeX", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(calculateSafeX, "Expected PlayerMovement.CalculateSafeX test seam.");

        object[] arguments = { 1.25f, movementDelta, sensitivity, false };
        float result = (float)calculateSafeX.Invoke(null, arguments);

        Assert.IsFalse(float.IsNaN(result) || float.IsInfinity(result));
        Assert.That(result, Is.InRange(-2.99f, 2.99f));
        Assert.IsTrue((bool)arguments[3], "Invalid input should be reported as rejected.");
    }

    [Test]
    public void MissingObstaclePrefabDisablesSpawnerWithOneDiagnosticAndNoSpawnException()
    {
        GameObject spawnerObject = new GameObject("MissingObstaclePrefabSpawnerTest");
        try
        {
            Component spawner = spawnerObject.AddComponent(FindType("SpawnerWithAudio"));
            MethodInfo spawnCube = spawner.GetType().GetMethod("SpawnCube", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(spawnCube);

            LogAssert.Expect(LogType.Error, new Regex("missing required obstacle prefab reference 'obsPrefab'.*Spawning is disabled"));
            Assert.DoesNotThrow(() => spawnCube.Invoke(spawner, null));
            Assert.DoesNotThrow(() => spawnCube.Invoke(spawner, null));

            FieldInfo canSpawn = spawner.GetType().GetField("canSpawn", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsFalse((bool)canSpawn.GetValue(spawner));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(spawnerObject);
        }
    }

    [Test]
    public void PoolRejectsNullPrefabThroughTryResult()
    {
        GameObject poolObject = new GameObject("NullPrefabPoolTest");
        try
        {
            Component pool = poolObject.AddComponent(FindType("ObjectPooler"));
            MethodInfo trySpawn = pool.GetType().GetMethod("TrySpawnFromPool");
            object[] arguments = { null, Vector3.zero, Quaternion.identity, null, null };

            Assert.IsFalse((bool)trySpawn.Invoke(pool, arguments));
            Assert.IsNull(arguments[3]);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(poolObject);
        }
    }

    private static Type FindType(string typeName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type found = assembly.GetType(typeName);
            if (found != null)
                return found;
        }
        Assert.Fail("Project type was not loaded: " + typeName);
        return null;
    }
}

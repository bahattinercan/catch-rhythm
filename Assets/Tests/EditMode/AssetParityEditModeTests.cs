using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class AssetParityEditModeTests
{
    [Test]
    public void AssetsHaveMatchingMetaFilesAndNoOrphanMetaFiles()
    {
        string assetsPath = Application.dataPath;
        string[] allPaths = Directory.GetFiles(assetsPath, "*", SearchOption.AllDirectories);
        string[] assetPaths = allPaths.Where(path => !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)).ToArray();
        string[] missing = assetPaths.Where(path => !File.Exists(path + ".meta")).ToArray();
        string[] orphaned = allPaths.Where(path => path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            .Where(path => !File.Exists(path.Substring(0, path.Length - 5)) && !Directory.Exists(path.Substring(0, path.Length - 5))).ToArray();

        Assert.IsEmpty(missing, "Assets without .meta files: " + string.Join(", ", missing));
        Assert.IsEmpty(orphaned, "Orphaned .meta files: " + string.Join(", ", orphaned));
    }

    [Test]
    public void EnumCountsMatchResourcesAssetCollections()
    {
        UnityEngine.Object materials = Resources.Load("MaterialsSO");
        UnityEngine.Object playerMeshes = Resources.Load("Player_MeshListSO");
        UnityEngine.Object obstaclePrefabs = Resources.Load("Obstacle_PrefabListSO");
        Assert.IsNotNull(materials);
        Assert.IsNotNull(playerMeshes);
        Assert.IsNotNull(obstaclePrefabs);

        Type colorType = FindProjectType("EColor");
        Type shapeType = FindProjectType("EShape");
        Assert.AreEqual(4, Enum.GetValues(colorType).Length);
        foreach (string color in new[] { "blue", "purple", "red", "yellow" })
            Assert.IsNotNull(materials.GetType().GetField(color).GetValue(materials), "Missing material for EColor." + color);

        int shapeCount = Enum.GetValues(shapeType).Length;
        Assert.AreEqual(shapeCount, ((IList)playerMeshes.GetType().GetField("list").GetValue(playerMeshes)).Count);
        Assert.AreEqual(shapeCount, ((IList)obstaclePrefabs.GetType().GetField("list").GetValue(obstaclePrefabs)).Count);
    }

    private static Type FindProjectType(string typeName)
    {
        Type type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(typeName)).FirstOrDefault(found => found != null);
        Assert.IsNotNull(type, "Project type was not loaded: " + typeName);
        return type;
    }
}


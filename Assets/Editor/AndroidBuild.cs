using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine;

public static class AndroidBuild
{
    private const string OutputPath = "Builds/android/catch-rhythm-dev.apk";

    public static void BuildDevelopmentAndroid()
    {
        try
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Could not switch the active build target to Android.");

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;

            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("EditorBuildSettings contains no enabled scenes.");

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            Debug.Log("ANDROID_PROFILE minSdk=25 targetSdk=34 scriptingBackend=IL2CPP architectures=ARM64 (arm64-v8a) signing=debug-keystore development=true");
            Debug.Log("ANDROID_BUILD_SCENES " + string.Join(" | ", scenes));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android development build ended with {report.summary.result}.");

            Debug.Log($"ANDROID_BUILD_SUCCESS path={OutputPath} sizeBytes={new FileInfo(OutputPath).Length}");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogError("ANDROID_BUILD_FAILURE " + exception);
            EditorApplication.Exit(1);
        }
    }
}

# Android Signing

## Local development builds

The repository's `AndroidBuild.BuildDevelopmentAndroid` editor entry point builds `Builds/android/catch-rhythm-dev.apk` with `BuildOptions.Development` (`-development` behavior) and `PlayerSettings.Android.useCustomKeystore = false`. Unity therefore signs the development APK with its default debug keystore. This is the local development path; it does not produce a store release. Run it from Unity's batch mode with:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -quit -projectPath (Get-Location).Path -executeMethod AndroidBuild.BuildDevelopmentAndroid
```

## Release signing without committing credentials

1. Create or retrieve the release keystore outside the repository, such as in a protected release workspace. Keep a separate encrypted backup in an approved secure location.
2. Store the keystore password, alias, and alias password in a CI secret store or provide them through protected environment variables to the release process. Never place secret values in source, command-line arguments, logs, or committed build configuration.
3. In Unity, open **Edit > Project Settings > Player > Android > Publishing Settings**. Enable **Custom Keystore**, select the external keystore file, select the required key alias, and enter the keystore and alias passwords from the secret store when prompted.
4. Set the Android build target and release options, then use **Build > Build Settings > Android > Build** (or the project's controlled CI build pipeline) to produce the release artifact. Confirm the resulting artifact uses the expected package identifier and signing identity before distribution.
5. Protect and retain the keystore and its backup for the lifetime of the app. Changing or losing the keystore breaks identity continuity and prevents updates to the existing store app; a different key is treated as a different signing identity.

The previous machine-local path `D:/Job Documents/Rowleyes Game Studios/Geometric Rhythm/geometric_rhythm.keystore` was removed from `ProjectSettings/ProjectSettings.asset`. No keystore or other key material was ever in the repository.

## Never-commit checklist

- [ ] No `.keystore` file.
- [ ] No `.jks` file.
- [ ] No `.p12` file.
- [ ] No `keystorePass` value.
- [ ] No `keyaliasPass` value.
- [ ] No passwords, private keys, or signing secrets in source, settings, logs, or build artifacts staged for commit.

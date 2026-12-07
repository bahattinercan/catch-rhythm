# Catch Rhythm - Performance & Optimization Guide

This guide records optimization targets and implementation notes. The performance budgets below are goals; no device benchmark results are verified here.

---

## 1. Performance Targets & Budgets

| Metric | Target (Mobile Android/iOS) | Target (Desktop PC) | Current Status |
|---|---|---|---|
| **Target Frame Rate** | $60\text{ FPS}$ | $120+\text{ FPS}$ | Unverified |
| **Max Frame Time** | $16.6\text{ ms}$ | $8.3\text{ ms}$ | Unverified |
| **Garbage Collection** | $0\text{ bytes/frame}$ during gameplay | $0\text{ bytes/frame}$ | Unverified |
| **RAM Footprint** | $< 180\text{ MB}$ | $< 500\text{ MB}$ | Unverified |
| **Draw Calls (Batches)**| $< 65\text{ draw calls}$ | $< 150\text{ draw calls}$ | Unverified |
| **App Bundle Size** | $< 120\text{ MB}$ APK / IPA | $< 300\text{ MB}$ | Goal only; no Unity 6 build measured |

---

## 2. Memory & Garbage Collection (GC) Optimization

Garbage collection spikes cause noticeable frame stutter (micro-freezes), which is disastrous for rhythm games where timing precision is paramount.

### 2.1 Object Pooling Implementation
In earlier iterations, `SpawnerWithAudio.cs` used `GameObject.Instantiate()` every $0.35$ seconds, and `DestroyWithTag.cs` called `GameObject.Destroy()`. This generated substantial heap allocations and frequent GC pauses.

#### Solution:
- **`ObjectPooler`**: Creates prefab instances on first use and reuses instances after recycling.
- **Queue Recycling**: Objects are moved off-screen, deactivated, and re-enqueued.
- **Result**: Zero runtime heap allocation during active obstacle translation.

### 2.2 Eliminating String Allocations
- **String Concatenation in `Update()`**: Replaced dynamic string formatting (e.g., `"" + score`) with cached strings or TextMeshPro direct number setting where possible.
- **Tag Comparison**: Replaced `collision.gameObject.tag == "Player"` with `collision.CompareTag("Player")` to prevent string heap allocation during collision detection.

### 2.3 Audio Array Pre-Allocation
`AudioPeer.cs` maintains instance arrays for FFT buffers. The raw sample, frequency-band and decay arrays are private; the visualizer band arrays are public:
```csharp
private float[] samples = new float[512];
private float[] freqBands = new float[8];
private float[] bandBuffer = new float[8];
public float[] audioBand = new float[8];
public float[] audioBandBuffer = new float[8];
```
No arrays are instantiated inside `Update()`.

---

## 3. Audio Asset Compression Recipe

`Assets/Musics/` contains 50 `.wav` and 40 `.mp3` files. The 50 WAV importer metadata files specify Vorbis streaming; MP3 settings and resulting build size are not verified here.

### Recommended Audio Importer Settings in Unity

```
┌─────────────────────────────────────────────────────────────┐
│ AudioImporter Settings (Assets/Musics/*.wav)               │
├───────────────────────────────┬─────────────────────────────┤
│ Force To Mono                 │ Enabled (saves 50% memory)  │
│ Load In Background            │ Enabled                     │
│ Ambisonic                     │ Disabled                    │
├───────────────────────────────┼─────────────────────────────┤
│ Default / Standalone Settings │                             │
│   Load Type                   │ Streaming                   │
│   Preload Audio Data          │ Disabled                    │
│   Compression Format          │ Vorbis                      │
│   Quality                     │ 70%                         │
├───────────────────────────────┼─────────────────────────────┤
│ Android / iOS Settings        │                             │
│   Override for Android/iOS    │ Checked                     │
│   Load Type                   │ Streaming                   │
│   Compression Format          │ Vorbis                      │
│   Quality                     │ 65% - 70%                   │
└───────────────────────────────┴─────────────────────────────┘
```

### Automated Batch Audio Optimization Script
`Assets/Editor/AudioOptimizer.cs` is the existing editor utility for updating audio importer settings. In Unity 6, `preloadAudioData` is set on `AudioImporterSampleSettings`:

```csharp
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class AudioOptimizer
{
    [MenuItem("Tools/Catch Rhythm/Optimize All Music Clips")]
    public static void OptimizeMusicClips()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Musics" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.70f;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Optimized {guids.Length} music tracks to Vorbis Streaming!");
    }
}
#endif
```

---

## 4. Rendering & Draw Call Batching

### 4.1 GPU Instancing for Background Visualizers
The background features multiple audio-reactive monolithic cubes (`AudioCube.cs`).
- **Optimization**: Enable **GPU Instancing** on the shared materials in `Assets/Materials/`. This allows Unity to render all 512 visualizer cubes in a single instanced draw call.

### 4.2 Real-time Lighting Management
- The game uses 1 Directional Light and 1 Audio-Reactive Point Light (`LightOnAudio.cs`).
- Avoid adding point lights to moving obstacles. Instead, use emissive shaders (`Toony Colors Free`) that give glowing visual feedback without taxing the mobile pixel fillrate.

---

## 5. Mobile Ergonomics & Battery Life

### 5.1 Screen-Width-Scaled Touch Drag
Touch delta uses `1080f / Mathf.Max(1f, Screen.width)`, `touchSpeed`, and the `TouchSensitivity` preference, then applies a lane-boundary clamp. Device behavior has not been measured in this guide.

### 5.2 Haptic Feedback Power Management
`HapticFeedback.cs` invokes `Handheld.Vibrate()` exclusively on milestone events (combo tiers, taking damage, song completion). It avoids continuous frame-by-frame vibration to conserve battery life and prevent device motor overheating.

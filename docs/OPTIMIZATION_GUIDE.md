# Catch Rhythm - Performance & Optimization Guide

This guide details optimization strategies, profiling metrics, garbage collection reduction, and asset compression workflows for running Catch Rhythm smoothly at 60 FPS on low-to-mid-range mobile devices.

---

## 1. Performance Targets & Budgets

| Metric | Target (Mobile Android/iOS) | Target (Desktop PC) | Current Status |
|---|---|---|---|
| **Target Frame Rate** | $60\text{ FPS}$ (Constant) | $120+\text{ FPS}$ | Achievable with pooling |
| **Max Frame Time** | $16.6\text{ ms}$ | $8.3\text{ ms}$ | Peak $< 12.0\text{ ms}$ |
| **Garbage Collection** | $0\text{ bytes/frame}$ during gameplay | $0\text{ bytes/frame}$ | Fully pooled in Phase 5 |
| **RAM Footprint** | $< 180\text{ MB}$ | $< 500\text{ MB}$ | Currently inflated by WAVs |
| **Draw Calls (Batches)**| $< 65\text{ draw calls}$ | $< 150\text{ draw calls}$ | Within budget |
| **App Bundle Size** | $< 120\text{ MB}$ APK / IPA | $< 300\text{ MB}$ | Currently ~1.5 GB uncompressed |

---

## 2. Memory & Garbage Collection (GC) Optimization

Garbage collection spikes cause noticeable frame stutter (micro-freezes), which is disastrous for rhythm games where timing precision is paramount.

### 2.1 Object Pooling Implementation
In earlier iterations, `SpawnerWithAudio.cs` used `GameObject.Instantiate()` every $0.35$ seconds, and `DestroyWithTag.cs` called `GameObject.Destroy()`. This generated substantial heap allocations and frequent GC pauses.

#### Solution:
- **`ObjectPooler`**: Pre-instantiates 20 obstacle row units into memory at scene launch.
- **Queue Recycling**: Objects are moved off-screen, deactivated, and re-enqueued.
- **Result**: Zero runtime heap allocation during active obstacle translation.

### 2.2 Eliminating String Allocations
- **String Concatenation in `Update()`**: Replaced dynamic string formatting (e.g., `"" + score`) with cached strings or TextMeshPro direct number setting where possible.
- **Tag Comparison**: Replaced `collision.gameObject.tag == "Player"` with `collision.CompareTag("Player")` to prevent string heap allocation during collision detection.

### 2.3 Audio Array Pre-Allocation
`AudioPeer.cs` maintains static pre-allocated arrays for FFT buffers:
```csharp
public static float[] samples = new float[512];
public static float[] freqBand = new float[8];
public static float[] bandBuffer = new float[8];
public static float[] audioBand = new float[8];
public static float[] audioBandBuffer = new float[8];
```
No arrays are instantiated inside `Update()`.

---

## 3. Audio Asset Compression Recipe

The 89 music files in `Assets/Musics/` are raw 16-bit PCM `.wav` files totaling ~1.4 GB. In a production build, uncompressed audio leads to excessive download sizes, high memory consumption, and slow loading.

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
If Unity Editor is open, the following editor script can be placed in `Assets/Editor/AudioOptimizer.cs` to batch-convert all 89 tracks with one click:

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
                importer.defaultSampleSettings = settings;
                importer.preloadAudioData = false;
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

### 5.1 DPI-Compensated Touch Drag
Touch sensitivity adapts dynamically to physical device pixel density:
$$\text{DeltaX} = \text{Input.GetTouch(0).deltaPosition.x} \times \left(\frac{\text{Screen.dpi}}{160}\right)$$
This prevents erratic super-fast dragging on 4K mobile displays while keeping the game responsive on 720p budget devices.

### 5.2 Haptic Feedback Power Management
`HapticFeedback.cs` invokes `Handheld.Vibrate()` exclusively on milestone events (combo tiers, taking damage, song completion). It avoids continuous frame-by-frame vibration to conserve battery life and prevent device motor overheating.

# C15 Audio Meta Restoration Report

## Restored sidecars

- Restored 50 `Assets/Musics/*.wav.meta` files from `6a91b26^`.
- The tree has 52 `.wav.meta` files total: 50 in `Assets/Musics` and 2 unchanged in `Assets/Sounds`. The two sound sidecars and binaries were not touched.
- Tracked audio binaries: 0 `Assets/Musics/*.wav`; the external audio archive remains binary-only.
- Full file comparison after normalizing CRLF/LF found 0 content mismatches across the 50 restored sidecars. The GUID comparison also found 0 mismatches.
- The 89 audio references in `Assets/ScriptableObjects/Musics/*.asset` resolve against the existing music asset meta GUID set: 0 unresolved. The 39 references after `Music SO 30` point to other existing music formats, so resolution includes all music metas, including the unchanged MP3 sidecars.

## Gate results

Before the gate change, with the WAV sidecars restored:

```text
OK assets-have-meta
FAIL meta-files-have-assets Assets\Musics\0-2NEONS-ISAo.wav.meta, Assets\Musics\1-Blue Garnet-ISAo.wav.meta, Assets\Musics\10-High Keys-VOiD1 Gaming.wav.meta, Assets\Musics\11-No Messing with us-VOiD1 Gaming.wav.meta, Assets\Musics\12-Chasm-VOiD1 Gaming.wav.meta
OK unity-version
OK package-ugui
OK package-test-framework
OK unity-modules-allow-list
OK menu-before-gameplay
OK editmode-asmdef
OK signing-hygiene
SKIP audio-manifest 50 untracked audio file(s) not fetched
Total checks: 10 (ok=8, skip=1, fail=1)
```

After the gate change in the worktree:

```text
OK assets-have-meta
SKIP meta-files-have-assets external audio .meta: Assets\Musics\0-2NEONS-ISAo.wav.meta, Assets\Musics\1-Blue Garnet-ISAo.wav.meta, ... (50 sidecars)
OK unity-version
OK package-ugui
OK package-test-framework
OK unity-modules-allow-list
OK menu-before-gameplay
OK editmode-asmdef
OK signing-hygiene
SKIP audio-manifest 50 untracked audio file(s) not fetched
Total checks: 10 (ok=8, skip=2, fail=0)
```

A detached throwaway worktree was populated from the worktree's `Assets` tree and changed scripts/docs, with 0 WAV binaries and 50 WAV sidecars. `scripts/fetch-audio.sh --check` reported the expected missing first WAV (download check only; the 1.3 GB archive was not downloaded). Running `scripts/static-checks.sh` immediately afterwards produced the 10-check, 0-fail result above.

## Documentation and fetch behavior

Added **What stays in Git** to `docs/AUDIO_ASSETS.md`: WAV sidecars remain because they hold catalog GUIDs, archives contain binaries only, and fetch restores binaries alongside existing metas. Added a `fetch-audio.sh` code comment documenting that the script never creates, overwrites, or deletes `.meta` files; its existing manifest-listed binary move behavior was left unchanged.

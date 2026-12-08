# Audio Assets Policy and Hosting Workflow

## 1. Policy and Rationale

Catch Rhythm stores its music library under `Assets/Musics/` (50 `.wav` files and 40 `.mp3` files). The project policy is **external versioned hosting + content-addressed manifest** (`audio.manifest.json`), rather than Git LFS or a Git history rewrite.

- **Why external versioned hosting + manifest**:
  - Keeps Git clones fast and lightweight once the cutover is executed, without coupling the repository to LFS server quotas or bandwidth billing.
  - Preserves bit-for-bit reproducibility through `audio.manifest.json` (recording `version`, `generated_at`, optional `base_url`, `total_bytes`, and per-file `path`, `bytes`, and `sha256`).
  - Allows any static object store or release host (configured via `base_url` in `audio.manifest.json`, or overridden at runtime via `CATCHRHYTHM_AUDIO_BASE_URL`) to serve versioned archives (`audio-<version>.tar.zst` or `audio-<version>.tar.gz` and `audio-<version>.sha256`).
- **Why not Git LFS**:
  - Git LFS introduces vendor lock-in, bandwidth/storage billing limits on hosted Git providers, and extra client setup (`git lfs install`) for contributors and CI runners.
  - A plain manifest + shell script workflow has no Git filter-driver dependency and works with standard HTTP hosting.
- **Why not a history rewrite**:
  - Rewriting Git history (`git filter-repo` / BFG) invalidates every existing clone, fork, branch, and commit reference across collaborators.
  - Keeping history intact and removing tracked `.wav` files only in a future, explicitly approved cutover commit avoids disruptive force-pushes.

## 2. Publish Procedure

Run all commands from the repository root:

1. **Generate or update the manifest**:
   ```sh
   sh scripts/gen-audio-manifest.sh [version]
   ```
   Walks `Assets/Musics/*.wav` in deterministic path order and writes `audio.manifest.json` (defaulting `version` to the current UTC date `YYYYMMDD`).

2. **Pack the versioned archive**:
   ```sh
   sh scripts/pack-audio.sh
   ```
   Verifies that `audio.manifest.json` matches every `.wav` file currently in `Assets/Musics/` (refusing to run on any mismatch), then writes:
   - `dist/audio-<version>.tar.zst` (or `dist/audio-<version>.tar.gz` as a local fallback when `zstd` is not installed)
   - `dist/audio-<version>.sha256`

   For hosted distribution, publish `audio-<version>.tar.zst` and `audio-<version>.sha256` to the versioned object store.

3. **Upload to the versioned host**:
   Upload `dist/audio-<version>.tar.zst` and `dist/audio-<version>.sha256` to the base URL path used by `CATCHRHYTHM_AUDIO_BASE_URL` (the host must serve both files at `${CATCHRHYTHM_AUDIO_BASE_URL}/audio-<version>.tar.zst` and `${CATCHRHYTHM_AUDIO_BASE_URL}/audio-<version>.sha256`).

4. **Commit the manifest**:
   Commit `audio.manifest.json` to Git. Do not commit `dist/`.

## 3. Fetch Procedure

Developers and CI jobs that need the `.wav` files after cutover (or want to verify a local checkout) run:

- **Verify local files without downloading**:
  ```sh
  sh scripts/fetch-audio.sh --check
  ```
  Exits `0` if every file listed in `audio.manifest.json` is present with matching byte length and SHA-256 hash; exits non-zero with a one-line reason otherwise.

- **Download and verify**:
  ```sh
  sh scripts/fetch-audio.sh
  ```
  `fetch-audio.sh` is idempotent: if all local files already match `audio.manifest.json`, it exits `0` without touching the network. Otherwise it resolves the download base from `CATCHRHYTHM_AUDIO_BASE_URL` (falling back to `base_url` in `audio.manifest.json`), downloads `audio-<version>.sha256` and the archive referenced therein (`audio-<version>.tar.zst` or `audio-<version>.tar.gz`), verifies the archive SHA-256, extracts into a temporary directory, verifies every extracted file against `audio.manifest.json`, and only then moves missing or mismatched files into `Assets/Musics/`.

## 4. Post-Cutover Repository Contents

Once the cutover is approved and executed:

- **The repository WILL contain**:
  - `audio.manifest.json` (version, timestamp, total byte count, and per-file sizes and SHA-256 digests)
  - `scripts/gen-audio-manifest.sh`, `scripts/pack-audio.sh`, `scripts/fetch-audio.sh`, and `scripts/static-checks.sh`
  - `docs/AUDIO_ASSETS.md`
  - `.meta` files and Unity project configuration as required by the project's asset management decisions
- **The repository WILL NOT contain**:
  - The large `.wav` audio blobs under `Assets/Musics/` (fetched on demand via `scripts/fetch-audio.sh`)
  - Generated `dist/` archives (ignored via `.gitignore`)

## What stays in Git

The `.wav.meta` sidecars stay in Git because they carry the GUIDs referenced by the music catalog. The hosted archive contains audio binaries only, and `scripts/fetch-audio.sh` restores those binaries beside the existing metas so the GUIDs never change.

## 5. Licensing and Approval Gate

- **Third-Party Licensing Notice**: The music packs in `Assets/Musics/` are third-party assets and may only be hosted, mirrored, or redistributed where their respective licences permit. Do not publish archives to public or unauthenticated endpoints unless the asset licences allow redistribution.
- **Cutover Approval Gate**: Removing the `.wav` files from Git (`git rm` / cutover) is a **separate, explicitly approval-gated step**. The music library remains in the repository as-is until the project owner approves the cutover, verifies external hosting availability, and authorizes the removal commit.

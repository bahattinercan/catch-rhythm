#!/bin/sh
set -eu

# Packs Assets/Musics/*.wav listed in audio.manifest.json into dist/.
# Refuses to run if audio.manifest.json is missing or does not match current files.
# Usage: scripts/pack-audio.sh

if python3 -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python3"
elif python -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python"
else
  echo "ERROR: python3 or python is required" >&2
  exit 1
fi

if ! command -v tar >/dev/null 2>&1; then
  echo "ERROR: tar is required" >&2
  exit 1
fi

LIST_FILE="$(mktemp)"
VER_FILE="$(mktemp)"
cleanup() {
  rm -f "$LIST_FILE" "$VER_FILE"
}
trap cleanup EXIT

"$PYTHON_BIN" - "$LIST_FILE" "$VER_FILE" <<'PY'
import hashlib
import json
import pathlib
import sys

root = pathlib.Path.cwd()
manifest_path = root / "audio.manifest.json"
if not manifest_path.is_file():
    print("ERROR: audio.manifest.json not found; run scripts/gen-audio-manifest.sh first", file=sys.stderr)
    sys.exit(1)

try:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
except Exception as exc:
    print(f"ERROR: failed to parse audio.manifest.json: {exc}", file=sys.stderr)
    sys.exit(1)

version = str(manifest.get("version", "")).strip()
files = manifest.get("files")
if not version or not isinstance(files, list) or not files:
    print("ERROR: audio.manifest.json is missing version or files list", file=sys.stderr)
    sys.exit(1)

musics_dir = root / "Assets" / "Musics"
if not musics_dir.is_dir():
    print("ERROR: Assets/Musics directory not found", file=sys.stderr)
    sys.exit(1)

current_wavs = sorted(
    (p.relative_to(root).as_posix() for p in musics_dir.iterdir() if p.is_file() and p.suffix.lower() == ".wav")
)
manifest_paths = [entry.get("path", "") for entry in files]

if sorted(manifest_paths) != current_wavs:
    manifest_set = set(manifest_paths)
    current_set = set(current_wavs)
    missing_from_disk = sorted(manifest_set - current_set)
    extra_on_disk = sorted(current_set - manifest_set)
    parts = []
    if missing_from_disk:
        parts.append(f"missing={len(missing_from_disk)} ({missing_from_disk[0]})")
    if extra_on_disk:
        parts.append(f"unlisted={len(extra_on_disk)} ({extra_on_disk[0]})")
    print("ERROR: manifest does not match Assets/Musics/*.wav: " + ", ".join(parts), file=sys.stderr)
    sys.exit(1)

total_bytes = 0
list_lines = []
for entry in files:
    rel_path = entry.get("path", "")
    expected_bytes = entry.get("bytes")
    expected_sha = entry.get("sha256", "")
    file_path = root / rel_path
    actual_bytes = file_path.stat().st_size
    if actual_bytes != expected_bytes:
        print(f"ERROR: size mismatch for {rel_path} (manifest={expected_bytes}, actual={actual_bytes})", file=sys.stderr)
        sys.exit(1)
    h = hashlib.sha256()
    with file_path.open("rb") as f:
        while True:
            chunk = f.read(1024 * 1024)
            if not chunk:
                break
            h.update(chunk)
    actual_sha = h.hexdigest()
    if actual_sha != expected_sha:
        print(f"ERROR: sha256 mismatch for {rel_path} (manifest={expected_sha}, actual={actual_sha})", file=sys.stderr)
        sys.exit(1)
    total_bytes += actual_bytes
    list_lines.append(rel_path)

if total_bytes != manifest.get("total_bytes"):
    print("ERROR: manifest total_bytes does not match sum of file sizes", file=sys.stderr)
    sys.exit(1)

pathlib.Path(sys.argv[1]).write_text("\n".join(list_lines) + "\n", encoding="utf-8", newline="\n")
pathlib.Path(sys.argv[2]).write_text(version, encoding="utf-8", newline="\n")
PY
VERSION="$(cat "$VER_FILE")"

mkdir -p dist

if command -v zstd >/dev/null 2>&1; then
  ARCHIVE_NAME="audio-${VERSION}.tar.zst"
  ARCHIVE_PATH="dist/${ARCHIVE_NAME}"
  echo "Packing with zstd: ${ARCHIVE_PATH}"
  tar -cf - -T "$LIST_FILE" | zstd -q -f -o "$ARCHIVE_PATH"
elif command -v gzip >/dev/null 2>&1; then
  ARCHIVE_NAME="audio-${VERSION}.tar.gz"
  ARCHIVE_PATH="dist/${ARCHIVE_NAME}"
  echo "zstd not found; falling back to gzip: ${ARCHIVE_PATH}"
  tar -czf "$ARCHIVE_PATH" -T "$LIST_FILE"
else
  echo "ERROR: neither zstd nor gzip is available to compress the archive" >&2
  exit 1
fi

SHA_PATH="dist/audio-${VERSION}.sha256"
"$PYTHON_BIN" - "$ARCHIVE_PATH" "$ARCHIVE_NAME" "$SHA_PATH" <<'PY'
import hashlib
import pathlib
import sys

archive_path = pathlib.Path(sys.argv[1])
archive_name = sys.argv[2]
sha_path = pathlib.Path(sys.argv[3])

h = hashlib.sha256()
with archive_path.open("rb") as f:
    while True:
        chunk = f.read(1024 * 1024)
        if not chunk:
            break
        h.update(chunk)

digest = h.hexdigest()
sha_path.write_text(f"{digest}  {archive_name}\n", encoding="utf-8", newline="\n")
print(f"Wrote {archive_path.as_posix()} ({archive_path.stat().st_size} bytes)")
print(f"Wrote {sha_path.as_posix()} ({digest})")
PY

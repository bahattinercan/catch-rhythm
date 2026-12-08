#!/bin/sh
set -eu

# Verifies or fetches Assets/Musics/*.wav from ${CATCHRHYTHM_AUDIO_BASE_URL}
# according to audio.manifest.json.
# Usage: scripts/fetch-audio.sh [--check] [--root <dir>]

CHECK_ONLY=0
ROOT_DIR="."

while [ "$#" -gt 0 ]; do
  case "$1" in
    --check)
      CHECK_ONLY=1
      shift
      ;;
    --root)
      if [ "$#" -lt 2 ] || [ -z "${2:-}" ]; then
        echo "ERROR: --root requires a directory argument" >&2
        exit 1
      fi
      ROOT_DIR="$2"
      shift 2
      ;;
    -h|--help)
      echo "Usage: scripts/fetch-audio.sh [--check] [--root <dir>]"
      exit 0
      ;;
    *)
      echo "ERROR: unknown argument: $1" >&2
      exit 1
      ;;
  esac
done

if python3 -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python3"
elif python -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python"
else
  echo "ERROR: python3 or python is required" >&2
  exit 1
fi

if [ ! -d "$ROOT_DIR" ]; then
  echo "ERROR: root directory not found: $ROOT_DIR" >&2
  exit 1
fi

if [ "$CHECK_ONLY" -eq 1 ]; then
  "$PYTHON_BIN" - "$ROOT_DIR" <<'PY'
import hashlib
import json
import pathlib
import sys

root = pathlib.Path(sys.argv[1]).resolve()
manifest_path = root / "audio.manifest.json"
if not manifest_path.is_file():
    print("ERROR: audio.manifest.json not found", file=sys.stderr)
    sys.exit(1)

try:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
except Exception as exc:
    print(f"ERROR: invalid audio.manifest.json: {exc}", file=sys.stderr)
    sys.exit(1)

files = manifest.get("files")
if not isinstance(files, list) or not files:
    print("ERROR: audio.manifest.json has no files entries", file=sys.stderr)
    sys.exit(1)

total_bytes = 0
for entry in files:
    rel_path = entry.get("path", "")
    expected_bytes = entry.get("bytes")
    expected_sha = entry.get("sha256", "")
    target = root / rel_path
    if not target.is_file():
        print(f"ERROR: missing file: {rel_path}", file=sys.stderr)
        sys.exit(1)
    actual_bytes = target.stat().st_size
    if actual_bytes != expected_bytes:
        print(f"ERROR: size mismatch for {rel_path} (expected={expected_bytes}, actual={actual_bytes})", file=sys.stderr)
        sys.exit(1)
    h = hashlib.sha256()
    with target.open("rb") as f:
        while True:
            chunk = f.read(1024 * 1024)
            if not chunk:
                break
            h.update(chunk)
    actual_sha = h.hexdigest()
    if actual_sha != expected_sha:
        print(f"ERROR: sha256 mismatch for {rel_path} (expected={expected_sha}, actual={actual_sha})", file=sys.stderr)
        sys.exit(1)
    total_bytes += actual_bytes

print(f"OK: verified {len(files)} files ({total_bytes} bytes) against audio.manifest.json")
PY
  exit 0
fi

# Idempotent pre-check: if all files already match, skip download.
if "$PYTHON_BIN" - "$ROOT_DIR" >/dev/null 2>&1 <<'PY'
import hashlib
import json
import pathlib
import sys

root = pathlib.Path(sys.argv[1]).resolve()
manifest_path = root / "audio.manifest.json"
if not manifest_path.is_file():
    sys.exit(1)
manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
files = manifest.get("files")
if not isinstance(files, list) or not files:
    sys.exit(1)
for entry in files:
    target = root / entry.get("path", "")
    if not target.is_file() or target.stat().st_size != entry.get("bytes"):
        sys.exit(1)
    h = hashlib.sha256()
    with target.open("rb") as f:
        while True:
            chunk = f.read(1024 * 1024)
            if not chunk:
                break
            h.update(chunk)
    if h.hexdigest() != entry.get("sha256"):
        sys.exit(1)
PY
then
  echo "OK: all audio files already match audio.manifest.json; skipping download"
  exit 0
fi

TMP_DIR="$(mktemp -d)"
cleanup() {
  rm -rf "$TMP_DIR"
}
trap cleanup EXIT

VER_FILE="${TMP_DIR}/version.txt"
MANIFEST_BASE_FILE="${TMP_DIR}/base_url.txt"
"$PYTHON_BIN" - "$ROOT_DIR" "$VER_FILE" "$MANIFEST_BASE_FILE" <<'PY'
import json
import pathlib
import sys

manifest_path = pathlib.Path(sys.argv[1]).resolve() / "audio.manifest.json"
if not manifest_path.is_file():
    print("ERROR: audio.manifest.json not found", file=sys.stderr)
    sys.exit(1)
try:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
except Exception as exc:
    print(f"ERROR: invalid audio.manifest.json: {exc}", file=sys.stderr)
    sys.exit(1)
version = str(manifest.get("version", "")).strip()
if not version:
    print("ERROR: audio.manifest.json is missing version", file=sys.stderr)
    sys.exit(1)
base_url = str(manifest.get("base_url", "")).strip()
pathlib.Path(sys.argv[2]).write_text(version, encoding="utf-8", newline="\n")
pathlib.Path(sys.argv[3]).write_text(base_url, encoding="utf-8", newline="\n")
PY
VERSION="$(cat "$VER_FILE")"
BASE_URL="${CATCHRHYTHM_AUDIO_BASE_URL:-$(cat "$MANIFEST_BASE_FILE")}"
if [ -z "$BASE_URL" ]; then
  echo "ERROR: CATCHRHYTHM_AUDIO_BASE_URL is not set and audio.manifest.json has no base_url" >&2
  exit 1
fi
BASE_URL="${BASE_URL%/}"

if ! command -v curl >/dev/null 2>&1; then
  echo "ERROR: curl is required to download audio archive" >&2
  exit 1
fi

if ! command -v tar >/dev/null 2>&1; then
  echo "ERROR: tar is required to extract audio archive" >&2
  exit 1
fi

SHA_NAME="audio-${VERSION}.sha256"
SHA_FILE="${TMP_DIR}/${SHA_NAME}"
EXTRACT_DIR="${TMP_DIR}/extract"
mkdir -p "$EXTRACT_DIR"

if ! curl -fsSL "${BASE_URL}/${SHA_NAME}" -o "$SHA_FILE"; then
  echo "ERROR: failed to download ${BASE_URL}/${SHA_NAME}" >&2
  exit 1
fi

ARCHIVE_NAME_FILE="${TMP_DIR}/archive_name.txt"
"$PYTHON_BIN" - "$SHA_FILE" "$VERSION" "$ARCHIVE_NAME_FILE" <<'PY'
import pathlib
import sys

sha_text = pathlib.Path(sys.argv[1]).read_text(encoding="utf-8").strip()
version = sys.argv[2]
parts = sha_text.split()
archive_name = parts[1].lstrip("*") if len(parts) >= 2 else f"audio-{version}.tar.zst"
pathlib.Path(sys.argv[3]).write_text(archive_name, encoding="utf-8", newline="\n")
PY
ARCHIVE_NAME="$(cat "$ARCHIVE_NAME_FILE")"
ARCHIVE_FILE="${TMP_DIR}/${ARCHIVE_NAME}"

if ! curl -fsSL "${BASE_URL}/${ARCHIVE_NAME}" -o "$ARCHIVE_FILE"; then
  echo "ERROR: failed to download ${BASE_URL}/${ARCHIVE_NAME}" >&2
  exit 1
fi

"$PYTHON_BIN" - "$ARCHIVE_FILE" "$SHA_FILE" <<'PY'
import hashlib
import pathlib
import sys

archive_file = pathlib.Path(sys.argv[1])
sha_file = pathlib.Path(sys.argv[2])
text = sha_file.read_text(encoding="utf-8").strip()
if not text:
    print("ERROR: downloaded sha256 file is empty", file=sys.stderr)
    sys.exit(1)
expected = text.split()[0].lower()
h = hashlib.sha256()
with archive_file.open("rb") as f:
    while True:
        chunk = f.read(1024 * 1024)
        if not chunk:
            break
        h.update(chunk)
actual = h.hexdigest().lower()
if actual != expected:
    print(f"ERROR: archive sha256 mismatch (expected={expected}, actual={actual})", file=sys.stderr)
    sys.exit(1)
PY

case "$ARCHIVE_NAME" in
  *.tar.zst)
    if ! command -v zstd >/dev/null 2>&1; then
      echo "ERROR: zstd is required to extract ${ARCHIVE_NAME}" >&2
      exit 1
    fi
    if ! zstd -dc "$ARCHIVE_FILE" | tar -xf - -C "$EXTRACT_DIR"; then
      echo "ERROR: failed to extract ${ARCHIVE_NAME}" >&2
      exit 1
    fi
    ;;
  *.tar.gz|*.tgz)
    if ! tar -xzf "$ARCHIVE_FILE" -C "$EXTRACT_DIR"; then
      echo "ERROR: failed to extract ${ARCHIVE_NAME}" >&2
      exit 1
    fi
    ;;
  *)
    echo "ERROR: unsupported archive format: ${ARCHIVE_NAME}" >&2
    exit 1
    ;;
esac

"$PYTHON_BIN" - "$ROOT_DIR" "$EXTRACT_DIR" <<'PY'
import hashlib
import json
import pathlib
import shutil
import sys

root = pathlib.Path(sys.argv[1]).resolve()
extract_dir = pathlib.Path(sys.argv[2]).resolve()
manifest = json.loads((root / "audio.manifest.json").read_text(encoding="utf-8"))
files = manifest.get("files", [])

def file_matches(path_obj, expected_bytes, expected_sha):
    if not path_obj.is_file() or path_obj.stat().st_size != expected_bytes:
        return False
    h = hashlib.sha256()
    with path_obj.open("rb") as f:
        while True:
            chunk = f.read(1024 * 1024)
            if not chunk:
                break
            h.update(chunk)
    return h.hexdigest() == expected_sha

# Verify every extracted file against the manifest before moving anything.
for entry in files:
    rel_path = entry.get("path", "")
    extracted = extract_dir / rel_path
    if not extracted.is_file():
        print(f"ERROR: extracted archive missing {rel_path}", file=sys.stderr)
        sys.exit(1)
    if not file_matches(extracted, entry.get("bytes"), entry.get("sha256")):
        print(f"ERROR: extracted file failed verification: {rel_path}", file=sys.stderr)
        sys.exit(1)

moved = 0
skipped = 0
# Only manifest-listed audio binaries are moved; this script never creates, overwrites, or deletes .meta files.
for entry in files:
    rel_path = entry.get("path", "")
    dest = root / rel_path
    if file_matches(dest, entry.get("bytes"), entry.get("sha256")):
        skipped += 1
        continue
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.move(str(extract_dir / rel_path), str(dest))
    moved += 1

print(f"OK: fetched audio files (moved={moved}, skipped={skipped})")
PY

#!/bin/sh
set -eu

# Generates audio.manifest.json from Assets/Musics/*.wav.
# Usage: scripts/gen-audio-manifest.sh [version] [base_url]

VERSION="${1:-}"
BASE_URL="${2:-${CATCHRHYTHM_AUDIO_BASE_URL:-}}"

if python3 -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python3"
elif python -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python"
else
  echo "ERROR: python3 or python is required" >&2
  exit 1
fi

"$PYTHON_BIN" - "$VERSION" "$BASE_URL" <<'PY'
import datetime
import hashlib
import json
import pathlib
import sys

root = pathlib.Path.cwd()
musics_dir = root / "Assets" / "Musics"
if not musics_dir.is_dir():
    print("ERROR: Assets/Musics directory not found", file=sys.stderr)
    sys.exit(1)

wav_files = sorted(
    (p for p in musics_dir.iterdir() if p.is_file() and p.suffix.lower() == ".wav"),
    key=lambda p: p.relative_to(root).as_posix(),
)

if not wav_files:
    print("ERROR: no .wav files found in Assets/Musics", file=sys.stderr)
    sys.exit(1)

now_utc = datetime.datetime.now(datetime.timezone.utc)
version = sys.argv[1].strip() if len(sys.argv) > 1 and sys.argv[1].strip() else now_utc.strftime("%Y%m%d")
generated_at = now_utc.strftime("%Y-%m-%dT%H:%M:%SZ")

entries = []
total_bytes = 0
for path in wav_files:
    rel_path = path.relative_to(root).as_posix()
    size = path.stat().st_size
    h = hashlib.sha256()
    with path.open("rb") as f:
        while True:
            chunk = f.read(1024 * 1024)
            if not chunk:
                break
            h.update(chunk)
    entries.append({
        "path": rel_path,
        "bytes": size,
        "sha256": h.hexdigest(),
    })
    total_bytes += size

out_path = root / "audio.manifest.json"
base_url = sys.argv[2].strip() if len(sys.argv) > 2 and sys.argv[2].strip() else ""
if not base_url and out_path.is_file():
    try:
        existing = json.loads(out_path.read_text(encoding="utf-8"))
        base_url = str(existing.get("base_url", "")).strip()
    except Exception:
        base_url = ""

manifest = {
    "version": version,
    "generated_at": generated_at,
}
if base_url:
    manifest["base_url"] = base_url.rstrip("/")
manifest["total_bytes"] = total_bytes
manifest["files"] = entries

out_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
print(f"Wrote {out_path.name}: version={version}, files={len(entries)}, total_bytes={total_bytes}")
PY

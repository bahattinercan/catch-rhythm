#!/bin/sh
set -eu

# Generates audio.manifest.json from Assets/Musics/*.wav.
# Usage: scripts/gen-audio-manifest.sh [version]

VERSION="${1:-}"

if python3 -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python3"
elif python -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python"
else
  echo "ERROR: python3 or python is required" >&2
  exit 1
fi

"$PYTHON_BIN" - "$VERSION" <<'PY'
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

manifest = {
    "version": version,
    "generated_at": generated_at,
    "total_bytes": total_bytes,
    "files": entries,
}

out_path = root / "audio.manifest.json"
out_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
print(f"Wrote {out_path.name}: version={version}, files={len(entries)}, total_bytes={total_bytes}")
PY

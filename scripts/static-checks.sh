#!/bin/sh
set -eu

if python3 -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python3"
elif python -c "import sys" >/dev/null 2>&1; then
  PYTHON_BIN="python"
else
  echo "ERROR: python3 or python is required" >&2
  exit 1
fi

"$PYTHON_BIN" - <<'PY'
import hashlib
import json
import pathlib
import re
import subprocess
import sys

root = pathlib.Path.cwd()
checks = []
assets = root / "Assets"
all_paths = list(assets.rglob("*"))
missing = [str(path.relative_to(root)) for path in all_paths if not path.name.endswith(".meta") and not pathlib.Path(str(path) + ".meta").exists()]
orphaned = [path for path in all_paths if path.name.endswith(".meta") and not pathlib.Path(str(path)[:-5]).exists()]
external_audio = [path for path in orphaned if path.name.endswith(".wav.meta")]
unexpected_orphaned = [path for path in orphaned if not path.name.endswith(".wav.meta")]
checks.append(("assets-have-meta", "OK" if not missing else "FAIL", ", ".join(missing[:5])))
orphan_detail = ""
if external_audio:
    orphan_detail = "external audio .meta: " + ", ".join(str(path.relative_to(root)) for path in external_audio)
if unexpected_orphaned:
    orphan_detail = ", ".join(str(path.relative_to(root)) for path in unexpected_orphaned[:5])
checks.append(("meta-files-have-assets", "FAIL" if unexpected_orphaned else "SKIP" if external_audio else "OK", orphan_detail))
version = (root / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
checks.append(("unity-version", "OK" if "6000.3.28f1" in version else "FAIL", "expected 6000.3.28f1"))
manifest = json.loads((root / "Packages/manifest.json").read_text(encoding="utf-8"))
deps = manifest.get("dependencies", {})
checks.append(("package-ugui", "OK" if "com.unity.ugui" in deps else "FAIL", "com.unity.ugui missing"))
checks.append(("package-test-framework", "OK" if deps.get("com.unity.test-framework") == "1.6.0" else "FAIL", "expected com.unity.test-framework 1.6.0"))
modules = [name for name in deps if name.startswith("com.unity.modules.")]
# Unity 6000.3.28f1 writes these editor-managed module dependencies to manifest.json.
editor_managed_modules = {
    "com.unity.modules.accessibility",
    "com.unity.modules.adaptiveperformance",
    "com.unity.modules.vectorgraphics",
}
unexpected_modules = [name for name in modules if name not in editor_managed_modules]
checks.append(("unity-modules-allow-list", "OK" if not unexpected_modules else "FAIL", "unexpected entries: " + ", ".join(unexpected_modules)))
build_settings = (root / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
menu = build_settings.find("Assets/Scenes/Menu.unity")
gameplay = build_settings.find("Assets/Scenes/Gameplay.unity")
checks.append(("menu-before-gameplay", "OK" if menu >= 0 and gameplay > menu else "FAIL", "expected Menu before Gameplay"))
asmdef = root / "Assets/Tests/EditMode/CatchRhythm.EditMode.Tests.asmdef"
checks.append(("editmode-asmdef", "OK" if asmdef.is_file() else "FAIL", "test assembly definition missing"))
tracked = subprocess.run(["git", "ls-files"], cwd=root, check=True, capture_output=True, text=True).stdout.splitlines()
tracked_keystores = [path for path in tracked if re.search(r"\.(keystore|jks|p12)$", path, re.IGNORECASE)]
settings = (root / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
keystore_name = re.search(r"^[ \t]*AndroidKeystoreName:[ \t]*([^\r\n]*?)[ \t]*$", settings, re.MULTILINE)
signing_hygiene = not tracked_keystores and keystore_name is not None and not keystore_name.group(1)
checks.append(("signing-hygiene", "OK" if signing_hygiene else "FAIL", "tracked keystore or non-empty AndroidKeystoreName"))

audio_manifest_path = root / "audio.manifest.json"
if not audio_manifest_path.is_file():
    checks.append(("audio-manifest", "SKIP", "audio.manifest.json not present"))
else:
    tracked_set = set(tracked)
    audio_status = "OK"
    audio_detail = ""
    try:
        audio_manifest = json.loads(audio_manifest_path.read_text(encoding="utf-8"))
        entries = audio_manifest.get("files")
        if not isinstance(entries, list) or not entries:
            audio_status = "FAIL"
            audio_detail = "audio.manifest.json has no files entries"
        else:
            absent_untracked = []
            for entry in entries:
                rel_path = entry.get("path", "")
                target = root / rel_path
                if not target.is_file():
                    if rel_path in tracked_set:
                        audio_status = "FAIL"
                        audio_detail = f"tracked audio file missing: {rel_path}"
                        break
                    absent_untracked.append(rel_path)
                    continue
                if target.stat().st_size != entry.get("bytes"):
                    audio_status = "FAIL"
                    audio_detail = f"size mismatch for {rel_path}"
                    break
                h = hashlib.sha256()
                with target.open("rb") as f:
                    while True:
                        chunk = f.read(1024 * 1024)
                        if not chunk:
                            break
                        h.update(chunk)
                if h.hexdigest() != entry.get("sha256"):
                    audio_status = "FAIL"
                    audio_detail = f"sha256 mismatch for {rel_path}"
                    break
            if audio_status == "OK" and absent_untracked:
                audio_status = "SKIP"
                audio_detail = f"{len(absent_untracked)} untracked audio file(s) not fetched"
    except Exception as exc:
        audio_status = "FAIL"
        audio_detail = f"invalid audio.manifest.json: {exc}"
    checks.append(("audio-manifest", audio_status, audio_detail))

for name, status, detail in checks:
    print(status + " " + name + (" " + detail if status != "OK" and detail else ""))
ok_count = sum(1 for _, status, _ in checks if status == "OK")
skip_count = sum(1 for _, status, _ in checks if status == "SKIP")
fail_count = sum(1 for _, status, _ in checks if status == "FAIL")
print(f"Total checks: {len(checks)} (ok={ok_count}, skip={skip_count}, fail={fail_count})")
sys.exit(0 if fail_count == 0 else 1)
PY

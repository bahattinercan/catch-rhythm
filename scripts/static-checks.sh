#!/bin/sh
set -eu

python3 - <<'PY'
import json
import pathlib
import sys

root = pathlib.Path.cwd()
checks = []
assets = root / "Assets"
all_paths = list(assets.rglob("*"))
missing = [str(path.relative_to(root)) for path in all_paths if not path.name.endswith(".meta") and not pathlib.Path(str(path) + ".meta").exists()]
orphaned = [str(path.relative_to(root)) for path in all_paths if path.name.endswith(".meta") and not pathlib.Path(str(path)[:-5]).exists()]
checks.append(("assets-have-meta", not missing, ", ".join(missing[:5])))
checks.append(("meta-files-have-assets", not orphaned, ", ".join(orphaned[:5])))
version = (root / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
checks.append(("unity-version", "6000.3.28f1" in version, "expected 6000.3.28f1"))
manifest = json.loads((root / "Packages/manifest.json").read_text(encoding="utf-8"))
deps = manifest.get("dependencies", {})
checks.append(("package-ugui", "com.unity.ugui" in deps, "com.unity.ugui missing"))
checks.append(("package-test-framework", deps.get("com.unity.test-framework") == "1.6.0", "expected com.unity.test-framework 1.6.0"))
modules = [name for name in deps if name.startswith("com.unity.modules.")]
# Unity 6000.3.28f1 writes these editor-managed module dependencies to manifest.json.
editor_managed_modules = {
    "com.unity.modules.accessibility",
    "com.unity.modules.adaptiveperformance",
    "com.unity.modules.vectorgraphics",
}
unexpected_modules = [name for name in modules if name not in editor_managed_modules]
checks.append(("unity-modules-allow-list", not unexpected_modules, "unexpected entries: " + ", ".join(unexpected_modules)))
build_settings = (root / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
menu = build_settings.find("Assets/Scenes/Menu.unity")
gameplay = build_settings.find("Assets/Scenes/Gameplay.unity")
checks.append(("menu-before-gameplay", menu >= 0 and gameplay > menu, "expected Menu before Gameplay"))
asmdef = root / "Assets/Tests/EditMode/CatchRhythm.EditMode.Tests.asmdef"
checks.append(("editmode-asmdef", asmdef.is_file(), "test assembly definition missing"))
for name, passed, detail in checks:
    print(("OK " if passed else "FAIL ") + name + (" " + detail if not passed else ""))
sys.exit(0 if all(passed for _, passed, _ in checks) else 1)
PY

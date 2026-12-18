"""Check tracked Unity project files from the repository root without Unity."""
import json
import re
import subprocess
import sys
from pathlib import Path, PurePosixPath


def check_conflicts():
    # git grep returns 1 for no matches. Treat other errors as failures.
    result = subprocess.run([
        "git", "grep", "-InE", r"^(<<<<<<< |=======[[:space:]]*$|>>>>>>> )"
    ])
    if result.returncode == 0:
        yield "Unresolved merge markers (see lines above)"
    elif result.returncode != 1:
        result.check_returncode()


def check_assets(files, guids):
    assets = {p for p in files if p.startswith("Assets/")}
    folders = {str(d) for p in assets for d in PurePosixPath(p).parents}
    owners = {}
    for path in sorted(assets | folders):
        if path in (".", "Assets"):
            continue
        if not path.endswith(".meta"):
            if path + ".meta" not in assets:
                yield f"{path}: missing .meta"
            continue
        text = Path(path).read_text(encoding="utf-8-sig")
        asset = path[:-5]
        # Git does not track empty Unity folders.
        if "folderAsset: yes" in text.splitlines():
            if asset in assets:
                yield f"{path}: folder metadata for a file"
        elif asset not in assets:
            yield f"{path}: missing asset"
        ids = re.findall(r"^guid: (.*)$", text, re.M)
        if len(ids) != 1 or not re.fullmatch("[0-9a-f]{32}", ids[0]):
            yield f"{path}: missing or malformed GUID"
            continue
        guid = ids[0]
        if guid in owners:
            yield f"{path}: duplicate GUID shared with {owners[guid]}"
        owners[guid] = path
        guids[asset] = guid


def check_scenes(files, guids):
    settings = Path("ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8-sig")
    enabled = 0
    for block in re.split(r"^  - enabled: ", settings, flags=re.M)[1:]:
        if block.splitlines()[0] != "1":
            continue
        enabled += 1
        fields = dict(re.findall(r"^    (path|guid): (.*)$", block, re.M))
        scene = fields.get("path", "")
        if scene not in files or not scene.endswith(".unity"):
            yield f"Build Settings: missing scene {scene!r}"
        elif scene not in guids or fields.get("guid") != guids[scene]:
            yield f"{scene}: Build Settings GUID differs from .meta"
    if not enabled:
        yield "Build Settings: no enabled scenes"


def check_packages():
    def dependencies(name):
        return json.loads(Path("Packages", name).read_text(encoding="utf-8-sig"))["dependencies"]

    manifest = dependencies("manifest.json")
    locked = dependencies("packages-lock.json")
    for name, version in manifest.items():
        entry = locked.get(name, {})
        if entry.get("version") != version or entry.get("depth") != 0:
            yield f"{name}: lock file does not match direct dependency {version}"
    for name, entry in locked.items():
        for dependency in entry["dependencies"]:
            if dependency not in locked:
                yield f"{name}: missing locked dependency {dependency}"


if __name__ == "__main__":
    tracked = set(subprocess.check_output(["git", "ls-files", "-z"]).decode().split("\0"))
    asset_guids = {}
    errors = [
        *check_conflicts(),
        *check_assets(tracked, asset_guids),
        *check_scenes(tracked, asset_guids),
        *check_packages(),
    ]
    if errors:
        sys.exit("\n".join(errors))
    print(f"Project checks passed ({len(asset_guids)} asset GUIDs)")

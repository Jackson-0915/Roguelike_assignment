"""Package only player files and optionally publish a new version from main."""
from hashlib import sha256
import re
import subprocess
from zipfile import ZipFile, ZIP_DEFLATED

REPO = "Jackson-0915/Roguelike_assignment"


def package(player, sha):
    archive = player.parent / f"NoBackup-Win64-{sha[:12]}.zip"
    with ZipFile(archive, "x", ZIP_DEFLATED, compresslevel=3) as out:
        for file in sorted(player.rglob("*")):
            rel = file.relative_to(player)
            if not file.is_file() or file.suffix.lower() in (".pdb", ".mdb"):
                continue
            if rel.parts[0] in ("NoBackup_Data", "MonoBleedingEdge") or rel.as_posix() in (
                    "NoBackup.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe"):
                out.write(file, rel.as_posix())
    with ZipFile(archive) as result:
        if result.testzip() or not {"NoBackup.exe", "UnityPlayer.dll",
                                   "NoBackup_Data/Managed/Assembly-CSharp.dll"} <= set(result.namelist()):
            raise RuntimeError("Invalid Win64 archive")
    digest = sha256()
    with archive.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    checksum = archive.with_suffix(".zip.sha256")
    checksum.write_text(f"{digest.hexdigest()}  {archive.name}\n", encoding="ascii")
    print(f"Verified {archive} ({digest.hexdigest()})")
    return archive, checksum


def publish(tag, sha, artifacts):
    if not re.fullmatch(r"v\d+\.\d+\.\d+", tag):
        raise ValueError("Expected a new vMAJOR.MINOR.PATCH version")
    remote = f"https://github.com/{REPO}.git"
    refs = subprocess.check_output(["git", "ls-remote", remote, "refs/heads/main",
                                    f"refs/tags/{tag}"], text=True).strip()
    if refs != f"{sha}\trefs/heads/main":
        raise RuntimeError("Release requires current remote main and an unused tag")
    verdict = subprocess.check_output([
        "gh", "api", f"repos/{REPO}/commits/{sha}/check-runs", "--jq",
        '.check_runs[] | select(.name=="integrity" and .app.id==15368) | .conclusion'
    ], text=True).strip()
    if verdict != "success":
        raise RuntimeError("main integrity check is missing, pending or unsuccessful")
    subprocess.run(["gh", "release", "create", tag, "--repo", REPO, "--target", sha,
                    "--title", f"No Backup {tag}", "--generate-notes", *artifacts], check=True)

"""Run a trusted, reviewed revision with an activated Windows Unity editor."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

from verify_unity import verify_gameplay, verify_player
from performance import measure
from release import package, publish


def output(*args):
    return subprocess.check_output(args, text=True).strip()


def clean_project(project):
    # Unity's PackageCache can exceed MAX_PATH even on a normal checkout.
    root = Path("Builds/CI").resolve()
    if project.resolve().parent.parent != root or project.name != "Project" or project.is_symlink():
        raise ValueError("Unexpected CI project path")
    path = str(project.resolve())
    if os.name == "nt":
        path = "\\\\?\\UNC\\" + path[2:] if path.startswith("\\\\") else "\\\\?\\" + path
    shutil.rmtree(path)


def run_editor(editor, project, log, *args):
    print(f"Starting Unity, log: {log}", flush=True)
    subprocess.run([editor, "-batchmode", "-projectPath", project, "-logFile", log,
                    "-buildTarget", "Win64", *args], check=True, timeout=1800,
                   creationflags=subprocess.CREATE_NO_WINDOW)


def validate(sha, editor, stress):
    folder = Path("Builds/CI").resolve()
    folder.mkdir(parents=True, exist_ok=True)
    run = Path(tempfile.mkdtemp(prefix=sha[:8] + "-", dir=folder))
    project = run / "Project"
    project.mkdir()
    # Export only committed inputs. Never import untracked files or old build outputs.
    archive = run / "source.tar"
    subprocess.run(["git", "archive", "-o", archive, sha,
                    "Assets", "Packages", "ProjectSettings"], check=True)
    subprocess.run(["tar", "-xf", archive, "-C", project], check=True)
    archive.unlink()
    tests = run / "Checks.log"
    flags = ["-stressConstruction", "-renderStress", "-stressHouses"] if stress else []
    run_editor(editor, project, tests, "-executeMethod", "RunChecks.Launch", *flags)
    count = verify_gameplay(tests)
    print(f"{count} gameplay checks passed", flush=True)
    fps = None
    if stress:
        report_file = run / "HousingStress1080.txt"
        shutil.copyfile(project / "Library" / report_file.name, report_file)
        fps = measure(report_file)
    player = run / "Player"
    player.mkdir()
    build = run / "Build.log"
    run_editor(editor, project, build, "-quit", "-buildWindows64Player", player / "NoBackup.exe")
    verify_player(build, player)
    print(f"Verified Win64 player: {player}")
    clean_project(project)
    return count, fps, player


def report(sha, state, description):
    subprocess.run(["gh", "api", "--silent", "--method", "POST",
                    f"repos/Jackson-0915/Roguelike_assignment/statuses/{sha}",
                    "-f", "context=unity-win64", "-f", f"state={state}",
                    "-f", f"description={description}"], check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--editor", default=os.environ.get(
        "UNITY_EDITOR", "C:/Program Files/Unity 2022.3.53f1/Editor/Unity.exe"))
    parser.add_argument("sha", help="Full reviewed commit SHA at HEAD")
    parser.add_argument("--report", action="store_true", help="Publish the result to GitHub")
    parser.add_argument("--stress", action="store_true", help="Require reference GPU performance")
    parser.add_argument("--publish", metavar="vX.Y.Z", help="Publish a new GitHub Release from main")
    args = parser.parse_args()
    if args.sha != output("git", "rev-parse", "HEAD"):
        parser.error("Review and check out the exact commit first")
    if output("git", "status", "--porcelain", "--", "ci"):
        parser.error("Commit or discard local CI edits before validating")
    if args.report:
        report(args.sha, "pending", "Running Unity gameplay checks and Windows build")
    try:
        passed, fps, player = validate(args.sha, args.editor, args.stress or bool(args.publish))
        artifacts = package(player, args.sha)
    except (Exception, KeyboardInterrupt):
        if args.report:
            report(args.sha, "failure", "Unity validation failed or was interrupted")
        raise
    if args.report:
        extra = f", {fps} FPS" if fps else ""
        report(args.sha, "success", f"{passed} gameplay checks passed, Win64 player verified{extra}")
    if args.publish:
        publish(args.publish, args.sha, artifacts)

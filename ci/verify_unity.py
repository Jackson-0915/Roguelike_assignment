"""Validate fresh Unity logs and Windows player output from a CI run."""
import re
from pathlib import Path


def verify_gameplay(log):
    text = Path(log).read_text(encoding="utf-8-sig", errors="replace")
    count = len(re.findall(r"^PASS ", text, re.M))
    if not re.search(r"^CHECKS PASSED$", text, re.M) or not count:
        raise RuntimeError(f"RunChecks did not finish after {count} checks. See {log}")
    if re.search(r"^FAILED |error CS\d+:|^Shader error", text, re.M):
        raise RuntimeError(f"Unity reported errors. See {log}")
    return count


def verify_player(log, folder):
    text = Path(log).read_text(encoding="utf-8-sig", errors="replace")
    if "Build Finished, Result: Success." not in text:
        raise RuntimeError(f"Win64 build did not succeed. See {log}")
    for filename in ("NoBackup.exe", "UnityPlayer.dll", "NoBackup_Data/globalgamemanagers",
                     "NoBackup_Data/Managed/Assembly-CSharp.dll"):
        path = Path(folder) / filename
        if not path.is_file() or not path.stat().st_size:
            raise RuntimeError(f"Missing or empty build output: {path}")

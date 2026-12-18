"""Compare the existing housing stress test against the reference laptop."""
import math
from pathlib import Path


def measure(report):
    lines = Path(report).read_text(encoding="utf-8-sig").splitlines()
    reference = "Unity 2022.3.53f1 | NVIDIA GeForce RTX 3060 Laptop GPU | camera 1920x1080 | batchmode=True | offscreen=True"
    if not lines or lines[0] != reference:
        raise ValueError("Unexpected GPU, Unity version or resolution. Review the baseline first.")
    heavy, = [line for line in lines if line.startswith("STRESS heavy=True ")]
    values = dict(item.split("=") for item in heavy.split()[2:])
    frames = int(values["frames"])
    fps = float(values["fps"])
    p95 = float(values["p95"].removesuffix("ms"))
    seconds = float(values["seconds"])
    if not (frames > 0 and int(values["renders"]) == frames and seconds >= 30
            and int(values["enemies"]) == 64 and int(values["shots"]) > 0
            and math.isclose(frames / seconds, fps, abs_tol=0.1) and 0 < p95 < math.inf):
        raise ValueError("Invalid housing stress measurement")
    print(heavy, flush=True)
    # Allow 15% variation from 87.8 FPS while keeping p95 within the 60 FPS budget.
    if fps < 87.8 * 0.85 or p95 > 1000 / 60:
        raise RuntimeError(f"Performance regression: {fps} FPS, p95 {p95} ms")
    return fps

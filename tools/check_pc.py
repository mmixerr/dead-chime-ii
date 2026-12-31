"""Run after RiftForge.BuildPC on Windows with a D3D11 GPU."""
import hashlib
from pathlib import Path
import subprocess
import tempfile

exe = Path(__file__).resolve().parents[1] / "PCPlayer" / "DeadChimePC.exe"
with tempfile.TemporaryDirectory() as temp:
    root = Path(temp)
    log = root / "player.log"
    subprocess.run([
        str(exe), "-batchmode", "-force-d3d11", "-screen-fullscreen", "0",
        "-screen-width", "1600", "-screen-height", "900", "-logfile", str(log),
        "-probe", str(root / "pair"), "-trial", "intro", "-variant", "1",
        "-frames", "140", "-record", "16", "-fg", "2", "-dlss", "0"
    ], cwd=exe.parent, check=True, timeout=180)
    report = log.read_text(encoding="utf-8", errors="replace")
    images = {hashlib.sha256(f.read_bytes()).digest() for f in root.glob("pair?????.jpg")}
    if ("PROBE OK" not in report or "PAIR originals=9 generated=8" not in report
            or "Exception:" in report or len(images) != 16):
        raise SystemExit(f"Frame probe failed ({len(images)} distinct images). " + report[-800:])
    print("PC probe passed, 16 distinct images, 8 interpolated frames")

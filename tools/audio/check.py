#!/usr/bin/env python3
"""Verify the rendered audio against the manifest. Exits non-zero on any problem."""

import json
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np

from build import OUT
from effects import EFFECTS
from synth import SR, loudest_rms_db

BUSES = {"Ui", "Sfx", "Voice", "Music", "Ambience"}


def decode(path):
    info = json.loads(subprocess.run(["ffprobe", "-v", "error", "-show_streams", "-of", "json", str(path)],
                                     capture_output=True, check=True).stdout)["streams"][0]
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return int(info["sample_rate"]), np.frombuffer(raw, "<f4").reshape(-1, info["channels"]).astype(float)


def inspect(item):
    name, file, sound = item
    path, problems = OUT / file, []
    if not path.exists():
        return file, 0, 0, 0, ["missing"]
    rate, x = decode(path)
    peak, loud = np.abs(x).max(), loudest_rms_db(x.mean(axis=1))
    if rate != SR:
        problems.append(f"sample rate {rate}")
    if x.shape[1] != (2 if sound["bus"] in ("Music", "Ambience") else 1):
        problems.append(f"{x.shape[1]} channels")
    if peak >= 0.999:
        problems.append("clipped")
    if not -26 < loud < -8:
        problems.append(f"loudness {loud:.1f} dB")
    if abs(x.mean()) > 0.005:
        problems.append("DC offset")
    if sound["loop"]:
        # The step across the seam must look like any other step in the file.
        seam = np.abs(x[0] - x[-1]).max()
        if seam > max(0.02, np.quantile(np.abs(np.diff(x, axis=0)), 0.999) * 1.5):
            problems.append(f"loop seam jumps {seam:.3f}")
        if file.endswith(".wav") and b"smpl" not in path.read_bytes()[:60]:
            problems.append("no loop points")
    elif np.abs(x[-20:]).max() > 0.02:
        problems.append("ends abruptly")
    return file, len(x) / SR, 20 * np.log10(peak), loud, problems


def main():
    sounds = json.loads((OUT / "audio.json").read_text())["sounds"]
    items = [(name, file, sound) for name, sound in sounds.items() for file in sound["files"]]
    failures = [f"{name}: unknown bus {s['bus']}" for name, s in sounds.items() if s["bus"] not in BUSES]
    failures += [f"{name}: not in the manifest" for name in EFFECTS if name not in sounds]
    listed = {file for _, file, _ in items}
    on_disk = {str(p.relative_to(OUT)) for p in OUT.rglob("*") if p.suffix in (".wav", ".ogg")}
    failures += [f"{file}: not in the manifest" for file in sorted(on_disk - listed)]
    with ThreadPoolExecutor() as pool:
        for file, seconds, peak, loud, problems in pool.map(inspect, items):
            if "-v" in sys.argv:
                print(f"{file:48} {seconds:7.2f} s  peak {peak:6.1f}  loud {loud:6.1f}")
            failures += [f"{file}: {problem}" for problem in problems]
    print("\n".join(failures) or f"All {len(items)} files pass")
    sys.exit(bool(failures))


if __name__ == "__main__":
    main()

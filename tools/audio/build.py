#!/usr/bin/env python3
"""Render every Sandbreaker sound and write game/audio/audio.json.

Usage: python3 tools/audio/build.py [name-prefix ...]
With prefixes, only matching sounds are rendered; the manifest is always complete.
"""

import json
import os
import struct
import subprocess
import sys
from collections import defaultdict
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

os.environ.setdefault("OMP_NUM_THREADS", "1")

import numpy as np

import accents
import music
import voices
from effects import EFFECTS
from synth import SR, level, rng_for, trim

OUT = Path(__file__).resolve().parents[2] / "game" / "audio"


def pcm(x):
    return (np.clip(x, -1, 1) * 32767).round().astype("<i2").tobytes()


def write_wav(path, x, loop):
    """16-bit mono WAV. Loops carry a 'smpl' chunk, which Godot reads on import."""
    data = pcm(x)
    chunks = b"fmt " + struct.pack("<IHHIIHH", 16, 1, 1, SR, SR * 2, 2, 16)
    if loop:
        chunks += b"smpl" + struct.pack("<I9I6I", 60, 0, 0, 1_000_000_000 // SR, 60, 0, 0, 0, 1, 0,
                                        0, 0, 0, len(x) - 1, 0, 0)
    chunks += b"data" + struct.pack("<I", len(data)) + data
    path.write_bytes(b"RIFF" + struct.pack("<I", 4 + len(chunks)) + b"WAVE" + chunks)


def write_ogg(path, x, quality):
    channels = 1 if x.ndim == 1 else 2
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(SR), "-ac", str(channels), "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(quality), "-fflags", "+bitexact", "-flags:a", "+bitexact", str(path)],
                   input=pcm(x), check=True)


def render(job):
    kind, file, name, detail = job
    path = OUT / file
    path.parent.mkdir(parents=True, exist_ok=True)
    if kind == "effect":
        spec = EFFECTS[name]
        x = spec["function"](rng_for(f"{name}:{detail}"))
        write_wav(path, level(x if spec["loop"] else trim(x), spec["loudness"]), spec["loop"])
    elif kind == "voice":
        text, role = detail
        x = voices.announcer(text) if role == "announcer" else voices.radio(text, role)
        write_ogg(path, level(trim(x), -15.0), 4)
    elif kind == "accent":
        write_ogg(path, level(trim(accents.record(*detail)), -15.0), 4)
    elif kind == "music":
        write_ogg(path, music.TRACKS[name][0]().render(), 4)
    elif kind == "ambience":
        write_ogg(path, music.desert_wind(), 3)
    return file


def plan():
    """The jobs to run and the manifest that describes their results."""
    jobs, entries = [], {}

    def entry(name, files, bus, volume, jitter=0.0, instances=1, cooldown=0, positional=False, loop=False):
        entries[name] = dict(files=files, bus=bus, volumeDb=volume, pitchJitter=jitter, maxInstances=instances,
                             cooldownMs=cooldown, positional=positional, loop=loop)

    for name, spec in EFFECTS.items():
        files = [f"sfx/{name}.wav"] if spec["takes"] == 1 else [f"sfx/{name}_{i + 1}.wav" for i in range(spec["takes"])]
        jobs += [("effect", file, name, i) for i, file in enumerate(files)]
        entry(name, files, spec["bus"], spec["volume"], spec["jitter"], spec["instances"], spec["cooldown"],
              spec["positional"], spec["loop"])

    takes = defaultdict(list)
    for name, text, role in voices.lines():
        takes[name].append((text, role))
    for name, recordings in takes.items():
        stem = "voice/en/" + name.removeprefix("voice_")
        files = [f"{stem}.ogg"] if len(recordings) == 1 else [f"{stem}_{i + 1}.ogg" for i in range(len(recordings))]
        jobs += [("voice", file, name, recording) for file, recording in zip(files, recordings)]
        announcer = recordings[0][1] == "announcer"
        entry(name, files, "Voice", 0 if announcer else -5, cooldown=4000 if announcer else 700)

    accented = defaultdict(list)
    for faction, name, text, spelling, role in accents.lines():
        accented[faction, name].append((spelling, faction, role, text))
    for (faction, name), recordings in accented.items():
        stem = f"voice/en-{faction}/{name}"
        files = [f"{stem}.ogg"] if len(recordings) == 1 else [f"{stem}_{i + 1}.ogg" for i in range(len(recordings))]
        jobs += [("accent", file, f"voice_{faction}_{name}", recording) for file, recording in zip(files, recordings)]
        announcer = recordings[0][2] == "announcer"
        entry(f"voice_{faction}_{name}", files, "Voice", 0 if announcer else -5, cooldown=4000 if announcer else 700)

    for name, (_, volume) in music.TRACKS.items():
        file = f"music/{name.removeprefix('music_')}.ogg"
        jobs.append(("music", file, name, None))
        entry(name, [file], "Music", volume, loop=name not in ("music_victory", "music_defeat"))

    jobs.append(("ambience", "ambience/desert_wind.ogg", "ambience_desert_wind", None))
    entry("ambience_desert_wind", ["ambience/desert_wind.ogg"], "Ambience", -16, loop=True)
    return jobs, entries


def main():
    jobs, entries = plan()
    prefixes = tuple(sys.argv[1:])
    if prefixes:
        jobs = [job for job in jobs if job[2].startswith(prefixes)]
    if any(job[0] == "accent" for job in jobs):
        accents.fetch()
    # Longest work first, so the last worker is not left alone with a music track.
    jobs.sort(key=lambda job: job[0] not in ("music", "ambience"))
    with ProcessPoolExecutor() as pool:
        for file in pool.map(render, jobs):
            print(file)
    manifest = {"formatVersion": 1, "sounds": dict(sorted(entries.items()))}
    (OUT / "audio.json").write_text(json.dumps(manifest, indent=2) + "\n")
    print(f"{len(jobs)} files rendered, {len(entries)} sounds in the manifest")


if __name__ == "__main__":
    main()

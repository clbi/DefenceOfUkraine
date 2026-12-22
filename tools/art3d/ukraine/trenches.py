"""Trenches: one 64 px tile for each set of neighbors, dug into the ground with earth thrown up on both sides.

Usage: python3 ukraine/trenches.py [output folder]
Writes trench.png and trench_front.png (only the bank nearest the camera, drawn over the soldiers inside).
"""
import math
import random
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
import kit  # noqa: E402
import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402

from buildings import b  # noqa: E402
from parts import look, rod  # noqa: E402

CELL, MARGIN = 64, 16
DEPTH, HALF = 0.21, 0.185  # Tiles
ARMS = {1: (0, 1), 2: (1, 0), 4: (0, -1), 8: (-1, 0)}
STEP = 1 / 48


def nearest(x, y, mask):
    """Distance to the middle line of the trench and the offset to its nearest point."""
    arms = [v for k, v in ARMS.items() if mask & k] or [(0.16, 0), (-0.16, 0)]
    best = (np.hypot(x, y), -x, -y)
    for ax, ay in arms:
        long = 2.0 if mask else 1.0
        t = np.clip((x * ax + y * ay) / (ax * ax + ay * ay), 0, long)
        dx, dy = ax * t - x, ay * t - y
        d = np.hypot(dx, dy)
        near = d < best[0]
        best = tuple(np.where(near, new, old) for new, old in zip((d, dx, dy), best))
    return best


def uneven(x, y, mask, seed=0):
    """Noise that repeats every tile, so that neighbors fit. Away from the edges it also differs between tiles."""
    def waves(rnd, count, low, high):
        out = 0
        for _ in range(count):
            fx, fy = rnd.randint(-high, high), rnd.randint(low, high)
            out = out + np.sin(math.tau * (fx * x + fy * y) + rnd.uniform(0, math.tau))
        return out / math.sqrt(count)
    inside = np.clip(1 - np.maximum(np.abs(x), np.abs(y)) / 0.5, 0, 1)
    return 0.7 * waves(random.Random(seed + 5), 7, 1, 5) + waves(random.Random(seed + 100 + mask), 9, 2, 9) * np.clip(inside * 4, 0, 1)


def smooth(a, z, v):
    t = np.clip((v - a) / (z - a), 0, 1)
    return t * t * (3 - 2 * t)


def ground(mask, front):
    """The dug earth as one height field. front: paint the near bank as a mask."""
    line = np.arange(-1.0, 1.0001, STEP)
    x, y = np.meshgrid(line, line)
    d, _, dy = nearest(x, y, mask)
    rough = uneven(x, y, mask)
    e = d + 0.012 * rough
    z = -DEPTH * (1 - smooth(HALF - 0.035, HALF + 0.015, e))
    z += (0.085 + 0.016 * uneven(x, y, mask, 40)) * smooth(HALF, HALF + 0.055, e) * (1 - smooth(HALF + 0.075, 0.43, e))
    z += 0.006 * uneven(x, y, mask, 80)
    n = len(line)
    verts = [tuple(p) for p in np.stack([x, y, z], -1).reshape(-1, 3)]
    groups = {"trench_floor": [], "trench_bank": [], "team": []}
    for j in range(n - 1):
        for i in range(n - 1):
            near = front and dy[j, i] > 0.72 * d[j, i] and e[j, i] > HALF - 0.01
            kind = "team" if near else "trench_floor" if e[j, i] < HALF + 0.005 else "trench_bank"
            groups[kind].append((j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i))
    for kind, faces in groups.items():
        if faces:
            used = sorted({v for f in faces for v in f})
            at = {v: i for i, v in enumerate(used)}
            kit._mesh([verts[v] for v in used], [tuple(at[v] for v in f) for f in faces], look(kind), 0, True)


def timber(mask):
    """Boards along the walls and slats on the floor."""
    for bit, (ax, ay) in ARMS.items():
        if not mask & bit:
            continue
        with kit.group((0, 0, 0), (0, 0, math.degrees(math.atan2(ay, ax)))):
            for k in range(12):
                x = 0.0625 + k * 0.125
                b(x, 0, -DEPTH - 0.004, 0.075, 0.24, 0.022, "trench_wood", 0.003, rot=(0, 0, 3 * (-1) ** k))
            for s in (-1, 1):
                turned = {1: 90, 2: 0, 4: -90, 8: 180}[bit] + s * 90
                side = next(k for k, v in ARMS.items() if abs((math.degrees(math.atan2(v[1], v[0])) - turned) % 360) < 1)
                start = 0.24 if mask & side else 0.0
                for level in (0.035, 0.095, 0.155):
                    b((start + 1.5) / 2, s * (HALF - 0.022), -level - 0.045, 1.5 - start, 0.016, 0.047, "trench_wood", 0.003)
                for x in (0.25, 0.75, 1.25):
                    rod((x, s * (HALF - 0.036), -DEPTH), (x, s * (HALF - 0.030), 0.045), 0.013, "trench_wood", sides=8)


def bags(mask, front):
    """A few sandbags on the banks, away from the edges of the tile."""
    rnd = random.Random(mask * 7 + 3)
    for angle in range(0, 360, 20):
        # Walk outward until the bank, and keep what is well inside the tile
        c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        for r in np.arange(0.1, 0.42, 0.01):
            x, y = r * c, r * s
            d, _, dy = (float(v) for v in nearest(np.array(x), np.array(y), mask))
            if d >= HALF + 0.05:
                break
        else:
            continue
        if max(abs(x), abs(y)) > 0.40 or rnd.random() < 0.35:
            continue
        near = front and dy > 0.72 * d
        turn = math.degrees(math.atan2(y, x)) + 90 if not mask else (0 if abs(dy) > 0.7 * d else 90)
        for k in range(rnd.choice((1, 2))):
            b(x, y, 0.055 + k * 0.040, 0.115, 0.066, 0.046, "team" if near else "sandbag", 0.016, rot=(0, 0, turn + rnd.uniform(-14, 14)))


def tile(job):
    import bpy
    mask, front = job
    kit.reset(64)
    render = bpy.context.scene.render
    render.threads_mode, render.threads = "FIXED", 1
    ground(mask, front)
    timber(mask)
    bags(mask, front)
    size = CELL + 2 * MARGIN
    color, team, _, _ = kit.render(size, size, shadow=False, floor=-3)
    return color, team


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE.parents[2] / "game/assets/art/ukraine/terrain"
    out.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(4) as pool:
        cells = list(pool.map(tile, [(mask, front) for front in (False, True) for mask in range(16)]))
    size = CELL + 2 * MARGIN
    y, x = (np.mgrid[0:size, 0:size] + 0.5) / CELL - size / CELL / 2
    whole, near = Image.new("RGBA", (CELL * 4, CELL * 4)), Image.new("RGBA", (CELL * 4, CELL * 4))
    for mask in range(16):
        d = nearest(x, -y, mask)[0] + 0.018 * uneven(x, -y, mask, 120)
        fade = 1 - smooth(0.33, 0.455, d)
        picture = np.asarray(cells[mask][0]).copy()
        picture[..., 3] = (picture[..., 3] * fade).astype(np.uint8)
        front = picture.copy()
        front[..., 3] = (picture[..., 3] * (np.asarray(cells[16 + mask][1])[..., 3] / 255.0)).astype(np.uint8)
        for sheet, pixels in ((whole, picture), (near, front)):
            sheet.paste(Image.fromarray(pixels, "RGBA").crop((MARGIN, MARGIN, MARGIN + CELL, MARGIN + CELL)), (mask % 4 * CELL, mask // 4 * CELL))
    whole.save(out / "trench.png", optimize=True)
    near.save(out / "trench_front.png", optimize=True)


if __name__ == "__main__":
    main()

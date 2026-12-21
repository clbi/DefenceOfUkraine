"""Original Sandbreaker models, built from the shapes in kit.py. Units face +x."""
import math
import random

from kit import _mesh, ball, box, group, lathe, material, pipe, prism, tube


def _track(y, half, width=0.15, height=0.17):
    """One caterpillar track with a long flat run, cleats and road wheels."""
    h = height
    prof = [(-half, h * 0.55), (-half + 0.03, h * 0.9), (-half + 0.1, h), (half - 0.1, h), (half - 0.02, h * 0.85),
            (half, h * 0.6), (half - 0.12, 0.0), (-half + 0.12, 0.0)]
    prism(prof, y - width / 2, y + width / 2, "black", 0.01, axis="y")
    n = int(half * 2 / 0.075)
    for i in range(n):
        x = -half + 0.06 + i * (2 * half - 0.12) / (n - 1)
        box(x, y, h - 0.004, 0.034, width * 1.04, 0.016, "steel", 0)
    out = math.copysign(width / 2, y)
    for i in range(5):
        x = (-half + 0.14) + i * (2 * half - 0.28) / 4
        tube((x, y + out * 0.8, h * 0.42), (x, y + out * 1.14, h * 0.42), h * 0.32, "dark", sides=14)


def _wheel(x, y, r=0.10, w=0.085):
    s = math.copysign(1, y)
    tube((x, y - s * w / 2, r), (x, y + s * w / 2, r), r, "black", sides=18)
    tube((x, y + s * w / 2, r), (x, y + s * w * 0.68, r), r * 0.55, "steel", sides=10)


def battle_tank_body():
    for s in (-1, 1):
        _track(s * 0.29, 0.47)
        box(-0.03, s * 0.285, 0.185, 0.80, 0.19, 0.035, "hull", 0.012)
        box(-0.12, s * 0.285, 0.215, 0.44, 0.165, 0.025, "team", 0.01)
        box(0.36, s * 0.24, 0.20, 0.05, 0.06, 0.04, "lamp", 0.01)
    prism([(-0.44, 0.10), (-0.40, 0.26), (0.18, 0.27), (0.48, 0.15), (0.42, 0.07), (-0.38, 0.05)], -0.21, 0.21,
          "hull", 0.02, axis="y")
    box(-0.33, 0, 0.255, 0.17, 0.34, 0.035, "dark")
    box(0.24, 0.0, 0.235, 0.10, 0.20, 0.03, "dark", 0.01, rot=(0, 20, 0))
    for s in (-1, 1):  # Side skirts and stowage
        for i in range(4):
            box(-0.30 + i * 0.20, s * 0.378, 0.07, 0.17, 0.018, 0.13, "dark", 0.006)
        box(-0.40, s * 0.285, 0.215, 0.10, 0.15, 0.07, "rust", 0.01)
    for i in range(4):
        box(-0.385 + i * 0.037, 0, 0.285, 0.014, 0.30, 0.012, "black", 0)
    for s in (-1, 1):
        tube((-0.40, s * 0.13, 0.22), (-0.50, s * 0.13, 0.24), 0.028, "rust")


def battle_tank_turret():
    z = 0.27
    lathe(0, 0, [(0.17, 0), (0.17, 0.03)], "dark", z=z)
    prism([(-0.27, -0.13), (-0.20, -0.18), (0.10, -0.18), (0.22, -0.08), (0.22, 0.08), (0.10, 0.18), (-0.20, 0.18),
           (-0.27, 0.13)], z + 0.02, z + 0.16, "hull", 0.02, top=0.80)
    prism([(-0.17, -0.12), (0.06, -0.12), (0.12, -0.05), (0.12, 0.05), (0.06, 0.12), (-0.17, 0.12)], z + 0.155,
          z + 0.18, "team", 0.008)
    box(0.20, 0, z + 0.035, 0.10, 0.13, 0.09, "dark")
    tube((0.22, 0, z + 0.08), (0.62, 0, z + 0.09), 0.030, "steel")
    tube((0.36, 0, z + 0.083), (0.46, 0, z + 0.086), 0.042, "dark")
    tube((0.57, 0, z + 0.088), (0.67, 0, z + 0.09), 0.046, "dark")
    lathe(-0.08, 0.05, [(0.06, 0), (0.055, 0.04)], "dark", z=z + 0.175)
    box(-0.29, 0, z + 0.04, 0.08, 0.24, 0.08, "dark")
    for s in (-1, 1):
        box(-0.12, s * 0.185, z + 0.05, 0.16, 0.05, 0.08, "rust", 0.008)
        for k in range(3):
            tube((0.10, s * 0.155, z + 0.10 + 0), (0.15 + k * 0.012, s * (0.165 + k * 0.012), z + 0.13), 0.012, "steel", sides=6)
    tube((-0.18, -0.10, z + 0.16), (-0.24, -0.12, z + 0.48), 0.007, "black", sides=6)


def colossus_body():
    for s in (-1, 1):
        for x in (-0.36, 0.36):  # Four separate track pods
            half = 0.33
            prof = [(-half, 0.12), (-half + 0.08, 0.25), (half - 0.08, 0.25), (half, 0.12), (half - 0.1, 0), (-half + 0.1, 0)]
            prism([(x + a, b) for a, b in prof], s * 0.44 - 0.12, s * 0.44 + 0.12, "black", 0.01, axis="y")
            for i in range(8):
                box(x - half + 0.09 + i * 0.069, s * 0.44, 0.247, 0.034, 0.25, 0.018, "steel", 0)
            box(x, s * 0.45, 0.26, 0.50, 0.26, 0.09, "dark", 0.02, top=(0.8, 0.8))
            box(x, s * 0.46, 0.345, 0.26, 0.15, 0.03, "team", 0.01)
    prism([(-0.70, 0.14), (-0.62, 0.40), (0.40, 0.40), (0.74, 0.20), (0.66, 0.10), (-0.6, 0.08)], -0.32, 0.32,
          "dark", 0.03, axis="y")
    prism([(0.60, -0.36), (0.86, -0.20), (0.86, 0.20), (0.60, 0.36)], 0.08, 0.26, "rust", 0.02, top=0.95)  # Ram
    for i in (-1, 0, 1):
        box(0.80, i * 0.16, 0.24, 0.10, 0.05, 0.04, "hazard", 0.008)
    box(-0.52, 0, 0.39, 0.22, 0.48, 0.10, "black")
    for s in (-1, 1):
        lathe(-0.56, s * 0.14, [(0.05, 0), (0.05, 0.22), (0.062, 0.23), (0.062, 0.28)], "rust", z=0.42)
        lathe(-0.56, s * 0.14, [(0.045, 0), (0.045, 0.01)], "furnace", z=0.70)


def colossus_turret():
    z = 0.40
    lathe(0, 0, [(0.29, 0), (0.29, 0.05)], "black", z=z)
    prism([(-0.40, -0.22), (-0.28, -0.32), (0.16, -0.32), (0.34, -0.18), (0.34, 0.18), (0.16, 0.32), (-0.28, 0.32),
           (-0.40, 0.22)], z + 0.04, z + 0.25, "dark", 0.025, top=0.82)
    for s in (-1, 1):
        prism([(-0.28, 0.17), (0.12, 0.17), (0.20, 0.10), (-0.28, 0.10)], z + 0.24, z + 0.275, "team", 0.008,
              loc=(0, s * 0.135 - 0.135, 0))
        tube((0.26, s * 0.11, z + 0.13), (0.86, s * 0.11, z + 0.15), 0.046, "steel")
        tube((0.30, s * 0.11, z + 0.13), (0.52, s * 0.11, z + 0.14), 0.066, "black")
        tube((0.78, s * 0.11, z + 0.148), (0.92, s * 0.11, z + 0.152), 0.066, "black")
    lathe(-0.16, 0, [(0.09, 0), (0.08, 0.06)], "steel", z=z + 0.25)
    box(-0.05, 0, z + 0.26, 0.05, 0.06, 0.04, "red_lamp", 0.01)


def harvester_body():
    for s in (-1, 1):
        _track(s * 0.37, 0.58, 0.17, 0.20)
        box(-0.05, s * 0.375, 0.21, 0.98, 0.20, 0.03, "hull", 0.01)
    prism([(-0.66, 0.16), (-0.60, 0.52), (0.18, 0.52), (0.26, 0.40), (0.30, 0.14)], -0.30, 0.30, "tan", 0.02, axis="y")
    box(-0.20, 0, 0.515, 0.66, 0.44, 0.012, "black", 0)
    for i in range(4):  # Ribs over the open cargo bay
        box(-0.47 + i * 0.18, 0, 0.51, 0.045, 0.52, 0.045, "dark", 0.008)
    for i in range(11):  # Solite load
        x, y = -0.46 + (i * 0.37 % 0.54), -0.17 + (i * 0.23 % 0.34)
        tube((x, y, 0.50), (x + 0.03 * (i % 3 - 1), y + 0.02, 0.60), 0.035, "violet", 0.002, sides=5)
    for s in (-1, 1):
        box(-0.20, s * 0.305, 0.30, 0.60, 0.02, 0.13, "team", 0.006)
        tube((-0.62, s * 0.20, 0.45), (-0.72, s * 0.20, 0.62), 0.03, "rust")
    prism([(0.22, 0.16), (0.24, 0.50), (0.40, 0.50), (0.52, 0.30), (0.54, 0.16)], -0.21, 0.21, "team", 0.02, axis="y")
    prism([(0.425, 0.475), (0.52, 0.315), (0.535, 0.33), (0.44, 0.495)], -0.16, 0.16, "glass", 0, axis="y")
    for s in (-1, 1):  # Arms and the toothed intake drum
        tube((0.42, s * 0.29, 0.26), (0.72, s * 0.36, 0.13), 0.035, "hazard")
    tube((0.74, -0.42, 0.12), (0.74, 0.42, 0.12), 0.095, "dark", sides=16)
    for i in range(9):
        for k in range(6):
            a = math.radians(k * 60 + i * 23)
            y = -0.38 + i * 0.095
            tube((0.74 + 0.08 * math.cos(a), y, 0.12 + 0.08 * math.sin(a)),
                 (0.74 + 0.155 * math.cos(a), y, 0.12 + 0.155 * math.sin(a)), 0.022, "steel", 0.003, sides=5)


def scout_body():
    for x in (-0.24, 0.25):
        for y in (-0.22, 0.22):
            _wheel(x, y, 0.105, 0.09)
            tube((x, y * 0.4, 0.14), (x, y * 0.85, 0.11), 0.018, "steel", sides=8)
    prism([(-0.34, 0.12), (-0.32, 0.22), (0.02, 0.22), (0.40, 0.13), (0.38, 0.08), (-0.3, 0.07)], -0.11, 0.11, "team",
          0.015, axis="y")
    box(-0.02, 0, 0.20, 0.17, 0.17, 0.05, "black")
    ball(-0.03, 0, 0.29, 0.045, "cloth")
    for s in (-1, 1):  # Roll cage
        pipe([(0.10, s * 0.10, 0.18), (0.03, s * 0.10, 0.36), (-0.17, s * 0.10, 0.36), (-0.26, s * 0.10, 0.20)], 0.012)
    tube((0.03, -0.1, 0.36), (0.03, 0.1, 0.36), 0.012, "steel")
    tube((-0.17, -0.1, 0.36), (-0.17, 0.1, 0.36), 0.012, "steel")
    box(-0.30, 0, 0.19, 0.12, 0.19, 0.10, "dark")
    for s in (-1, 1):
        tube((-0.34, s * 0.06, 0.24), (-0.45, s * 0.06, 0.27), 0.02, "rust", sides=10)
        box(0.37, s * 0.06, 0.115, 0.03, 0.035, 0.03, "lamp", 0.004)


def scout_turret():
    tube((0, 0, 0.36), (0, 0, 0.42), 0.02, "dark")
    box(0.02, 0, 0.40, 0.13, 0.055, 0.05, "dark", 0.008)
    tube((0.06, 0, 0.427), (0.30, 0, 0.435), 0.014, "steel", sides=10)


def rocket_truck_body():
    for x in (-0.34, -0.12, 0.32):
        for y in (-0.25, 0.25):
            _wheel(x, y, 0.11, 0.10)
    box(-0.04, 0, 0.12, 0.90, 0.34, 0.08, "dark")
    prism([(0.16, 0.16), (0.17, 0.42), (0.36, 0.42), (0.47, 0.28), (0.50, 0.14)], -0.23, 0.23, "hull", 0.02, axis="y")
    prism([(0.385, 0.405), (0.465, 0.295), (0.48, 0.31), (0.40, 0.425)], -0.18, 0.18, "glass", 0, axis="y")
    box(0.265, 0, 0.415, 0.15, 0.36, 0.022, "team", 0.008)
    for s in (-1, 1):
        box(-0.20, s * 0.24, 0.215, 0.50, 0.15, 0.03, "hull", 0.01)
        box(-0.20, s * 0.24, 0.24, 0.36, 0.10, 0.015, "team", 0.005)
        box(0.49, s * 0.17, 0.18, 0.03, 0.05, 0.04, "lamp", 0.005)


def rocket_truck_turret():
    lathe(0, 0, [(0.12, 0), (0.10, 0.10)], "dark", z=0.20)
    a = math.radians(24)
    c, s = math.cos(a), math.sin(a)

    def at(x, z):
        return x * c - z * s, 0.36 + x * s + z * c

    x, z = at(0, -0.02)
    prism([at(-0.24, -0.09), at(0.24, -0.09), at(0.24, 0.10), at(-0.24, 0.10)], -0.22, 0.22, "hull", 0.015, axis="y")
    prism([at(-0.20, 0.10), at(0.10, 0.10), at(0.10, 0.12), at(-0.20, 0.12)], -0.17, 0.17, "team", 0.004, axis="y")
    for r in range(2):
        for k in range(4):
            y = -0.156 + k * 0.104
            h = -0.045 + r * 0.095
            p, q = at(0.235, h), at(0.25, h)
            tube((p[0], y, p[1]), (q[0], y, q[1]), 0.040, "black", sides=12)
            p, q = at(0.24, h), at(0.31, h)
            tube((p[0], y, p[1]), (q[0], y, q[1]), 0.028, "warhead", 0.003, sides=10)


SOLDIER_FRAMES = ["idle", "walk_1", "walk_2", "walk_3", "walk_4", "fire", "dead"]


def soldier(kind="trooper", frame="idle"):
    """Heavily armored desert infantry."""
    if frame == "dead":
        with group((-0.22, 0.02, 0.09), (0, 88, 0)):
            _soldier(kind, 0.7, False)
        return
    step = {"walk_1": 1.0, "walk_2": 0.15, "walk_3": -1.0, "walk_4": -0.15, "idle": 0.35, "fire": 0.6}[frame]
    lean = 9 if frame.startswith("walk") else (6 if frame == "fire" else 0)
    with group((0, 0, 0.015 if frame in ("walk_2", "walk_4") else 0), (0, lean, 0)):
        _soldier(kind, step, frame == "fire")


def _soldier(kind, step, fire):
    elite, shade = kind == "oathguard", kind == "shade"
    suit = "black" if shade else "cloth"
    if elite:
        armor = material("pearl", "#a49f90", metallic=0.35, rough=0.3, wear=0.4, dirt=0.9, rust=0.1)
        trim = material("brass", "#a8752a", metallic=0.85, rough=0.3)
    else:
        armor, trim = "dark", "steel"
    for s in (-1, 1):
        swing = s * step * 0.11
        hip, knee, foot = (0, s * 0.055, 0.25), (swing * 0.6 + 0.03, s * 0.065, 0.14), (swing, s * 0.072, 0.03)
        tube(hip, knee, 0.044, suit, sides=10)
        tube(knee, foot, 0.042, armor, 0.052, sides=10)
        box(foot[0] + 0.02, foot[1], 0, 0.13, 0.075, 0.05, "black", 0.01)
        ball(*knee, 0.047, trim, sides=10)
    box(0, 0, 0.23, 0.13, 0.17, 0.07, "black", 0.015)
    if shade:  # Hooded cloak with only a thin team-colored sash
        cloak = material("cloak", "#232028", metallic=0.0, rough=0.95, wear=0.1, rust=0.0)
        lathe(-0.02, 0, [(0.17, 0.10), (0.13, 0.28), (0.12, 0.42), (0.05, 0.47)], cloak, 9, smooth=False)
        lathe(-0.02, 0, [(0.139, 0.27), (0.132, 0.33)], "team", 9, smooth=False)
        ball(0.0, 0, 0.50, 0.075, cloak, 1.05, 12)
        box(0.055, 0, 0.485, 0.035, 0.06, 0.022, "violet", 0.004)
        tube((0.05, -0.12, 0.36), (0.16, -0.10, 0.30), 0.028, cloak, sides=8)
        prism([(0, -0.012), (0.26, 0), (0, 0.012)], 0, 0.012, "steel", 0.003, loc=(0.15, -0.10, 0.33 if fire else 0.29),
              rot=(0, -25 if fire else 10, 0))
        return
    box(0.005, 0, 0.29, 0.16, 0.22, 0.15, "team", 0.03, top=(0.9, 1.1))
    box(0.078, 0, 0.31, 0.03, 0.12, 0.09, armor, 0.01)
    if kind == "engineer":
        box(-0.12, 0, 0.27, 0.10, 0.20, 0.20, "hazard", 0.02)
        for s in (-1, 1):
            tube((-0.13, s * 0.06, 0.46), (-0.13, s * 0.06, 0.53), 0.022, "steel", sides=8)
    else:
        box(-0.11, 0, 0.29, 0.08, 0.17, 0.16, armor, 0.015)
    for s in (-1, 1):
        ball(0, s * 0.148, 0.425, 0.075 if elite else 0.068, "team", 0.85, sides=16)
        if elite:
            tube((-0.02, s * 0.15, 0.46), (-0.06, s * 0.19, 0.58), 0.018, trim, 0.004, sides=6)
    helmet = "hazard" if kind == "engineer" else (armor if elite else "hull")
    ball(0.01, 0, 0.49, 0.070, helmet, sides=18)
    box(0.052, 0, 0.475, 0.045, 0.088, 0.030, "red_lamp" if elite else "cyan", 0.008)
    if elite:
        prism([(-0.09, 0.50), (0.05, 0.60), (0.06, 0.55), (-0.02, 0.50)], -0.01, 0.01, trim, 0.003, axis="y")
    if kind == "rocket_trooper":
        tube((0, -0.14, 0.41), (0.09, -0.15, 0.40), 0.032, suit, sides=10)
        tube((0, 0.14, 0.41), (0.13, 0.0, 0.40), 0.032, suit, sides=10)
        tube((-0.24, -0.14, 0.50), (0.27, -0.14, 0.50), 0.054, "dark", sides=14)
        tube((-0.27, -0.14, 0.50), (-0.20, -0.14, 0.50), 0.066, "black", sides=14)
        tube((0.02, -0.14, 0.50), (0.10, -0.14, 0.50), 0.058, "hazard", sides=14)
        if not fire:
            tube((0.26, -0.14, 0.50), (0.36, -0.14, 0.50), 0.047, "warhead", 0.006, sides=12)
        return
    if kind == "engineer":
        tube((0, 0.14, 0.41), (0.10, 0.14, 0.29), 0.032, suit, sides=10)
        tube((0, -0.14, 0.41), (0.14, -0.09, 0.34 if fire else 0.28), 0.032, suit, sides=10)
        box(0.10, 0.16, 0.14, 0.17, 0.09, 0.11, "rust", 0.012)
        tube((0.13, -0.09, 0.34 if fire else 0.28), (0.27, -0.08, 0.36 if fire else 0.24), 0.018, "steel", sides=8)
        ball(0.28, -0.08, 0.36 if fire else 0.24, 0.024, "cyan", sides=8)
        return
    k = 1.35 if elite else 1.0
    z = 0.33 if fire else 0.29
    tube((0, 0.14, 0.41), (0.13, 0.06, z + 0.04), 0.032, suit, sides=10)
    tube((0, -0.14, 0.41), (0.05, -0.10, z + 0.02), 0.032, suit, sides=10)
    box(0.12, -0.05, z, 0.26 * k, 0.045 * k, 0.065 * k, "black", 0.008)
    tube((0.24, -0.05, z + 0.035 * k), (0.12 + 0.25 * k, -0.05, z + 0.035 * k), 0.014 * k, "steel", sides=8)
    if elite:
        box(0.14, -0.05, z + 0.08, 0.16, 0.02, 0.018, "cyan", 0)


# Buildings: the origin is the center of the footprint ---------------------------

def _pad(w, h):
    """Worn foundation: a rounded, uneven slab, half buried in drifted sand."""
    rnd = random.Random(int(w * 10 + h))
    a, b, n = w / 2 - 0.05, h / 2 - 0.05, 56
    points = []
    for i in range(n):
        t = 2 * math.pi * i / n
        c, s = math.cos(t), math.sin(t)
        k = 1 - rnd.uniform(0, 0.05)
        points.append((math.copysign(abs(c) ** 0.55, c) * a * k, math.copysign(abs(s) ** 0.55, s) * b * k))
    slab = prism(points, -0.02, 0.05, material(f"pad_{w}x{h}", "#57544f", metallic=0.0, rough=0.9, wear=0.3, panels=1, rust=0.15,
                                        fade=(w / 2 - 0.10, h / 2 - 0.10, 0.60, 3.4)), 0.02)
    slab.visible_shadow = False
    for _ in range(int(w * h * 2.2)):  # Loose stones along the rim
        x, y = rnd.choice(points)
        ball(x * rnd.uniform(0.86, 1.0), y * rnd.uniform(0.86, 1.0), 0.01, rnd.uniform(0.02, 0.05), "concrete", 0.6, 7)


def _windows(x0, x1, y, z, n, mat="lamp"):
    for i in range(n):
        box(x0 + (x1 - x0) * i / max(1, n - 1), y - 0.01, z, 0.05, 0.10, 0.045, mat, 0)


def _hall(x, y, z, sx, sy, h, mat="plate", top=0.80, power=0.42):
    """Main building mass: a rounded-rectangle plan that curves in toward the roof."""
    n, profile = 48, ((1.0, 0.0), (1.0, 0.55), (0.965, 0.78), (0.90, 0.93), (top, 1.0))
    verts, faces = [], []
    for scale, level in profile:
        for i in range(n):
            t = 2 * math.pi * i / n
            c, s = math.cos(t), math.sin(t)
            inset = (1 - scale) * min(sx, sy) / 2
            verts.append((math.copysign(abs(c) ** power, c) * (sx / 2 - inset), math.copysign(abs(s) ** power, s) * (sy / 2 - inset),
                          h * level))
    for j in range(len(profile) - 1):
        for i in range(n):
            k = (i + 1) % n
            faces.append((j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i))
    faces += [tuple(range(n))[::-1], tuple(range((len(profile) - 1) * n, len(profile) * n))]
    return _mesh(verts, faces, mat, 0, True, loc=(x, y, z))


def _buttress(x, y, h, mat="dark", d=0.12):
    box(x, y, 0.04, 0.10, d, h, mat, 0.015, top=(0.75, 0.6))


def power_plant():
    _pad(2, 2)
    # Reactor hall in front, two flared cooling stacks behind
    _hall(0, -0.42, 0.04, 1.66, 0.82, 0.42)
    _hall(-0.42, -0.42, 0.45, 0.56, 0.46, 0.06, "team", 0.7, 0.7)
    box(0.42, -0.42, 0.45, 0.62, 0.52, 0.05, "dark", 0.012)
    for i in range(5):
        box(0.20 + i * 0.11, -0.42, 0.49, 0.045, 0.44, 0.03, "black", 0.004)
    _windows(-0.62, -0.2, -0.80, 0.19, 4)
    box(0.35, -0.815, 0.05, 0.40, 0.05, 0.26, "black", 0.01)
    box(0.35, -0.845, 0.10, 0.30, 0.02, 0.13, "furnace", 0)
    for x in (-0.78, 0.0, 0.80):
        _buttress(x, -0.80, 0.36)
    for x in (-0.44, 0.44):
        lathe(x, 0.42, [(0.42, 0), (0.42, 0.10), (0.36, 0.30), (0.29, 0.62), (0.28, 0.78), (0.33, 1.0), (0.33, 1.03),
                        (0.27, 1.03), (0.25, 0.86)], "hull", 40, z=0.04)
        lathe(x, 0.42, [(0.305, 0), (0.300, 0.10)], "team", 40, z=0.62)
        lathe(x, 0.42, [(0.262, 0), (0.262, 0.01)], "black", 32, z=0.86)
        for k in range(6):  # Fan over the glowing shaft
            box(x, 0.42, 0.90, 0.50, 0.05, 0.02, "cyan" if k % 2 else "steel", 0, rot=(0, 0, k * 30))
        lathe(x, 0.42, [(0.07, 0), (0.05, 0.05)], "dark", z=0.90)
        for k in range(6):
            a = math.radians(k * 60 + 30)
            tube((x + 0.46 * math.cos(a), 0.42 + 0.46 * math.sin(a), 0.05),
                 (x + 0.31 * math.cos(a), 0.42 + 0.31 * math.sin(a), 0.62), 0.024, "dark", sides=8)
    pipe([(-0.44, 0.05, 0.30), (-0.44, -0.05, 0.52), (0.0, -0.05, 0.52), (0.0, 0.2, 0.52), (0.44, 0.1, 0.52)], 0.045)
    tube((0, 0.34, 0.04), (0, 0.34, 0.95), 0.05, "rust")
    ball(0, 0.34, 1.0, 0.045, "red_lamp")


def refinery():
    _pad(3, 2)
    # Processing block with a sloped front
    _hall(-0.75, 0.40, 0.04, 1.30, 0.96, 0.70)
    _hall(-0.75, 0.40, 0.70, 1.06, 0.72, 0.05, "dark")
    _hall(-1.0, 0.42, 0.74, 0.46, 0.50, 0.10, "team", 0.7, 0.75)
    for i in range(3):
        lathe(-0.55 + i * 0.16, 0.62, [(0.055, 0), (0.05, 0.42), (0.065, 0.43), (0.065, 0.48)], "rust", 16, z=0.72)
        lathe(-0.55 + i * 0.16, 0.62, [(0.045, 0), (0.045, 0.01)], "furnace", 12, z=1.20)
    box(-0.42, 0.22, 0.73, 0.36, 0.24, 0.12, "hull")
    _windows(-1.22, -0.35, -0.06, 0.45, 7)
    for x in (-1.36, -0.76, -0.14):
        _buttress(x, -0.09, 0.62)
    # Solite smelters: armored spheres with glowing collars
    for x, y, r in ((0.42, 0.42, 0.40), (1.08, 0.46, 0.33)):
        lathe(x, y, [(r * 0.95, 0), (r * 0.95, 0.10), (r * 0.7, 0.16), (r * 0.7, 0.24)], "dark", 36, z=0.04)
        ball(x, y, 0.24 + r * 0.72, r, "hull", 0.92, 40)
        z = 0.24 + r * 0.72
        lathe(x, y, [(r * 1.015, 0), (r * 1.015, 0.05)], "violet", 40, z=z - 0.02)
        for k in range(8):
            a = math.radians(k * 45 + 22)
            tube((x + r * 1.02 * math.cos(a), y + r * 1.02 * math.sin(a), 0.05),
                 (x + r * 0.98 * math.cos(a), y + r * 0.98 * math.sin(a), z + 0.05), 0.024, "dark", sides=8)
        lathe(x, y, [(r * 0.42, 0), (r * 0.36, 0.09)], "team", 28, z=z + r * 0.83)
        lathe(x, y, [(r * 0.2, 0), (r * 0.2, 0.012)], "violet", 20, z=z + r * 0.83 + 0.085)
    pipe([(-0.12, 0.30, 0.56), (0.15, 0.30, 0.56)], 0.06, "steel")
    pipe([(0.42, 0.05, 0.42), (0.42, -0.06, 0.42), (1.08, -0.06, 0.42), (1.08, 0.16, 0.42)], 0.04, "rust")
    # Unloading dock
    box(0.42, -0.55, 0.045, 1.86, 0.66, 0.03, "plate", 0.008)
    for i in range(12):
        box(-0.40 + i * 0.15, -0.25, 0.07, 0.075, 0.05, 0.035, "hazard" if i % 2 else "black", 0.004)
        box(-0.40 + i * 0.15, -0.85, 0.07, 0.075, 0.05, 0.035, "hazard" if i % 2 else "black", 0.004)
    for y in (-0.25, -0.86):
        box(-0.42, y, 0.05, 0.14, 0.14, 0.62, "hull", 0.015)
    box(-0.42, -0.55, 0.62, 0.18, 0.78, 0.12, "team", 0.02)
    box(-0.42, -0.55, 0.50, 0.10, 0.30, 0.13, "dark")
    for i in range(3):
        ball(0.10 + i * 0.42, -0.88, 0.12, 0.03, "lamp", sides=10)
    _hall(-0.98, -0.55, 0.04, 0.74, 0.66, 0.34, "tan")
    lathe(-0.98, -0.55, [(0.19, 0), (0.17, 0.05)], "dark", z=0.37)
    for k in range(4):
        box(-0.98, -0.55, 0.415, 0.30, 0.035, 0.012, "steel", 0, rot=(0, 0, k * 45))


def cannon_turret_body():
    prism([(0.44 * math.cos(math.radians(a)), 0.44 * math.sin(math.radians(a))) for a in range(22, 382, 45)], 0, 0.16,
          "concrete", 0.02, top=0.88)
    lathe(0, 0, [(0.32, 0), (0.27, 0.22), (0.27, 0.26)], "dark", 28, z=0.15)
    lathe(0, 0, [(0.305, 0), (0.295, 0.06)], "team", 28, z=0.20)
    for k in range(4):
        a = math.radians(45 + k * 90)
        box(0.33 * math.cos(a), 0.33 * math.sin(a), 0.12, 0.12, 0.12, 0.16, "hull", 0.015, top=(0.6, 0.6))


def cannon_turret_turret():
    z = 0.41
    prism([(-0.26, -0.14), (-0.16, -0.22), (0.12, -0.22), (0.24, -0.10), (0.24, 0.10), (0.12, 0.22), (-0.16, 0.22),
           (-0.26, 0.14)], z, z + 0.20, "hull", 0.02, top=0.8)
    prism([(-0.18, -0.13), (0.06, -0.13), (0.12, -0.06), (0.12, 0.06), (0.06, 0.13), (-0.18, 0.13)], z + 0.195, z + 0.22,
          "team", 0.006)
    tube((0.18, 0, z + 0.10), (0.62, 0, z + 0.12), 0.040, "steel")
    tube((0.18, 0, z + 0.10), (0.34, 0, z + 0.107), 0.064, "black")
    tube((0.55, 0, z + 0.117), (0.67, 0, z + 0.122), 0.058, "black")
    box(0.0, 0.17, z + 0.17, 0.07, 0.05, 0.05, "red_lamp", 0.008)


def wall_run(n):
    """A straight east-west wall over n tiles."""
    box(0, 0, 0, n - 0.02, 0.26, 0.34, "plate", 0.02, top=(1, 0.7))
    box(0, 0, 0.33, n - 0.02, 0.12, 0.05, "dark", 0.01)
    for i in range(n):
        x = i - (n - 1) / 2
        box(x, 0, 0, 0.36, 0.40, 0.46, "dark", 0.025, top=(0.75, 0.75))
        box(x, 0, 0.45, 0.18, 0.20, 0.03, "team", 0.008)
        box(x, -0.17, 0.30, 0.10, 0.02, 0.03, "cyan", 0)


def crystal_cluster(seed, rich=False, size=1.0):
    """Tall, broken Solite growth."""
    rnd = random.Random(seed)
    solid = material("solite", "#7a35d0", metallic=0.35, rough=0.22, wear=0.0, dirt=0.6)
    nodes, link = solid.node_tree.nodes, solid.node_tree.links.new
    lit = nodes["Lit"]
    # Dark at the root, pale at the tip
    geo, split, fade = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeValToRGB")
    link(geo.outputs["Position"], split.inputs[0])
    link(split.outputs[2], fade.inputs[0])
    stops = fade.color_ramp.elements
    stops[0].position, stops[0].color = 0.0, (0.01, 0.05, 0.10, 1) if rich else (0.05, 0.01, 0.13, 1)
    stops[1].position, stops[1].color = 0.75, (0.66, 1.0, 0.96, 1) if rich else (0.90, 0.62, 1.0, 1)
    stops.new(0.32).color = (0.02, 0.46, 0.56, 1) if rich else (0.34, 0.07, 0.80, 1)
    link(fade.outputs[0], lit.inputs["Base Color"])
    link(fade.outputs[0], lit.inputs["Emission Color"])
    lit.inputs["Emission Strength"].default_value = 0.12
    for i in range(rnd.randint(5, 7)):
        a, d = rnd.uniform(0, 6.28), rnd.uniform(0, 0.26) * (0.4 if i < 2 else 1)
        x, y = d * math.cos(a), d * math.sin(a)
        h = size * (rnd.uniform(0.42, 0.72) if i < 2 else rnd.uniform(0.14, 0.40))
        lean = d * 1.9
        r = h * rnd.uniform(0.19, 0.27)
        obj = lathe(x, y, [(r * 0.8, -0.03), (r, h * 0.55), (0.003, h)], solid, rnd.choice((5, 6)), smooth=False)
        obj.rotation_euler = (-lean * math.sin(a), lean * math.cos(a), rnd.uniform(0, 3))
    for i in range(7):
        a, d = rnd.uniform(0, 6.28), rnd.uniform(0.2, 0.42)
        ball(d * math.cos(a), d * math.sin(a), 0.0, rnd.uniform(0.02, 0.05), "rust", 0.7, 6)


def barracks():
    _pad(2, 2)
    # Bunker with sloped armor, a dark doorway and a lookout tower
    _hall(-0.22, 0.16, 0.04, 1.28, 1.34, 0.50, "tan")
    _hall(-0.21, 0.16, 0.51, 1.00, 1.04, 0.05, "dark")
    for y in (-0.10, 0.42):
        _hall(-0.36, y, 0.545, 0.56, 0.38, 0.06, "team", 0.7, 0.7)
    for i in range(3):
        box(0.16, -0.12 + i * 0.28, 0.545, 0.18, 0.16, 0.05, "black", 0.01)
    box(-0.22, -0.50, 0.04, 0.50, 0.16, 0.42, "hull", 0.02, top=(0.9, 0.5))
    box(-0.22, -0.59, 0.05, 0.28, 0.03, 0.27, "black", 0)
    box(-0.22, -0.60, 0.34, 0.30, 0.04, 0.03, "lamp", 0)
    for x in (-0.80, -0.55, 0.12, 0.36):
        _buttress(x, -0.52, 0.42, "dark", 0.16)
    lathe(0.68, 0.42, [(0.24, 0), (0.20, 0.10), (0.15, 0.70), (0.25, 0.82), (0.25, 0.98), (0.19, 1.04)], "hull", 8, z=0.04,
          smooth=False)
    lathe(0.68, 0.42, [(0.252, 0), (0.252, 0.05)], "cyan", 8, z=0.90, smooth=False)
    lathe(0.68, 0.42, [(0.17, 0), (0.12, 0.07)], "team", 8, z=1.07, smooth=False)
    tube((0.68, 0.42, 1.1), (0.68, 0.42, 1.42), 0.012, "steel", sides=6)
    ball(0.68, 0.42, 1.43, 0.03, "red_lamp", sides=8)
    # Crates, fuel drums and sandbags in the yard
    for x, y, z in ((0.66, -0.30, 0.05), (0.84, -0.30, 0.05), (0.74, -0.30, 0.20)):
        box(x, y, z, 0.16, 0.16, 0.15, "rust", 0.012)
    for x, y in ((0.60, -0.62), (0.74, -0.68), (0.72, -0.54)):
        lathe(x, y, [(0.06, 0), (0.06, 0.17)], "hazard", 14, z=0.05)
    for i in range(7):
        ball(-0.80 + i * 0.13, -0.84, 0.09, 0.07, "cloth", 0.6, 10)


def resonance_body():
    """Halcyon: pale curved armor with brass trim."""
    pearl = material("pearl", "#a49f90", metallic=0.35, rough=0.3, wear=0.4, dirt=0.9, rust=0.1)
    brass = material("brass", "#a8752a", metallic=0.85, rough=0.3)
    for s in (-1, 1):
        _track(s * 0.30, 0.44, 0.13, 0.15)
        prism([(-0.48, 0.10), (-0.36, 0.25), (0.20, 0.27), (0.52, 0.12), (0.30, 0.09)], s * 0.31 - 0.095, s * 0.31 + 0.095,
              pearl, 0.03, axis="y")
        box(-0.10, s * 0.31, 0.258, 0.34, 0.10, 0.02, "team", 0.008)
    prism([(-0.40, 0.10), (-0.34, 0.28), (0.10, 0.29), (0.40, 0.14)], -0.21, 0.21, pearl, 0.04, axis="y")
    for s in (-1, 1):
        tube((-0.30, s * 0.205, 0.27), (0.12, s * 0.205, 0.285), 0.014, brass, sides=8)
    box(-0.30, 0, 0.27, 0.12, 0.26, 0.05, "dark", 0.015)


def resonance_turret():
    pearl, brass = material("pearl", "#a49f90"), material("brass", "#a8752a")
    lathe(-0.04, 0, [(0.17, 0), (0.17, 0.05), (0.13, 0.13), (0.06, 0.17)], pearl, 28, z=0.29)
    lathe(-0.04, 0, [(0.075, 0), (0.05, 0.02)], "team", 20, z=0.45)
    tube((0.05, 0, 0.38), (0.34, 0, 0.40), 0.035, "dark")
    for x, r in ((0.16, 0.10), (0.25, 0.14), (0.35, 0.19)):  # Resonator dishes
        o = lathe(0, 0, [(r * 0.5, 0), (r, 0.035), (r, 0.05), (r * 0.8, 0.045), (r * 0.4, 0.02)], brass, 28)
        o.location, o.rotation_euler = (x, 0, 0.40), (0, math.radians(90), 0)
    ball(0.40, 0, 0.40, 0.05, "cyan", sides=14)


def turncoat_body():
    """Sirocco: low, hooded, covered in cloth and tanks."""
    drape = material("drape", "#39432f", metallic=0.0, rough=0.95, wear=0.1)
    toxic = material("toxic", "#7dff4a", glow=0.9)
    for x in (-0.30, 0.0, 0.30):
        for y in (-0.21, 0.21):
            _wheel(x, y, 0.10, 0.09)
    prism([(-0.44, -0.17), (0.28, -0.20), (0.50, -0.07), (0.50, 0.07), (0.28, 0.20), (-0.44, 0.17)], 0.11, 0.22, "dark", 0.02)
    prism([(0.06, 0.20), (0.10, 0.36), (0.24, 0.34), (0.48, 0.18)], -0.13, 0.13, "team", 0.03, axis="y")
    box(0.31, 0, 0.255, 0.03, 0.17, 0.035, "red_lamp", 0.005, rot=(0, 35, 0))
    for s in (-1, 1):
        tube((-0.42, s * 0.09, 0.29), (0.0, s * 0.09, 0.29), 0.075, "hull")
        tube((-0.32, s * 0.09, 0.29), (-0.27, s * 0.09, 0.29), 0.079, toxic)
        tube((-0.14, s * 0.09, 0.29), (-0.09, s * 0.09, 0.29), 0.079, toxic)
    prism([(-0.46, -0.20), (0.10, -0.17), (0.10, 0.17), (-0.46, 0.20)], 0.335, 0.375, drape, 0.02, top=0.8)
    box(-0.22, 0, 0.365, 0.20, 0.16, 0.02, "team", 0.008)


def turncoat_turret():
    lathe(0, 0, [(0.07, 0), (0.06, 0.06)], "dark", 16, z=0.36)
    tube((-0.02, 0, 0.44), (0.24, 0, 0.45), 0.040, "hull")
    tube((0.24, 0, 0.45), (0.33, 0, 0.452), 0.040, "black", 0.075)
    tube((0.325, 0, 0.452), (0.332, 0, 0.452), 0.055, "toxic_glow")


def armored_car_body():
    """Six-wheeled wedge with twin guns."""
    for x in (-0.32, 0.0, 0.31):
        for y in (-0.24, 0.24):
            _wheel(x, y, 0.115, 0.10)
    prism([(-0.46, 0.14), (-0.42, 0.33), (0.10, 0.34), (0.47, 0.18), (0.44, 0.10), (-0.42, 0.09)], -0.19, 0.19, "hull", 0.02,
          axis="y")
    for s in (-1, 1):
        prism([(-0.44, 0.17), (-0.40, 0.29), (0.16, 0.29), (0.40, 0.17)], s * 0.225 - 0.035, s * 0.225 + 0.035, "plate", 0.012,
              axis="y")
        box(-0.16, s * 0.225, 0.285, 0.30, 0.06, 0.02, "team", 0.006)
        box(0.43, s * 0.12, 0.17, 0.04, 0.05, 0.035, "lamp", 0.005)
        tube((-0.40, s * 0.13, 0.30), (-0.49, s * 0.13, 0.33), 0.024, "rust", sides=10)
    prism([(0.17, 0.315), (0.30, 0.255), (0.31, 0.265), (0.18, 0.328)], -0.13, 0.13, "glass", 0, axis="y")
    box(-0.33, 0, 0.325, 0.16, 0.28, 0.035, "black", 0.008)


def armored_car_turret():
    z = 0.34
    prism([(-0.17, -0.11), (0.08, -0.13), (0.15, -0.06), (0.15, 0.06), (0.08, 0.13), (-0.17, 0.11)], z, z + 0.11, "dark", 0.015,
          top=0.8)
    prism([(-0.11, -0.07), (0.05, -0.07), (0.05, 0.07), (-0.11, 0.07)], z + 0.105, z + 0.125, "team", 0.006)
    for s in (-1, 1):
        box(0.06, s * 0.135, z + 0.02, 0.16, 0.05, 0.07, "black", 0.008)
        tube((0.12, s * 0.135, z + 0.055), (0.42, s * 0.135, z + 0.065), 0.016, "steel", sides=10)
        tube((0.35, s * 0.135, z + 0.063), (0.43, s * 0.135, z + 0.065), 0.024, "black", sides=10)


def siege_vehicle_body():
    """Long gun carriage with recoil spades."""
    for s in (-1, 1):
        _track(s * 0.34, 0.56, 0.17, 0.19)
        box(-0.05, s * 0.345, 0.20, 0.94, 0.20, 0.035, "plate", 0.012)
        box(-0.24, s * 0.345, 0.23, 0.36, 0.16, 0.022, "team", 0.008)
        tube((-0.46, s * 0.20, 0.24), (-0.72, s * 0.24, 0.05), 0.035, "hazard", sides=10)
        box(-0.73, s * 0.24, 0.0, 0.05, 0.22, 0.17, "steel", 0.01, rot=(0, -20, 0))
        box(0.18, s * 0.35, 0.23, 0.20, 0.13, 0.08, "rust", 0.01)
    prism([(-0.54, 0.12), (-0.52, 0.27), (0.30, 0.28), (0.56, 0.16), (0.48, 0.08), (-0.48, 0.06)], -0.25, 0.25, "hull", 0.02,
          axis="y")
    box(0.38, 0, 0.235, 0.09, 0.30, 0.05, "black", 0.01, rot=(0, 22, 0))


def siege_vehicle_turret():
    z = 0.28
    lathe(0, 0, [(0.21, 0), (0.21, 0.04)], "black", z=z)
    for s in (-1, 1):  # Open cradle
        prism([(-0.24, 0), (-0.18, 0.24), (0.06, 0.26), (0.16, 0.0)], s * 0.16 - 0.03, s * 0.16 + 0.03, "plate", 0.015, axis="y",
              loc=(0, 0, z + 0.03))
        box(-0.07, s * 0.16, z + 0.27, 0.16, 0.05, 0.02, "team", 0.006)
        tube((-0.14, s * 0.08, z + 0.20), (0.30, s * 0.08, z + 0.27), 0.028, "steel", sides=10)
    tube((-0.30, 0, z + 0.12), (0.84, 0, z + 0.36), 0.058, "dark")
    tube((-0.36, 0, z + 0.108), (-0.10, 0, z + 0.163), 0.088, "black")
    tube((0.22, 0, z + 0.23), (0.34, 0, z + 0.255), 0.078, "hazard")
    tube((0.74, 0, z + 0.34), (0.92, 0, z + 0.377), 0.086, "black")
    prism([(0.05, -0.20), (0.10, -0.20), (0.10, 0.20), (0.05, 0.20)], z + 0.06, z + 0.30, "hull", 0.012)


def base_crawler_body():
    """A folded-up factory on four tracks."""
    for s in (-1, 1):
        for x in (-0.42, 0.42):
            half = 0.36
            prof = [(-half, 0.13), (-half + 0.08, 0.27), (half - 0.08, 0.27), (half, 0.13), (half - 0.1, 0), (-half + 0.1, 0)]
            prism([(x + a, b) for a, b in prof], s * 0.46 - 0.12, s * 0.46 + 0.12, "black", 0.01, axis="y")
            for i in range(9):
                box(x - half + 0.09 + i * 0.068, s * 0.46, 0.266, 0.034, 0.25, 0.018, "steel", 0)
        box(0, s * 0.45, 0.28, 1.40, 0.24, 0.05, "plate", 0.012)
        for i in range(8):
            box(-0.62 + i * 0.175, s * 0.575, 0.285, 0.08, 0.012, 0.045, "hazard" if i % 2 else "black", 0)
    prism([(-0.86, 0.20), (-0.82, 0.62), (0.34, 0.62), (0.42, 0.50), (0.42, 0.14)], -0.40, 0.40, "hull", 0.025, axis="y")
    prism([(0.40, 0.18), (0.40, 0.56), (0.62, 0.56), (0.84, 0.32), (0.84, 0.18)], -0.33, 0.33, "team", 0.025, axis="y")
    prism([(0.655, 0.535), (0.80, 0.375), (0.815, 0.39), (0.67, 0.555)], -0.26, 0.26, "glass", 0, axis="y")
    for s in (-1, 1):  # Folded wall panels
        box(-0.40, s * 0.21, 0.615, 0.74, 0.34, 0.05, "plate", 0.012)
        box(-0.56, s * 0.21, 0.66, 0.28, 0.24, 0.02, "team", 0.008)
        box(-0.18, s * 0.21, 0.66, 0.18, 0.22, 0.025, "black", 0.006)
        box(0.85, s * 0.24, 0.22, 0.03, 0.08, 0.05, "lamp", 0.006)
        lathe(-0.76, s * 0.33, [(0.045, 0), (0.045, 0.20), (0.055, 0.21), (0.055, 0.25)], "rust", 12, z=0.60)
    lathe(0.18, 0, [(0.13, 0), (0.11, 0.07)], "dark", z=0.62)  # Folded crane
    tube((0.18, 0, 0.74), (-0.72, 0.05, 0.80), 0.045, "hazard", sides=10)
    tube((-0.10, 0.02, 0.76), (-0.40, 0.03, 0.78), 0.060, "black", sides=10)
    ball(0.18, 0, 0.74, 0.08, "steel", sides=14)
    ball(0.52, 0.22, 0.59, 0.03, "red_lamp", sides=8)


def skylift_body():
    """Twin-boom heavy lifter with four tilting fans. Drawn at ground level; the game raises it."""
    prism([(-0.56, -0.13), (0.42, -0.15), (0.66, -0.06), (0.66, 0.06), (0.42, 0.15), (-0.56, 0.13)], 0.10, 0.30, "hull", 0.03,
          top=0.85)
    prism([(0.40, 0.29), (0.60, 0.19), (0.615, 0.205), (0.42, 0.31)], -0.09, 0.09, "glass", 0, axis="y")
    box(-0.08, 0, 0.29, 0.52, 0.18, 0.04, "team", 0.012)
    box(-0.44, 0, 0.29, 0.14, 0.16, 0.05, "black", 0.01)
    for x in (-0.36, 0.34):
        box(x, 0, 0.17, 0.16, 1.02, 0.06, "plate", 0.015, top=(0.8, 1))
        for s in (-1, 1):
            y = s * 0.58
            lathe(x, y, [(0.235, 0), (0.25, 0.05), (0.25, 0.12), (0.215, 0.14), (0.205, 0.02)], "dark", 30, z=0.12)
            lathe(x, y, [(0.255, 0), (0.253, 0.035)], "team", 30, z=0.175)
            for k in range(4):
                box(x, y, 0.20, 0.40, 0.045, 0.014, "steel", 0, rot=(0, 0, k * 45 + 10))
            lathe(x, y, [(0.055, 0), (0.03, 0.05)], "hull", 14, z=0.20)
            lathe(x, y, [(0.20, 0), (0.20, 0.005)], "furnace_dim", 24, z=0.12)
    for s in (-1, 1):  # Cargo claws and tail
        for x in (-0.18, 0.12):
            pipe([(x, s * 0.14, 0.14), (x, s * 0.30, 0.10), (x, s * 0.28, -0.02)], 0.022, "hazard")
        prism([(-0.80, 0.18), (-0.88, 0.44), (-0.76, 0.44), (-0.56, 0.18)], s * 0.12 - 0.015, s * 0.12 + 0.015, "team", 0.008,
              axis="y")
        box(-0.68, s * 0.12, 0.15, 0.30, 0.05, 0.05, "dark", 0.01)
        ball(0.34, s * 0.84, 0.20, 0.022, "red_lamp", sides=8)


# More buildings -----------------------------------------------------------------

def _stack(x, y, z, r, h, glow=True):
    lathe(x, y, [(r, 0), (r * 0.9, h * 0.86), (r * 1.2, h * 0.88), (r * 1.2, h)], "rust", 18, z=z)
    if glow:
        lathe(x, y, [(r * 0.85, 0), (r * 0.85, 0.01)], "furnace", 14, z=z + h)


def _vents(x, y, z, sx, sy, n, along="x"):
    box(x, y, z, sx, sy, 0.03, "black", 0.006)
    for i in range(n):
        k = (i + 0.5) / n - 0.5
        if along == "x":
            box(x + k * sx, y, z + 0.02, sx / n * 0.45, sy * 0.9, 0.03, "steel", 0.003)
        else:
            box(x, y + k * sy, z + 0.02, sx * 0.9, sy / n * 0.45, 0.03, "steel", 0.003)


def _door(x, y, w, h):
    """Large ribbed gate in a south wall, lit from inside at the bottom."""
    box(x, y, 0.04, w + 0.12, 0.08, h + 0.08, "black", 0.015)
    n = max(3, int(h / 0.07))
    for i in range(1, n):
        box(x, y - 0.045, 0.05 + i * h / n, w, 0.03, h / n * 0.7, "steel", 0.004)
    box(x, y - 0.045, 0.045, w, 0.02, 0.045, "lamp", 0)
    n = int(w / 0.08)
    for i in range(n):
        box(x - w / 2 + (i + 0.5) * w / n, y - 0.045, h + 0.055, w / n * 0.55, 0.02, 0.05, "hazard", 0)


def fabrication_hub():
    _pad(3, 3)
    _hall(-0.38, 0.52, 0.04, 1.90, 1.60, 0.64)
    _hall(-0.38, 0.52, 0.66, 1.56, 1.24, 0.09, "dark")
    _hall(-0.78, 0.60, 0.74, 0.54, 0.84, 0.12, "team", 0.6, 0.75)
    _vents(-0.08, 0.72, 0.74, 0.50, 0.50, 6)
    box(-0.08, 0.22, 0.74, 0.50, 0.26, 0.14, "hull", 0.015)
    _windows(-0.25, 0.10, 0.085, 0.80, 4, "cyan")
    _door(-0.38, -0.27, 0.86, 0.44)
    for x in (-1.24, -1.0, 0.25, 0.48):
        _buttress(x, -0.25, 0.56, "dark", 0.18)
    for y in (0.95, 0.65, 0.35):
        _stack(0.72, y, 0.04, 0.075, 1.0)
    # Assembly yard with a tower crane
    box(-0.36, -0.90, 0.045, 1.74, 0.92, 0.03, "black", 0.01)
    for i in range(12):
        box(-1.16 + i * 0.146, -1.33, 0.07, 0.075, 0.05, 0.03, "hazard" if i % 2 else "black", 0.004)
    prism([(-0.40, 0), (-0.30, 0.18), (0.24, 0.18), (0.42, 0)], -0.22, 0.22, "rust", 0.02, axis="y", loc=(-0.62, -0.88, 0.07))
    box(-0.70, -0.88, 0.25, 0.30, 0.28, 0.08, "hull", 0.015)
    for x, y in ((0.18, -0.70), (0.32, -0.74), (0.24, -1.05)):
        box(x, y, 0.07, 0.13, 0.22, 0.12, "steel", 0.01, rot=(0, 0, 12))
    box(0.98, -0.62, 0.04, 0.62, 0.62, 0.22, "dark", 0.03, top=(0.8, 0.8))
    for sx in (-1, 1):
        for sy in (-1, 1):
            tube((0.98 + sx * 0.13, -0.62 + sy * 0.13, 0.25), (0.98 + sx * 0.08, -0.62 + sy * 0.08, 1.30), 0.026, "hazard", sides=8)
    for k in range(4):
        z = 0.38 + k * 0.24
        box(0.98, -0.62, z, 0.27 - k * 0.025, 0.27 - k * 0.025, 0.025, "hazard", 0)
    box(0.98, -0.62, 1.28, 0.28, 0.28, 0.16, "team", 0.02)
    tube((1.30, -0.50, 1.40), (-0.42, -0.98, 1.40), 0.050, "hazard", sides=10)
    tube((0.98, -0.62, 1.62), (-0.36, -0.96, 1.42), 0.014, "steel", sides=6)
    tube((0.98, -0.62, 1.42), (0.98, -0.62, 1.63), 0.03, "steel", sides=8)
    box(1.26, -0.51, 1.30, 0.18, 0.18, 0.14, "black", 0.012)
    tube((-0.40, -0.97, 1.40), (-0.40, -0.97, 0.52), 0.010, "steel", sides=6)
    box(-0.40, -0.97, 0.44, 0.12, 0.12, 0.09, "hazard", 0.01)
    # Control tower
    _hall(1.08, 0.62, 0.04, 0.54, 0.64, 0.92, "hull", 0.9, 0.7)
    box(1.08, 0.62, 0.94, 0.58, 0.66, 0.18, "black", 0.02)
    box(1.08, 0.62, 0.985, 0.595, 0.675, 0.07, "cyan", 0)
    box(1.08, 0.62, 1.11, 0.54, 0.62, 0.05, "team", 0.012)
    tube((1.18, 0.78, 1.15), (1.18, 0.78, 1.52), 0.012, "steel", sides=6)
    ball(1.18, 0.78, 1.53, 0.03, "red_lamp", sides=8)


def silo():
    _pad(2, 2)
    for x, y in ((-0.43, 0.44), (0.43, 0.44), (-0.43, -0.42), (0.43, -0.42)):
        lathe(x, y, [(0.37, 0), (0.37, 0.07), (0.33, 0.10), (0.33, 0.50), (0.30, 0.60), (0.12, 0.68)], "hull", 32, z=0.04)
        for z in (0.24, 0.50):
            lathe(x, y, [(0.342, 0), (0.342, 0.03)], "dark", 32, z=z)
        lathe(x, y, [(0.338, 0), (0.338, 0.14)], "team", 32, z=0.31)
        box(x, y - 0.335, 0.14, 0.07, 0.03, 0.34, "violet", 0)  # Level gauge
        lathe(x, y, [(0.12, 0), (0.10, 0.05)], "violet", 20, z=0.70)
        for k in range(4):
            a = math.radians(45 + 90 * k)
            tube((x + 0.36 * math.cos(a), y + 0.36 * math.sin(a), 0.05), (x + 0.33 * math.cos(a), y + 0.33 * math.sin(a), 0.56),
                 0.022, "steel", sides=8)
    box(0, 0, 0.04, 0.26, 0.26, 0.66, "dark", 0.02)
    ball(0, 0, 0.74, 0.05, "red_lamp", sides=10)
    pipe([(-0.43, 0.44, 0.80), (0.0, 0.10, 0.80), (0.43, 0.44, 0.80)], 0.03, "rust")
    pipe([(-0.43, -0.42, 0.80), (0.0, -0.05, 0.80), (0.43, -0.42, 0.80)], 0.03, "rust")


def light_factory():
    _pad(2, 2)
    _hall(0, 0.30, 0.04, 1.78, 1.18, 0.42, "tan", 0.88)
    for i in range(4):  # Saw-tooth roof with lit glazing
        x = -0.60 + i * 0.40
        prism([(-0.18, 0), (-0.14, 0.24), (0.19, 0)], -0.46, 0.46, "dark", 0.012, axis="y", loc=(x, 0.32, 0.43))
        prism([(-0.186, 0.03), (-0.150, 0.22), (-0.142, 0.22), (-0.176, 0.03)], -0.40, 0.40, "lamp", 0, axis="y",
              loc=(x, 0.32, 0.43))
        box(x + 0.04, 0.32, 0.525, 0.17, 0.62, 0.02, "team", 0.006, rot=(0, 36, 0))
    _door(0.0, -0.29, 0.72, 0.32)
    for x in (-0.80, -0.52, 0.52, 0.80):
        _buttress(x, -0.27, 0.36, "dark", 0.16)
    box(0, -0.66, 0.045, 0.84, 0.54, 0.025, "black", 0.008)
    for s in (-1, 1):
        for i in range(5):
            box(s * 0.46, -0.44 - i * 0.10, 0.05, 0.05, 0.05, 0.05, "hazard" if i % 2 else "black", 0.004)
    box(-0.72, -0.62, 0.04, 0.34, 0.44, 0.24, "hull", 0.02, top=(0.85, 0.85))
    box(-0.72, -0.62, 0.275, 0.22, 0.28, 0.03, "team", 0.008)
    lathe(0.72, -0.62, [(0.17, 0), (0.17, 0.24), (0.10, 0.32)], "rust", 24, z=0.04)
    _stack(0.70, 0.80, 0.04, 0.06, 0.95)


def heavy_factory():
    _pad(3, 2)
    _hall(-0.29, 0.25, 0.04, 2.26, 1.26, 0.67)
    _hall(-0.29, 0.26, 0.69, 2.02, 1.00, 0.06, "dark")
    for i in range(3):  # Roof fans
        x = -1.02 + i * 0.52
        lathe(x, 0.40, [(0.21, 0), (0.21, 0.10), (0.18, 0.11), (0.18, 0.02)], "hull", 28, z=0.74)
        lathe(x, 0.40, [(0.17, 0), (0.17, 0.005)], "furnace_dim", 24, z=0.76)
        for k in range(3):
            box(x, 0.40, 0.80, 0.33, 0.06, 0.015, "steel", 0, rot=(0, 0, k * 60 + 15 * i))
    _hall(0.42, 0.28, 0.74, 0.40, 0.74, 0.11, "team", 0.6, 0.75)
    box(-0.55, -0.06, 0.74, 1.20, 0.18, 0.05, "team", 0.012)
    _door(-0.29, -0.38, 1.10, 0.48)
    for x in (-1.30, -1.02, 0.44, 0.72):
        _buttress(x, -0.40, 0.62, "black", 0.20)
    box(-0.29, -0.70, 0.045, 1.24, 0.46, 0.025, "black", 0.008)
    for i in range(9):
        box(-0.85 + i * 0.14, -0.90, 0.06, 0.07, 0.05, 0.03, "hazard" if i % 2 else "black", 0.004)
    for y, h in ((0.62, 1.30), (0.22, 1.12)):  # Smelter stacks
        lathe(1.12, y, [(0.20, 0), (0.20, 0.30), (0.12, 0.44), (0.10, h - 0.1), (0.13, h - 0.08), (0.13, h)], "rust", 24, z=0.04)
        lathe(1.12, y, [(0.10, 0), (0.10, 0.01)], "furnace", 20, z=0.04 + h)
        lathe(1.12, y, [(0.207, 0), (0.207, 0.06)], "furnace", 24, z=0.18)
    pipe([(0.82, 0.50, 0.50), (0.98, 0.50, 0.50)], 0.06)
    box(1.10, -0.52, 0.04, 0.52, 0.62, 0.34, "hull", 0.02, top=(0.88, 0.85))
    _windows(0.95, 1.25, -0.80, 0.20, 3)
    _vents(1.10, -0.50, 0.37, 0.34, 0.36, 4)


def radar():
    _pad(2, 2)
    _hall(0, -0.46, 0.04, 1.72, 0.74, 0.37)
    _hall(-0.42, -0.45, 0.40, 0.58, 0.42, 0.06, "team", 0.7, 0.75)
    box(0.42, -0.44, 0.39, 0.56, 0.44, 0.08, "dark", 0.012)
    for i in range(3):
        box(0.24 + i * 0.18, -0.44, 0.465, 0.10, 0.34, 0.015, "cyan", 0)
    _windows(-0.66, -0.10, -0.80, 0.18, 5, "cyan")
    for x in (-0.80, 0.05, 0.80):
        _buttress(x, -0.79, 0.34)
    lathe(0, 0.36, [(0.52, 0), (0.50, 0.14), (0.30, 0.26), (0.24, 0.62), (0.30, 0.66), (0.30, 0.72)], "hull", 12, z=0.04,
          smooth=False)
    lathe(0, 0.36, [(0.505, 0), (0.500, 0.05)], "team", 12, z=0.12, smooth=False)
    for k in range(6):
        a = math.radians(k * 60)
        tube((0.46 * math.cos(a), 0.36 + 0.46 * math.sin(a), 0.10), (0.25 * math.cos(a), 0.36 + 0.25 * math.sin(a), 0.66), 0.025,
             "dark", sides=8)
    for x in (-0.80, 0.80):
        tube((x, 0.76, 0.04), (x, 0.76, 1.0), 0.02, "steel", 0.008, sides=8)
        ball(x, 0.76, 1.01, 0.028, "red_lamp", sides=8)


def radar_dish():
    """Sits on the radar tower. The origin is on the ground below it."""
    z = 0.76
    lathe(0, 0, [(0.16, 0), (0.12, 0.12)], "dark", 20, z=z)
    box(-0.05, 0, z + 0.08, 0.14, 0.22, 0.22, "black", 0.015)
    with group((0.02, 0, z + 0.30), (0, 62, 0)):
        lathe(0, 0, [(0.05, -0.05), (0.26, 0.02), (0.44, 0.13), (0.50, 0.21), (0.485, 0.215), (0.42, 0.145), (0.25, 0.045),
                     (0.03, 0.0)], "hull", 36)
        lathe(0, 0, [(0.508, 0.0), (0.512, 0.028)], "team", 36, z=0.19)
        for k in range(3):
            a = math.radians(k * 120)
            tube((0.40 * math.cos(a), 0.40 * math.sin(a), 0.14), (0, 0, 0.42), 0.014, "steel", sides=6)
        ball(0, 0, 0.43, 0.05, "red_lamp", sides=12)


def repair_pad():
    _pad(3, 3)
    ring = [(1.18 * math.cos(math.radians(a)), 1.18 * math.sin(math.radians(a))) for a in range(22, 382, 45)]
    prism(ring, 0.04, 0.09, "dark", 0.02, top=0.97)
    prism([(x * 0.84, y * 0.84) for x, y in ring], 0.085, 0.10, "plate", 0.008)
    for k in range(8):  # Broken team-colored ring
        a = math.radians(k * 45)
        box(1.03 * math.cos(a), 1.03 * math.sin(a), 0.09, 0.10, 0.52, 0.025, "team", 0.006, rot=(0, 0, k * 45))
    lathe(0, 0, [(0.42, 0), (0.42, 0.012)], "dark", 40, z=0.10)
    for sx, sy in ((0.62, 0.17), (0.17, 0.62)):
        box(0, 0, 0.11, sx, sy, 0.012 + sx * 0.01, "bone", 0)
    for k in range(12):
        a = math.radians(k * 30)
        ball(0.47 * math.cos(a), 0.47 * math.sin(a), 0.11, 0.018, "lamp", 0.6, 8)
    _vents(0, 0.62, 0.10, 0.6, 0.18, 7)
    _vents(0, -0.62, 0.10, 0.6, 0.18, 7)
    for sx in (-1, 1):
        for sy in (-1, 1):  # Service arms in the corners
            x, y = sx * 1.20, sy * 1.20
            box(x, y, 0.04, 0.34, 0.34, 0.22, "hull", 0.02, top=(0.8, 0.8))
            lathe(x, y, [(0.10, 0), (0.08, 0.10)], "dark", 16, z=0.25)
            pipe([(x, y, 0.36), (x - sx * 0.18, y - sy * 0.16, 0.62), (x - sx * 0.42, y - sy * 0.38, 0.44)], 0.035, "hazard")
            tube((x - sx * 0.42, y - sy * 0.38, 0.44), (x - sx * 0.47, y - sy * 0.43, 0.34), 0.028, "steel", 0.008, sides=8)
            ball(x - sx * 0.47, y - sy * 0.43, 0.34, 0.022, "cyan", sides=8)


def rocket_turret_body():
    prism([(-0.42, -0.42), (0.42, -0.42), (0.42, 0.42), (-0.42, 0.42)], 0, 0.16, "concrete", 0.03, top=0.86)
    box(0, 0, 0.15, 0.50, 0.50, 0.16, "dark", 0.03, top=(0.75, 0.75))
    for k in range(4):
        a = math.radians(k * 90)
        box(0.24 * math.cos(a), 0.24 * math.sin(a), 0.19, 0.05, 0.26, 0.06, "team", 0.006, rot=(0, 0, k * 90))
    lathe(0, 0, [(0.15, 0), (0.13, 0.12)], "steel", 20, z=0.30)


def rocket_turret_turret():
    z = 0.42
    box(-0.02, 0, z, 0.24, 0.20, 0.20, "dark", 0.02)
    ball(0.10, 0, z + 0.15, 0.045, "red_lamp", sides=10)
    for s in (-1, 1):
        with group((0, s * 0.24, z + 0.17), (0, -22, 0)):
            box(0, 0, -0.12, 0.50, 0.22, 0.24, "hull", 0.015)
            box(-0.04, 0, 0.115, 0.32, 0.16, 0.02, "team", 0.006)
            for y in (-0.055, 0.055):
                for h in (-0.055, 0.055):
                    tube((0.245, y, h), (0.256, y, h), 0.044, "black", sides=12)
                    tube((0.25, y, h), (0.33, y, h), 0.030, "warhead", 0.003, sides=10)


def research_center():
    _pad(2, 2)
    _hall(0, -0.38, 0.04, 1.74, 0.90, 0.37)
    _hall(0.48, -0.40, 0.40, 0.50, 0.50, 0.07, "team", 0.7, 0.8)
    _windows(-0.62, 0.62, -0.80, 0.18, 9, "cyan")
    for x in (-0.80, 0.0, 0.80):
        _buttress(x, -0.79, 0.34)
    # Containment sphere held by claws
    lathe(-0.30, 0.22, [(0.52, 0), (0.50, 0.22), (0.40, 0.34)], "dark", 32, z=0.04)
    ball(-0.30, 0.22, 0.62, 0.36, "plasma", 1.0, 36)
    for k in range(5):
        a = math.radians(k * 72 + 54)
        c, s = math.cos(a), math.sin(a)
        pipe([(-0.30 + 0.48 * c, 0.22 + 0.48 * s, 0.26), (-0.30 + 0.46 * c, 0.22 + 0.46 * s, 0.70),
              (-0.30 + 0.20 * c, 0.22 + 0.20 * s, 1.03)], 0.045, "hull")
    lathe(-0.30, 0.22, [(0.24, 0), (0.18, 0.07)], "team", 24, z=0.99)
    # Tesla mast
    box(0.60, 0.46, 0.04, 0.44, 0.60, 0.40, "hull", 0.02, top=(0.85, 0.85))
    lathe(0.60, 0.50, [(0.09, 0), (0.05, 0.75)], "steel", 14, z=0.42)
    for k in range(4):
        lathe(0.60, 0.50, [(0.14 - k * 0.015, 0), (0.14 - k * 0.015, 0.035)], "rust", 20, z=0.56 + k * 0.14)
    ball(0.60, 0.50, 1.22, 0.075, "cyan", sides=16)


def spaceport():
    _pad(3, 3)
    ring = [(1.12 * math.cos(math.radians(a)), 1.12 * math.sin(math.radians(a))) for a in range(22, 382, 45)]
    prism(ring, 0.04, 0.12, "dark", 0.025, top=0.96, loc=(-0.26, 0.26, 0))
    prism([(x * 0.88, y * 0.88) for x, y in ring], 0.115, 0.13, "plate", 0.008, loc=(-0.26, 0.26, 0))
    for k in range(8):
        a = math.radians(k * 45)
        box(-0.26 + 0.86 * math.cos(a), 0.26 + 0.86 * math.sin(a), 0.125, 0.08, 0.40, 0.012, "team", 0.003, rot=(0, 0, k * 45))
        ball(-0.26 + 1.03 * math.cos(a), 0.26 + 1.03 * math.sin(a), 0.14, 0.035, "red_lamp" if k % 2 else "lamp", sides=8)
    # Landed cargo shuttle
    with group((-0.26, 0.28, 0.16), (0, 0, 90)):
        prism([(-0.50, -0.17), (0.18, -0.19), (0.52, -0.05), (0.52, 0.05), (0.18, 0.19), (-0.50, 0.17)], 0.04, 0.30, "hull", 0.03,
              top=0.8)
        for s in (-1, 1):
            prism([(-0.48, s * 0.15), (0.05, s * 0.15), (-0.34, s * 0.60), (-0.52, s * 0.60)][::s], 0.09, 0.14, "team", 0.01)
            tube((-0.56, s * 0.11, 0.17), (-0.36, s * 0.11, 0.17), 0.085, "black", sides=16)
            tube((-0.57, s * 0.11, 0.17), (-0.555, s * 0.11, 0.17), 0.065, "furnace", sides=16)
            box(-0.40, s * 0.13, 0.26, 0.20, 0.02, 0.20, "dark", 0.006, top=(0.5, 1))
        prism([(0.20, 0.30), (0.38, 0.22), (0.395, 0.235), (0.22, 0.32)], -0.08, 0.08, "glass", 0, axis="y")
    # Control tower and freight
    lathe(1.10, -0.94, [(0.32, 0), (0.24, 0.12), (0.17, 0.92), (0.34, 1.06), (0.34, 1.22), (0.26, 1.29)], "hull", 10, z=0.04,
          smooth=False)
    lathe(1.10, -0.94, [(0.343, 0), (0.343, 0.09)], "cyan", 10, z=1.13, smooth=False)
    lathe(1.10, -0.94, [(0.24, 0), (0.16, 0.06)], "team", 10, z=1.32, smooth=False)
    tube((1.10, -0.94, 1.36), (1.10, -0.94, 1.72), 0.012, "steel", sides=6)
    ball(1.10, -0.94, 1.73, 0.03, "red_lamp", sides=8)
    _hall(-0.60, -1.14, 0.04, 1.42, 0.48, 0.31, "tan")
    box(-0.95, -1.16, 0.335, 0.46, 0.28, 0.03, "team", 0.01)
    _windows(-1.15, -0.10, -1.375, 0.15, 7)
    for i, (x, y, z, m) in enumerate(((0.38, -1.18, 0.04, "rust"), (0.38, -1.18, 0.22, "hull"), (0.62, -1.18, 0.04, "hazard"),
                                      (1.18, 0.10, 0.04, "rust"), (1.18, 0.44, 0.04, "tan"), (1.18, 0.10, 0.22, "tan"))):
        box(x, y, z, 0.20, 0.32, 0.17, m, 0.01)


def palace():
    _pad(3, 3)
    stone = material("palace_stone", "#5f564a", metallic=0.1, rough=0.8, wear=0.5, dirt=1.0, panels=2, rust=0.2)
    brass = material("brass", "#a8752a", metallic=0.85, rough=0.3)
    prism([(1.34 * math.cos(math.radians(a)), 1.28 * math.sin(math.radians(a))) for a in range(22, 382, 45)], 0.04, 0.42, stone,
          0.04, top=0.92, loc=(0, 0.06, 0))
    prism([(0.96 * math.cos(math.radians(a)), 0.92 * math.sin(math.radians(a))) for a in range(22, 382, 45)], 0.41, 0.80, "plate",
          0.03, top=0.90, loc=(0, 0.10, 0))
    for k in range(8):
        a = math.radians(k * 45)
        with group((0.80 * math.cos(a), 0.10 + 0.77 * math.sin(a), 0.42), (0, 0, k * 45)):
            box(0, 0, 0, 0.26, 0.20, 0.52, "dark", 0.02, top=(0.4, 0.8), shift=(-0.07, 0))
    lathe(0, 0.10, [(0.62, 0), (0.62, 0.10), (0.55, 0.13)], brass, 40, z=0.79)
    lathe(0, 0.10, [(0.55, 0), (0.53, 0.14), (0.44, 0.30), (0.28, 0.42), (0.10, 0.48)], "team", 40, z=0.90)
    for k in range(8):
        a = math.radians(k * 45 + 22)
        pts = [(r * math.cos(a), 0.10 + r * math.sin(a), 0.905 + h) for r, h in ((0.56, 0), (0.54, 0.14), (0.45, 0.305), (0.29, 0.425),
                                                                               (0.11, 0.485))]
        pipe(pts, 0.022, brass)
    lathe(0, 0.10, [(0.12, 0), (0.09, 0.10), (0.03, 0.40), (0.005, 0.55)], brass, 16, z=1.36)
    lathe(0, 0.10, [(0.125, 0), (0.125, 0.04)], "furnace", 16, z=1.40)
    for sx in (-1, 1):
        for y in (-0.98, 1.08):  # Corner towers
            x = sx * 1.12
            lathe(x, y, [(0.26, 0), (0.20, 0.16), (0.16, 0.80), (0.23, 0.90), (0.23, 1.02), (0.16, 1.06), (0.02, 1.36)], "hull", 8,
                  z=0.04, smooth=False)
            lathe(x, y, [(0.235, 0), (0.235, 0.05)], "furnace", 8, z=0.97, smooth=False)
            lathe(x, y, [(0.18, 0), (0.17, 0.16)], "team", 8, z=0.62, smooth=False)
    # Gate with braziers and a carpet
    box(0, -1.06, 0.04, 0.66, 0.42, 0.50, "dark", 0.03, top=(0.85, 0.8))
    box(0, -1.28, 0.05, 0.36, 0.05, 0.36, "furnace", 0)
    for i in range(-2, 3):
        box(i * 0.075, -1.30, 0.05, 0.022, 0.03, 0.36, "black", 0)
    box(0, -1.10, 0.535, 0.42, 0.26, 0.03, "team", 0.008)
    for s in (-1, 1):
        lathe(s * 0.46, -1.26, [(0.05, 0), (0.04, 0.20), (0.09, 0.28)], "black", 12, z=0.05)
        ball(s * 0.46, -1.26, 0.36, 0.07, "furnace", 1.0, 10)


def wall(mask):
    """Wall piece for one tile. mask: north 1, east 2, south 4, west 8."""
    def run(x, y, sx, sy, along_x):
        box(x, y, 0, sx, sy, 0.36, "plate", 0.0, top=(1, 0.7) if along_x else (0.7, 1))
        box(x, y, 0.355, sx if along_x else 0.13, 0.13 if along_x else sy, 0.05, "dark", 0.0)
    if mask & 2:
        run(0.25, 0, 0.5, 0.28, True)
    if mask & 8:
        run(-0.25, 0, 0.5, 0.28, True)
    if mask & 1:
        run(0, 0.25, 0.28, 0.5, False)
    if mask & 4:
        run(0, -0.25, 0.28, 0.5, False)
    box(0, 0, 0, 0.42, 0.42, 0.48, "dark", 0.025, top=(0.75, 0.75))
    box(0, 0, 0.47, 0.20, 0.20, 0.03, "team", 0.008)
    if not mask & 4:
        box(0, -0.185, 0.30, 0.10, 0.02, 0.035, "cyan", 0)


# Loose things -------------------------------------------------------------------

def rubble(seed):
    rnd = random.Random(seed)
    for _ in range(26):
        a, d = rnd.uniform(0, 6.28), rnd.uniform(0, 0.42)
        s = rnd.uniform(0.05, 0.17) * (1.2 - d)
        box(d * math.cos(a), d * math.sin(a), 0, s * 1.3, s, s * rnd.uniform(0.4, 1.0),
            rnd.choice(("plate", "dark", "rust", "concrete", "black", "hull")), 0.008,
            rot=(rnd.uniform(-35, 35), rnd.uniform(-35, 35), rnd.uniform(0, 180)))
    for _ in range(4):
        a = rnd.uniform(0, 6.28)
        tube((0.1 * math.cos(a), 0.1 * math.sin(a), 0.02), (0.42 * math.cos(a), 0.42 * math.sin(a), rnd.uniform(0.1, 0.32)), 0.014,
             "rust", sides=6)
    ball(rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), 0.02, 0.05, "furnace", 0.6, 8)


def scaffold():
    """One tile of a building under construction."""
    for x in (-0.47, 0.47):
        for y in (-0.47, 0.47):
            tube((x, y, 0), (x, y, 0.62), 0.022, "hazard", sides=8)
        for z in (0.30, 0.60):
            tube((x, -0.47, z), (x, 0.47, z), 0.016, "steel", sides=6)
    for y in (-0.47, 0.47):
        for z in (0.30, 0.60):
            tube((-0.47, y, z), (0.47, y, z), 0.016, "steel", sides=6)
        tube((-0.47, y, 0.02), (0.47, y, 0.58), 0.012, "steel", sides=6)
    box(0, 0.30, 0.30, 0.94, 0.24, 0.02, "tan", 0.004)
    box(-0.1, -0.1, 0, 0.34, 0.26, 0.16, "rust", 0.012)
    box(0.24, -0.22, 0, 0.16, 0.16, 0.24, "plate", 0.012)


def crystal_field(seed, level, rich=False):
    """Crystals on one map tile. level: 1 nearly mined out, 3 full.

    The growths are spread over the whole tile, so that a field does not show the rows of the map."""
    rnd = random.Random(seed * 10 + level)
    size = {1: 0.55, 2: 0.78, 3: 1.0}[level]
    across = [-0.27, 0.0, 0.27]
    rnd.shuffle(across)
    for i in range(level):
        y = (i - (level - 1) / 2) * 0.34 + 0.06 + rnd.uniform(-1, 1) * {1: 0.34, 2: 0.22, 3: 0.14}[level]
        with group((across[i] + rnd.uniform(-0.08, 0.08), y, 0)):
            crystal_cluster(seed * 31 + i * 7 + level, rich, size * rnd.choice((0.62, 0.85, 1.1)))


# The Maw ------------------------------------------------------------------------

SAND = "#836345"


def _surface(height, half, fade, n=72, name="maw_sand"):
    """Sand formed by height(x, y), melting into the ground at its edge."""
    verts = [((i / n * 2 - 1) * half, (j / n * 2 - 1) * half) for j in range(n + 1) for i in range(n + 1)]
    verts = [(x, y, height(x, y)) for x, y in verts]
    faces = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i)
             for j in range(n) for i in range(n)]
    return _mesh(verts, faces, material(name, SAND, metallic=0.0, rough=0.95, wear=0.0, dirt=0.5, rust=0.0, fade=fade), 0, True)


def maw_ripple(t):
    """The animal just below the sand, heading east. t: 0 to 1, loops."""
    def height(x, y):
        head = 0.58 * math.exp(-((x - 0.35) / 0.40) ** 2 - (y / 0.31) ** 2)
        wake = 0.0
        if x < 0.4:
            wide = 0.22 + 0.42 * (0.4 - x)
            roll = 0.5 + 0.5 * math.sin((x * 1.6 + t) * 2 * math.pi)
            wake = 0.24 * math.exp(-((abs(y) - wide) / 0.14) ** 2) * max(0, 1 - (0.4 - x) / 1.5) * (0.6 + 0.4 * roll)
            wake -= 0.10 * math.exp(-(y / 0.2) ** 2) * min(1, max(0, 0.1 - x) * 3) * max(0, 1 - (0.4 - x) / 1.5)
        return head + wake

    _surface(height, 1.3, (1.25, 1.0, 0.25, 2.2))
    for k in range(4):  # Back plates cut through the surface
        x = 0.46 - k * 0.17
        z = height(x, 0) - 0.07 + 0.025 * math.sin((t + k * 0.25) * 2 * math.pi)
        prism([(-0.13, 0), (-0.17, 0.20), (0.07, 0.11), (0.12, 0)], -0.055, 0.055, "chitin", 0.01, axis="y", loc=(x, 0, z))


def _crater(radius, depth):
    def height(x, y):
        d = math.hypot(x, y)
        d += 0.05 * math.sin(5 * math.atan2(y, x) + 1) * radius
        d = max(0.0, d)
        if d < radius:
            return -depth * (1 - (d / radius) ** 2.2) + 0.10 * (d / radius) ** 6
        return 0.10 * math.exp(-((d - radius) / 0.16) ** 2)
    edge = (radius + 0.42)
    _surface(height, 2.4, (edge, edge, 0.62, 2.0), 140, f"maw_sand_{radius:.2f}")


def maw_warning(t):
    """The ground caves in under the target. t: 0 to 1."""
    _crater(0.25 + 0.75 * t, 0.10 + 0.50 * t)
    rnd = random.Random(5)
    for k in range(26):
        a, d = rnd.uniform(0, 6.28) + t * 1.4, (0.25 + 0.75 * t) * ((rnd.random() + 1 - t) % 1) * 0.95
        ball(d * math.cos(a), d * math.sin(a), -0.05 - (0.4 * t) * (1 - d), rnd.uniform(0.02, 0.05), "rust", 0.7, 6)


MAW_BITE = [(-0.55, 0.35), (-0.25, 0.75), (0.0, 1.0), (0.12, 1.0), (0.16, 0.92), (0.18, 0.55), (0.20, 0.20), (0.18, 0.0),
            (0.05, 0.0), (-0.18, 0.02), (-0.45, 0.05), (-0.9, 0.05)]


def maw_bite(frame):
    """Six hooked jaws around a throat full of teeth."""
    lift, opening = MAW_BITE[frame]
    sink = max(0, frame - 8) / 3
    _crater(1.0 - 0.45 * sink, 1.45 - 1.25 * sink)
    if frame == len(MAW_BITE) - 1:
        return
    with group((0, 0, lift)):
        lathe(0, 0, [(0.62, -0.75), (0.72, -0.35), (0.66, -0.12), (0.52, -0.16), (0.34, -0.45), (0.12, -0.85)], "chitin", 36)
        lathe(0, 0, [(0.50, -0.17), (0.33, -0.45), (0.10, -0.84)], "flesh", 36)
        for ring, (r, z) in enumerate(((0.50, -0.17), (0.38, -0.36))):
            for k in range(18):
                a = math.radians(k * 20 + ring * 10)
                tube((r * math.cos(a), r * math.sin(a), z), (r * 0.72 * math.cos(a), r * 0.72 * math.sin(a), z + 0.10), 0.028, "bone",
                     0.003, sides=6)
        for k in range(6):
            with group((0, 0, 0), (0, 0, k * 60 + 30)):
                points, spread = [], 0.30 + 0.62 * opening
                for i in range(7):  # Curved hook from the rim up over the mouth
                    s = i / 6
                    x = 0.64 + math.sin(s * 2.6) * 0.42 * spread - s * s * (0.66 - 0.34 * opening)
                    z = -0.22 + 1.0 * s ** 0.9 * (0.72 + 0.28 * opening)
                    points.append((x, 0, z))
                for i in range(6):
                    r0, r1 = 0.155 * (1 - i / 6.6), 0.155 * (1 - (i + 1) / 6.6)
                    tube(points[i], points[i + 1], r0 * 1.12, "chitin", r1, sides=12)
                    if 0 < i < 5:
                        x, _, z = points[i]
                        for side in (-1, 1):
                            tube((x, side * r0 * 0.7, z), (x - 0.15, side * r0 * 0.9, z + 0.02), 0.026, "bone", 0.003, sides=6)
                x, _, z = points[-1]
                tube(points[-2], (x - 0.10, 0, z + 0.03), 0.05, "bone", 0.003, sides=8)
                ball(points[1][0] + 0.13, 0, points[1][2] + 0.04, 0.035, "furnace", sides=8)


# id -> (body, turret or None, pivot x in tiles)
VEHICLES = {
    "scout": (scout_body, scout_turret, -0.07),
    "armored_car": (armored_car_body, armored_car_turret, -0.08),
    "battle_tank": (battle_tank_body, battle_tank_turret, -0.05),
    "rocket_truck": (rocket_truck_body, rocket_truck_turret, -0.17),
    "siege_vehicle": (siege_vehicle_body, siege_vehicle_turret, -0.10),
    "harvester": (harvester_body, None, 0),
    "base_crawler": (base_crawler_body, None, 0),
    "skylift": (skylift_body, None, 0),
    "resonance_tank": (resonance_body, resonance_turret, 0),
    "turncoat_truck": (turncoat_body, turncoat_turret, -0.20),
    "colossus_tank": (colossus_body, colossus_turret, -0.06),
}
INFANTRY = ["trooper", "rocket_trooper", "engineer", "oathguard", "shade"]
# id -> (body, turret or None, footprint in tiles)
BUILDINGS = {
    "fabrication_hub": (fabrication_hub, None, (3, 3)),
    "power_plant": (power_plant, None, (2, 2)),
    "refinery": (refinery, None, (3, 2)),
    "silo": (silo, None, (2, 2)),
    "barracks": (barracks, None, (2, 2)),
    "light_factory": (light_factory, None, (2, 2)),
    "heavy_factory": (heavy_factory, None, (3, 2)),
    "radar": (radar, None, (2, 2)),
    "repair_pad": (repair_pad, None, (3, 3)),
    "cannon_turret": (cannon_turret_body, cannon_turret_turret, (1, 1)),
    "rocket_turret": (rocket_turret_body, rocket_turret_turret, (1, 1)),
    "research_center": (research_center, None, (2, 2)),
    "spaceport": (spaceport, None, (3, 3)),
    "palace": (palace, None, (3, 3)),
}


# Projectiles, pointing east ------------------------------------------------------

def rocket():
    tube((-0.12, 0, 0.1), (0.09, 0, 0.1), 0.030, "steel", sides=12)
    tube((0.09, 0, 0.1), (0.17, 0, 0.1), 0.030, "warhead", 0.004, sides=12)
    for k in range(4):
        a = math.radians(k * 90 + 45)
        box(-0.10, 0.045 * math.cos(a), 0.1 + 0.045 * math.sin(a) - 0.02, 0.07, 0.05, 0.012, "dark", 0, rot=(k * 90 + 45, 0, 0))
    tube((-0.13, 0, 0.1), (-0.20, 0, 0.1), 0.024, "furnace", 0.003, sides=10)


def shell():
    tube((-0.09, 0, 0.1), (0.03, 0, 0.1), 0.034, "furnace", sides=12)
    tube((0.03, 0, 0.1), (0.12, 0, 0.1), 0.034, "lamp", 0.006, sides=12)


def heavy_shell():
    tube((-0.12, 0, 0.1), (0.04, 0, 0.1), 0.062, "black", sides=16)
    tube((0.04, 0, 0.1), (0.16, 0, 0.1), 0.062, "rust", 0.010, sides=16)
    tube((-0.08, 0, 0.1), (-0.04, 0, 0.1), 0.068, "furnace", sides=16)


def hammerfall_missile():
    tube((-0.42, 0, 0.2), (0.36, 0, 0.2), 0.125, "hull", sides=24)
    tube((0.36, 0, 0.2), (0.66, 0, 0.2), 0.125, "warhead", 0.012, sides=24)
    for x in (-0.30, 0.22):
        tube((x, 0, 0.2), (x + 0.08, 0, 0.2), 0.133, "hazard", sides=24)
    for k in range(4):
        a = math.radians(k * 90 + 45)
        prism([(-0.52, 0.10), (-0.56, 0.32), (-0.42, 0.32), (-0.20, 0.10)], -0.012, 0.012, "dark", 0.004, axis="y",
              loc=(0, 0, 0.2), rot=(k * 90 + 45, 0, 0))
    tube((-0.42, 0, 0.2), (-0.50, 0, 0.2), 0.09, "black", 0.12, sides=20)
    tube((-0.50, 0, 0.2), (-0.72, 0, 0.2), 0.08, "furnace", 0.01, sides=16)


def slab_stack():
    """Build-menu picture for the foundation slab."""
    for x in (-0.36, 0.36):
        for y in (-0.36, 0.36):
            box(x, y, 0, 0.66, 0.66, 0.09, "concrete", 0.03, rot=(0, 0, 4 * x * y))
    box(0.05, 0.02, 0.10, 0.66, 0.66, 0.09, "concrete", 0.03, rot=(0, 0, 14))

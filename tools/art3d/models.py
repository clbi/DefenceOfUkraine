"""Original Sandbreaker models, built from the shapes in kit.py. Units face +x."""
import math

from kit import ball, box, lathe, pipe, prism, tube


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
    prism([(0.425, 0.475), (0.52, 0.315), (0.535, 0.33), (0.44, 0.495)], -0.16, 0.16, "cyan", 0, axis="y")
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
    prism([(0.385, 0.405), (0.465, 0.295), (0.48, 0.31), (0.40, 0.425)], -0.18, 0.18, "cyan", 0, axis="y")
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


def soldier(kind="trooper", step=0.0):
    """Heavily armored desert infantry. step is the leg swing from -1 to 1."""
    k = 0.92
    for s in (-1, 1):
        swing = s * step * 0.10
        hip, knee = (0, s * 0.055 * k, 0.25), (swing * 0.6 + 0.03, s * 0.065, 0.14)
        foot = (swing, s * 0.07, 0.03)
        tube(hip, knee, 0.042, "cloth", sides=10)
        tube(knee, foot, 0.040, "dark", 0.048, sides=10)
        box(foot[0] + 0.02, foot[1], 0, 0.12, 0.07, 0.045, "black", 0.01)
        ball(*knee, 0.045, "steel", sides=10)
    box(0, 0, 0.23, 0.13, 0.17, 0.07, "dark", 0.015)
    box(0.005, 0, 0.29, 0.16, 0.22, 0.15, "team", 0.03, top=(0.9, 1.1))
    box(0.075, 0, 0.33, 0.03, 0.10, 0.07, "dark", 0.01)
    box(-0.11, 0, 0.29, 0.08, 0.17, 0.16, "dark", 0.015)
    for s in (-1, 1):
        ball(0, s * 0.145, 0.425, 0.066, "team", 0.85, sides=16)
    ball(0.01, 0, 0.49, 0.068, "hull", sides=18)
    box(0.05, 0, 0.475, 0.045, 0.085, 0.030, "cyan", 0.008)
    if kind == "trooper":
        tube((0, 0.14, 0.41), (0.13, 0.06, 0.33), 0.032, "cloth", sides=10)
        tube((0, -0.14, 0.41), (0.05, -0.10, 0.31), 0.032, "cloth", sides=10)
        box(0.12, -0.05, 0.29, 0.26, 0.045, 0.065, "black", 0.008)
        tube((0.24, -0.05, 0.325), (0.37, -0.05, 0.325), 0.014, "steel", sides=8)
    else:
        tube((0, -0.14, 0.41), (0.09, -0.15, 0.40), 0.032, "cloth", sides=10)
        tube((0, 0.14, 0.41), (0.13, 0.0, 0.40), 0.032, "cloth", sides=10)
        tube((-0.24, -0.14, 0.50), (0.27, -0.14, 0.50), 0.052, "dark", sides=14)
        tube((-0.27, -0.14, 0.50), (-0.20, -0.14, 0.50), 0.064, "black", sides=14)
        tube((0.02, -0.14, 0.50), (0.10, -0.14, 0.50), 0.056, "hazard", sides=14)
        tube((0.26, -0.14, 0.50), (0.35, -0.14, 0.50), 0.045, "warhead", 0.006, sides=12)


# Buildings: the origin is the center of the footprint ---------------------------

def _pad(w, h):
    box(0, 0, 0, w - 0.08, h - 0.08, 0.05, "concrete", 0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(sx * (w / 2 - 0.13), sy * (h / 2 - 0.13), 0.045, 0.14, 0.14, 0.03, "hazard", 0.008)


def _windows(x0, x1, y, z, n, mat="lamp"):
    for i in range(n):
        box(x0 + (x1 - x0) * i / max(1, n - 1), y, z, 0.05, 0.015, 0.045, mat, 0)


def _buttress(x, y, h, mat="dark", d=0.12):
    box(x, y, 0.04, 0.10, d, h, mat, 0.015, top=(0.75, 0.6))


def power_plant():
    _pad(2, 2)
    # Reactor hall in front, two flared cooling stacks behind
    box(0, -0.42, 0.04, 1.62, 0.78, 0.42, "plate", 0.03, top=(0.94, 0.86))
    box(-0.42, -0.42, 0.45, 0.58, 0.50, 0.04, "team", 0.012)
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
    prism([(-1.38, -0.05), (-0.12, -0.05), (-0.12, 0.86), (-1.38, 0.86)], 0.04, 0.70, "plate", 0.03, top=1.0)
    prism([(-1.34, 0.0), (-0.16, 0.0), (-0.16, 0.80), (-1.34, 0.80)], 0.69, 0.74, "dark", 0.01)
    box(-0.98, 0.44, 0.73, 0.52, 0.52, 0.10, "team", 0.02, top=(0.9, 0.9))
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
    box(-0.98, -0.55, 0.04, 0.72, 0.62, 0.34, "tan", 0.03, top=(0.9, 0.85))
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


def crystal_cluster(seed):
    """Tall, broken Solite growth."""
    import random
    from kit import material
    rnd = random.Random(seed)
    solid = material("solite", "#7a35d0", metallic=0.35, rough=0.22, wear=0.0, dirt=0.6)
    nodes, link = solid.node_tree.nodes, solid.node_tree.links.new
    lit = nodes["Lit"]
    # Dark at the root, pale at the tip
    geo, split, fade = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeValToRGB")
    link(geo.outputs["Position"], split.inputs[0])
    link(split.outputs[2], fade.inputs[0])
    stops = fade.color_ramp.elements
    stops[0].position, stops[0].color = 0.0, (0.05, 0.01, 0.13, 1)
    stops[1].position, stops[1].color = 0.75, (0.90, 0.62, 1.0, 1)
    stops.new(0.32).color = (0.34, 0.07, 0.80, 1)
    link(fade.outputs[0], lit.inputs["Base Color"])
    link(fade.outputs[0], lit.inputs["Emission Color"])
    lit.inputs["Emission Strength"].default_value = 0.12
    for i in range(rnd.randint(5, 7)):
        a, d = rnd.uniform(0, 6.28), rnd.uniform(0, 0.26) * (0.4 if i < 2 else 1)
        x, y = d * math.cos(a), d * math.sin(a)
        h = rnd.uniform(0.42, 0.72) if i < 2 else rnd.uniform(0.14, 0.40)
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
    prism([(-0.84, -0.48), (0.40, -0.48), (0.40, 0.80), (-0.84, 0.80)], 0.04, 0.50, "tan", 0.03, top=0.90)
    box(-0.21, 0.16, 0.49, 0.98, 1.02, 0.06, "dark", 0.02)
    for y in (-0.10, 0.42):
        box(-0.36, y, 0.545, 0.58, 0.36, 0.035, "team", 0.012)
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
    from kit import material
    pearl = material("pearl", "#c9c4b4", metallic=0.25, rough=0.3, wear=0.3, dirt=0.7)
    brass = material("brass", "#c08a34", metallic=0.85, rough=0.3)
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
    from kit import material
    pearl, brass = material("pearl", "#c9c4b4"), material("brass", "#c08a34")
    lathe(-0.04, 0, [(0.17, 0), (0.17, 0.05), (0.13, 0.13), (0.06, 0.17)], pearl, 28, z=0.29)
    lathe(-0.04, 0, [(0.075, 0), (0.05, 0.02)], "team", 20, z=0.45)
    tube((0.05, 0, 0.38), (0.34, 0, 0.40), 0.035, "dark")
    for x, r in ((0.16, 0.10), (0.25, 0.14), (0.35, 0.19)):  # Resonator dishes
        o = lathe(0, 0, [(r * 0.5, 0), (r, 0.035), (r, 0.05), (r * 0.8, 0.045), (r * 0.4, 0.02)], brass, 28)
        o.location, o.rotation_euler = (x, 0, 0.40), (0, math.radians(90), 0)
    ball(0.40, 0, 0.40, 0.05, "cyan", sides=14)


def turncoat_body():
    """Sirocco: low, hooded, covered in cloth and tanks."""
    from kit import material
    drape = material("drape", "#4d5a48", metallic=0.0, rough=0.95, wear=0.1)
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

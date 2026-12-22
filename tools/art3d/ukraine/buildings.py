"""Bases of both armies: ordinary Ukrainian and Russian buildings pressed into service. One unit is one map tile.

The origin is the center of the footprint and south (-y) is toward the viewer.
"""
import math
import random

import kit
from parts import block, line, look, loft, marking, metres, mirror, plan, rod, side, turned

S = 0.008  # How much edges are rounded


def pad(w, h):
    """Worn concrete with an uneven edge that melts into the ground."""
    rnd = random.Random(int(w * 10 + h))
    a, b, n = w / 2 - 0.04, h / 2 - 0.04, 56
    points = []
    for i in range(n):
        t = math.tau * i / n
        c, s = math.cos(t), math.sin(t)
        k = 1 - rnd.uniform(0, 0.04)
        points.append((math.copysign(abs(c) ** 0.45, c) * a * k, math.copysign(abs(s) ** 0.45, s) * b * k))
    slab = kit.prism(points, -0.02, 0.03, kit.material(f"yard_{w}x{h}", "#66625b", metallic=0.0, rough=0.95, wear=0.2, panels=2, rust=0.10, dust=0.0,
                                                       fade=(w / 2 - 0.06, h / 2 - 0.06, 0.62, 4.0)), 0.01)
    slab.visible_shadow = False


def b(x, y, z, sx, sy, sz, mat, soft=S, **shape):
    return block(x, y, z, sx, sy, sz, mat, soft, **shape)


def sandbags(points, height=0.11, r=0.034):
    """A wall of sandbags along a line."""
    rows = max(1, round(height / (r * 1.25)))
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        length = math.hypot(x1 - x0, y1 - y0)
        n = max(1, round(length / 0.085))
        turn = math.degrees(math.atan2(y1 - y0, x1 - x0))
        for k in range(rows):
            for i in range(n):
                t = min(1, (i + (0.5 if k % 2 else 0.15)) / n)
                b(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, 0.03 + k * r * 1.15, 0.082, 0.050, r * 1.25, "sandbag", 0.014, rot=(0, 0, turn))


def hesco(x0, y0, x1, y1, height=0.17):
    """Wire baskets filled with earth."""
    length = math.hypot(x1 - x0, y1 - y0)
    n = max(1, round(length / 0.15))
    turn = math.degrees(math.atan2(y1 - y0, x1 - x0))
    for i in range(n):
        t = (i + 0.5) / n
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        b(x, y, 0.02, length / n * 0.95, 0.14, height, "basket", 0.012, rot=(0, 0, turn))
        b(x, y, 0.02 + height - 0.008, length / n * 0.80, 0.11, 0.018, "earth", 0.006, rot=(0, 0, turn))


def windows(x0, x1, y, z, n, size=(0.06, 0.07), lit=(), mat="glass"):
    """A row of windows in a wall that faces south."""
    for i in range(n):
        x = x0 + (x1 - x0) * i / max(1, n - 1)
        b(x, y - 0.004, z - 0.006, size[0] + 0.022, 0.012, size[1] + 0.02, "plaster", 0)
        b(x, y - 0.010, z, size[0], 0.012, size[1], "lamp" if i in lit else mat, 0)


def gable(x, y, z, sx, sy, rise, mat, along_x=True, over=0.03):
    """A pitched roof with seams."""
    if not along_x:
        with kit.group((x, y, 0), (0, 0, 90)):
            gable(0, 0, z, sy, sx, rise, mat, True, over)
        return
    half = sy / 2 + over
    slope = math.degrees(math.atan2(rise, half))
    wide = math.hypot(rise, half)
    side([(-sx / 2, 0), (sx / 2, 0), (sx / 2, 0.001), (-sx / 2, 0.001)], 0, 0.001, mat, 0)
    loft([[(x + e, y - sy / 2, z), (x + e, y + sy / 2, z), (x + e, y, z + rise * 0.96)] for e in (-sx / 2, sx / 2)], "plaster", 0)
    for s in (-1, 1):
        b(x, y + s * half / 2, z + rise / 2 - 0.004, sx + 2 * over, wide, 0.022, mat, 0.004, rot=(-s * slope, 0, 0))
        n = int(sx / 0.11)
        for i in range(n):
            b(x - sx / 2 + (i + 0.5) * sx / n, y + s * half / 2, z + rise / 2 + 0.012, 0.010, wide, 0.012, mat, 0, rot=(-s * slope, 0, 0))
    rod((x - sx / 2 - over, y, z + rise + 0.012), (x + sx / 2 + over, y, z + rise + 0.012), 0.014, mat, sides=8)


def roof_mark(x, y, z, sx, sy, rise, share=0.5):
    """The player color on the south side of a pitched roof."""
    half = sy / 2 + 0.03
    slope = math.degrees(math.atan2(rise, half))
    marking(x, y - half / 2, z + rise / 2 + 0.014, sx, math.hypot(rise, half) * share, 0, 0.014, rot=(slope, 0, 0))


def flag(x, y, height=0.75, size=0.24):
    rod((x, y, 0.02), (x, y, height), 0.010, "steel", 0.006, 8)
    points = [(x + size * i / 6, y + 0.018 * math.sin(i * 1.3), 0) for i in range(7)]
    for (x0, y0, _), (x1, y1, _) in zip(points, points[1:]):
        marking((x0 + x1) / 2, (y0 + y1) / 2, height - size * 0.62, math.hypot(x1 - x0, y1 - y0) * 1.03, 0.007, 0, size * 0.60,
                rot=(0, 0, math.degrees(math.atan2(y1 - y0, x1 - x0))))


def container(x, y, z, mat, turn=0, length=0.62, wide=0.25, tall=0.26):
    with kit.group((x, y, z), (0, 0, turn)):
        b(0, 0, 0, length, wide, tall, mat, 0.006)
        n = int(length / 0.045)
        for i in range(n):
            for s in (-1, 1):
                b(-length / 2 + (i + 0.5) * length / n, s * wide / 2, 0.02, 0.020, 0.008, tall - 0.04, mat, 0)
            b(-length / 2 + (i + 0.5) * length / n, 0, tall - 0.002, 0.020, wide - 0.03, 0.008, mat, 0)


def tent(x, y, sx, sy, height, turn=0):
    with kit.group((x, y, 0.02), (0, 0, turn)):
        side([(-sx / 2, 0), (-sx / 2, 0.001), (sx / 2, 0.001), (sx / 2, 0)], 0, 0.001, "canvas", 0)
        n = 7
        rings = []
        for i in range(n):
            e = -sx / 2 + sx * i / (n - 1)
            sag = 0.012 * (i % 2)
            rings.append([(e, -sy / 2, 0), (e, -sy / 2 + 0.01, height * 0.45 - sag), (e, 0, height - sag), (e, sy / 2 - 0.01, height * 0.45 - sag), (e, sy / 2, 0)])
        loft(rings, "canvas", 0.008)
        b(-sx / 2 - 0.002, 0, 0, 0.01, sy * 0.35, height * 0.55, "black", 0)


def mast(x, y, height, lattice=True):
    if lattice:
        for s, t in ((-1, -1), (1, -1), (0, 1)):
            rod((x + s * 0.035, y + t * 0.03, 0.02), (x + s * 0.010, y + t * 0.008, height), 0.007, "steel", 0.005, 6)
        n = int(height / 0.10)
        for i in range(n):
            w = 0.035 - 0.025 * i / n
            z = 0.05 + i * height / n
            rod((x - w, y - w, z), (x + w, y - w, z + height / n), 0.004, "steel", sides=5)
            rod((x + w, y - w, z), (x, y + w, z + height / n), 0.004, "steel", sides=5)
    else:
        rod((x, y, 0.02), (x, y, height), 0.012, "steel", 0.007, 8)
    for i, z in enumerate((height * 0.78, height * 0.9)):
        rod((x - 0.09, y, z), (x + 0.09, y, z), 0.005, "steel", sides=5)
        for k in (-1, 0, 1):
            rod((x + k * 0.08, y, z - 0.035), (x + k * 0.08, y, z + 0.035), 0.004, "steel", sides=5)
    kit.ball(x, y, height + 0.01, 0.014, look("red_lamp"), sides=8)


def barrels(x, y, n, mats=("ru_green", "gunmetal", "tin")):
    for i in range(n):
        turned(x + (i % 3) * 0.062, y + (i // 3) * 0.062, 0.03, [(0.027, 0), (0.028, 0.03), (0.026, 0.035), (0.028, 0.045), (0.027, 0.08)], mats[i % len(mats)], 14)


def crates(x, y, seed, count=4):
    rnd = random.Random(seed)
    for i in range(count):
        b(x + (i % 2) * 0.13, y + (i // 2 % 2) * 0.09, 0.03 + (i // 4) * 0.06, 0.12, 0.075, 0.058, "crate", 0.005, rot=(0, 0, rnd.uniform(-8, 8)))


def dish(x, y, z, r, turn, tilt=40):
    turned(x, y, z, [(0.02, 0), (r * 0.7, r * 0.16), (r, r * 0.38), (r * 0.95, r * 0.38), (r * 0.6, r * 0.18), (0.01, r * 0.06)], "plaster", 28, rot=(tilt, 0, turn))


def vent(x, y, z, size=0.11):
    b(x, y, z, size, size, 0.055, "steel", 0.006)
    turned(x, y, z + 0.055, [(size * 0.38, 0), (size * 0.38, 0.006)], "grille", 16)


# Buildings ---------------------------------------------------------------------------

def command_post():
    # Two-storey headquarters with a bunker entrance, inside a ring of earth baskets
    b(-0.25, 0.42, 0.02, 1.55, 0.72, 0.50, "panel", 0.012)
    b(-0.25, 0.42, 0.52, 1.60, 0.77, 0.035, "roofing", 0.006)
    for y in (0.06, 0.785):
        b(-0.25, y, 0.53, 1.60, 0.025, 0.06, "panel", 0.004)
    windows(-0.93, 0.43, 0.06, 0.36, 9, (0.075, 0.085), (1, 4, 5))
    windows(-0.93, 0.43, 0.06, 0.14, 9, (0.075, 0.085), (7,))
    sandbags([(-0.98, 0.0), (-0.52, 0.0)], 0.12)
    sandbags([(0.02, 0.0), (0.50, 0.0)], 0.12)
    b(-0.25, -0.02, 0.02, 0.30, 0.20, 0.19, "concrete_old", 0.015)
    b(-0.25, -0.125, 0.03, 0.15, 0.02, 0.13, "black", 0)
    marking(-0.70, 0.45, 0.55, 0.50, 0.42, 0.004, 0.012)
    b(-0.08, 0.48, 0.55, 0.26, 0.24, 0.12, "panel_pale", 0.008)
    dish(-0.08, 0.48, 0.70, 0.13, 30)
    dish(0.36, 0.60, 0.60, 0.10, -50)
    for x in (0.22, 0.40):
        vent(x, 0.32, 0.55)
    mast(-1.18, 0.95, 1.35)
    mast(1.18, 1.08, 1.05, False)
    # Command containers under a camouflage net
    container(0.98, 0.45, 0.03, "ua_green", 90)
    container(0.98, -0.22, 0.03, "ru_green", 90)
    net(0.98, 0.12, 0.62, 1.45, 0.40)
    tent(-0.92, -0.66, 0.66, 0.40, 0.27)
    tent(-0.12, -0.70, 0.62, 0.38, 0.26)
    # Tower crane that puts up the other buildings
    b(0.55, -0.80, 0.03, 0.26, 0.26, 0.10, "concrete_old", 0.01)
    for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        rod((0.55 + s * 0.045, -0.80 + t * 0.045, 0.1), (0.55 + s * 0.045, -0.80 + t * 0.045, 1.15), 0.009, "combine_yellow", sides=6)
    for i in range(9):
        z = 0.12 + i * 0.115
        for s in (-1, 1):
            rod((0.505, -0.80 + s * 0.045, z), (0.595, -0.80 + s * 0.045, z + 0.11), 0.006, "combine_yellow", sides=5)
    b(0.55, -0.80, 1.13, 0.13, 0.13, 0.12, "combine_yellow", 0.008)
    with kit.group((0.55, -0.80, 1.27), (0, 0, 158)):
        for y, z in ((-0.03, 0), (0.03, 0), (0, 0.055)):
            rod((-0.35, y, z), (1.15, y, z), 0.008, "combine_yellow", sides=6)
        for i in range(15):
            rod((-0.35 + i * 0.1, -0.03, 0), (-0.30 + i * 0.1, 0, 0.055), 0.005, "combine_yellow", sides=5)
            rod((-0.30 + i * 0.1, 0, 0.055), (-0.25 + i * 0.1, 0.03, 0), 0.005, "combine_yellow", sides=5)
        b(-0.33, 0, -0.06, 0.13, 0.12, 0.10, "concrete_old", 0.006)
        rod((0.82, 0, 0), (0.82, 0, -0.55), 0.004, "black", sides=5)
    for line_ in ((-1.38, -1.30, -0.35, -1.30), (0.10, -1.30, 1.38, -1.30), (-1.40, -1.18, -1.40, 1.25), (1.40, -1.18, 1.40, 1.25), (-1.30, 1.34, 1.30, 1.34)):
        hesco(*line_)
    crates(0.86, -0.92, 3, 6)
    barrels(-0.45, -1.08, 5)
    flag(-0.40, -1.20, 0.80)
    flag(0.14, -1.20, 0.80)


def net(x, y, sx, sy, height):
    """Camouflage net on poles, with holes and sagging edges."""
    rnd = random.Random(int(x * 100 + y * 10))
    n, m = max(4, int(sx / 0.075)), max(4, int(sy / 0.075))

    def z(u, v):
        edge = max(abs(u), abs(v)) ** 3
        return height * (1 - 0.50 * edge) + 0.018 * math.sin(u * 9 + v * 4) * math.cos(v * 8)
    for i in range(n):
        for j in range(m):
            if rnd.random() < 0.13:
                continue
            u, v = (i + 0.5) / n * 2 - 1, (j + 0.5) / m * 2 - 1
            b(x + u * sx / 2, y + v * sy / 2, z(u, v), sx / n * 1.12, sy / m * 1.12, 0.005, rnd.choice(("net_a", "net_b", "net_a", "net_c")), 0,
              rot=(rnd.uniform(-16, 16), rnd.uniform(-16, 16), rnd.uniform(-20, 20)))
    for u in (-0.9, 0.9):
        for v in (-0.9, 0.0, 0.9):
            rod((x + u * sx / 2, y + v * sy / 2, 0.02), (x + u * sx / 2, y + v * sy / 2, z(u, v)), 0.008, "wood", sides=6)


def generator_station():
    # Three diesel generators in containers, a transformer yard and a fuel tank
    for i, mat in enumerate(("ua_green", "panel_pale", "ua_green")):
        x = -0.62 + i * 0.44
        container(x, 0.32, 0.03, mat, 90, 0.92, 0.33, 0.34)
        b(x, 0.58, 0.37, 0.24, 0.26, 0.05, "steel", 0.006)
        turned(x, 0.58, 0.42, [(0.095, 0), (0.095, 0.012)], "grille", 20)
        for s in (-1, 1):
            rod((x + s * 0.07, 0.12, 0.36), (x + s * 0.07, 0.12, 0.62), 0.026, "gunmetal", sides=12)
            rod((x + s * 0.07, 0.12, 0.62), (x + s * 0.07, 0.16, 0.66), 0.026, "burnt", sides=12)
        marking(x, 0.30, 0.373, 0.24, 0.22, 0, 0.012)
        for k in range(5):
            b(x, -0.148, 0.09 + k * 0.045, 0.22, 0.012, 0.018, "grille", 0)
        b(x + 0.11, -0.150, 0.32, 0.025, 0.012, 0.02, "lamp", 0)
    rod((0.72, 0.02, 0.20), (0.72, 0.74, 0.20), 0.150, "plaster", sides=26)  # Fuel tank
    for y in (0.02, 0.74):
        kit.ball(0.72, y, 0.20, 0.148, look("plaster"), sides=22)
    for y in (0.16, 0.60):
        b(0.72, y, 0.02, 0.26, 0.05, 0.12, "concrete_old", 0.005)
        rod((0.72, y - 0.015, 0.20), (0.72, y + 0.015, 0.20), 0.156, "team", sides=26)
    # Transformers with cooling fins and insulators
    for x in (-0.58, -0.12):
        b(x, -0.52, 0.03, 0.26, 0.22, 0.23, "steel", 0.008)
        for i in range(6):
            for s in (-1, 1):
                b(x - 0.11 + i * 0.044, -0.52 + s * 0.135, 0.05, 0.018, 0.055, 0.17, "steel", 0)
        for k in (-1, 0, 1):
            turned(x + k * 0.075, -0.52, 0.26, [(0.018, 0), (0.026, 0.015), (0.016, 0.03), (0.024, 0.045), (0.014, 0.06), (0.020, 0.075), (0.008, 0.10)],
                   "insulator", 12)
    for x in (-0.80, 0.14):  # Line gantry
        rod((x, -0.52, 0.02), (x, -0.52, 0.72), 0.018, "concrete_old", 0.012, 8)
    rod((-0.80, -0.52, 0.68), (0.14, -0.52, 0.68), 0.012, "steel", sides=6)
    for x in (-0.655, -0.58, -0.505, -0.195, -0.12, -0.045):
        rod((x, -0.52, 0.36), (x, -0.52, 0.67), 0.004, "black", sides=4)
    b(0.58, -0.50, 0.03, 0.52, 0.34, 0.30, "brick", 0.008)  # Control hut
    b(0.58, -0.50, 0.33, 0.58, 0.40, 0.03, "roofing", 0.005)
    windows(0.44, 0.60, -0.67, 0.14, 2, (0.08, 0.08), (0,))
    b(0.75, -0.675, 0.04, 0.09, 0.012, 0.17, "rail", 0)
    sandbags([(-0.86, -0.80), (0.25, -0.80)], 0.10)
    barrels(0.36, -0.80, 5)


def _tower(x, y, r, height, mat="concrete_old", mark=False):
    turned(x, y, 0.02, [(r, 0), (r, height)], mat, 36)
    for k in range(1, int(height / 0.13)):
        turned(x, y, 0.02 + k * 0.13, [(r * 1.004, 0), (r * 1.004, 0.006)], "panel", 36)
    if mark:
        turned(x, y, height * 0.72, [(r * 1.015, 0), (r * 1.015, 0.10)], "team", 36)


def grain_elevator():
    # Two rows of concrete silos with a gallery on top and a tall machine house, as beside every Ukrainian railway
    for i in range(5):
        for j in range(2):
            _tower(-0.98 + i * 0.32, 0.32 + j * 0.31, 0.165, 0.92, mark=j == 0 and i in (0, 1, 2, 3, 4))
    b(-0.34, 0.47, 0.94, 1.66, 0.30, 0.17, "panel_pale", 0.008)
    b(-0.34, 0.47, 1.11, 1.70, 0.34, 0.022, "tin", 0.004)
    windows(-1.08, 0.42, 0.32, 1.00, 12, (0.05, 0.055))
    b(0.74, 0.44, 0.02, 0.46, 0.56, 1.32, "panel", 0.01)
    b(0.74, 0.44, 1.34, 0.50, 0.60, 0.03, "roofing", 0.004)
    marking(0.74, 0.44, 1.372, 0.32, 0.40, 0, 0.012)
    b(0.80, 0.52, 1.37, 0.20, 0.22, 0.13, "panel_pale", 0.006)
    for z in (0.30, 0.55, 0.80, 1.05):
        windows(0.62, 0.86, 0.16, z, 3, (0.055, 0.085), (1,) if z == 0.55 else ())
    line([(0.98, 0.10, 0.10), (0.98, 0.10, 1.40)], 0.008, "steel")
    # Conveyor from the unloading shed up to the machine house
    with metres(1, (1.22, -0.28, 0.24), (0, 0, 0)):
        for s in (-1, 1):
            rod((s * 0.05, -0.12, 0.0), (s * 0.05 - 0.30, 0.55, 0.62), 0.012, "steel", sides=6)
        rod((0, -0.12, 0.03), (-0.30, 0.55, 0.65), 0.055, "tin", sides=10)
    # Drive-through shed where harvesters unload
    for x in (0.10, 1.30):
        for y in (-0.28, -0.80):
            b(x, y, 0.02, 0.06, 0.06, 0.44, "steel", 0.006)
    gable(0.70, -0.54, 0.45, 1.30, 0.62, 0.12, "tin")
    roof_mark(0.70, -0.54, 0.45, 0.62, 0.62, 0.12, 0.72)
    b(0.70, -0.54, 0.028, 1.1, 0.36, 0.012, "grille", 0)
    b(0.70, -0.54, 0.034, 0.7, 0.26, 0.020, "grain", 0.008)
    b(-0.82, -0.52, 0.02, 0.84, 0.44, 0.34, "brick", 0.008)  # Weigh house
    gable(-0.82, -0.52, 0.36, 0.84, 0.44, 0.13, "slate")
    windows(-1.12, -0.52, -0.74, 0.17, 5, (0.07, 0.09), (0, 3))
    turned(-0.18, -0.55, 0.02, [(0.16, 0), (0.09, 0.075), (0.01, 0.12)], "grain", 24)
    flag(-0.28, -0.84, 0.62, 0.20)


def grain_silo():
    # Corrugated steel bins with cone roofs
    for x, y, r, h in ((-0.48, 0.44, 0.40, 0.62), (0.46, 0.46, 0.38, 0.62), (-0.44, -0.46, 0.36, 0.52), (0.42, -0.42, 0.33, 0.46)):
        turned(x, y, 0.02, [(r * 1.04, 0), (r * 1.04, 0.05)], "concrete_old", 40)
        rings = int(h / 0.028)
        turned(x, y, 0.06, [(r + 0.006 * (k % 2), k * h / rings) for k in range(rings + 1)], "galvanized", 44)
        for k in range(20):
            a = math.tau * k / 20
            rod((x + r * 1.012 * math.cos(a), y + r * 1.012 * math.sin(a), 0.06), (x + r * 1.012 * math.cos(a), y + r * 1.012 * math.sin(a), 0.06 + h),
                0.006, "galvanized", sides=5)
        turned(x, y, 0.06 + h, [(r * 1.04, 0), (r * 0.16, r * 0.42), (r * 0.16, r * 0.42 + 0.03), (0.02, r * 0.42 + 0.05)], "galvanized", 40)
        for k in range(20):
            a = math.tau * k / 20
            rod((x + r * 1.03 * math.cos(a), y + r * 1.03 * math.sin(a), 0.066 + h), (x + r * 0.16 * math.cos(a), y + r * 0.16 * math.sin(a), 0.066 + h + r * 0.42),
                0.005, "galvanized", sides=4)
        turned(x, y, 0.06 + h * 0.70, [(r * 1.02, 0), (r * 1.02, 0.085)], "team", 44)
        b(x + 0.02, y - r - 0.008, 0.07, 0.07, 0.02, 0.12, "steel", 0.003)
    # Elevator leg between the bins with pipes to each roof
    for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        rod((s * 0.035, t * 0.035, 0.02), (s * 0.035, t * 0.035, 1.10), 0.007, "steel", sides=6)
    b(0, 0, 0.02, 0.055, 0.055, 1.10, "galvanized", 0.004)
    b(0, 0, 1.10, 0.13, 0.11, 0.09, "combine_red", 0.008)
    for x, y, z in ((-0.48, 0.44, 0.86), (0.46, 0.46, 0.85), (-0.44, -0.46, 0.75), (0.42, -0.42, 0.68)):
        rod((0, 0, 1.12), (x, y, z), 0.018, "galvanized", sides=8)
    turned(0.02, -0.80, 0.02, [(0.11, 0), (0.06, 0.05), (0.01, 0.08)], "grain", 20)


def barracks():
    # Two-storey brick block with a tin roof, a drill yard and tents
    b(0, 0.42, 0.02, 1.72, 0.62, 0.46, "brick", 0.008)
    b(0, 0.42, 0.02, 1.75, 0.65, 0.06, "concrete_old", 0.004)
    gable(0, 0.42, 0.48, 1.72, 0.62, 0.20, "tin")
    roof_mark(0, 0.42, 0.48, 0.60, 0.62, 0.20, 0.70)
    for z in (0.12, 0.32):
        windows(-0.76, -0.16, 0.11, z, 5, (0.065, 0.09), (1, 3) if z > 0.2 else (4,))
        windows(0.16, 0.76, 0.11, z, 5, (0.065, 0.09), (2,) if z > 0.2 else ())
    b(0, 0.06, 0.02, 0.24, 0.14, 0.24, "plaster", 0.006)
    b(0, 0.06, 0.26, 0.28, 0.18, 0.02, "tin", 0.004)
    b(0, -0.012, 0.03, 0.11, 0.012, 0.17, "wood", 0)
    for x in (-0.55, 0.42):
        b(x, 0.50, 0.60, 0.09, 0.09, 0.18, "brick", 0.004)
    tent(-0.50, -0.42, 0.68, 0.36, 0.25)
    tent(0.44, -0.42, 0.68, 0.36, 0.25)
    sandbags([(-0.88, -0.78), (-0.20, -0.78)], 0.12)
    sandbags([(0.20, -0.78), (0.88, -0.78)], 0.12)
    crates(-0.06, -0.50, 5, 5)
    flag(-0.12, -0.80, 0.78)
    barrels(0.72, -0.12, 4)


def motor_pool():
    # Garage with three gates, a fuel pump and stacks of tyres
    b(0, 0.36, 0.02, 1.74, 0.80, 0.42, "panel_pale", 0.008)
    b(0, 0.36, 0.44, 1.80, 0.86, 0.035, "roofing", 0.005)
    b(0, -0.055, 0.40, 1.80, 0.03, 0.085, "team", 0)
    marking(-0.50, 0.42, 0.476, 0.42, 0.46, 0, 0.012)
    for i in range(3):
        x = -0.56 + i * 0.56
        b(x, -0.045, 0.03, 0.42, 0.03, 0.32, "black", 0)
        if i != 1:
            b(x, -0.062, 0.03 if i else 0.20, 0.42, 0.012, 0.32 if i else 0.15, "rail", 0)
            for k in range(6 if i else 3):
                b(x, -0.070, (0.05 if i else 0.21) + k * 0.052, 0.41, 0.008, 0.006, "gunmetal", 0)
    for x in (0.12, 0.40, 0.68):
        vent(x, 0.55, 0.475, 0.12)
    b(0.42, 0.22, 0.475, 0.62, 0.16, 0.04, "glass", 0.004)
    # An army lorry with its hood toward the yard
    with metres(6.4 / 0.92, (0.0, -0.36, 0.03), (0, 0, -90)):
        import wheeled
        wheeled.truck_frame(6.2, (-2.0, -0.8, 2.0), "ru_green", 0.0, 1.95, 0.56, 0.38, 0.72)
        wheeled.cab(3.1, 0.9, 2.25, 0.92, 2.3, "ru_green", nose=1.2, slope=0.12)
        block(-1.4, 0, 1.0, 3.5, 2.25, 0.5, "ru_green", 0.05)
        block(-1.4, 0, 1.5, 3.5, 2.2, 1.0, "canvas", 0.22)
    for x, y, n in ((-0.80, -0.32, 3), (-0.62, -0.38, 2), (-0.78, -0.50, 2)):
        for k in range(n):
            turned(x, y, 0.03 + k * 0.045, [(0.045, 0), (0.078, 0.006), (0.082, 0.02), (0.078, 0.036), (0.045, 0.042)], "rubber", 20)
    for x in (0.56, 0.72):  # Pumps under a small roof
        b(x, -0.52, 0.03, 0.07, 0.05, 0.16, "combine_red", 0.006)
        b(x, -0.547, 0.13, 0.045, 0.006, 0.035, "plaster", 0)
    for x in (0.44, 0.84):
        rod((x, -0.52, 0.02), (x, -0.52, 0.40), 0.012, "steel", sides=8)
    b(0.64, -0.52, 0.40, 0.52, 0.34, 0.035, "team", 0.006)
    barrels(-0.46, -0.76, 6)
    crates(0.36, -0.80, 9, 4)


def tank_plant():
    # Hall with a saw-tooth roof, a tall chimney and a tank under the crane
    b(-0.32, 0.36, 0.02, 2.06, 0.98, 0.46, "brick", 0.008)
    for i in range(6):
        x = -1.35 + 0.172 + i * 0.343
        loft([[(x - 0.171, y, 0.48), (x + 0.171, y, 0.48), (x - 0.165, y, 0.68)] for y in (-0.12, 0.84)], "tin", 0)
        with metres(1, (x - 0.17, 0.36, 0.585)):
            b(-0.004, 0, -0.085, 0.012, 0.90, 0.16, "glass", 0)
        b(x + 0.004, 0.36, 0.585, 0.385, 0.99, 0.012, "team" if i in (1, 4) else "tin", 0, rot=(0, 30.8, 0))
    windows(-1.25, -0.72, -0.13, 0.18, 4, (0.085, 0.17), (1, 2))
    windows(0.10, 0.60, -0.13, 0.18, 4, (0.085, 0.17), (2,))
    b(-0.34, -0.135, 0.03, 0.58, 0.02, 0.38, "black", 0)
    b(-0.34, -0.145, 0.41, 0.64, 0.03, 0.05, "combine_yellow", 0.004)
    for s in (-1, 1):
        b(-0.34 + s * 0.40, -0.155, 0.03, 0.20, 0.02, 0.37, "rail", 0)
    turned(1.10, 0.62, 0.02, [(0.115, 0), (0.105, 0.12), (0.072, 1.45), (0.082, 1.46), (0.082, 1.50), (0.055, 1.50), (0.055, 1.40)], "brick", 28)
    for z in (1.12, 1.30):
        turned(1.10, 0.62, z, [(0.088, 0), (0.086, 0.07)], "team", 28)
    b(1.06, 0.12, 0.02, 0.62, 0.52, 0.34, "panel", 0.008)
    b(1.06, 0.12, 0.36, 0.66, 0.56, 0.03, "roofing", 0.004)
    windows(0.84, 1.28, -0.14, 0.14, 4, (0.075, 0.10), (0, 3))
    for x in (0.92, 1.16):
        vent(x, 0.14, 0.39, 0.13)
    for y in (-0.28, -0.84):  # Rails and gantry crane in front
        b(0, y, 0.03, 2.7, 0.035, 0.02, "rail", 0)
    for y in (-0.28, -0.84):
        for s in (-1, 1):
            rod((0.42 + s * 0.13, y, 0.05), (0.42 + s * 0.03, y, 0.60), 0.018, "combine_yellow", sides=8)
    b(0.42, -0.56, 0.58, 0.12, 0.76, 0.09, "combine_yellow", 0.006)
    b(0.42, -0.50, 0.50, 0.14, 0.14, 0.09, "gunmetal", 0.006)
    rod((0.42, -0.50, 0.50), (0.42, -0.50, 0.40), 0.006, "black", sides=5)
    import armor
    with metres(7.6, (0.42, -0.56, 0.02)):  # New hull waiting for its turret, which hangs in the crane
        armor.t72b3_body_plain()
    with metres(7.6, (-0.80, -0.56, 0.02), (0, 0, 8)):
        armor.t72b3_body_plain()
        armor.t72b3_turret_plain()
    crates(1.08, -0.62, 2, 6)
    barrels(1.08, -0.84, 5)


def radar_station():
    # Two operator cabins, a generator and the tower that carries the turning antenna
    container(-0.58, -0.42, 0.03, "ua_green", 0, 0.70, 0.30, 0.30)
    container(0.42, -0.50, 0.03, "ru_green", 0, 0.70, 0.30, 0.30)
    marking(-0.58, -0.42, 0.336, 0.44, 0.20, 0, 0.012)
    marking(0.42, -0.50, 0.336, 0.44, 0.20, 0, 0.012)
    b(-0.78, -0.575, 0.06, 0.09, 0.012, 0.19, "rail", 0)
    windows(-0.52, -0.38, -0.575, 0.17, 2, (0.07, 0.06), (0,))
    windows(0.34, 0.60, -0.655, 0.17, 2, (0.07, 0.06), (1,))
    b(0, 0.36, 0.02, 0.62, 0.62, 0.16, "concrete_old", 0.015)
    for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        rod((s * 0.22, 0.36 + t * 0.22, 0.16), (s * 0.12, 0.36 + t * 0.12, 0.66), 0.020, "ua_green", sides=8)
        rod((s * 0.22, 0.36 + t * 0.22, 0.18), (-s * 0.12, 0.36 + t * 0.12, 0.64), 0.008, "ua_green", sides=6)
        rod((s * 0.22, 0.36 + t * 0.22, 0.18), (s * 0.12, 0.36 - t * 0.12, 0.64), 0.008, "ua_green", sides=6)
    turned(0, 0.36, 0.64, [(0.20, 0), (0.20, 0.05), (0.13, 0.06), (0.13, 0.10)], "ua_green", 28)
    dish(-0.72, 0.42, 0.24, 0.20, 40, 46)
    rod((-0.72, 0.42, 0.02), (-0.72, 0.42, 0.26), 0.030, "steel", sides=10)
    mast(0.74, 0.70, 1.05)
    line([(-0.30, -0.30, 0.05), (-0.18, 0.0, 0.05), (-0.10, 0.10, 0.18)], 0.012, "black")
    line([(0.30, -0.34, 0.05), (0.16, 0.0, 0.05), (0.10, 0.10, 0.18)], 0.012, "black")
    hesco(-0.88, 0.86, 0.88, 0.86, 0.14)
    sandbags([(-0.88, -0.78), (0.10, -0.78)], 0.12)
    b(0.66, -0.10, 0.03, 0.32, 0.22, 0.20, "ru_green", 0.01)
    rod((0.74, -0.06, 0.22), (0.74, -0.06, 0.34), 0.018, "gunmetal", sides=10)


def radar_antenna():
    """The wide lattice reflector of an air search radar. Turns around the middle of its tower."""
    z = 0.74
    turned(0, 0, z, [(0.10, 0), (0.09, 0.08)], "ua_green", 22)
    b(-0.02, 0, z + 0.06, 0.20, 0.26, 0.15, "ua_green", 0.012)
    n, m = 17, 7

    def at(i, j):
        u, v = i / (n - 1) * 2 - 1, j / (m - 1) * 2 - 1
        return (0.13 + 0.10 * (u * u + 0.6 * v * v) - 0.05 * v, u * 0.72, z + 0.40 + v * 0.26 * (1 - 0.12 * u * u))
    for j in range(m):
        line([at(i, j) for i in range(n)], 0.0075, "ua_green")
    for i in range(n):
        line([at(i, j) for j in range(m)], 0.0065, "ua_green")
    loft([[at(i, j) for i in range(n)] + [(x - 0.004, y, h) for x, y, h in [at(i, j) for i in reversed(range(n))]] for j in range(m)], "net_metal", 0)
    for j in (0, m - 1):
        for i in range(n - 1):
            a, c = at(i, j), at(i + 1, j)
            rod(a, c, 0.016, "team", sides=6)
    for y in (-0.45, -0.15, 0.15, 0.45):
        rod((-0.05, y * 0.4, z + 0.14), (0.14, y, z + 0.38), 0.012, "ua_green", sides=6)
    rod((0.05, 0, z + 0.12), (0.50, 0, z + 0.24), 0.014, "ua_green", sides=8)
    b(0.52, 0, z + 0.21, 0.06, 0.30, 0.09, "plaster", 0.008)


def repair_workshop():
    # Low concrete ramp with tools around it. The middle stays free for the vehicle.
    plan([(-1.0, -0.85), (1.0, -0.85), (1.0, 0.75), (-1.0, 0.75)], 0.02, 0.05, "concrete_old", 0.01)
    for x in (-0.34, 0.34):
        b(x, -0.05, 0.05, 0.22, 1.56, 0.022, "steel", 0.004)
        for i in range(16):
            b(x, -0.78 + i * 0.097, 0.070, 0.20, 0.012, 0.008, "gunmetal", 0)
    b(0, -0.05, 0.048, 0.40, 1.3, 0.008, "black", 0)
    for i in range(14):
        for y in (-0.83, 0.73):
            b(-0.93 + i * 0.143, y, 0.05, 0.072, 0.05, 0.006, "combine_yellow" if i % 2 else "black", 0)
    # Open shed with a workbench behind the ramp
    b(0, 1.16, 0.02, 2.3, 0.36, 0.42, "panel_pale", 0.008)
    b(0, 1.12, 0.44, 2.4, 0.50, 0.03, "tin", 0.004)
    marking(-0.72, 1.12, 0.472, 0.52, 0.36, 0, 0.012)
    marking(0.72, 1.12, 0.472, 0.52, 0.36, 0, 0.012)
    for x in (-0.78, 0.0, 0.78):
        b(x, 0.975, 0.03, 0.52, 0.02, 0.32, "black", 0)
        b(x, 0.965, 0.10, 0.34, 0.03, 0.02, "lamp", 0)
    # Slewing crane, welding sets and spare parts
    b(-1.24, 0.16, 0.02, 0.26, 0.26, 0.16, "concrete_old", 0.01)
    turned(-1.24, 0.16, 0.18, [(0.09, 0), (0.07, 0.50), (0.09, 0.52), (0.09, 0.60)], "combine_yellow", 20)
    with kit.group((-1.24, 0.16, 0.74), (0, -8, -28)):
        b(0.38, 0, 0, 1.0, 0.085, 0.085, "combine_yellow", 0.008, top=(1, 0.8))
        b(-0.18, 0, -0.03, 0.18, 0.17, 0.14, "gunmetal", 0.01)
        rod((0.82, 0, 0), (0.82, 0, -0.24), 0.006, "black", sides=5)
        b(0.82, 0, -0.29, 0.05, 0.05, 0.06, "gunmetal", 0.01)
    for i in range(3):
        for k in range(2):
            turned(1.22, -0.55 + i * 0.17, 0.03 + k * 0.05, [(0.03, 0), (0.075, 0.006), (0.078, 0.04), (0.03, 0.046)], "track", 20)
    with kit.group((1.22, 0.22, 0.03), (0, 0, 90)):  # Spare tank gun on trestles
        for x in (-0.3, 0.25):
            b(x, 0, 0, 0.05, 0.16, 0.09, "wood", 0.004)
        rod((-0.45, 0, 0.12), (0.52, 0, 0.12), 0.022, "ru_green", 0.016, 14)
        rod((0.02, 0, 0.12), (0.14, 0, 0.12), 0.034, "ru_green", sides=14)
    barrels(-1.30, -0.72, 6)
    crates(-1.30, -0.44, 4, 6)
    for x, mat in ((0.66, "plaster_blue"), (0.72, "combine_red"), (-0.62, "plaster_blue")):
        turned(x, 0.90, 0.03, [(0.022, 0), (0.022, 0.14), (0.010, 0.16)], mat, 12)
    for x in (-1.36, 1.36):
        rod((x, -1.24, 0.02), (x, -1.24, 0.62), 0.014, "steel", sides=8)
        b(x, -1.22, 0.60, 0.12, 0.06, 0.045, "lamp", 0.004)
        turned(x, -1.24, 0.30, [(0.022, 0), (0.022, 0.12)], "team", 12)


def concrete_barrier(mask):
    """Barrier for one tile. mask: north 1, east 2, south 4, west 8."""
    def run(x0, y0, x1, y1, turn):
        with kit.group(((x0 + x1) / 2, (y0 + y1) / 2, 0), (0, 0, turn)):
            for i in (-1, 1):
                side_view = [(-0.105, 0), (-0.105, 0.05), (-0.045, 0.12), (-0.030, 0.27), (0.030, 0.27), (0.045, 0.12), (0.105, 0.05), (0.105, 0)]
                with kit.group((i * 0.125, 0, 0.01), (0, 0, 90)):
                    side(side_view, -0.120, 0.120, "concrete_old", 0.006)
                b(i * 0.125, -0.036, 0.19, 0.12, 0.010, 0.035, "team", 0, rot=(6, 0, 0))
            for i in range(7):  # Razor wire along the top
                turned(-0.215 + i * 0.072, 0, 0.32, [(0.042, -0.003), (0.046, 0), (0.042, 0.003)], "steel", 14, rot=(78, 0, 90 + 14 * (-1) ** i))
    if mask & 2:
        run(0, 0, 0.5, 0, 0)
    if mask & 8:
        run(-0.5, 0, 0, 0, 0)
    if mask & 1:
        run(0, 0, 0, 0.5, 90)
    if mask & 4:
        run(0, -0.5, 0, 0, 90)
    b(0, 0, 0.01, 0.30, 0.30, 0.34, "concrete_old", 0.012, top=(0.72, 0.72))
    marking(0, 0, 0.345, 0.15, 0.15, 0, 0.014)


def _emplacement(radius=0.40, rows=0.14):
    points = [(radius * math.cos(math.radians(a)), radius * math.sin(math.radians(a))) for a in range(-60, 241, 20)]
    sandbags(points, rows)
    turned(0, 0, 0.012, [(radius * 0.92, 0), (radius * 0.92, 0.012)], "earth", 30)


def mt12_rapira_body():
    _emplacement()
    b(0.30, -0.36, 0.02, 0.18, 0.10, 0.06, "crate", 0.006, rot=(0, 0, 14))
    turned(0, 0, 0.02, [(0.30, 0), (0.30, 0.012)], "team", 32)
    turned(0, 0, 0.022, [(0.24, 0), (0.24, 0.014)], "earth", 32)


def mt12_rapira_turret():
    with metres(5.0, (0, 0, 0.02)):  # The 100 mm gun with its low shield, split trails and long barrel
        m = "ru_green"
        for s in (-1, 1):
            truck = (0.05, s * 0.85)
            turned(truck[0], truck[1] - s * 0.13, 0.62, [(0.36, 0), (0.50, 0.04), (0.50, 0.22), (0.36, 0.26)], "rubber", 24, rot=(-90 * s, 0, 0))
            rod((truck[0], s * 0.98, 0.62), (truck[0], s * 1.12, 0.62), 0.26, m, sides=16)
            rod((-0.1, s * 0.25, 0.70), (-2.55, s * 0.95, 0.30), 0.09, m, 0.07, 10)
            block(-2.62, s * 0.98, 0.12, 0.16, 0.42, 0.34, m, 0.03, rot=(0, 0, -s * 16))
            side([(0.32, 0.45), (0.62, 0.95), (0.40, 1.55), (0.34, 1.55), (0.55, 0.95), (0.26, 0.45)], s * 0.62 - 0.44, s * 0.62 + 0.44, m, 0.02)
            block(0.42, s * 0.62, 1.20, 0.05, 0.50, 0.24, "team", 0.01, rot=(0, -20, 0))
        block(-0.25, 0, 0.92, 1.15, 0.36, 0.32, "gunmetal", 0.05)
        rod((0.3, 0, 1.12), (4.6, 0, 1.24), 0.095, m, 0.075, 16)
        rod((0.3, 0, 1.12), (1.6, 0, 1.155), 0.14, m, sides=16)
        rod((4.35, 0, 1.235), (4.85, 0, 1.25), 0.15, "gunmetal", sides=16)
        block(-0.05, 0.42, 1.05, 0.30, 0.16, 0.30, "gunmetal", 0.02)


def _air_defence_body(mat):
    _emplacement(0.42, 0.10)
    b(0, 0, 0.02, 0.62, 0.42, 0.13, mat, 0.014)
    for s in (-1, 1):
        for x in (-0.24, 0.24):
            rod((x, s * 0.20, 0.08), (x, s * 0.36, 0.08), 0.020, "gunmetal", sides=8)
            turned(x, s * 0.36, 0.02, [(0.045, 0), (0.045, 0.02), (0.02, 0.07)], "gunmetal", 14)
    marking(0.0, -0.155, 0.150, 0.50, 0.07, 0, 0.010)
    marking(0.0, 0.155, 0.150, 0.50, 0.07, 0, 0.010)


def skynex_body():
    _air_defence_body("ua_green")


def skynex_turret():
    with metres(6.4, (0, 0, 0.15)):  # Unmanned 35 mm revolver gun
        m = "ua_green"
        turned(0, 0, 0, [(0.85, 0), (0.85, 0.16), (0.70, 0.26)], m, 30)
        loft([[(x, y, 0.25) for x, y in mirror([(0.95, 0.40), (0.55, 0.82), (-1.05, 0.88), (-1.35, 0.60)])],
              [(x, y, 0.80) for x, y in mirror([(1.05, 0.38), (0.55, 0.80), (-1.05, 0.86), (-1.40, 0.58)])],
              [(x, y, 1.35) for x, y in mirror([(0.35, 0.34), (0.10, 0.58), (-0.95, 0.64), (-1.20, 0.46)])]], m, 0.05)
        with metres(1, (0.55, 0, 0.92), (0, -9, 0)):
            block(0.25, 0, -0.20, 0.95, 0.46, 0.42, m, 0.05)
            rod((0.6, 0, 0.02), (3.7, 0, 0.02), 0.085, "gunmetal", 0.065, 14)
            rod((0.6, 0, 0.02), (1.5, 0, 0.02), 0.14, "gunmetal", 0.10, 14)
            rod((3.55, 0, 0.02), (3.95, 0, 0.02), 0.125, "gunmetal", sides=14)
        block(-0.10, 0.95, 0.72, 0.55, 0.34, 0.42, m, 0.04)
        block(0.19, 0.95, 0.80, 0.03, 0.24, 0.26, "glass", 0)
        block(-0.62, 0, 1.34, 0.42, 0.42, 0.30, m, 0.04)
        turned(-0.62, 0, 1.64, [(0.17, 0), (0.17, 0.22), (0.10, 0.28)], "gunmetal", 18)
        marking(-0.52, 0.36, 1.33, 0.62, 0.26, 0.01, 0.06)
        marking(-0.52, -0.36, 1.33, 0.62, 0.26, 0.01, 0.06)


def pantsir_s1_body():
    _air_defence_body("ru_green")


def pantsir_s1_turret():
    with metres(6.4, (0, 0, 0.15)):  # Two twin 30 mm guns, twelve missiles and two radars
        m = "ru_green"
        turned(0, 0, 0, [(0.80, 0), (0.80, 0.18)], m, 30)
        block(-0.10, 0, 0.16, 1.75, 1.15, 1.05, m, 0.06, top=(0.88, 0.90))
        turned(0.78, 0, 0.72, [(0.42, 0), (0.42, 0.12), (0.30, 0.17)], "plaster", 28, rot=(0, 82, 0))
        rod((0, -1.15, 0.72), (0, 1.15, 0.72), 0.16, m, sides=14)
        for s in (-1, 1):
            for dy in (0.72, 0.90):
                rod((-0.45, s * dy, 0.48), (2.65, s * dy, 0.72), 0.048, "gunmetal", sides=10)
            block(-0.05, s * 0.81, 0.32, 1.1, 0.36, 0.32, m, 0.04, rot=(0, -4, 0))
            with metres(1, (-0.15, s * 1.42, 0.80), (0, -15, 0)):
                for r in range(3):
                    for k in range(2):
                        rod((-1.45, (k - 0.5) * 0.31, (r - 1) * 0.31), (1.75, (k - 0.5) * 0.31, (r - 1) * 0.31), 0.135, m, sides=14)
                        rod((1.74, (k - 0.5) * 0.31, (r - 1) * 0.31), (1.80, (k - 0.5) * 0.31, (r - 1) * 0.31), 0.12, "rubber", sides=14)
                for x in (-0.95, 1.05):
                    block(x, 0, -0.50, 0.14, 0.70, 1.0, "gunmetal", 0.02)
                marking(0.05, 0, 0.45, 0.85, 0.56, 0.01, 0.05)
        block(-0.85, 0, 1.18, 0.25, 0.36, 0.46, m, 0.03)
        block(-0.85, 0, 1.55, 0.26, 1.55, 0.52, m, 0.04, rot=(0, -10, 0))
        block(-0.71, 0, 1.62, 0.04, 1.40, 0.38, "grille", 0, rot=(0, -10, 0))


def design_bureau():
    # Five-storey institute with a glass front, a workshop dome and masts on the roof
    b(-0.28, 0.40, 0.02, 1.16, 0.78, 0.78, "panel_pale", 0.008)
    for k in range(4):
        z = 0.12 + k * 0.17
        b(-0.28, 0.005, z, 1.08, 0.014, 0.095, "glass", 0)
        for i in range(12):
            b(-0.80 + i * 0.0945, 0.0, z - 0.02, 0.018, 0.022, 0.14, "panel", 0)
        for i in ((2, 7), (4, 5), (9,), (1, 6))[k]:
            b(-0.755 + i * 0.0945, -0.004, z + 0.01, 0.065, 0.008, 0.07, "lamp", 0)
    b(-0.28, 0.40, 0.80, 1.20, 0.82, 0.03, "roofing", 0.004)
    marking(-0.50, 0.42, 0.832, 0.50, 0.44, 0, 0.012)
    b(0.10, 0.52, 0.83, 0.26, 0.30, 0.14, "panel", 0.006)
    dish(0.10, 0.50, 1.00, 0.15, -30)
    for x in (-0.76, -0.66):
        rod((x, 0.68, 0.82), (x, 0.68, 1.25), 0.008, "steel", 0.005, 6)
    vent(-0.05, 0.16, 0.83)
    # Test hall with a round roof
    n = 14
    loft([[(x, 0.40 + 0.40 * math.cos(math.pi * i / n), 0.18 + 0.30 * math.sin(math.pi * i / n)) for i in range(n + 1)] for x in (0.34, 0.92)], "galvanized", 0)
    b(0.63, 0.40, 0.02, 0.58, 0.80, 0.17, "brick", 0.004)
    for x in (0.42, 0.60, 0.78):
        loft([[(x + e, 0.40 + 0.405 * math.cos(math.pi * i / n), 0.18 + 0.305 * math.sin(math.pi * i / n)) for i in range(n + 1)] for e in (0, 0.03)],
             "team" if x == 0.60 else "steel", 0)
    b(0.63, -0.008, 0.03, 0.30, 0.012, 0.20, "rail", 0)
    # Courtyard: a drone on its test stand, and lecture hall
    b(-0.50, -0.46, 0.02, 0.72, 0.44, 0.24, "brick", 0.008)
    b(-0.50, -0.46, 0.26, 0.76, 0.48, 0.03, "roofing", 0.004)
    windows(-0.78, -0.22, -0.68, 0.10, 6, (0.065, 0.09), (0, 1, 4))
    b(-0.50, -0.46, 0.292, 0.36, 0.20, 0.03, "glass", 0.004)
    turned(0.38, -0.46, 0.02, [(0.34, 0), (0.34, 0.02)], "asphalt", 36)
    turned(0.38, -0.46, 0.024, [(0.29, 0), (0.29, 0.02), (0.27, 0.02), (0.27, 0)], "road_paint", 36)
    import air
    with metres(1.9, (0.38, -0.46, 0.10), (0, 0, -58)):
        with metres(1 / 2.0):
            air.lancet_body()
    rod((0.38, -0.46, 0.03), (0.38, -0.46, 0.22), 0.012, "steel", sides=8)
    flag(-0.02, -0.80, 0.70, 0.20)


def rail_terminal():
    # Two tracks with loaded wagons, a platform, a warehouse and a gantry crane
    for y in (-0.55, -1.06):
        b(0, y, 0.015, 2.92, 0.34, 0.03, "gravel", 0.01)
        for i in range(29):
            b(-1.40 + i * 0.10, y, 0.040, 0.045, 0.27, 0.018, "wood", 0)
        for s in (-1, 1):
            b(0, y + s * 0.095, 0.055, 2.92, 0.014, 0.022, "rail", 0)
    import armor
    for x, y, load in ((-0.98, -0.55, "tank"), (0.0, -0.55, "tank"), (0.98, -0.55, "box"), (-0.52, -1.06, "box"), (0.48, -1.06, "covered")):
        b(x, y, 0.13, 0.90, 0.27, 0.035, "tin", 0.004)
        for s in (-1, 1):
            for e in (-0.32, -0.22, 0.22, 0.32):
                rod((x + e, y + s * 0.085, 0.10), (x + e, y + s * 0.105, 0.10), 0.036, "gunmetal", sides=14)
            b(x, y + s * 0.10, 0.09, 0.62, 0.012, 0.03, "gunmetal", 0)
            rod((x + s * 0.45, y, 0.14), (x + s * 0.49, y, 0.14), 0.014, "gunmetal", sides=8)
        if load == "tank":
            with metres(8.6, (x - 0.05, y, 0.165)):
                armor.t72b3_body_plain()
                armor.t72b3_turret_plain()
        elif load == "box":
            container(x - 0.20, y, 0.165, "plaster_blue" if y > -1 else "tin", 0, 0.40, 0.23, 0.22)
            container(x + 0.21, y, 0.165, "ua_green", 0, 0.40, 0.23, 0.22)
        else:
            b(x, y, 0.165, 0.86, 0.26, 0.24, "tin", 0.02)
            for i in range(9):
                b(x - 0.38 + i * 0.095, y - 0.132, 0.18, 0.012, 0.010, 0.20, "tin", 0)
    b(0, 0.02, 0.02, 2.8, 0.56, 0.12, "concrete_old", 0.008)  # Platform
    b(0, -0.245, 0.135, 2.8, 0.035, 0.008, "combine_yellow", 0)
    b(-0.50, 0.86, 0.02, 1.70, 0.80, 0.46, "brick", 0.008)
    gable(-0.50, 0.86, 0.48, 1.70, 0.80, 0.22, "slate")
    roof_mark(-0.50, 0.86, 0.48, 0.80, 0.80, 0.22, 0.66)
    for i in range(4):
        x = -1.14 + i * 0.43
        b(x, 0.452, 0.14, 0.28, 0.014, 0.24, "wood" if i != 2 else "black", 0)
        b(x, 0.38, 0.40, 0.34, 0.16, 0.014, "tin", 0, rot=(12, 0, 0))
    b(0.92, 0.88, 0.02, 0.72, 0.62, 0.70, "plaster_yellow", 0.008)  # Station house with a clock
    gable(0.92, 0.88, 0.72, 0.72, 0.62, 0.18, "tin", False)
    for z in (0.20, 0.45):
        windows(0.68, 1.16, 0.57, z, 4, (0.07, 0.11), (1,) if z > 0.3 else (0, 2))
    turned(0.92, 0.565, 0.78, [(0.060, 0), (0.060, 0.012)], "plaster", 24, rot=(90, 0, 0))
    for x in (-0.24, 0.30):  # Gantry crane over both tracks
        for y in (-1.33, -0.27):
            rod((x + (0.27 - 0) * 0, y, 0.03), (0.03 + (x - 0.03) * 0.35, y, 0.86), 0.020, "combine_yellow", sides=8)
    for y in (-1.33, -0.27):
        b(0.03, y, 0.03, 0.66, 0.06, 0.05, "combine_yellow", 0.006)
    b(0.03, -0.80, 0.85, 0.16, 1.28, 0.11, "combine_yellow", 0.008)
    marking(0.03, -0.80, 0.955, 0.10, 0.90, 0, 0.012)
    b(0.03, -0.62, 0.72, 0.20, 0.16, 0.14, "gunmetal", 0.008)
    crates(-1.16, 0.06, 6, 6)
    crates(-0.60, 0.08, 7, 5)
    for i in range(3):
        container(0.55 + i * 0.30, 0.06, 0.14, ("ru_green", "tin", "ua_green")[i], 90, 0.40, 0.22, 0.20)
    for x in (-1.36, 1.36):
        rod((x, -0.24, 0.03), (x, -0.24, 0.75), 0.012, "steel", sides=8)
        b(x, -0.25, 0.73, 0.10, 0.06, 0.03, "lamp", 0.004)


def general_staff():
    # Heavy post-war government building: columns, wings and a stepped tower, now behind sandbags
    b(0, 0.55, 0.02, 2.56, 0.78, 0.68, "plaster_yellow", 0.008)
    for s in (-1, 1):
        b(s * 1.04, 0.05, 0.02, 0.52, 1.30, 0.62, "plaster_yellow", 0.008)
        b(s * 1.04, 0.05, 0.64, 0.58, 1.36, 0.035, "plaster", 0.005)
        gable(s * 1.04, 0.05, 0.675, 0.52, 1.30, 0.14, "tin", False)
        windows(s * 1.04 - 0.16, s * 1.04 + 0.16, -0.60, 0.15, 3, (0.075, 0.12), (0,) if s < 0 else (1,))
        windows(s * 1.04 - 0.16, s * 1.04 + 0.16, -0.60, 0.40, 3, (0.075, 0.13), (2,) if s < 0 else (0, 1))
        marking(s * 1.04, -0.10, 0.80, 0.09, 0.70, 0, 0.030)
    b(0, 0.55, 0.70, 2.62, 0.84, 0.04, "plaster", 0.005)
    b(0, 0.55, 0.74, 2.40, 0.62, 0.05, "tin", 0.004)
    windows(-0.70, -0.38, 0.16, 0.15, 3, (0.075, 0.12), (1,))
    windows(0.38, 0.70, 0.16, 0.15, 3, (0.075, 0.12))
    windows(-0.70, -0.38, 0.16, 0.42, 3, (0.075, 0.14), (0, 2))
    windows(0.38, 0.70, 0.16, 0.42, 3, (0.075, 0.14), (1,))
    # Portico
    b(0, 0.02, 0.02, 0.66, 0.34, 0.06, "concrete_old", 0.004)
    for k in range(3):
        b(0, -0.18 - k * 0.045, 0.02, 0.66 + k * 0.05, 0.05, 0.05 - k * 0.014, "concrete_old", 0.003)
    for i in range(6):
        x = -0.27 + i * 0.108
        turned(x, -0.09, 0.08, [(0.030, 0), (0.024, 0.02), (0.021, 0.42), (0.030, 0.44), (0.030, 0.46)], "plaster", 16)
    b(0, 0.02, 0.54, 0.70, 0.36, 0.06, "plaster", 0.005)
    loft([[(x, y, 0.60) for x, y in ((-0.35, -0.16),) * 1] + [(0.35, -0.16, 0.60), (0, -0.16, 0.74)],
          [(-0.35, 0.20, 0.60), (0.35, 0.20, 0.60), (0, 0.20, 0.74)]], "plaster", 0)
    turned(0, -0.158, 0.65, [(0.040, 0), (0.040, 0.010)], "team", 24, rot=(90, 0, 0))
    b(0, 0.155, 0.08, 0.13, 0.02, 0.24, "wood", 0)
    # Tower in three steps with a spire
    b(0, 0.60, 0.74, 0.72, 0.56, 0.34, "plaster_yellow", 0.006)
    b(0, 0.60, 1.08, 0.78, 0.62, 0.03, "plaster", 0.004)
    b(0, 0.60, 1.11, 0.50, 0.42, 0.24, "plaster_yellow", 0.006)
    b(0, 0.60, 1.35, 0.55, 0.47, 0.03, "plaster", 0.004)
    windows(-0.24, 0.24, 0.32, 0.84, 5, (0.055, 0.14), (1, 3))
    windows(-0.13, 0.13, 0.39, 1.16, 3, (0.055, 0.12), (1,))
    for s in (-1, 1):
        marking(s * 0.31, 0.60, 1.112, 0.10, 0.50, 0, 0.012)
    turned(0, 0.60, 1.38, [(0.16, 0), (0.12, 0.08), (0.05, 0.16), (0.020, 0.20), (0.004, 0.50)], "tin", 24)
    for x in (-0.86, 0.86):
        mast(x, 0.72, 1.35, False)
    dish(-0.56, 0.62, 0.86, 0.13, 40)
    dish(0.58, 0.66, 0.86, 0.11, -40)
    # Fortified court
    for a, c in (((-0.66, -0.66), (-0.30, -0.66)), ((0.30, -0.66), (0.66, -0.66))):
        sandbags([a, c], 0.14)
    hesco(-1.34, -1.22, -0.36, -1.22, 0.16)
    hesco(0.36, -1.22, 1.34, -1.22, 0.16)
    for s in (-1, 1):
        for k in range(3):  # Tank traps
            x, y = s * (0.62 + k * 0.26), -0.94
            for r in ((45, 0, 20), (-45, 0, 70), (0, 50, 10)):
                with kit.group((x, y, 0.09), r):
                    b(0, 0, -0.11, 0.022, 0.022, 0.22, "tin", 0)
        flag(s * 0.44, -0.44, 0.92, 0.24)
    b(0, -0.86, 0.022, 0.42, 0.90, 0.012, "asphalt", 0)


def foundation_stack():
    """Build-menu picture for the foundation."""
    for x in (-0.36, 0.36):
        for y in (-0.36, 0.36):
            b(x, y, 0, 0.66, 0.66, 0.09, "concrete_old", 0.02, rot=(0, 0, 4 * x * y))
    b(0.05, 0.02, 0.10, 0.66, 0.66, 0.09, "concrete_old", 0.02, rot=(0, 0, 14))

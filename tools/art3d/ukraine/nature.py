"""Crops, trees, ruined houses and bridges for the terrain. One unit is one map tile."""
import math
import random

import bpy
import kit
import numpy as np
from parts import block, look, paint, rod


def cards(name, places, sizes, tilts, turns, colors, rows, shape=((-0.5, 0), (0.5, 0), (0.35, 1), (-0.35, 1))):
    """Thousands of small flat leaves in one mesh. rows picks one of the colors for each leaf."""
    n, base = len(places), np.array(shape, np.float32)
    k = len(base)
    ct, st, cr, sr = np.cos(tilts), np.sin(tilts), np.cos(turns), np.sin(turns)
    x = base[None, :, 0] * sizes[:, :1]
    up = base[None, :, 1] * sizes[:, 1:2]
    out, z = up * st[:, None], up * ct[:, None]
    verts = np.stack([x * cr[:, None] - out * sr[:, None], x * sr[:, None] + out * cr[:, None], z], -1) + places[:, None, :]
    me = bpy.data.meshes.new(name)
    me.vertices.add(n * k)
    me.vertices.foreach_set("co", verts.astype(np.float32).ravel())
    me.loops.add(n * k)
    me.loops.foreach_set("vertex_index", np.arange(n * k))
    me.polygons.add(n)
    me.polygons.foreach_set("loop_start", np.arange(n) * k)
    for i, c in enumerate(colors):
        me.materials.append(leaf(c))
    me.polygons.foreach_set("material_index", rows)
    me.update(calc_edges=True)
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = kit._root[0]
    return obj


def leaf(color):
    """Thin leaves that let some light through."""
    name = "leaf" + color
    if name in kit._materials:
        return kit._materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    n, link = mat.node_tree.nodes, mat.node_tree.links.new
    n.clear()
    front, back, mix = n.new("ShaderNodeBsdfDiffuse"), n.new("ShaderNodeBsdfTranslucent"), n.new("ShaderNodeMixShader")
    for shader in (front, back):
        shader.inputs[0].default_value = (*kit.srgb(color), 1)
    mix.inputs[0].default_value = 0.35
    link(front.outputs[0], mix.inputs[1])
    link(back.outputs[0], mix.inputs[2])
    out, flat = n.new("ShaderNodeOutputMaterial"), n.new("ShaderNodeEmission")
    flat.inputs[0].default_value = (0, 0, 0, 1)
    out.name, mix.name, flat.name = "Out", "Lit", "Mask"
    link(mix.outputs[0], out.inputs[0])
    kit._materials[name] = mat
    return mat


# Crops ----------------------------------------------------------------------------

def wheat(seed, level):
    """One tile of ripe wheat. Level 3 is untouched, level 1 is mostly cut."""
    rng = np.random.default_rng(seed * 10 + level)
    n = 2600
    x, y = rng.uniform(-0.54, 0.54, n), rng.uniform(-0.54, 0.54, n)
    y = np.round(y * 22) / 22 + rng.normal(0, 0.007, n)  # Sown in rows
    ragged = 0.06 * np.sin(x * 9 + seed) + rng.normal(0, 0.025, n)
    cut = (y + ragged < {3: -9.0, 2: -0.12, 1: 0.24}[level])
    height = np.where(cut, 0.035, 0.24 + 0.03 * np.sin(x * 5 + seed) + rng.normal(0, 0.022, n))
    places = np.stack([x, y, np.zeros(n)], -1)
    lean, turn = rng.normal(0.16, 0.14, n), rng.normal(-0.9, 0.5, n)
    stem = rng.choice(3, n, p=[0.45, 0.35, 0.20])
    cards("stalks", places, np.stack([np.full(n, 0.011), height], -1), lean, turn, ["#a98a45", "#8f7436", "#c3a55c"], stem)
    tops = ~cut
    top = places[tops].copy()
    top[:, 0] -= height[tops] * np.sin(lean[tops]) * np.sin(turn[tops])
    top[:, 1] += height[tops] * np.sin(lean[tops]) * np.cos(turn[tops])
    top[:, 2] += height[tops] * np.cos(lean[tops])
    m = len(top)
    cards("ears", top, np.stack([np.full(m, 0.026), rng.uniform(0.055, 0.085, m)], -1), rng.normal(0.8, 0.35, m), rng.normal(-0.9, 0.6, m),
          ["#c9a655", "#b08a3c", "#dcc07a"], rng.choice(3, m, p=[0.5, 0.3, 0.2]), ((-0.35, 0), (0.35, 0), (0.5, 0.45), (0, 1), (-0.5, 0.45)))


def sunflowers(seed, level):
    """One tile of sunflowers, all facing the morning sun."""
    rng = np.random.default_rng(seed * 10 + level + 500)
    leaves, stems = [], []
    grid = [(i, j) for j in range(4) for i in range(4)]
    for i, j in grid:
        x, y = -0.375 + i * 0.25 + rng.normal(0, 0.035), -0.375 + j * 0.25 + rng.normal(0, 0.025)
        if y < {3: -9, 2: -0.1, 1: 0.25}[level]:
            rod((x, y, 0), (x + 0.01, y, 0.05), 0.010, "straw", sides=5)
            continue
        h = 0.36 + rng.normal(0, 0.03)
        rod((x, y, 0), (x + 0.02, y - 0.02, h), 0.009, "stalk", sides=5)
        for k in range(14):
            leaves.append((x, y, h * rng.uniform(0.25, 0.88), rng.uniform(0.9, 1.5), rng.uniform(0, 6.28)))
        with kit.group((x + 0.03, y - 0.035, h), (24 + rng.normal(0, 9), 0, 40 + rng.normal(0, 25))):
            kit.lathe(0, 0, [(0.052, 0), (0.050, 0.014), (0.02, 0.018)], look("seeds"), 12)
            for k in range(13):
                a = k * math.tau / 13
                block(0.082 * math.cos(a), 0.082 * math.sin(a), 0.004, 0.078, 0.036, 0.004, "petal", 0, rot=(0, -8, math.degrees(a)))
    if leaves:
        a = np.array(leaves)
        n = len(a)
        cards("leaves", a[:, :3], np.stack([rng.uniform(0.07, 0.10, n), rng.uniform(0.11, 0.16, n)], -1), a[:, 3], a[:, 4],
              ["#4f6a2c", "#3f5825", "#64793a"], rng.integers(0, 3, n), ((-0.2, 0), (0.2, 0), (0.5, 0.4), (0, 1), (-0.5, 0.4)))


# Trees -----------------------------------------------------------------------------

LEAVES = {
    "oak": ["#47592a", "#394a22", "#596a33", "#2c3a1b"],
    "birch": ["#6b7836", "#58672d", "#83853f", "#43501f"],
    "pine": ["#2f4227", "#26361f", "#3c4f2e", "#1c2917"],
}


def tree(kind, seed):
    """One to three trees that fill a tile."""
    rnd, rng = random.Random(seed), np.random.default_rng(seed)
    spots = [(rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12), 1.0)]
    if seed % 2:
        spots = [(-0.24, 0.16, 0.78), (0.24, -0.12, 0.84)]
    for x, y, size in spots:
        size *= rnd.uniform(0.92, 1.1) * (1.0 if kind == "pine" else 1.28)
        rod((x, y, 0), (x, y, 0.75 * size), 0.040 * size, "bark_white" if kind == "birch" else "bark", 0.015, 8)
        if kind == "pine":
            n = 3400
            h = rng.random(n) ** 0.8  # 0 at the lowest branches, 1 at the top
            whorl = np.round(h * 11) / 11
            r = (1 - whorl) ** 0.85 * 0.40 * size * np.sqrt(rng.random(n)) + 0.012
            a = np.round(rng.random(n) * 9) / 9 * math.tau + whorl * 7 + rng.normal(0, 0.16, n)
            z = 0.16 + whorl * 1.02 * size - r * 0.30 + rng.normal(0, 0.012, n)
            places = np.stack([x + r * np.cos(a), y + r * np.sin(a), z], -1)
            wide, tilt, turn = np.full(n, 0.030), rng.normal(1.75, 0.25, n), a - math.pi / 2 + rng.normal(0, 0.45, n)
            sizes = np.stack([wide, rng.uniform(0.05, 0.10, n)], -1)
        else:
            clumps = 15
            middle = rng.normal(0, 1, (clumps, 3))
            middle /= np.linalg.norm(middle, axis=1, keepdims=True)
            slim = 0.72 if kind == "birch" else 1.0
            middle = middle * np.array([0.25 * slim, 0.25 * slim, 0.24]) * size + np.array([x, y, 0.62 * size])
            n = 4600
            pick = rng.integers(0, clumps, n)
            d = rng.normal(0, 1, (n, 3))
            d /= np.linalg.norm(d, axis=1, keepdims=True)
            places = middle[pick] + d * rng.uniform(0.10, 0.17, (n, 1)) * size * slim ** 0.5
            sizes = np.stack([rng.uniform(0.022, 0.038, n), rng.uniform(0.030, 0.050, n)], -1)
            tilt, turn = rng.uniform(0.5, 2.0, n), rng.uniform(0, math.tau, n)
        cards("crown", places, sizes, tilt, turn, LEAVES[kind], rng.choice(4, n, p=[0.35, 0.3, 0.2, 0.15]),
              ((-0.3, 0), (0.3, 0), (0.5, 0.5), (0, 1), (-0.5, 0.5)))
    n = 260  # Undergrowth
    away, round_ = 0.66 * np.sqrt(rng.random(n)), rng.uniform(0, math.tau, n)
    cards("bushes", np.stack([away * np.cos(round_), away * np.sin(round_), np.zeros(n)], -1),
          np.stack([np.full(n, 0.03), rng.uniform(0.03, 0.09, n)], -1), rng.normal(0.4, 0.3, n), rng.uniform(0, math.tau, n),
          ["#4a5427", "#5f6434", "#383f1e"], rng.integers(0, 3, n))


# Towns -----------------------------------------------------------------------------

def _rubble(rnd, w, d, count, mats=("brick", "plaster", "concrete_old", "burnt")):
    for _ in range(count):
        a, r = rnd.uniform(0, math.tau), rnd.random() ** 0.6
        s = rnd.uniform(0.02, 0.075)
        block(r * w / 2 * math.cos(a), r * d / 2 * math.sin(a), rnd.uniform(-0.01, 0.03), s, s * rnd.uniform(0.5, 1), s * rnd.uniform(0.4, 0.8),
              rnd.choice(mats), 0.004, rot=(rnd.uniform(-30, 30), rnd.uniform(-30, 30), rnd.uniform(0, 180)))


def _wall(x0, y0, x1, y1, height, mat, rnd, floors=1, broken=0.5, thick=0.045):
    """A wall with window holes whose top edge has been shot to pieces."""
    length = math.hypot(x1 - x0, y1 - y0)
    n = max(3, round(length / 0.15))
    turn = math.degrees(math.atan2(y1 - y0, x1 - x0))
    storey = height / floors
    level = rnd.uniform(0.6, 1)
    for i in range(n):
        level = min(1.0, max(1 - broken, level + rnd.uniform(-0.30, 0.30) * broken * 1.4))
        top = height * level
        t = (i + 0.5) / n
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        step = length / n + 0.002
        if i % 2 == 0 or n < 4:
            block(x, y, 0, step, thick, top, mat, 0, rot=(0, 0, turn))
            continue
        z = 0.0
        for f in range(floors):  # Below and above each window
            low, high = f * storey + storey * 0.32, f * storey + storey * 0.80
            if z < min(low, top):
                block(x, y, z, step, thick, min(low, top) - z, mat, 0, rot=(0, 0, turn))
            z = high
        if z < top:
            block(x, y, z, step, thick, top - z, mat, 0, rot=(0, 0, turn))


def house(seed):
    """A one-tile village house: some only damaged, most burnt out."""
    rnd = random.Random(seed + 40)
    mat = ["plaster", "brick", "plaster_blue", "plaster_yellow"][seed % 4]
    w, d, h = rnd.uniform(0.70, 0.80), rnd.uniform(0.56, 0.64), rnd.uniform(0.26, 0.32)
    a, b = w / 2, d / 2
    with kit.group((0, 0.02, 0), (0, 0, rnd.uniform(-7, 7))):
        block(0, 0, 0, w, d, 0.02, "burnt", 0)
        broken = 0.15 if seed % 3 == 0 else 0.65
        for ends in ((-a, -b, a, -b), (a, -b, a, b), (a, b, -a, b), (-a, b, -a, -b)):
            _wall(*ends, h, mat, rnd, 1, broken)
        _wall(0.02, -b, 0.02, b, h, mat, rnd, 1, broken)
        roof = "slate" if seed % 2 else "tin"
        rise, half = 0.19, b + 0.05
        slope = math.degrees(math.atan2(rise, half))
        long = math.hypot(rise, half)
        n = 7
        for s in (-1, 1):  # Roof in strips, with some gone so that the rafters show
            for i in range(n):
                x = -a - 0.03 + (i + 0.5) * (w + 0.06) / n
                rod((x, s * half, h - 0.01), (x, 0, h + rise - 0.01), 0.010, "charred", sides=5)
                gone = (abs(i - 4) < 2 and s < 0) if seed % 3 == 0 else rnd.random() < 0.62
                if not gone:
                    block(x, s * half / 2, h + rise / 2, (w + 0.06) / n * 0.99, long, 0.018, roof, 0, rot=(-s * slope, 0, 0))
        rod((-a, 0, h + rise), (a, 0, h + rise), 0.012, "charred", sides=5)
        block(0.14, 0.07, h * 0.6, 0.08, 0.08, 0.42, "brick", 0.005)
    _rubble(rnd, 1.0, 0.95, 26)


def apartments(seed):
    """A two by two tile block of flats, torn open."""
    rnd = random.Random(seed + 80)
    floors, storey = 4 + seed % 2, 0.19
    h = floors * storey
    mat = ["panel", "brick", "panel_pale"][seed % 3]
    w, d = 1.72, 0.98
    a, b = w / 2, d / 2
    with kit.group((0, 0.12, 0), (0, 0, 0 if seed % 2 else 180)):
        gone = rnd.uniform(0.1, 0.5)  # Where the shell hit, in x
        columns = 8
        step = w / columns
        for i in range(columns):
            x = -a + (i + 0.5) * step
            hit = max(0.0, 1 - abs(x - gone) / 0.50)
            left = max(1, round(floors * (1 - hit) + rnd.uniform(-0.4, 0.3)))
            left = min(floors, left)
            for f in range(left):
                z = f * storey
                block(x, 0, z + storey - 0.022, step, d, 0.022, "concrete_old", 0)
                for s in (-1, 1):
                    if f == left - 1 and left < floors and rnd.random() < 0.5:
                        continue
                    block(x, s * b, z, step, 0.04, storey * 0.42, mat, 0)
                    block(x, s * b, z + storey * 0.82, step, 0.04, storey * 0.18, mat, 0)
                    for e in (-1, 1):
                        block(x + e * step * 0.35, s * b, z, step * 0.30, 0.04, storey, mat, 0)
                    if rnd.random() < 0.35:  # Balcony, or soot above a burnt window
                        block(x, s * (b + 0.05), z + storey * 0.05, step * 0.8, 0.08, storey * 0.30, "plaster", 0)
                    elif rnd.random() < 0.5:
                        block(x, s * (b + 0.002), z + storey * 0.80, step * 0.5, 0.042, storey * 0.2, "burnt", 0)
                block(x, 0, z, 0.03, d * 0.96, storey, mat if i % 2 else "plaster_blue", 0)
            if left == floors:
                block(x, 0, h, step, d + 0.04, 0.02, "roofing", 0)
            else:  # Slabs that hang down from the edge
                block(x, rnd.uniform(-0.2, 0.2), left * storey - 0.05, step * 0.9, d * 0.5, 0.02, "concrete_old", 0,
                      rot=(rnd.uniform(-35, 35), rnd.uniform(-25, 25), 0))
        for x in (-a, a):
            block(x, 0, 0, 0.04, d, h if x < 0 else storey * 2.4, mat, 0)
        for i in range(3):
            block(-a + 0.25 + i * 0.3, 0.1, h + 0.02, 0.09, 0.12, 0.09, "brick", 0.004)
        with kit.group((gone, -b - 0.12, 0)):
            _rubble(rnd, 0.95, 0.5, 60)
    _rubble(rnd, 1.95, 1.8, 60)


# Bridges ------------------------------------------------------------------------------

def bridge(along_x):
    """Road bridge, 5 tiles wide and 4 long, that repeats lengthwise. The road is level with the ground."""
    with kit.group((0, 0, 0), (0, 0, 90 if along_x else 0)):
        long = 7  # Longer than the picture, so that light and shadow repeat
        block(0, 0, -0.13, 4.4, long, 0.12, "asphalt", 0)
        for s in (-1, 1):
            block(s * 2.18, 0, -0.42, 0.10, long, 0.40, "concrete_old", 0)
            block(s * 2.02, 0, -0.02, 0.36, long, 0.055, "concrete_old", 0.01)
            block(s * 1.70, 0, -0.012, 0.035, long, 0.004, "road_paint", 0)
            for i in range(-14, 15):
                block(s * 2.17, i * 0.25, 0.03, 0.045, 0.045, 0.17, "rail", 0)
            for z in (0.10, 0.18):
                block(s * 2.17, 0, z, 0.03, long, 0.025, "rail", 0)
            for i in range(-1, 2):
                rod((s * 2.10, i * 4 + 1, 0), (s * 2.10, i * 4 + 1, 0.85), 0.022, "rail", 0.015, 8)
                rod((s * 2.10, i * 4 + 1, 0.84), (s * 1.75, i * 4 + 1, 0.90), 0.014, "rail", sides=6)
        for i in range(-7, 8):
            block(0, i * 0.5, -0.012, 0.045, 0.26, 0.004, "road_paint", 0)
        for i in (-1, 0, 1):
            block(0, i * 4, -0.011, 4.3, 0.05, 0.004, "black", 0)

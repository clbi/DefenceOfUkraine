"""Life-size infantry for close pictures. One unit is one meter and the figure faces east (+x).

The soldiers in models.py are exaggerated so that they can be told apart at 30 pixels. These have
human proportions, cloth with folds and layered armor.
"""
import math
import random

import bpy
from mathutils import Euler, Vector, noise

from kit import _mesh, _root, ball, box, group, lathe, material, pipe, prism, std, tube

NARROW = 0.55


def _suit():
    return material("field_suit", "#4a4031", metallic=0.0, rough=0.92, wear=0.05, dirt=0.8, rust=0.0, dust=0.3)


def _armor():
    return material("field_armor", "#3b3e41", metallic=0.45, rough=0.48, wear=0.7, dirt=0.9, rust=0.35, dust=0.2)


def _leather():
    return material("leather", "#2c2119", metallic=0.0, rough=0.6, wear=0.35, dirt=0.9, rust=0.0)


def _plate():
    return material("faded_paint", "#6b3a2a", metallic=0.25, rough=0.5, wear=0.9, dirt=0.9, rust=0.3)


def body(limbs, mat, folds=0.012, voxel=0.013, seed=0):
    """One skin around capsules ((point, radius), ...), with folds in the cloth."""
    verts, faces = [], []
    sides, rings = 14, 7
    for limb in limbs:
        for (a, ra), (b, rb) in zip(limb, limb[1:]):
            a, b = Vector(a), Vector(b)
            turn = (b - a).to_track_quat("Z", "Y")
            reach = (b - a).length
            rows = [(ra * math.cos(t), -ra * math.sin(t)) for t in [math.pi / 2 * (1 - i / rings) for i in range(rings + 1)]]
            rows += [(rb * math.cos(t), reach + rb * math.sin(t)) for t in [math.pi / 2 * i / rings for i in range(rings + 1)]]
            first = len(verts)
            for r, h in rows:
                for k in range(sides):
                    q = 2 * math.pi * k / sides
                    verts.append(tuple(a + turn @ Vector((max(r, 1e-4) * math.cos(q), max(r, 1e-4) * math.sin(q), h))))
            for j in range(len(rows) - 1):
                for k in range(sides):
                    n = (k + 1) % sides
                    faces.append((first + j * sides + k, first + j * sides + n, first + (j + 1) * sides + n, first + (j + 1) * sides + k))
            faces += [tuple(range(first, first + sides))[::-1], tuple(range(first + (len(rows) - 1) * sides, first + len(rows) * sides))]
    obj = _mesh(verts, faces, mat, 0, True)
    remesh = obj.modifiers.new("skin", "REMESH")
    remesh.mode, remesh.voxel_size, remesh.use_smooth_shade = "VOXEL", voxel, True
    soft = obj.modifiers.new("soft", "SMOOTH")
    soft.factor, soft.iterations = 0.5, 7
    if folds:
        cloth = bpy.data.textures.new("folds", "MARBLE")
        cloth.noise_scale, cloth.turbulence, cloth.noise_depth = 0.10, 9, 1
        move = obj.modifiers.new("folds", "DISPLACE")
        move.texture, move.strength, move.mid_level = cloth, folds, 0.5
        move.texture_coords = "LOCAL"
    return obj


def shell(x, y, z, sx, sy, sz, mat, rot=(0, 0, 0), power=NARROW, cut=None, n=36):
    """A molded plate: half sizes along the axes, power 1 is an egg and 0.2 nearly a box.

    cut(px, py, pz) in -1..1 keeps the part where it is true."""
    def curve(v):
        return math.copysign(abs(v) ** power, v)

    verts, faces = [], []
    for j in range(n + 1):
        lat = -math.pi / 2 + math.pi * j / n
        for i in range(2 * n):
            lon = math.pi * i / n
            verts.append((curve(math.cos(lat)) * curve(math.cos(lon)), curve(math.cos(lat)) * curve(math.sin(lon)), curve(math.sin(lat))))
    for j in range(n):
        for i in range(2 * n):
            k = (i + 1) % (2 * n)
            face = (j * 2 * n + i, j * 2 * n + k, (j + 1) * 2 * n + k, (j + 1) * 2 * n + i)
            if cut is None or cut(*[sum(verts[v][c] for v in face) / 4 for c in range(3)]):
                faces.append(face)
    used = sorted({v for f in faces for v in f})
    where = {v: i for i, v in enumerate(used)}
    verts = [(verts[v][0] * sx, verts[v][1] * sy, verts[v][2] * sz) for v in used]
    obj = _mesh(verts, [tuple(where[v] for v in f) for f in faces], mat, 0, True, loc=(x, y, z), rot=rot)
    if cut:
        thick = obj.modifiers.new("thick", "SOLIDIFY")
        thick.thickness, thick.offset = 0.016, 1
        edge = obj.modifiers.new("edge", "BEVEL")
        edge.width, edge.segments = 0.005, 2
    return obj


def cape(wind, seed=1, length=1.05):
    """Torn cloth from the shoulders, blown toward -y or +y."""
    rnd = random.Random(seed)
    cols, rows = 44, 54
    tears = [rnd.uniform(0.80, 1.0) for _ in range(cols + 1)]
    verts, faces = [], []
    for j in range(rows + 1):
        t = j / rows
        for i in range(cols + 1):
            s = i / cols * 2 - 1
            d = t * tears[i] * length
            wide = 0.215 + 0.17 * t
            fold = 0.035 * t ** 0.6 * math.sin(s * 9 + 2.4 * t + seed) + 0.02 * t * math.sin(s * 19 - 3 * t)
            back = -0.15 - 0.10 * math.sin(min(1, t * 3) * math.pi / 2) - 0.20 * abs(wind) * t ** 1.5
            wrap = 0.10 * s * s * (1 - 0.6 * t)
            side = wind * 0.55 * t ** 1.8
            flap = 0.05 * t * math.sin(5 * t + s * 2 + seed)
            verts.append((back + fold + wrap, s * wide + side + flap, 1.50 - d * (1 - 0.18 * abs(wind) * t) + 0.02 * (1 - s * s)))
    for j in range(rows):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
    obj = _mesh(verts, faces, material("cape", "#4c3527", metallic=0.0, rough=0.95, wear=0.0, dirt=0.5, rust=0.0), 0, True)
    thick = obj.modifiers.new("thick", "SOLIDIFY")
    thick.thickness = 0.008


def rifle():
    """Long-barreled rifle along +x with its grip at the origin."""
    armor, steel = _armor(), std("steel")
    box(0.05, 0, -0.03, 0.42, 0.042, 0.085, armor, 0.006, top=(0.94, 0.7))
    box(-0.27, 0, -0.055, 0.24, 0.036, 0.11, _leather(), 0.01, top=(1, 0.8), shift=(0.01, 0))
    box(0.02, 0, -0.13, 0.045, 0.032, 0.11, "black", 0.006, rot=(0, 14, 0))
    box(0.13, 0, -0.17, 0.065, 0.03, 0.15, "dark", 0.006, rot=(0, -9, 0))
    tube((0.25, 0, 0.012), (0.50, 0, 0.012), 0.026, armor, sides=16)
    for k in range(5):
        tube((0.28 + k * 0.042, 0, 0.012), (0.297 + k * 0.042, 0, 0.012), 0.031, "black", sides=16)
    tube((0.48, 0, 0.012), (0.80, 0, 0.012), 0.012, steel, sides=12)
    tube((0.78, 0, 0.012), (0.87, 0, 0.012), 0.020, "black", sides=12)
    tube((-0.03, 0, 0.09), (0.19, 0, 0.09), 0.022, "black", 0.026, sides=16)
    box(0.02, 0, 0.05, 0.03, 0.02, 0.03, "dark", 0.004)
    box(0.13, 0, 0.05, 0.03, 0.02, 0.03, "dark", 0.004)


def helmet(turn=0.0, nod=0.0, armor=None, stripe=None, crest=False):
    armor, stripe = armor or _armor(), stripe or _plate()
    with group((0.015, 0, 1.70), (0, nod, turn)):
        shell(-0.005, 0, 0.035, 0.150, 0.122, 0.135, armor, power=0.86, cut=lambda x, y, z: z > -0.10 or (x < 0.1 and z > -0.60))
        shell(-0.012, 0, 0.045, 0.158, 0.040, 0.137, stripe, power=0.86, cut=lambda x, y, z: z > 0.25)
        prism([(0.10, -0.112), (0.165, -0.07), (0.182, 0), (0.165, 0.07), (0.10, 0.112)], 0.040, 0.058, armor, 0.006)
        if crest:
            prism([(-0.20, 0.02), (-0.24, 0.16), (-0.10, 0.27), (0.12, 0.22), (0.0, 0.17), (-0.13, 0.12)], -0.012, 0.012, stripe, 0.004, axis="y")
        # Face: dust mask with two filters and narrow goggles
        shell(0.045, 0, -0.035, 0.105, 0.092, 0.115, "black", power=0.8)
        for s in (-1, 1):
            shell(0.118, s * 0.042, 0.012, 0.022, 0.032, 0.016, material("goggles", "#d8792a", glow=0.8), power=0.8)
            tube((0.10, s * 0.055, -0.075), (0.155, s * 0.075, -0.092), 0.032, armor, 0.030, sides=18)
            tube((0.152, s * 0.074, -0.091), (0.160, s * 0.077, -0.094), 0.024, "black", sides=18)
            shell(-0.01, s * 0.122, -0.005, 0.045, 0.020, 0.052, armor, power=0.6)
        tube((-0.03, 0.135, 0.02), (-0.06, 0.140, 0.24), 0.0045, "black", sides=6)
    body([[((-0.02, 0, 1.47), 0.085), ((0.0, 0, 1.60), 0.075)], [((0.05, -0.06, 1.545), 0.05), ((0.05, 0.06, 1.545), 0.05)],
          [((-0.06, -0.08, 1.54), 0.05), ((-0.06, 0.08, 1.54), 0.05)]],
         material("scarf", "#6d5a3f", metallic=0.0, rough=0.95, wear=0.0, dirt=0.8, rust=0.0), 0.02)


def launcher():
    """Rocket launcher along +x that rests on the right shoulder."""
    armor = _armor()
    tube((-0.62, 0, 0), (0.62, 0, 0), 0.075, armor, sides=24)
    tube((-0.70, 0, 0), (-0.58, 0, 0), 0.105, "black", 0.080, sides=24)
    for x in (-0.36, 0.30):
        tube((x, 0, 0), (x + 0.07, 0, 0), 0.084, "hazard", sides=24)
    tube((0.60, 0, 0), (0.86, 0, 0), 0.066, "warhead", 0.010, sides=20)
    box(0.14, 0.09, -0.02, 0.18, 0.06, 0.12, "dark", 0.01)
    box(0.12, 0, -0.20, 0.05, 0.04, 0.15, "black", 0.008)


def torch():
    """Cutting torch of the engineer."""
    tube((-0.05, 0, 0), (0.24, 0, 0), 0.026, "steel", sides=14)
    tube((0.24, 0, 0), (0.36, 0, 0.05), 0.017, "dark", sides=12)
    ball(0.37, 0, 0.054, 0.022, "cyan")
    box(0.0, 0, -0.10, 0.045, 0.035, 0.11, "black", 0.008)


def hood():
    """Infiltrator: a deep hood with one narrow light in the dark."""
    cloth = _cloak()
    shell(-0.015, 0, 1.70, 0.155, 0.130, 0.165, cloth, power=0.9, cut=lambda x, y, z: x < 0.45 or abs(y) > 0.75 or z > 0.65)
    shell(0.0, 0, 1.69, 0.115, 0.095, 0.120, "black", power=0.85)
    box(0.108, 0, 1.705, 0.022, 0.10, 0.018, "violet", 0.004)


def _cloak():
    return material("cloak", "#27232c", metallic=0.0, rough=0.95, wear=0.0, dirt=0.6, rust=0.0)


STRIDE = {"walk_1": 1.0, "walk_2": 0.2, "walk_3": -1.0, "walk_4": -0.2}


def legs_of(pose):
    """Hip, knee and ankle of both legs."""
    if pose not in STRIDE and pose != "walk":
        wide = 0.16 if pose == "fire" else 0.05
        return {1: ((0.02, 0.10, 0.94), (0.05 + wide, 0.13, 0.52), (wide, 0.15, 0.10)),
                -1: ((0.0, -0.10, 0.94), (0.03, -0.12, 0.50), (-wide, -0.17, 0.10))}
    out = {}
    for side in (1, -1):
        s = side * STRIDE.get(pose, 1.0)
        lift = 0.10 * max(0.0, 1 - abs(s)) * (side * STRIDE.get(pose, 1) < 0) + 0.06 * max(0.0, -s)
        out[side] = ((0.01, side * 0.10, 0.94), (0.05 + 0.17 * s + 0.4 * lift, side * 0.125, 0.52 + 0.4 * lift), (0.29 * s - 0.02, side * 0.15, 0.10 + lift))
    return out


def soldier(pose="stand", wind=0.7, seed=1, turn=0.0, kind="scout"):
    """pose: stand (rifle held low), fire, walk or one of the four steps in STRIDE.

    kind: scout for the menu, or a unit id. Units carry the player color. wind=None leaves out the cape."""
    suit, armor, leather, paint = _suit(), _armor(), _leather(), _plate()
    if kind != "scout":
        paint = "team"
    if kind == "oathguard":
        armor = material("pearl", "#a49f90", metallic=0.35, rough=0.3, wear=0.5, dirt=0.9, rust=0.1)
        leather = material("brass", "#a8752a", metallic=0.85, rough=0.3)
    elif kind == "shade":
        suit = _cloak()
    walk = pose.startswith("walk")
    legs = legs_of(pose)
    skin = [[((0, 0, 0.98), 0.135), ((0.0, 0, 1.12), 0.120), ((0.0, 0, 1.34), 0.150)],
            [((0, -0.07, 0.97), 0.11), ((0, 0.07, 0.97), 0.11)],
            [((0, -0.15, 1.45), 0.075), ((0, 0.15, 1.45), 0.075)]]
    for hip, knee, ankle in legs.values():
        skin.append([(hip, 0.105), (knee, 0.070), (ankle, 0.052)])
        calf = Vector(knee).lerp(Vector(ankle), 0.38) + Vector((-0.02, 0, 0))
        skin.append([(tuple(calf), 0.074), (ankle, 0.056)])
    grip = Vector((0.27, -0.12, 1.12)) if not walk else Vector((0.24, -0.14, 1.16))
    fore = Vector((0.36, 0.13, 1.03)) if not walk else Vector((0.30, 0.16, 1.28))
    if pose == "fire":
        grip, fore = Vector((0.20, -0.13, 1.42)), Vector((0.46, 0.02, 1.43))
    if kind == "rocket_trooper":
        grip, fore = Vector((0.16, -0.20, 1.44)), Vector((0.26, 0.02, 1.40))
    elif kind == "engineer":
        grip, fore = Vector((0.30, -0.18, 1.20 if pose == "fire" else 1.06)), Vector((0.06, 0.30, 0.86))
    elif kind == "shade":
        grip, fore = Vector((0.30, -0.16, 1.30 if pose == "fire" else 1.02)), Vector((0.12, 0.26, 0.98))
    arms = {-1: ((0, -0.215, 1.44), (-0.05, -0.31, 1.17), grip), 1: ((0, 0.215, 1.44), (0.10, 0.31, 1.18), fore)}
    for shoulder, elbow, hand in arms.values():
        skin.append([(shoulder, 0.072), (elbow, 0.056), (tuple(hand), 0.038)])
    body(skin, suit, 0.022, seed=seed)

    # Boots, shins and knees
    for hip, knee, ankle in legs.values():
        knee, ankle = Vector(knee), Vector(ankle)
        body([[(tuple(ankle + Vector((-0.02, 0, 0.12))), 0.066), (tuple(ankle), 0.056)],
              [(tuple(ankle + Vector((-0.035, 0, -0.045))), 0.050), (tuple(ankle + Vector((0.13, 0, -0.055))), 0.044)]], leather, 0.004)
        box(ankle.x + 0.045, ankle.y, ankle.z - 0.105, 0.28, 0.095, 0.03, "black", 0.008)
        shin = knee.lerp(ankle, 0.50)
        lean = math.degrees(math.atan2(knee.x - ankle.x, knee.z - ankle.z))
        shell(shin.x + 0.012, shin.y, shin.z, 0.076, 0.068, 0.160, armor, (0, lean, 0), 0.62, lambda x, y, z: x > 0.05)
        shell(knee.x + 0.025, knee.y, knee.z + 0.01, 0.072, 0.062, 0.068, armor, (0, lean, 0), 0.75, lambda x, y, z: x > 0.1)
        shell(knee.x + 0.0, knee.y, knee.z + 0.01, 0.082, 0.078, 0.014, leather, (0, lean, 0), 0.8)
        thigh = Vector(hip).lerp(knee, 0.42)
        shell(thigh.x + 0.01, thigh.y + math.copysign(0.02, thigh.y), thigh.z, 0.094, 0.086, 0.13, armor,
              (0, math.degrees(math.atan2(hip[0] - knee.x, hip[2] - knee.z)), 0), 0.55,
              lambda x, y, z, s=math.copysign(1, thigh.y): y * s > 0.05 and z < 0.9)

    # Belt with pouches, chest and back
    shell(0, 0, 1.03, 0.150, 0.172, 0.030, leather, power=0.75)
    rnd = random.Random(seed)
    for a in (-150, -115, -70, -35, 0, 35, 75, 120, 155):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        tall = rnd.uniform(0.07, 0.11)
        box(0.158 * c, 0.180 * s, 1.035 - tall, 0.045, 0.085, tall, leather, 0.008, rot=(0, 0, a))
    shell(0.005, 0, 1.335, 0.180, 0.195, 0.185, armor, power=0.62, cut=lambda x, y, z: z < 0.86 and not (abs(y) > 0.72 and z > -0.2))
    shell(0.022, 0, 1.40, 0.178, 0.150, 0.085, paint, power=0.6, cut=lambda x, y, z: x > 0.3)
    shell(0.010, 0, 1.17, 0.150, 0.160, 0.045, armor, power=0.6)
    for s in (-1, 1):
        prism([(-0.19, 1.30), (-0.08, 1.525), (0.08, 1.525), (0.19, 1.30), (0.17, 1.30), (0.07, 1.500), (-0.07, 1.500), (-0.17, 1.30)],
              -0.022, 0.022, leather, 0.004, axis="y", loc=(0, s * 0.105, 0))
    # Shoulders of two overlapping plates, and lower arms
    for s, (shoulder, elbow, hand) in arms.items():
        shoulder, elbow, hand = Vector(shoulder), Vector(elbow), Vector(hand)
        tilt = -s * 24
        shell(shoulder.x, shoulder.y + s * 0.030, shoulder.z + 0.005, 0.092, 0.080, 0.090, paint if s > 0 or kind != "scout" else armor, (tilt, 0, 0), 0.72,
              lambda x, y, z, s=s: z > -0.35 and y * s > -0.55)
        shell(shoulder.x, shoulder.y + s * 0.048, shoulder.z - 0.065, 0.088, 0.070, 0.095, armor, (tilt * 0.8, 0, 0), 0.72,
              lambda x, y, z, s=s: z > -0.55 and z < 0.4 and y * s > -0.2)
        middle = elbow.lerp(hand, 0.52)
        way = (hand - elbow).to_track_quat("Z", "Y").to_euler()
        shell(*middle, 0.058, 0.058, 0.100, armor, [math.degrees(v) for v in way], 0.75, lambda x, y, z: x < 0.5)
        shell(*elbow, 0.062, 0.062, 0.058, leather, power=0.9)
        shell(*(hand + (hand - elbow).normalized() * 0.035), 0.046, 0.040, 0.046, leather, power=0.8)

    # Pack: frame, bedroll, canister and a hose to the mask
    shell(-0.225, 0, 1.33, 0.085, 0.150, 0.175, armor, power=0.35)
    shell(-0.300, 0, 1.30, 0.035, 0.100, 0.115, leather, power=0.4)
    body([[((-0.235, -0.17, 1.545), 0.055), ((-0.235, 0.17, 1.545), 0.055)]], material("bedroll", "#5b5038", metallic=0.0, rough=0.95, wear=0.0, rust=0.0), 0.02)
    for y in (-0.10, 0.10):
        shell(-0.235, y, 1.545, 0.064, 0.012, 0.064, leather, power=0.95)
    for s in (-1, 1):
        lathe(-0.235, s * 0.185, [(0.001, 1.16), (0.034, 1.18), (0.038, 1.21), (0.038, 1.40), (0.030, 1.43), (0.012, 1.45), (0.012, 1.48)], "rust" if s > 0 else armor, 20)
    hose = [Vector((-0.23, 0.185, 1.47)), Vector((-0.17, 0.20, 1.60)), Vector((-0.02, 0.17, 1.63)), Vector((0.10, 0.09, 1.61))]
    pipe([tuple(p) for p in hose], 0.013, "black")
    tube((-0.27, -0.12, 1.50), (-0.33, -0.15, 2.02), 0.005, "black", 0.002, sides=6)
    if wind is not None:
        with group((-0.10, 0, -0.02)):
            cape(wind, seed)
    if kind == "shade":
        hood()
        with group(tuple(grip), (0, -50 if pose == "fire" else 18, 12)):
            prism([(0, -0.022), (0.62, 0.012), (0.70, 0.022), (0, 0.022)], -0.005, 0.005, "steel", 0.002, axis="y")
            tube((-0.12, 0, 0), (0.0, 0, 0), 0.018, "black", sides=10)
        return
    helmet(turn, 4 if walk else 0, "hazard" if kind == "engineer" else armor, paint, kind == "oathguard")
    if kind == "rocket_trooper":
        with group((0.02, -0.215, 1.62), (0, -4, 0)):
            launcher()
        return
    if kind == "engineer":
        with group(tuple(grip), (0, 25, 0)):
            torch()
        box(fore.x + 0.02, fore.y + 0.03, fore.z - 0.34, 0.42, 0.16, 0.24, "hazard", 0.02)
        return
    line = fore - grip
    aim = Vector((line.x, line.y, line.z))
    level = math.degrees(math.atan2(aim.y, aim.x))
    rise = math.degrees(math.asin(aim.z / aim.length))
    with group(tuple(grip + Vector((0.0, 0.0, 0.02))), (0, -rise, level)):
        rifle()

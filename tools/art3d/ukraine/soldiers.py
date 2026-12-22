"""Infantry of today: helmet, plate carrier and pixel camouflage. One unit is one metre, facing +x.

The body with its cloth folds and the plates come from ../hero.py.
"""
import math
import random

import hero
import kit
from mathutils import Vector
from parts import look, metres

SCALE = 1 / 0.42  # Metres per tile in the sprites
WEAR = {  # suit, vest, helmet
    "ukraine": ("cloth_ua", "vest_ua", "helmet_ua"),
    "russia": ("cloth_ru", "vest_ru", "helmet_ru"),
}


def _box(*args, soft=0.008, **shape):
    *place, mat = args
    return kit.box(*place, look(mat), soft / kit.SOFTNESS, **shape)


def rifle(side):
    """AK-74 for Russia, a CZ Bren 2 for Ukraine. Points along +x with its grip at the origin."""
    m = "gun_black"
    _box(0.06, 0, -0.03, 0.30, 0.040, 0.075, m)
    _box(0.02, 0, -0.13, 0.040, 0.030, 0.11, m, rot=(0, 14, 0))
    if side == "russia":
        for k in range(4):  # Curved magazine
            _box(0.13 + k * k * 0.006, 0, -0.07 - k * 0.045, 0.060, 0.026, 0.05, "gun_wood", rot=(0, -8 - k * 7, 0))
        _box(0.31, 0, -0.025, 0.20, 0.044, 0.055, "gun_wood")
        _box(-0.24, 0, -0.07, 0.27, 0.034, 0.075, "gun_wood", rot=(0, -5, 0))
    else:
        _box(0.14, 0, -0.18, 0.055, 0.028, 0.17, m, rot=(0, -8, 0))
        _box(0.31, 0, -0.025, 0.24, 0.046, 0.062, "gun_tan")
        _box(-0.22, 0, -0.065, 0.22, 0.034, 0.10, "gun_tan")
        kit.tube((0.02, 0, 0.082), (0.16, 0, 0.082), 0.024, look(m), 0.026, 14)
    kit.tube((0.36, 0, 0.012), (0.62, 0, 0.012), 0.011, look(m), sides=10)
    kit.tube((0.60, 0, 0.012), (0.68, 0, 0.012), 0.018, look(m), sides=10)


def _javelin():
    kit.tube((-0.52, 0, 0), (0.52, 0, 0), 0.070, look("javelin"), sides=20)
    for x in (-0.60, 0.50):
        kit.tube((x, 0, 0), (x + 0.10, 0, 0), 0.100, look("rubber"), sides=20)
    _box(0.05, 0.13, -0.10, 0.26, 0.20, 0.19, "javelin")
    kit.tube((0.17, 0.13, 0.02), (0.20, 0.13, 0.02), 0.055, look("glass"), sides=16)


def _nlaw():
    """Short disposable tube with thick square ends and a folding sight on its left side."""
    kit.tube((-0.40, 0, 0), (0.40, 0, 0), 0.088, look("nlaw"), sides=20)
    for x in (-0.44, 0.44):
        _box(x, 0, -0.120, 0.15, 0.235, 0.24, "rubber", soft=0.035)
    for x in (-0.20, 0.17):
        kit.tube((x, 0, 0), (x + 0.03, 0, 0), 0.093, look("strap"), sides=20)
    _box(0.02, 0.125, -0.05, 0.24, 0.085, 0.13, "nlaw", soft=0.015)
    _box(0.05, 0.125, 0.075, 0.12, 0.060, 0.070, "gun_black", soft=0.012)
    kit.tube((0.112, 0.125, 0.110), (0.120, 0.125, 0.110), 0.024, look("glass"), sides=14)
    _box(0.02, 0, -0.17, 0.14, 0.05, 0.10, "gun_black", soft=0.012)
    kit.tube((-0.36, 0, 0.092), (0.36, 0, 0.092), 0.012, look("strap"), sides=8)


def _kornet():
    kit.tube((-0.62, 0, 0), (0.58, 0, 0), 0.082, look("ru_green"), sides=20)
    for x in (-0.66, 0.52):
        kit.tube((x, 0, 0), (x + 0.08, 0, 0), 0.096, look("gunmetal"), sides=20)
    kit.tube((-0.68, 0, 0), (-0.66, 0, 0), 0.070, look("black"), sides=20)
    _box(0.08, 0.13, -0.12, 0.28, 0.15, 0.17, "ru_green")
    for a in (-25, 25):  # Folded tripod below
        kit.tube((0.05, 0, -0.07), (-0.36, math.sin(math.radians(a)) * 0.22, -0.13), 0.014, look("gunmetal"), sides=8)


def soldier(side="ukraine", kind="rifleman", pose="stand", seed=1, turn=0.0, marks=True):
    """pose: stand, fire or walk_1 to walk_4. kind: rifleman, missile, nlaw or engineer."""
    suit, vest, hat = (look(m) for m in WEAR[side])
    rnd = random.Random(seed)
    legs = hero.legs_of(pose)
    skin = [[((0, 0, 0.98), 0.130), ((0, 0, 1.12), 0.118), ((0, 0, 1.34), 0.148)],
            [((0, -0.07, 0.97), 0.108), ((0, 0.07, 0.97), 0.108)],
            [((0, -0.15, 1.44), 0.072), ((0, 0.15, 1.44), 0.072)]]
    for hip, knee, ankle in legs.values():
        calf = Vector(knee).lerp(Vector(ankle), 0.62)
        skin.append([(hip, 0.108), (knee, 0.082), (tuple(calf), 0.078)])
    grip, fore = Vector((0.25, -0.12, 1.10)), Vector((0.51, -0.05, 1.05))
    aim = pose == "fire"
    if aim:
        grip, fore = Vector((0.20, -0.12, 1.42)), Vector((0.48, -0.10, 1.42))
    if kind in ("missile", "nlaw"):
        grip, fore = Vector((0.16, -0.20, 1.42)), Vector((0.24, 0.00, 1.40))
    elif kind == "engineer":
        grip, fore = (Vector((0.36, -0.10, 1.00)), Vector((0.36, 0.10, 0.98))) if aim else (Vector((0.16, -0.24, 0.98)), Vector((0.10, 0.30, 0.88)))
    left = (0.02, 0.29, 1.15) if kind == "engineer" else (0.17, 0.27, 1.17)
    arms = {-1: ((0, -0.205, 1.43), (-0.05, -0.29, 1.17), grip), 1: ((0, 0.205, 1.43), left, fore)}
    for shoulder, elbow, hand in arms.values():
        skin.append([(shoulder, 0.076), (elbow, 0.062), (tuple(Vector(elbow).lerp(hand, 0.80)), 0.046)])
    hero.body(skin, suit, 0.030, seed=seed)

    boots, gloves = look("boots"), look("glove")
    for hip, knee, ankle in legs.values():
        knee, ankle = Vector(knee), Vector(ankle)
        hero.body([[(tuple(ankle.lerp(knee, 0.42)), 0.060), (tuple(ankle), 0.055)],
                   [(tuple(ankle + Vector((-0.035, 0, -0.045))), 0.050), (tuple(ankle + Vector((0.13, 0, -0.055))), 0.044)]], boots, 0.004)
        lean = math.degrees(math.atan2(knee.x - ankle.x, knee.z - ankle.z))
        hero.shell(knee.x + 0.03, knee.y, knee.z, 0.066, 0.062, 0.072, vest, (0, lean, 0), 0.8, lambda x, y, z: x > 0.35)
    for hand in (grip, fore):
        hero.shell(*hand, 0.050, 0.040, 0.042, gloves, power=0.9)

    # Plate carrier with pouches, belt, collar and pack
    hero.shell(0.005, 0, 1.28, 0.180, 0.188, 0.200, vest, power=0.5, cut=lambda x, y, z: z < 0.9 and not (abs(y) > 0.75 and z > 0.1))
    for i in range(3):
        _box(0.200, -0.105 + i * 0.105, 1.10, 0.060, 0.092, 0.150, WEAR[side][1], soft=0.02)
    _box(0.195, 0.05, 1.31, 0.045, 0.13, 0.08, WEAR[side][1], soft=0.02)
    hero.shell(0, 0, 1.00, 0.152, 0.168, 0.034, vest, power=0.75)
    for a in (-120, -80, 80, 120, 180):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        tall = rnd.uniform(0.11, 0.16)
        _box(0.165 * c, 0.185 * s, 1.03 - tall, 0.07, 0.11, tall, WEAR[side][1], rot=(0, 0, a), soft=0.02)
    pack = 0.13 if kind != "missile" else 0.09
    hero.shell(-0.17 - pack / 2, 0, 1.28, pack, 0.155, 0.215, vest, power=0.55)
    hero.shell(-0.17 - pack * 1.4, 0, 1.18, 0.05, 0.115, 0.10, suit, power=0.6)
    kit.tube((-0.17, 0.10, 1.45), (-0.21, 0.12, 1.86), 0.006, look("black"), sides=6)

    # Head: open face under a cloth-covered helmet with ear protection and a chin strap
    with kit.group((0.015, 0, 1.66), (0, 5 if aim else 0, turn)):
        face = look("face")
        hero.body([[((-0.02, 0, -0.17), 0.060), ((0, 0, -0.06), 0.062)]], face, 0)
        hero.shell(-0.012, 0, -0.165, 0.080, 0.082, 0.040, suit, power=0.8)  # Collar
        hero.body([[((0.012, 0, 0.03), 0.082), ((0.026, 0, -0.045), 0.066), ((0.042, 0, -0.082), 0.042)],
                   [((0.090, 0, 0.012), 0.012), ((0.108, 0, -0.022), 0.015)],  # Nose
                   [((0.078, -0.035, 0.030), 0.018), ((0.078, 0.035, 0.030), 0.018)]], face, 0, voxel=0.007)
        for s in (-1, 1):
            hero.shell(0.090, s * 0.032, 0.006, 0.010, 0.017, 0.009, look("hair"), power=0.9)  # Eyes in shadow
            kit.tube((0.035, s * 0.090, 0.02), (0.055, s * 0.045, -0.108), 0.007, look("strap"), sides=8)
        kit.tube((0.055, -0.045, -0.108), (0.055, 0.045, -0.108), 0.009, look("strap"), sides=8)
        if seed % 2:  # Beard
            hero.shell(0.030, 0, -0.072, 0.070, 0.064, 0.048, look("hair"), power=0.9, cut=lambda x, y, z: z < 0.15 and x > -0.3)
        hero.shell(-0.008, 0, 0.040, 0.132, 0.110, 0.114, hat, power=0.92, cut=lambda x, y, z: z > (0.12 if x > 0.45 else -0.10 if abs(y) > 0.5 else -0.55))
        for s in (-1, 1):
            hero.shell(-0.010, s * 0.098, -0.015, 0.038, 0.026, 0.046, look("strap"), power=0.75)
        _box(0.118, 0, 0.085, 0.022, 0.040, 0.030, "gun_black")
        if marks:  # Colored tape around the helmet
            hero.shell(-0.008, 0, 0.062, 0.137, 0.115, 0.020, look("team"), power=0.6)
    if marks:  # and around both arms, as both armies wear it, plus a rolled mat on the pack
        for shoulder, elbow, _ in arms.values():
            a, b = Vector(shoulder), Vector(elbow)
            kit.tube(tuple(a.lerp(b, 0.34)), tuple(a.lerp(b, 0.74)), 0.094, look("team"), 0.088, 18)
        kit.tube((-0.17 - pack * 0.55, -0.17, 1.52), (-0.17 - pack * 0.55, 0.17, 1.52), 0.060, look("team"), sides=20)
        for s in (-1, 1):
            kit.tube((-0.17 - pack * 0.55, s * 0.10 - 0.012, 1.52), (-0.17 - pack * 0.55, s * 0.10 + 0.012, 1.52), 0.064, look("strap"), sides=20)

    if kind in ("missile", "nlaw"):
        with kit.group((0.02 if kind == "missile" else 0.10, -0.185, 1.56), (0, -3, 0)):
            (_nlaw if kind == "nlaw" else _javelin if side == "ukraine" else _kornet)()
        return
    if kind == "engineer":
        _box(-0.40, 0, 1.12, 0.12, 0.30, 0.36, "canvas", soft=0.04)  # Tool pack with a spade
        kit.tube((-0.44, -0.17, 1.02), (-0.44, -0.17, 1.62), 0.016, look("wood"), sides=8)
        _box(-0.44, -0.17, 1.60, 0.03, 0.15, 0.20, "gunmetal")
        if aim:
            _box(0.42, 0, 0.90, 0.20, 0.32, 0.13, "combine_yellow", soft=0.02)
            return
        with kit.group(tuple(grip), (0, 78, 0)):
            rifle(side)
        return
    with kit.group(tuple(grip + Vector((0.0, 0, 0.05))), (0, 0 if aim else 10, 0 if aim else 14)):
        rifle(side)


def sprite(side, kind, frame):
    """The same figure at the size of the game."""
    with metres(SCALE):
        if frame == "dead":
            with kit.group((-0.75, 0.05, 0.22), (0, 86, 0)):
                soldier(side, kind, "stand", 3)
            return
        pose = "stand" if frame == "idle" else frame
        with kit.group((0, 0, 0), (0, 7 if frame.startswith("walk") else 0, 0)):
            soldier(side, kind, pose, 3)

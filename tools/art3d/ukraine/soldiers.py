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
FRAMES = ["idle", "walk_1", "walk_2", "walk_3", "walk_4", "fire", "dead"]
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


def _kornet():
    kit.tube((-0.62, 0, 0), (0.58, 0, 0), 0.082, look("ru_green"), sides=20)
    for x in (-0.66, 0.52):
        kit.tube((x, 0, 0), (x + 0.08, 0, 0), 0.096, look("gunmetal"), sides=20)
    kit.tube((-0.68, 0, 0), (-0.66, 0, 0), 0.070, look("black"), sides=20)
    _box(0.08, 0.13, -0.12, 0.28, 0.15, 0.17, "ru_green")
    for a in (-25, 25):  # Folded tripod below
        kit.tube((0.05, 0, -0.07), (-0.36, math.sin(math.radians(a)) * 0.22, -0.13), 0.014, look("gunmetal"), sides=8)


def soldier(side="ukraine", kind="rifleman", pose="stand", seed=1, turn=0.0, marks=True):
    """pose: stand, fire or walk_1 to walk_4. kind: rifleman, missile or engineer."""
    suit, vest, hat = (look(m) for m in WEAR[side])
    rnd = random.Random(seed)
    legs = hero.legs_of(pose)
    skin = [[((0, 0, 0.98), 0.130), ((0, 0, 1.12), 0.118), ((0, 0, 1.34), 0.148)],
            [((0, -0.07, 0.97), 0.108), ((0, 0.07, 0.97), 0.108)],
            [((0, -0.15, 1.44), 0.072), ((0, 0.15, 1.44), 0.072)]]
    for hip, knee, ankle in legs.values():
        skin.append([(hip, 0.102), (knee, 0.070), (ankle, 0.056)])
    grip, fore = Vector((0.25, -0.12, 1.10)), Vector((0.42, 0.11, 1.08))
    aim = pose == "fire"
    if aim:
        grip, fore = Vector((0.20, -0.12, 1.42)), Vector((0.44, 0.03, 1.42))
    if kind == "missile":
        grip, fore = Vector((0.16, -0.20, 1.42)), Vector((0.24, 0.00, 1.40))
    elif kind == "engineer" and aim:
        grip, fore = Vector((0.36, -0.10, 1.00)), Vector((0.36, 0.10, 0.98))
    arms = {-1: ((0, -0.205, 1.43), (-0.05, -0.29, 1.17), grip), 1: ((0, 0.205, 1.43), (0.12, 0.29, 1.18), fore)}
    for shoulder, elbow, hand in arms.values():
        skin.append([(shoulder, 0.070), (elbow, 0.055), (tuple(hand), 0.040)])
    hero.body(skin, suit, 0.022, seed=seed)

    boots, gloves = look("boots"), look("gun_black")
    for hip, knee, ankle in legs.values():
        knee, ankle = Vector(knee), Vector(ankle)
        hero.body([[(tuple(ankle + Vector((-0.02, 0, 0.10))), 0.062), (tuple(ankle), 0.055)],
                   [(tuple(ankle + Vector((-0.035, 0, -0.045))), 0.050), (tuple(ankle + Vector((0.13, 0, -0.055))), 0.044)]], boots, 0.004)
        lean = math.degrees(math.atan2(knee.x - ankle.x, knee.z - ankle.z))
        hero.shell(knee.x + 0.03, knee.y, knee.z, 0.062, 0.062, 0.080, vest, (0, lean, 0), 0.7, lambda x, y, z: x > 0.1)
    for hand in (grip, fore):
        hero.shell(*hand, 0.052, 0.045, 0.045, gloves, power=0.8)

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

    # Head: skin, balaclava, helmet with ear protection
    with kit.group((0.015, 0, 1.66), (0, 5 if aim else 0, turn)):
        hero.body([[((-0.015, 0, -0.16), 0.062), ((0, 0, -0.05), 0.066)]], suit, 0.01)
        hero.shell(0.015, 0, 0.0, 0.098, 0.078, 0.120, look("skin"), power=0.9)
        hero.shell(0.016, 0, -0.055, 0.103, 0.083, 0.075, suit, power=0.85)
        hero.shell(-0.005, 0, 0.040, 0.138, 0.116, 0.120, hat, power=0.88, cut=lambda x, y, z: z > (0.02 if x > 0.35 else -0.25 if abs(y) > 0.5 else -0.6))
        for s in (-1, 1):
            hero.shell(-0.005, s * 0.105, -0.010, 0.040, 0.030, 0.050, look("gun_black"), power=0.7)
        _box(0.128, 0, 0.075, 0.03, 0.045, 0.035, "gun_black")
        hero.shell(0.055, 0, 0.100, 0.085, 0.098, 0.022, look("glass"), power=0.6, cut=lambda x, y, z: x > 0.2)
        if marks:  # Colored tape around the helmet
            hero.shell(-0.005, 0, 0.055, 0.146, 0.124, 0.026, look("team"), power=0.5)
    if marks:  # and around both arms, as both armies wear it, plus a panel on the pack
        for shoulder, elbow, _ in arms.values():
            a, b = Vector(shoulder), Vector(elbow)
            kit.tube(tuple(a.lerp(b, 0.10)), tuple(a.lerp(b, 0.75)), 0.082, look("team"), 0.072, 14)
        _box(-0.17 - pack * 0.5, 0, 1.485, pack * 1.5, 0.25, 0.022, "team")

    if kind == "missile":
        with kit.group((0.02, -0.185, 1.56), (0, -3, 0)):
            (_javelin if side == "ukraine" else _kornet)()
        return
    if kind == "engineer":
        _box(-0.40, 0, 1.12, 0.12, 0.30, 0.36, "canvas", soft=0.04)  # Tool pack with a spade
        kit.tube((-0.44, -0.17, 1.02), (-0.44, -0.17, 1.62), 0.016, look("wood"), sides=8)
        _box(-0.44, -0.17, 1.60, 0.03, 0.15, 0.20, "gunmetal")
        if aim:
            _box(0.42, 0, 0.90, 0.20, 0.32, 0.13, "combine_yellow", soft=0.02)
            return
        with kit.group(tuple(Vector((0.10, -0.24, 0.98))), (0, 78, 0)):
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

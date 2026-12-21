"""Units. All face east (+x), which is rotation 0 in Godot."""
import palette as P
from canvas import Sprite, darken


def _tracks(s, half_len, y_in, y_out):
    for sign in (-1, 1):
        a, b = sorted((sign * y_in, sign * y_out))
        s.rect(-half_len, a, half_len, b, P.RUBBER, r=1.6)
        x = -half_len + 1.6
        while x < half_len - 1.5:
            s.rect(x, a + 0.6, x + 1.3, b - 0.6, P.TREAD)
            x += 2.6


def _wheels(s, xs, y, length=5, width=3):
    for x in xs:
        for sign in (-1, 1):
            s.rect(x - length / 2, sign * y - width / 2, x + length / 2, sign * y + width / 2, P.RUBBER, r=1)
            s.rect(x - length / 4, sign * y - width / 4, x + length / 4, sign * y + width / 4, P.TREAD)


def _grille(s, x0, x1, half):
    y = -half
    while y < half:
        s.rect(x0, y, x1, y + 0.9, P.OUTLINE)
        y += 1.9


def _barrel(s, x0, x1, width, color=P.STEEL_DARK, y=0, brake=True):
    s.rect(x0, y - width / 2, x1, y + width / 2, color)
    s.rect(x0, y - width / 2, x1, y - width / 6, darken(color, 1.5))
    if brake:
        s.rect(x1 - 2.4, y - width / 2 - 0.7, x1, y + width / 2 + 0.7, color, r=0.4)


def scout():
    s = Sprite(32, 32, True)
    _wheels(s, (-6, 6), 5.5, 5, 3)
    s.poly([(-9, -4), (4, -4), (10, -2), (10, 2), (4, 4), (-9, 4)], P.PLASTER)
    s.rect(-9, -4, -4, 4, P.TEAM, True)
    s.rect(4, -2, 9, 2, P.TEAM_LIGHT, True)
    s.rect(-3, -3, 3, 3, P.STEEL_DARK, r=1)
    s.rect(1, -2.6, 3, 2.6, P.GLASS)
    s.line([(-7, -3), (-11, -5)], 0.7, P.OUTLINE)
    t = Sprite(32, 32, True)
    _barrel(t, 0, 8, 1.4, brake=False)
    t.ellipse(0, 0, 2.2, color=P.STEEL)
    return s, t


def armored_car():
    s = Sprite(40, 40, True)
    _wheels(s, (-9, 0, 9), 7, 6, 3.6)
    s.poly([(-12, -6), (8, -6), (13, -3), (13, 3), (8, 6), (-12, 6)], P.PLASTER)
    s.plate(-11, -5, -5, 5, P.TEAM, True)
    s.poly([(7, -5), (11.5, -2.6), (11.5, 2.6), (7, 5)], P.TEAM_DARK, True)
    s.rect(4.5, -3.5, 6, 3.5, P.GLASS)
    t = Sprite(40, 40, True)
    _barrel(t, 1, 12, 1.5, y=-1.5, brake=False)
    _barrel(t, 1, 12, 1.5, y=1.5, brake=False)
    t.plate(-4.5, -4, 4, 4, P.METAL, r=1.6)
    t.rect(-3.5, -1.2, 0, 1.2, P.TEAM, True)
    return s, t


def battle_tank():
    s = Sprite(40, 40, True)
    _tracks(s, 13, 6.5, 11)
    s.plate(-12, -7, 11, 7, P.METAL)
    s.poly([(8, -7), (13, -4), (13, 4), (8, 7)], P.METAL_LIGHT)
    s.rect(-11, -6.5, -6.5, 6.5, P.STEEL_DARK)
    _grille(s, -10.4, -7, 5.6)
    s.rect(-5.5, -7, 7, -5, P.TEAM, True)
    s.rect(-5.5, 5, 7, 7, P.TEAM_DARK, True)
    t = Sprite(48, 48, True)
    _barrel(t, 4, 19, 2.6)
    t.poly([(-7, -4.5), (3, -5.5), (7, -2.5), (7, 2.5), (3, 5.5), (-7, 4.5)], P.METAL_DARK)
    t.poly([(-6, -3.8), (2.6, -4.6), (5.8, -2), (5.8, 2), (2.6, 4.6), (-6, 3.8)], P.TEAM, True)
    t.ellipse(-1.5, -1.2, 2.2, color=P.METAL_DARK)
    t.ellipse(-1.8, -1.5, 1.5, color=P.METAL_LIGHT)
    return s, t


def rocket_truck():
    s = Sprite(40, 40, True)
    _wheels(s, (-9, -3, 9), 7, 5.4, 3.6)
    s.plate(-14, -6, 5, 6, P.METAL_DARK)
    s.plate(5.5, -6, 13, 6, P.TEAM, True, r=1.6)
    s.rect(9.5, -4.6, 11.4, 4.6, P.GLASS)
    t = Sprite(40, 40, True)
    t.plate(-9, -5.5, 7, 5.5, P.STEEL)
    for y in (-3.4, 0, 3.4):
        t.rect(-7.5, y - 1.2, 6, y + 1.2, P.OUTLINE)
        t.rect(-6.5, y - 0.8, 4.5, y + 0.8, P.METAL_LIGHT)
        t.poly([(4.5, y - 1), (7.5, y), (4.5, y + 1)], (214, 70, 40))
    t.rect(-9, -5.5, -7.5, 5.5, P.TEAM, True)
    return s, t


def siege_vehicle():
    s = Sprite(48, 48, True)
    _tracks(s, 15, 8, 13)
    s.plate(-14, -8.5, 12, 8.5, P.METAL)
    s.poly([(9, -8.5), (15, -5), (15, 5), (9, 8.5)], P.METAL_LIGHT)
    for sign in (-1, 1):
        s.rect(-17, sign * 6 - 1.5, -12, sign * 6 + 1.5, P.STEEL_DARK)  # Recoil spades
    s.rect(-13, -8, 6, -5.6, P.TEAM, True)
    s.rect(-13, 5.6, 6, 8, P.TEAM_DARK, True)
    t = Sprite(56, 56, True)
    _barrel(t, 3, 23, 4.4)
    t.rect(10, -3, 13, 3, P.HAZARD)
    t.plate(-9, -6, 6, 6, P.METAL_DARK, r=2)
    t.plate(-8, -5, -1, 5, P.TEAM, True)
    t.rect(0.5, -3, 4.5, 3, P.STEEL)
    return s, t


def colossus_tank():
    s = Sprite(48, 48, True)
    _tracks(s, 18, 8.5, 15)
    s.plate(-17, -9, 15, 9, P.STEEL)
    s.poly([(11, -9), (19, -6), (19, 6), (11, 9)], P.METAL)
    for x in (-15, -8, -1, 6):
        for sign in (-1, 1):
            s.plate(x, sign * 12 - 2.4, x + 6, sign * 12 + 2.4, P.STEEL_DARK)
    _grille(s, -16, -11, 7)
    s.rect(9, -8.5, 11.5, 8.5, P.TEAM, True)
    t = Sprite(64, 64, True)
    for y in (-3.4, 3.4):
        _barrel(t, 5, 25, 3.2, y=y)
    t.poly([(-11, -6), (-7, -9), (5, -9), (10, -5), (10, 5), (5, 9), (-7, 9), (-11, 6)], P.STEEL_DARK)
    t.poly([(-10, -5.4), (-6.6, -8), (4.6, -8), (8.6, -4.4), (8.6, 4.4), (4.6, 8), (-6.6, 8), (-10, 5.4)], P.METAL)
    t.rect(-6, -7.6, 1, 7.6, P.TEAM, True)
    t.ellipse(-2.5, 0, 3, color=P.STEEL_DARK)
    t.ellipse(-3, -0.5, 2, color=P.METAL_LIGHT)
    return s, t


def resonance_tank():
    s = Sprite(48, 48, True)
    _tracks(s, 14, 7, 11.5)
    s.plate(-13, -7.5, 12, 7.5, P.PLASTER)
    s.poly([(9, -7.5), (14, -4), (14, 4), (9, 7.5)], darken(P.PLASTER, 1.15))
    s.rect(-12, -7, -7, 7, P.TEAM, True)
    t = Sprite(48, 48, True)
    t.plate(-8, -3.5, 5, 3.5, P.STEEL, r=1.5)
    t.rect(-7, -3, -3, 3, P.TEAM, True)
    # A stack of resonator rings narrowing toward the emitter
    for x, h in ((3, 5), (7, 7), (11, 9)):
        t.rect(x, -h, x + 2, h, P.METAL_DARK, r=1)
        t.rect(x + 0.4, -h + 1, x + 1.1, h - 1, P.GLASS)
    t.rect(4, -1, 15, 1, P.LAMP)
    return s, t


def turncoat_truck():
    s = Sprite(40, 40, True)
    _wheels(s, (-9, 8), 7, 7, 3.6)
    s.plate(-14, -5.5, 6, 5.5, P.METAL_DARK)
    s.poly([(5, -5.5), (11, -5.5), (14, -3), (14, 3), (11, 5.5), (5, 5.5)], P.TEAM, True)
    s.rect(9, -4, 11, 4, P.GLASS)
    for y in (-2.8, 2.8):
        s.rect(-13, y - 2.4, 1, y + 2.4, (74, 128, 74), r=2.3)
        s.rect(-12, y - 1.6, 0, y - 0.6, (150, 204, 128), r=0.5)
        s.rect(-8, y - 2.4, -6.6, y + 2.4, P.HAZARD)
    t = Sprite(40, 40, True)
    _barrel(t, 0, 10, 3, (74, 128, 74), brake=False)
    t.poly([(9, -1.5), (13, -3), (13, 3), (9, 1.5)], P.STEEL_DARK)
    t.ellipse(0, 0, 3.4, color=P.STEEL)
    t.ellipse(-0.4, -0.4, 2, color=P.TEAM, team=True)
    return s, t


def harvester():
    s = Sprite(48, 48, True)
    _tracks(s, 17, 8, 13)
    s.plate(-18, -10, 10, 10, P.PLASTER, r=2)
    s.rect(-15, -7.5, 3, 7.5, P.STEEL_DARK, r=1)
    for x in (-13, -8, -3):  # Cargo hatch slats
        s.plate(x, -6.5, x + 4, 6.5, P.METAL)
    s.plate(4, -9, 10, 9, P.TEAM, True)
    s.rect(7, -4, 9, 4, P.GLASS)
    s.rect(-18, -10, -16, 10, P.TEAM_DARK, True)
    s.rect(10, -2, 15, 2, P.STEEL_DARK)
    s.rect(14, -11.5, 20, 11.5, P.STEEL, r=1.5)  # Cutting drum
    for i in range(8):
        y = -10.5 + i * 2.8
        s.poly([(15, y), (21.5, y + 0.8), (15, y + 1.7)], P.HAZARD if i % 2 else P.METAL_LIGHT)
    return s, None


def base_crawler():
    s = Sprite(56, 56, True)
    _tracks(s, 21, 9, 15)
    s.plate(-22, -12, 13, 12, P.METAL, r=2)
    s.plate(13, -9, 22, 9, P.TEAM, True, r=2)
    s.rect(17.5, -6.5, 20, 6.5, P.GLASS)
    s.plate(-20, -10, -4, 10, P.STEEL)
    s.rect(-20, -10, -17, 10, P.TEAM_DARK, True)
    for x in range(-14, -5, 4):
        s.rect(x, -8.5, x + 1.3, 8.5, P.STEEL_DARK)
    for i in range(7):  # Hazard edge
        s.poly([(-2, -11 + i * 3.2), (0, -11 + i * 3.2), (2, -9.4 + i * 3.2), (0, -9.4 + i * 3.2)], P.HAZARD)
    s.line([(8, 7), (-14, -3)], 2.6, P.HAZARD)  # Folded crane
    s.line([(8, 7), (-14, -3)], 0.8, darken(P.HAZARD, 0.6))
    s.ellipse(8, 7, 3.4, color=P.STEEL_DARK)
    return s, None


def skylift():
    s = Sprite(72, 72, True)
    for sign in (-1, 1):
        s.poly([(8, 0), (0, sign * 28), (-8, sign * 28), (-8, 0)], P.METAL)
        s.poly([(1.5, sign * 21), (0, sign * 28), (-8, sign * 28), (-8, sign * 21)], P.TEAM, True)
        s.rect(-9, sign * 14 - 4, 8, sign * 14 + 4, P.STEEL_DARK, r=3)  # Engine pod
        s.ellipse(4, sign * 14, 2.6, color=P.GLASS)
        s.poly([(-20, 0), (-24, sign * 10), (-29, sign * 10), (-28, 0)], P.TEAM_DARK, True)
    s.rect(-28, -4.5, 20, 4.5, P.METAL_LIGHT, r=4)
    s.ellipse(17, 0, 9, 4.8, P.METAL_LIGHT)
    s.ellipse(20, 0, 4, 3, P.GLASS)
    s.rect(-14, -5.5, 8, 5.5, P.STEEL, r=1)  # Cargo clamps
    for x in (-12, 3):
        s.rect(x, -7.5, x + 3, 7.5, P.HAZARD, r=0.5)
    s.rect(-26, -0.8, -16, 0.8, P.STEEL_DARK)
    return s, None


# Infantry ------------------------------------------------------------------

INFANTRY_FRAMES = ["idle", "walk_1", "walk_2", "walk_3", "walk_4", "fire", "dead"]


def _soldier(frame, gear, suit, helmet_team=True):
    s = Sprite(20, 20, True)
    if frame == "dead":
        s.ellipse(-1, 1, 6, 3.4, (92, 30, 24, 150))
        s.line([(-6, 3), (-1, 1), (3, -1)], 3.2, suit)
        s.line([(-1, 1), (1, 5)], 1.6, darken(suit, 0.8))
        s.ellipse(4.5, -2, 2.1, color=P.TEAM_DARK, team=True)
        return s
    step = {"walk_1": 2.6, "walk_2": 0, "walk_3": -2.6, "walk_4": 0}.get(frame, 1.0)
    s.rect(step - 2, -3, step + 2, -0.8, P.RUBBER, r=1)
    s.rect(-step - 2, 0.8, -step + 2, 3, P.RUBBER, r=1)
    s.ellipse(-0.4, 0, 2.7, 4.8, suit)
    s.rect(-1.4, -4.7, 1.2, -2.9, P.TEAM_LIGHT, True, r=0.8)  # Shoulders
    s.rect(-1.4, 2.9, 1.2, 4.7, P.TEAM, True, r=0.8)
    gear(s, frame == "fire")
    s.ellipse(0.2, 0, 2.5, color=P.TEAM_DARK if helmet_team else darken(suit, 0.7), team=helmet_team)
    s.ellipse(-0.2, -0.4, 1.8, color=P.TEAM_LIGHT if helmet_team else suit, team=helmet_team)
    return s


def _flash(s, x, y, r=2):
    s.poly([(x, y - r * 0.8), (x + r * 1.6, y), (x, y + r * 0.8)], P.LAMP)


def _rifle(s, fire):
    s.line([(1, 3), (4, 2)], 1.3, P.SKIN)
    s.rect(0, 1.6, 7.4, 2.7, P.STEEL_DARK)
    if fire:
        _flash(s, 7.2, 2.1)


def _launcher(s, fire):
    s.rect(-6, 1.6, 7, 4.8, (74, 92, 70), r=0.6)
    s.rect(-6, 1.6, 7, 2.6, (120, 144, 108))
    if fire:
        s.poly([(-6, 2), (-9.5, 3.2), (-6, 4.4)], P.LAMP)
    else:
        s.poly([(7, 2.1), (9.4, 3.2), (7, 4.3)], (214, 70, 40))


def _toolbox(s, fire):
    s.line([(1, 3), (4.5, 3)], 1.4, P.SKIN)
    s.rect(2.8, 1.4, 7.6, 5, P.HAZARD, r=0.5)
    s.rect(2.8, 2.9, 7.6, 3.5, P.OUTLINE)
    if fire:
        s.ellipse(7, -1, 1.4, color=P.GLASS)


def _heavy_gun(s, fire):
    s.rect(-4.8, -3.4, -1.8, 3.4, P.STEEL, r=0.8)  # Backpack
    s.rect(-1, 1.6, 8, 4.4, P.STEEL_DARK, r=0.5)
    s.rect(1, 1.9, 7, 2.6, P.GLASS)
    if fire:
        _flash(s, 7.4, 3, 2.4)


def _blade(s, fire):
    s.poly([(-3, -4), (-7.6, 0), (-3, 4)], (52, 48, 62))  # Cloak
    s.line([(2, 3), (7.4 if fire else 5.4, 1 if fire else 3)], 1, P.METAL_LIGHT)


_INFANTRY = {
    "trooper": (_rifle, (126, 112, 82), True),
    "rocket_trooper": (_launcher, (104, 100, 80), True),
    "engineer": (_toolbox, (222, 206, 160), True),
    "oathguard": (_heavy_gun, (58, 62, 76), True),
    "shade": (_blade, (62, 56, 74), False),
}

INFANTRY = {
    name: (lambda spec: lambda: [_soldier(f, *spec) for f in INFANTRY_FRAMES])(spec)
    for name, spec in _INFANTRY.items()
}

# id -> (draw function, turret pivot [x, y] from the frame center)
VEHICLES = {
    "scout": (scout, (-1, 0)),
    "armored_car": (armored_car, (-1, 0)),
    "battle_tank": (battle_tank, (0, 0)),
    "rocket_truck": (rocket_truck, (-5, 0)),
    "siege_vehicle": (siege_vehicle, (-1, 0)),
    "colossus_tank": (colossus_tank, (-1, 0)),
    "resonance_tank": (resonance_tank, (-1, 0)),
    "turncoat_truck": (turncoat_truck, (2, 0)),
    "harvester": (harvester, None),
    "base_crawler": (base_crawler, None),
    "skylift": (skylift, None),
}

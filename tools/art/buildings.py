"""Buildings, drawn on their full footprint in 32 px tiles, light from the north-west."""
import palette as P
from canvas import Sprite, polar, darken

T = 32


def _base(w, h, color=P.METAL_DARK):
    s = Sprite(w * T, h * T)
    s.plate(1.5, 1.5, w * T - 1.5, h * T - 1.5, darken(color, 0.9), r=3)
    return s


def _vent(s, x, y, w=8, h=6):
    s.rect(x, y, x + w, y + h, P.OUTLINE, r=0.5)
    for i in range(int(h // 2)):
        s.rect(x + 0.8, y + 0.6 + i * 2, x + w - 0.8, y + 1.6 + i * 2, P.METAL_LIGHT)


def _windows(s, x0, x1, y, step=6):
    x = x0
    while x + 3 <= x1:
        s.rect(x, y, x + 3, y + 2, P.LAMP)
        x += step


def _hazard(s, x0, y0, x1, y1, step=6):
    s.rect(x0, y0, x1, y1, P.OUTLINE)
    x, h = x0, y1 - y0
    while x < x1:
        a, b = x, min(x + step / 2, x1)
        s.poly([(a + h / 2 if a + h / 2 < x1 else x1, y0), (min(b + h / 2, x1), y0), (b, y1), (a, y1)], P.HAZARD)
        x += step


def _door(s, x0, y0, x1, y1):
    s.rect(x0, y0, x1, y1, P.OUTLINE, r=0.5)
    y = y0 + 1
    while y + 1.4 < y1:
        s.rect(x0 + 1, y, x1 - 1, y + 1.4, P.STEEL)
        y += 2.4


def fabrication_hub():
    s = _base(3, 3)
    s.block(6, 6, 58, 56, P.METAL, 7)
    s.plate(10, 10, 54, 18, P.TEAM, True)
    s.rect(14, 23, 50, 44, P.STEEL_DARK, r=2)  # Open assembly bay
    for x in (20, 28, 36, 44):
        s.rect(x, 23, x + 1.4, 44, P.STEEL)
    s.rect(24, 28, 40, 39, P.METAL_LIGHT, r=1)
    _windows(s, 10, 56, 51.5)
    s.block(64, 34, 90, 62, P.PLASTER, 6)
    s.plate(67, 37, 87, 43, P.TEAM_DARK, True)
    _vent(s, 70, 47, 12, 6)
    s.rect(8, 66, 88, 90, P.CONCRETE, r=1)
    _hazard(s, 8, 87, 88, 90)
    s.plate(12, 70, 28, 82, P.HAZARD)
    s.plate(33, 72, 45, 82, P.STEEL)
    # Tower crane
    s.line([(75, 25), (24, 76)], 5, (0, 0, 0, 80))
    s.line([(76, 20), (26, 70)], 4.4, P.HAZARD)
    s.line([(76, 20), (26, 70)], 1.4, darken(P.HAZARD, 0.55))
    s.plate(66, 10, 86, 30, P.STEEL_DARK, r=3)
    s.ellipse(76, 20, 7, color=P.HAZARD)
    s.ellipse(76, 20, 3, color=P.OUTLINE)
    s.ellipse(26, 70, 3, color=P.STEEL_DARK)
    return s


def power_plant():
    s = _base(2, 2)
    s.block(5, 34, 59, 60, P.METAL, 6)
    s.plate(8, 37, 30, 44, P.TEAM, True)
    _vent(s, 36, 38, 18, 10)
    _windows(s, 9, 57, 56)
    for cx in (18, 46):  # Turbine drums
        s.dome(cx, 19, 13, P.STEEL)
        s.ellipse(cx, 19, 9, color=P.OUTLINE)
        for a in range(0, 360, 60):
            s.poly([(cx, 19), polar(cx, 19, 8.4, a), polar(cx, 19, 8.4, a + 28)], P.GLASS)
        s.ellipse(cx, 19, 2.6, color=P.LAMP)
    s.rect(30, 17, 34, 36, P.HAZARD)
    return s


def refinery():
    s = _base(3, 2)
    s.block(5, 5, 50, 40, P.PLASTER, 7)
    s.plate(9, 9, 46, 15, P.TEAM, True)
    _vent(s, 12, 20, 14, 8)
    _windows(s, 10, 48, 35.5)
    for cx in (63, 81):  # Crystal smelters
        s.dome(cx, 17, 10.5, P.METAL_LIGHT)
        s.ellipse(cx, 17, 5, color=P.CRYSTAL_DARK)
        s.ellipse(cx - 0.6, 16.4, 3.6, color=P.CRYSTAL)
        s.ellipse(cx - 1.4, 15.4, 1.4, color=P.CRYSTAL_LIGHT)
    s.rect(30, 24, 70, 27, P.STEEL_DARK)
    s.rect(30, 24, 70, 25, P.STEEL)
    s.rect(34, 36, 92, 60, P.STEEL_DARK, r=2)  # Harvester dock
    s.rect(38, 40, 92, 56, P.CONCRETE)
    _hazard(s, 38, 40, 92, 43)
    _hazard(s, 38, 53, 92, 56)
    s.poly([(50, 46), (58, 46), (58, 44), (62, 48), (58, 52), (58, 50), (50, 50)][::-1], P.TEAM_LIGHT, True)
    s.block(5, 44, 30, 60, P.METAL, 5)
    s.plate(8, 46, 27, 52, P.TEAM_DARK, True)
    return s


def silo():
    s = _base(2, 2)
    s.rect(28, 28, 36, 36, P.STEEL)
    for x, y in ((18, 18), (46, 18), (18, 46), (46, 46)):
        s.dome(x, y, 12, P.METAL_LIGHT)
        s.ring(x, y, 11.6, 2.6, P.TEAM, True)
        s.ellipse(x, y, 6.4, color=P.STEEL_DARK)
        s.ellipse(x, y, 5, color=P.CRYSTAL)
        s.poly([(x - 3, y + 1), (x - 1, y - 4), (x + 1, y)], P.CRYSTAL_LIGHT)
    s.plate(27, 27, 37, 37, P.HAZARD, r=2)
    return s


def barracks():
    s = _base(2, 2)
    for y, team in ((5, P.TEAM), (24, P.TEAM_DARK)):  # Two barrel-roofed halls
        s.block(5, y, 45, y + 17, P.PLASTER, 4)
        for i in range(5):
            s.rect(6 + i * 8, y + 1, 7 + i * 8, y + 12, darken(P.PLASTER, 0.75))
        s.rect(5.8, y + 5, 44, y + 9, team, True)
    s.rect(5, 45, 59, 59, darken(P.SAND, 0.85), r=1)  # Drill yard
    for x in (12, 20, 28, 36):
        s.rect(x, 48, x + 2, 56, P.METAL_LIGHT)
    s.block(48, 5, 59, 36, P.METAL, 6)
    _door(s, 50, 30.5, 57, 36)
    s.line([(53, 56), (53, 42)], 1.2, P.OUTLINE)
    s.poly([(53, 42), (61, 44.5), (53, 47)], P.TEAM_LIGHT, True)
    return s


def light_factory():
    s = _base(2, 2)
    s.block(5, 5, 59, 40, P.METAL_LIGHT, 7)
    for i in range(4):  # Saw-tooth roof
        x = 8 + i * 12.5
        s.rect(x, 8, x + 5, 28, P.GLASS)
        s.rect(x + 5, 8, x + 10, 28, P.STEEL)
    s.rect(5.8, 29, 58, 32.5, P.TEAM, True)
    _door(s, 20, 33.5, 44, 41)
    s.rect(18, 41, 46, 61, P.CONCRETE)
    _hazard(s, 18, 58, 46, 61)
    s.plate(6, 44, 15, 58, P.TEAM_DARK, True)
    s.dome(53, 51, 5.5, P.METAL)
    return s


def heavy_factory():
    s = _base(3, 2)
    s.block(5, 5, 91, 42, P.STEEL, 8)
    for x in (9, 27, 45):
        s.plate(x, 9, x + 15, 27, P.METAL)
        s.ellipse(x + 7.5, 18, 5.4, color=P.OUTLINE)
        for a in range(0, 360, 90):
            s.poly([(x + 7.5, 18), polar(x + 7.5, 18, 5, a), polar(x + 7.5, 18, 5, a + 40)], P.METAL_LIGHT)
    s.plate(64, 9, 88, 27, P.TEAM, True)
    s.rect(5.8, 29, 90, 32, P.TEAM_DARK, True)
    _door(s, 30, 34, 66, 43)
    s.rect(27, 43, 69, 61, P.CONCRETE)
    _hazard(s, 27, 58, 69, 61)
    for cx in (12, 22):
        s.dome(cx, 53, 5, P.METAL_DARK)
        s.ellipse(cx, 53, 2.6, color=P.OUTLINE)
    s.block(74, 45, 91, 60, P.PLASTER, 5)
    _windows(s, 76, 90, 56.5, 5)
    return s


def radar():
    s = _base(2, 2)
    s.block(5, 38, 59, 60, P.PLASTER, 6)
    s.plate(8, 41, 34, 48, P.TEAM, True)
    _windows(s, 9, 57, 56)
    s.rect(40, 41, 55, 50, P.STEEL_DARK, r=1)
    s.line([(42, 48), (45, 44), (49, 47), (53, 43)], 0.9, P.GLASS)
    s.dome(32, 21, 15, P.METAL)  # The dish is a separate rotating sprite
    s.ring(32, 21, 14.4, 2, P.TEAM_DARK, True)
    return s


def radar_dish():
    s = Sprite(48, 48, True)
    s.ellipse(1, 0, 8, 17, P.STEEL_DARK)
    s.ellipse(3, 0, 7, 16, P.METAL_LIGHT)
    s.ellipse(5, 0, 5, 13, P.METAL)
    s.line([(4, -9), (15, 0), (4, 9)], 1, P.STEEL_DARK)
    s.ellipse(15, 0, 2, color=(222, 60, 48))
    s.ellipse(-4, 0, 4, color=P.STEEL)
    return s


def repair_pad():
    s = _base(3, 3, P.CONCRETE)
    s.ellipse(48, 48, 40, color=P.STEEL_DARK)
    s.ring(48, 48, 40, 4, P.TEAM, True)
    s.ellipse(48, 48, 32, color=P.CONCRETE)
    s.ring(48, 48, 28, 1.2, P.METAL_LIGHT)
    s.rect(42, 30, 54, 66, P.LAMP, r=1)
    s.rect(30, 42, 66, 54, P.LAMP, r=1)
    for x, y in ((5, 5), (77, 5), (5, 77), (77, 77)):  # Service arms
        s.plate(x, y, x + 14, y + 14, P.STEEL)
        cx, cy = x + 7, y + 7
        tip = (cx + (48 - cx) * 0.36, cy + (48 - cy) * 0.36)
        s.line([(cx, cy), tip], 3, P.HAZARD)
        s.ellipse(*tip, 2.2, color=P.STEEL_DARK)
        s.ellipse(cx, cy, 3.4, color=P.METAL_LIGHT)
    return s


def cannon_turret():
    s = _base(1, 1)
    s.plate(4, 4, 28, 28, P.STEEL, r=5)
    s.ring(16, 16, 11, 2.4, P.TEAM, True)
    s.ellipse(16, 16, 8, color=P.STEEL_DARK)
    t = Sprite(48, 48, True)
    t.rect(4, -1.9, 19, 1.9, P.STEEL_DARK)
    t.rect(4, -1.9, 19, -0.6, P.METAL_LIGHT)
    t.rect(16, -2.8, 19.5, 2.8, P.STEEL_DARK, r=0.5)
    t.plate(-8, -7, 7, 7, P.METAL, r=3)
    t.plate(-6, -5, 0, 5, P.TEAM, True)
    return s, t


def rocket_turret():
    s = _base(1, 1)
    s.poly([(10, 3), (22, 3), (29, 10), (29, 22), (22, 29), (10, 29), (3, 22), (3, 10)], P.STEEL)
    s.ring(16, 16, 11, 2.4, P.TEAM, True)
    s.ellipse(16, 16, 8, color=P.STEEL_DARK)
    t = Sprite(48, 48, True)
    t.plate(-6, -3, 5, 3, P.STEEL)
    for sign in (-1, 1):
        y = sign * 6.5
        t.plate(-9, y - 4, 9, y + 4, P.METAL)
        for o in (-1.8, 1.8):
            t.ellipse(7, y + o, 1.5, color=P.OUTLINE)
            t.poly([(7, y + o - 1.1), (11, y + o), (7, y + o + 1.1)], (214, 70, 40))
        t.rect(-8, y - 3.2, -4, y + 3.2, P.TEAM, True)
    return s, t


def research_center():
    s = _base(2, 2)
    s.block(5, 30, 59, 60, P.METAL_LIGHT, 7)
    s.plate(8, 45, 56, 50, P.TEAM, True)
    _windows(s, 9, 57, 55, 5)
    s.dome(25, 23, 18, P.GLASS)
    for a in (0, 60, 120):
        s.line([polar(25, 23, 17.4, a), polar(25, 23, 17.4, a + 180)], 0.9, P.STEEL)
    s.ellipse(25, 23, 4, color=P.TEAM_DARK, team=True)
    s.block(46, 6, 59, 30, P.STEEL, 5)
    s.line([(52, 22), (52, 9)], 1.2, P.HAZARD)
    s.ellipse(52, 9, 2.4, color=(222, 60, 48))
    return s


def spaceport():
    s = _base(3, 3, P.CONCRETE)
    s.poly([polar(42, 42, 38, a) for a in range(22, 382, 45)], P.STEEL_DARK)
    s.poly([polar(42, 42, 35, a) for a in range(22, 382, 45)], P.CONCRETE)
    s.ring(42, 42, 27, 3, P.TEAM, True)
    s.ring(42, 42, 14, 1.6, P.HAZARD)
    for a in range(0, 360, 90):
        s.line([polar(42, 42, 17, a), polar(42, 42, 24, a)], 2, P.LAMP)
    for a in range(22, 382, 45):
        s.ellipse(*polar(42, 42, 33.5, a), 1.7, color=(222, 60, 48))
    s.poly([(42, 34), (49, 46), (42, 43), (35, 46)], P.TEAM_LIGHT, True)
    s.block(70, 58, 91, 91, P.PLASTER, 8)  # Control tower
    s.plate(73, 61, 88, 70, P.TEAM, True)
    s.rect(73, 73, 88, 79, P.GLASS)
    _windows(s, 73, 90, 86, 5)
    s.block(5, 80, 60, 92, P.METAL, 4)
    for x in range(9, 56, 8):
        s.plate(x, 82, x + 6, 87, P.HAZARD if x % 16 == 9 else P.STEEL)
    return s


def palace():
    s = _base(3, 3, P.PLASTER)
    s.block(10, 14, 86, 84, P.PLASTER, 9)
    s.plate(16, 19, 80, 70, darken(P.PLASTER, 1.1))
    for x, y in ((14, 16), (82, 16), (14, 78), (82, 78)):  # Corner towers
        s.dome(x, y, 10, P.METAL_LIGHT)
        s.ellipse(x, y, 5.6, color=P.TEAM_DARK, team=True)
        s.ellipse(x - 1, y - 1, 3, color=P.TEAM_LIGHT, team=True)
    s.poly([polar(48, 44, 24, a) for a in range(0, 360, 60)], P.STEEL_DARK)
    s.dome(48, 44, 20, P.TEAM, True)
    s.ring(48, 44, 21, 2, P.HAZARD)
    for a in range(0, 360, 60):
        s.ellipse(*polar(48, 44, 21, a), 2, color=P.LAMP)
    _windows(s, 28, 70, 78)
    s.rect(40, 74, 56, 93, P.TEAM_DARK, True)  # Entrance carpet
    s.rect(43, 74, 53, 93, P.TEAM_LIGHT, True)
    return s


# id -> (draw function, footprint in tiles). The first of a returned pair is the base.
BUILDINGS = {
    "fabrication_hub": (fabrication_hub, (3, 3)),
    "power_plant": (power_plant, (2, 2)),
    "refinery": (refinery, (3, 2)),
    "silo": (silo, (2, 2)),
    "barracks": (barracks, (2, 2)),
    "light_factory": (light_factory, (2, 2)),
    "heavy_factory": (heavy_factory, (3, 2)),
    "radar": (radar, (2, 2)),
    "repair_pad": (repair_pad, (3, 3)),
    "cannon_turret": (cannon_turret, (1, 1)),
    "rocket_turret": (rocket_turret, (1, 1)),
    "research_center": (research_center, (2, 2)),
    "spaceport": (spaceport, (3, 3)),
    "palace": (palace, (3, 3)),
}


def wall(mask):
    """Wall piece. mask = N1 + E2 + S4 + W8 for connected neighbors."""
    s = Sprite(T, T)
    arms = [(1, 11, 0, 21, 16), (2, 16, 11, 32, 21), (4, 11, 16, 21, 32), (8, 0, 11, 16, 21)]
    used = [a for a in arms if mask & a[0]]
    for _, x0, y0, x1, y1 in used:
        s.rect(x0, y0 + 3, x1, min(y1 + 4, T), darken(P.METAL, 0.45))
    s.rect(8, 11, 24, 27, darken(P.METAL, 0.45), r=2)
    for _, x0, y0, x1, y1 in used:
        s.rect(x0, y0, x1, y1, P.METAL)
        if x1 - x0 > y1 - y0:
            s.rect(x0, y0, x1, y0 + 1.4, P.METAL_LIGHT)
        else:
            s.rect(x0, y0, x0 + 1.4, y1, P.METAL_LIGHT)
    s.plate(8, 8, 24, 24, P.METAL, r=2)
    s.plate(12, 12, 20, 20, P.TEAM, True)
    return s

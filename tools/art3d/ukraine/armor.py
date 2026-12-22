"""Tanks and infantry fighting vehicles. Measures follow the real vehicles, in metres."""
import math

from parts import (aerial, block, bricks, gun, hatch, line, loft, look, machine_gun, marking, metres, mirror, plan, rod, side, smoke,
                   tracks, turned)


def _t72_hull(mat, era=True, skirt="rubber", mesh_rear=False, wheels=6, wheel=0.75):
    """The low hull that the T-64, T-72 and T-90 share: steep front plate, drums at the back."""
    tracks(6.7, 3.45, 0.56, wheels, wheel, 0.86, skirt=6.3, skirt_mat=skirt, skirt_z=0.42)
    side([(-3.25, 0.55), (-3.35, 1.0), (-3.2, 1.22), (1.75, 1.25), (3.35, 0.78), (3.05, 0.45), (-3.0, 0.42)], -1.18, 1.18, mat)
    for s in (-1, 1):  # Fenders with fuel tanks and tool boxes
        side([(-3.3, 0.93), (3.05, 0.93), (3.42, 0.72), (3.42, 0.77), (3.05, 1.0), (-3.3, 1.0)], s * 1.45 - 0.31, s * 1.45 + 0.31, mat, 0.015)
        for i, length in enumerate((1.2, 1.05, 1.2, 1.0)):
            block(-2.45 + i * 1.25, s * 1.47, 0.99, length, 0.52, 0.26, mat, 0.04, top=(0.97, 0.9))
    # Engine deck: louvres, grille and the exhaust on the left side
    block(-2.72, 0, 1.22, 0.62, 2.1, 0.05, "grille", 0.01)
    for i in range(6):
        block(-2.98 + i * 0.105, 0, 1.26, 0.045, 2.05, 0.04, mat, 0)
    block(-1.95, 0, 1.23, 0.75, 2.0, 0.05, mat, 0.02)
    for s in (-1, 1):
        block(-1.95, s * 0.55, 1.27, 0.55, 0.7, 0.03, "grille", 0.01)
    block(-2.2, 1.80, 0.93, 0.75, 0.16, 0.22, "gunmetal", 0.03)
    for s in (-1, 1):  # Spare fuel drums across the back
        rod((-3.62, s * 0.18, 1.02), (-3.62, s * 1.42, 1.02), 0.29, mat, sides=20)
        for k in (0.45, 1.12):
            rod((-3.62, s * k, 1.02), (-3.62, s * (k + 0.07), 1.02), 0.315, "gunmetal", sides=20)
    rod((-3.38, -1.35, 0.62), (-3.38, 1.35, 0.62), 0.12, "wood", sides=10)
    if era:
        bricks(1.85, 3.05, -1.12, 1.12, 1.22, 3, 6, "era_green" if mat != "ua_pixel" else mat, 0.10, 0.29)
    turned(1.62, 0, 1.22, [(0.30, 0), (0.28, 0.07)], mat, 20)
    for s in (-1, 1):
        turned(2.95, s * 1.42, 0.98, [(0.11, 0), (0.11, 0.16), (0.06, 0.20)], "steel", 12)
    block(3.18, 0, 0.62, 0.10, 1.9, 0.16, mat, 0.02)


def _dome(mat, r=1.28, squeeze=0.92, height=0.62, z=1.25, x=-0.05):
    """A cast turret: an oval that curves in toward the roof."""
    rings = []
    for k, level in ((1.0, 0.0), (1.03, 0.16), (0.99, 0.34), (0.86, 0.50), (0.62, 0.60), (0.30, height)):
        ring = []
        for i in range(36):
            a = math.tau * i / 36
            front = 1.10 if math.cos(a) > 0 else 1.0
            ring.append((x + r * k * front * math.cos(a), r * k * squeeze * math.sin(a) * 1.08, z + level))
        rings.append(ring)
    loft(rings, mat, 0.01)


def t72b3_body():
    with metres():
        _t72_hull("ru_green", skirt="rubber")
        for s in (-1, 1):  # Soft side armor bags
            for i in range(4):
                block(-0.1 + i * 0.72, s * 1.83, 0.50, 0.68, 0.14, 0.55, "ru_green", 0.04)


def t72b3_turret():
    with metres():
        m, z = "ru_green", 1.25
        _dome(m)
        for s in (-1, 1):  # Kontakt-5 wedges on the front
            for a in (22, 47, 72):
                c, d = math.cos(math.radians(a)), math.sin(math.radians(a))
                block(1.30 * c, s * 1.34 * d, z + 0.04, 0.42, 0.66, 0.44, "era_green", 0.03, top=(0.45, 0.92), shift=(-0.10, 0),
                      rot=(0, 0, s * a))
        bricks(-0.05, 0.85, -0.95, -0.35, z + 0.56, 2, 1, "era_green", 0.07, 0.15)
        bricks(-0.05, 0.85, 0.35, 0.95, z + 0.56, 2, 1, "era_green", 0.07, 0.15)
        _soviet_turret_fittings(m, z)
        marking(-0.50, 0, z + 0.60, 0.62, 1.10)


def _soviet_turret_fittings(m, z, bins=True):
    block(1.25, 0, z + 0.12, 0.45, 0.62, 0.40, m, 0.06)
    gun(1.35, z + 0.32, 4.75, 0.085, sleeve="gunmetal", extractor=0.62, mat=m, tip=True)
    hatch(-0.12, -0.52, z + 0.58, 0.33, m)
    hatch(-0.05, 0.52, z + 0.58, 0.30, m)
    machine_gun(-0.35, -0.62, z + 0.68, 12)
    block(0.62, 0.62, z + 0.52, 0.42, 0.34, 0.30, m, 0.04)
    block(0.84, 0.62, z + 0.56, 0.03, 0.26, 0.20, "glass", 0)
    for s in (-1, 1):
        smoke(0.72, s * 1.10, z + 0.36, 4, s * 25, gap=0.14)
        if bins:
            with_angle = [(-0.55, 1.16, 12), (-1.02, 0.86, 48)]
            for x, y, a in with_angle:
                block(x, s * y, z + 0.10, 0.62, 0.36, 0.34, m, 0.04, rot=(0, 0, -s * a if s > 0 else a))
    rod((-1.45, -0.75, z + 0.24), (-1.45, 0.75, z + 0.24), 0.17, "canvas", sides=12)
    aerial(-0.95, 0.55, z + 0.45)


def t72b3_body_plain():
    """For scenes that set the scale themselves."""
    _t72_hull("ru_green")


def t72b3_turret_plain():
    _dome("ru_green")
    _soviet_turret_fittings("ru_green", 1.25)


def t90m_body():
    with metres():
        _t72_hull("ru_camo", era=False, skirt="ru_camo")
        plan([(1.75, 1.16), (3.08, 1.16), (3.08, -1.16), (1.75, -1.16)], 0, 0.12, "ru_camo", 0.03, loc=(0.32, 0, 1.76), rot=(0, 16.5, 0))
        for i in range(3):  # Relikt tiles on the sloped front
            for j in range(4):
                block(2.0 + i * 0.40, -0.84 + j * 0.56, 1.30 - i * 0.118, 0.36, 0.52, 0.08, "ru_camo", 0.02, rot=(0, 16.5, 0))
        for s in (-1, 1):
            for i in range(5):
                block(-0.35 + i * 0.72, s * 1.84, 0.48, 0.69, 0.16, 0.60, "ru_camo", 0.03)
            for i in range(9):  # Bar armor beside the engine
                block(-3.0 + i * 0.27, s * 1.95, 0.45, 0.035, 0.035, 0.72, "gunmetal", 0)
            for k in range(5):
                block(-1.92, s * 1.95, 0.50 + k * 0.15, 2.2, 0.035, 0.035, "gunmetal", 0)


def t90m_turret():
    with metres():
        m, z = "ru_camo", 1.25
        base = mirror([(1.55, 0.35), (0.95, 1.38), (0.20, 1.55), (-0.85, 1.35), (-1.55, 1.10)])
        roof = mirror([(1.05, 0.35), (0.62, 1.05), (0.10, 1.20), (-0.85, 1.12), (-1.50, 0.98)])
        loft([[(x, y, z) for x, y in base], [(x, y, z + 0.22) for x, y in base], [(x, y, z + 0.66) for x, y in roof]], m, 0.05)
        # Separate ammunition box at the back with bar armor around it
        block(-2.02, 0, z + 0.10, 0.95, 2.25, 0.50, m, 0.05)
        for k in range(4):
            line([(-1.2, -1.42, z + 0.05 + k * 0.17), (-2.72, -1.35, z + 0.05 + k * 0.17), (-2.72, 1.35, z + 0.05 + k * 0.17),
                  (-1.2, 1.42, z + 0.05 + k * 0.17)], 0.025, "gunmetal")
        for i in range(9):
            rod((-2.72, -1.35 + i * 0.3375, z), (-2.72, -1.35 + i * 0.3375, z + 0.60), 0.022, "gunmetal", sides=6)
        for s in (-1, 1):  # Seams between the front modules
            block(0.86, s * 0.92, z + 0.44, 0.62, 0.035, 0.05, "black", 0, rot=(0, 24, -s * 52))
            smoke(0.05, s * 1.42, z + 0.42, 4, s * 42, gap=0.15)
        block(1.30, 0, z + 0.12, 0.60, 0.66, 0.42, m, 0.06)
        gun(1.45, z + 0.33, 4.75, 0.085, sleeve="gunmetal", extractor=0.62, mat=m, tip=True)
        hatch(-0.42, 0.52, z + 0.64, 0.32, m)
        turned(-0.35, -0.52, z + 0.64, [(0.42, 0), (0.42, 0.16), (0.34, 0.20)], m, 24)
        turned(-0.35, -0.52, z + 0.72, [(0.43, 0), (0.43, 0.07)], "glass", 24)
        block(-0.35, -0.52, z + 0.84, 0.34, 0.32, 0.34, "gunmetal", 0.03)  # Remote weapon station and panoramic sight
        machine_gun(-0.20, -0.52, z + 1.02, 6)
        block(0.55, 0.58, z + 0.62, 0.46, 0.42, 0.30, m, 0.04)
        block(0.79, 0.58, z + 0.67, 0.03, 0.32, 0.20, "glass", 0)
        marking(-1.22, 0, z + 0.65, 0.52, 1.35)
        marking(-2.05, 0, z + 0.60, 0.55, 1.35)
        aerial(-1.4, 0.95, z + 0.6)
        aerial(-1.4, -0.95, z + 0.6)


def t64bv_body():
    with metres():
        _t72_hull("ua_pixel", skirt="ua_pixel", wheel=0.56)


def t64bv_turret():
    with metres():
        m, z = "ua_pixel", 1.25
        _dome(m, 1.22, 0.96)
        for s in (-1, 1):  # Kontakt-1: rows of small bricks standing on frames
            for row in range(3):
                for k in range(5):
                    a = math.radians(16 + k * 17)
                    r = 1.52 - row * 0.16
                    block(r * math.cos(a), s * r * math.sin(a), z + 0.02 + row * 0.19, 0.17, 0.35, 0.15, m, 0.015,
                          rot=(0, 0, s * math.degrees(a)))
        bricks(-0.1, 0.8, -0.42, 0.42, z + 0.60, 3, 3, m, 0.07, 0.10)
        _soviet_turret_fittings(m, z)
        marking(-0.62, 0, z + 0.58, 0.62, 1.15)


def leopard_2a6_body():
    with metres():
        m = "nato_green"
        tracks(7.3, 3.60, 0.63, 7, 0.70, 0.95, skirt=7.0, skirt_mat=m, skirt_z=0.52, skirt_panels=6, skirt_top=1.22)
        side([(-3.75, 0.75), (-3.80, 1.35), (-3.6, 1.62), (1.55, 1.62), (3.62, 1.12), (3.72, 0.98), (3.0, 0.50), (-3.3, 0.45)], -1.15, 1.15, m)
        for s in (-1, 1):
            side([(-3.75, 1.10), (-3.75, 1.60), (1.5, 1.60), (3.55, 1.12), (3.55, 1.02), (-3.6, 1.02)], s * 1.45 - 0.36, s * 1.45 + 0.36, m, 0.03)
            for i in range(3):  # Heavy side armor in front
                block(1.35 + i * 0.78, s * 1.86, 0.50, 0.75, 0.13, 0.72, m, 0.03)
            turned(-2.55, s * 0.72, 1.60, [(0.60, 0), (0.60, 0.05), (0.54, 0.06)], m, 32)  # The two round cooling fans
            turned(-2.55, s * 0.72, 1.62, [(0.52, 0), (0.52, 0.05)], "grille", 32)
            for k in range(6):
                block(-2.55, s * 0.72, 1.665, 1.02, 0.035, 0.02, m, 0, rot=(0, 0, k * 30))
            block(3.35, s * 1.25, 1.10, 0.10, 0.22, 0.16, "steel", 0.02)
            block(-3.80, s * 1.2, 1.05, 0.05, 0.5, 0.22, "black", 0.01)
        block(-3.45, 0, 1.62, 0.42, 2.7, 0.04, "grille", 0.01)
        for i in range(4):
            block(-3.60 + i * 0.10, 0, 1.65, 0.04, 2.6, 0.03, m, 0)
        hatch(1.55, -0.62, 1.60, 0.30, m)
        block(2.3, 0.35, 1.44, 0.9, 0.04, 0.05, "gunmetal", 0, rot=(0, 13.6, 0))
        line([(-3.2, 1.5, 1.68), (1.2, 1.5, 1.68)], 0.035, "steel")


def leopard_2a6_turret():
    with metres():
        m, z = "nato_green", 1.64
        # Arrowhead armor: two pointed wedges on both sides of the gun
        low = mirror([(1.75, 0.42), (0.95, 1.55), (-0.2, 1.62), (-2.55, 1.48)])
        mid = mirror([(2.35, 0.42), (1.25, 1.60), (-0.2, 1.66), (-2.70, 1.50)])
        roof = mirror([(1.05, 0.42), (0.70, 1.28), (-0.2, 1.42), (-2.62, 1.38)])
        loft([[(x, y, z) for x, y in low], [(x, y, z + 0.38) for x, y in mid], [(x, y, z + 0.80) for x, y in roof]], m, 0.035)
        block(1.55, 0, z + 0.14, 0.95, 0.62, 0.50, m, 0.05)
        gun(1.95, z + 0.40, 5.55, 0.092, sleeve=m, extractor=0.55, mat=m, tip=True)
        block(-2.95, 0, z + 0.15, 0.55, 2.7, 0.48, m, 0.04)  # Stowage at the back
        for i in range(6):
            block(-3.24, -1.2 + i * 0.48, z + 0.13, 0.05, 0.05, 0.55, "gunmetal", 0)
        rod((-2.95, -1.0, z + 0.70), (-2.95, 0.5, z + 0.70), 0.16, "canvas", sides=12)
        hatch(-0.55, -0.62, z + 0.80, 0.36, m)
        hatch(-0.60, 0.62, z + 0.80, 0.34, m)
        machine_gun(-0.40, 0.72, z + 0.88, -5)
        block(0.42, -0.72, z + 0.74, 0.62, 0.46, 0.22, m, 0.03)
        block(0.74, -0.72, z + 0.78, 0.03, 0.34, 0.14, "glass", 0)
        turned(-0.05, -0.10, z + 0.78, [(0.22, 0), (0.20, 0.36), (0.17, 0.42)], m, 20)  # Commander's sight
        block(0.12, -0.10, z + 0.98, 0.12, 0.20, 0.16, "glass", 0.01)
        block(-1.15, 0, z + 0.80, 0.18, 2.0, 0.03, "black", 0)
        for s in (-1, 1):
            smoke(-1.45, s * 1.62, z + 0.42, 4, s * 62, gap=0.17)
            aerial(-2.45, s * 1.15, z + 0.8)
        marking(-1.85, 0, z + 0.79, 0.95, 1.90)


def m2a2_bradley_body():
    with metres():
        m = "sand"
        tracks(6.1, 3.15, 0.53, 6, 0.60, 0.92, skirt=6.0, skirt_mat=m, skirt_z=0.55, skirt_panels=5, skirt_top=1.35)
        side([(-3.1, 0.55), (-3.2, 2.05), (0.95, 2.05), (3.05, 1.22), (3.20, 0.95), (2.65, 0.45), (-2.9, 0.42)], -1.12, 1.12, m)
        for s in (-1, 1):
            side([(-3.15, 1.05), (-3.15, 1.98), (0.8, 1.98), (2.95, 1.16), (2.95, 1.02)], s * 1.36 - 0.27, s * 1.36 + 0.27, m, 0.04)
            for i in range(7):  # Reactive armor on the sides
                for k in range(2):
                    block(-2.55 + i * 0.68, s * 1.72, 0.62 + k * 0.62, 0.63, 0.20, 0.57, m, 0.035)
            block(2.85, s * 1.28, 1.17, 0.12, 0.24, 0.16, "steel", 0.02)
        bricks(1.45, 2.9, -1.05, 1.05, 1.84, 3, 4, m, 0.10, 0.395)
        block(1.55, 0.72, 1.78, 0.70, 0.62, 0.06, "grille", 0.01, rot=(0, 21, 0))
        hatch(1.05, -0.70, 1.98, 0.30, m)
        block(-2.05, 0, 2.04, 1.35, 1.35, 0.09, m, 0.03)
        for s in (-1, 1):
            block(-2.5, s * 1.25, 1.98, 1.15, 0.42, 0.20, "canvas", 0.08)
        marking(-2.05, 0, 2.13, 0.95, 1.05)
        block(-3.22, 0, 0.75, 0.10, 1.9, 1.15, m, 0.03)


def m2a2_bradley_turret():
    with metres():
        m, z = "sand", 2.06
        turned(0, 0, z - 0.02, [(1.05, 0), (1.05, 0.08)], m, 32)
        low = mirror([(1.10, 0.45), (0.65, 1.02), (-0.55, 1.05), (-1.15, 0.72)])
        roof = mirror([(0.72, 0.40), (0.42, 0.80), (-0.50, 0.86), (-1.05, 0.62)])
        loft([[(x, y, z + 0.05) for x, y in low], [(x, y, z + 0.70) for x, y in roof]], m, 0.04)
        block(1.05, 0, z + 0.18, 0.40, 0.52, 0.38, m, 0.05)
        gun(1.20, z + 0.38, 2.15, 0.055, mat="gunmetal", muzzle=True)
        block(-0.05, 1.28, z + 0.22, 1.50, 0.42, 0.55, m, 0.04)  # TOW launcher on the left side
        for k in (-0.10, 0.10):
            rod((0.70, 1.28 + k, z + 0.50), (0.73, 1.28 + k, z + 0.50), 0.085, "black", sides=12)
        block(0.38, 0.42, z + 0.68, 0.42, 0.40, 0.30, m, 0.04)
        block(0.60, 0.42, z + 0.74, 0.03, 0.30, 0.18, "glass", 0)
        hatch(-0.25, -0.42, z + 0.69, 0.30, m)
        hatch(-0.30, 0.36, z + 0.69, 0.28, m)
        block(-1.35, 0, z + 0.12, 0.45, 1.35, 0.38, "canvas", 0.08)
        for s in (-1, 1):
            smoke(0.92, s * 0.72, z + 0.30, 4, s * 28, gap=0.13)
        marking(-0.72, 0, z + 0.70, 0.40, 1.0)
        aerial(-0.95, -0.55, z + 0.7)


def bmp2_body():
    with metres():
        m = "ru_green"
        tracks(6.2, 3.10, 0.33, 6, 0.60, 0.88, front=0.85)
        side([(-3.25, 0.55), (-3.30, 1.45), (-3.15, 1.62), (0.75, 1.62), (3.40, 1.02), (3.42, 0.92), (2.45, 0.42), (-2.9, 0.42)], -1.18, 1.18, m)
        for s in (-1, 1):
            side([(-3.25, 0.98), (-3.25, 1.30), (-3.10, 1.42), (1.0, 1.42), (3.10, 1.03), (3.10, 0.95)], s * 1.35 - 0.20, s * 1.35 + 0.20, m, 0.05)
            side([(-3.1, 0.55), (-3.1, 0.98), (2.7, 0.98), (2.5, 0.72)], s * 1.57 - 0.025, s * 1.57 + 0.025, m, 0.01)
            for i in range(3):  # Firing ports
                turned(-2.45 + i * 0.75, s * 1.35, 1.40, [(0.13, 0), (0.10, 0.06)], "gunmetal", 12)
            block(-2.35, s * 0.55, 1.61, 1.45, 0.85, 0.07, m, 0.03)  # Roof hatches over the troops
            block(-3.45, s * 0.60, 0.62, 0.32, 1.05, 0.88, m, 0.06)  # Rear doors that carry fuel
            turned(2.9, s * 1.05, 1.08, [(0.11, 0), (0.11, 0.14), (0.05, 0.18)], "steel", 12)
        for i in range(6):
            side([(1.35 + i * 0.30, 1.50 - i * 0.068), (1.47 + i * 0.30, 1.47 - i * 0.068), (1.47 + i * 0.30, 1.52 - i * 0.068),
                  (1.35 + i * 0.30, 1.55 - i * 0.068)], -1.10, 0.10, m, 0.005)
        block(1.62, -0.52, 1.40, 0.62, 0.95, 0.07, "grille", 0.01, rot=(0, 12.8, 0))
        hatch(1.05, 0.62, 1.57, 0.28, m)
        block(2.75, 0, 1.16, 0.62, 1.9, 0.05, m, 0.02, rot=(0, 12.8, 0))
        rod((-3.05, -0.9, 1.80), (-3.05, 0.9, 1.80), 0.13, "wood", sides=10)
        marking(-2.35, 0, 1.68, 1.0, 1.45)


def bmp2_turret():
    with metres():
        m, z = "ru_green", 1.62
        turned(0, 0, z, [(1.08, 0), (1.05, 0.12), (0.78, 0.46), (0.70, 0.50)], m, 32)
        block(0.92, 0, z + 0.10, 0.36, 0.42, 0.30, m, 0.05)
        gun(1.0, z + 0.26, 2.45, 0.045, mat="gunmetal", muzzle=True)
        hatch(-0.12, -0.36, z + 0.49, 0.29, m)
        hatch(-0.12, 0.36, z + 0.49, 0.27, m)
        rod((-0.55, 0, z + 0.45), (-0.55, 0, z + 0.80), 0.06, "gunmetal", sides=8)  # Konkurs missile on its rail
        rod((-0.85, 0, z + 0.88), (0.40, 0, z + 0.92), 0.10, "ru_green", sides=14)
        rod((0.40, 0, z + 0.92), (0.46, 0, z + 0.92), 0.105, "black", sides=14)
        block(0.45, 0.42, z + 0.42, 0.28, 0.26, 0.24, m, 0.03)
        for s in (-1, 1):
            smoke(0.35, s * 0.92, z + 0.22, 3, s * 32, gap=0.15)
        marking(-0.62, 0, z + 0.45, 0.34, 0.80, rot=(0, -12, 0))
        aerial(-0.62, 0.5, z + 0.4)


def tos1a_body():
    with metres():
        _t72_hull("ru_camo", skirt="rubber")
        for s in (-1, 1):
            block(-3.45, s * 1.2, 0.55, 0.12, 0.45, 0.50, "gunmetal", 0.03)


def tos1a_turret():
    with metres():
        m, z = "ru_camo", 1.25
        turned(0, 0, z, [(1.25, 0), (1.25, 0.12), (1.05, 0.22)], m, 32)
        for s in (-1, 1):
            side([(-0.95, z + 0.1), (-0.75, z + 0.95), (0.05, z + 0.95), (0.55, z + 0.1)], s * 1.30 - 0.07, s * 1.30 + 0.07, m, 0.03)
        with metres(1, (-0.15, 0, z + 0.98), (0, -9, 0)):  # The box: 24 tubes of 220 mm in three rows
            block(0, 0, -0.52, 3.9, 2.45, 1.02, m, 0.05)
            block(1.95, 0, -0.56, 0.08, 2.52, 1.10, m, 0.02)
            for r in range(3):
                for k in range(8):
                    y, h = -1.03 + k * 0.294, -0.32 + r * 0.31
                    rod((1.97, y, h), (2.03, y, h), 0.128, "steel", sides=14)
                    rod((1.99, y, h), (2.045, y, h), 0.108, "black", sides=14)
            for x in (-1.3, -0.4, 0.5, 1.4):
                block(x, 0, 0.49, 0.10, 2.5, 0.05, "gunmetal", 0.01)
            marking(-0.85, 0, 0.50, 0.72, 1.9)
            marking(0.95, 0, 0.50, 0.72, 1.9)


def gepard_body():
    with metres():
        m = "nato_green"
        tracks(6.9, 3.30, 0.55, 7, 0.66, 0.92, skirt=6.6, skirt_mat=m, skirt_z=0.62, skirt_panels=6, skirt_top=1.10)
        side([(-3.5, 0.6), (-3.55, 1.42), (1.4, 1.46), (3.45, 0.92), (2.9, 0.45), (-3.2, 0.42)], -1.15, 1.15, m)
        for s in (-1, 1):
            side([(-3.5, 1.0), (-3.5, 1.40), (1.4, 1.42), (3.4, 0.98), (3.4, 0.92), (-3.4, 0.95)], s * 1.38 - 0.27, s * 1.38 + 0.27, m, 0.03)
            block(-2.6, s * 0.62, 1.43, 1.2, 0.85, 0.05, "grille", 0.01)
            for i in range(6):
                block(-3.05 + i * 0.18, s * 0.62, 1.47, 0.05, 0.85, 0.03, m, 0)
            block(3.1, s * 1.2, 1.02, 0.10, 0.22, 0.16, "steel", 0.02)
        block(1.9, 0.75, 1.28, 0.75, 0.75, 0.20, m, 0.05)
        hatch(1.75, -0.6, 1.35, 0.28, m)


def gepard_turret():
    with metres():
        m, z = "nato_green", 1.46
        turned(0, 0, z, [(1.30, 0), (1.30, 0.10)], m, 32)
        low = mirror([(1.45, 0.62), (0.95, 0.98), (-1.25, 1.02), (-1.70, 0.75)])
        roof = mirror([(1.05, 0.55), (0.70, 0.82), (-1.15, 0.88), (-1.55, 0.65)])
        loft([[(x, y, z + 0.08) for x, y in low], [(x, y, z + 0.60) for x, y in low], [(x, y, z + 1.02) for x, y in roof]], m, 0.05)
        for s in (-1, 1):  # A 35 mm gun in a big housing on each side
            rod((0, s * 0.95, z + 0.52), (0, s * 1.25, z + 0.52), 0.30, m, sides=20)
            block(0.05, s * 1.42, z + 0.28, 1.75, 0.42, 0.52, m, 0.08)
            gun(0.85, z + 0.55, 3.05, 0.055, y=s * 1.42, mat="gunmetal", muzzle=True)
            rod((0.9, s * 1.42, z + 0.55), (1.75, s * 1.42, z + 0.56), 0.10, m, 0.07, 14)
            smoke(-0.9, s * 1.12, z + 0.30, 4, s * 78, gap=0.15)
        turned(1.40, 0, z + 0.55, [(0.02, 0), (0.42, 0.10), (0.50, 0.22), (0.46, 0.22), (0.05, 0.12)], "steel", 28, rot=(0, 72, 0))
        block(-1.45, 0, z + 0.85, 0.30, 0.34, 0.55, m, 0.05)  # Search radar standing up at the back
        with metres(1, (-1.45, 0, z + 1.55), (0, -10, 0)):
            block(0, 0, 0, 0.16, 1.75, 0.62, m, 0.05)
            block(0.09, 0, 0.08, 0.05, 1.55, 0.46, "grille", 0.01)
        hatch(-0.25, -0.40, z + 1.0, 0.28, m)
        hatch(-0.25, 0.40, z + 1.0, 0.28, m)
        marking(-0.88, 0, z + 1.01, 0.52, 1.35)


def cv90_body():
    with metres():
        m = "se_green"
        tracks(6.3, 3.10, 0.50, 7, 0.60, 0.88, skirt=6.2, skirt_mat=m, skirt_z=0.55, skirt_panels=6, skirt_top=1.15)
        side([(-3.2, 0.55), (-3.25, 1.78), (0.35, 1.78), (3.35, 0.95), (3.2, 0.75), (2.7, 0.45), (-3.0, 0.42)], -1.12, 1.12, m)
        for s in (-1, 1):
            side([(-3.2, 1.0), (-3.2, 1.62), (0.5, 1.62), (3.2, 0.92)], s * 1.34 - 0.24, s * 1.34 + 0.24, m, 0.04)
            block(2.75, s * 1.15, 1.02, 0.10, 0.24, 0.15, "steel", 0.02)
            block(-2.45, s * 0.52, 1.77, 1.15, 0.85, 0.07, m, 0.03)
        for i in range(5):
            block(1.15 + i * 0.16, -0.55, 1.57 - i * 0.044, 0.06, 0.95, 0.06, "grille", 0, rot=(0, 15.5, 0))
        hatch(0.85, 0.62, 1.63, 0.28, m)
        marking(-2.45, 0, 1.84, 0.95, 1.45)


def cv90_turret():
    with metres():
        m, z = "se_green", 1.79
        low = mirror([(1.45, 0.38), (0.75, 1.10), (-0.6, 1.15), (-1.45, 0.92)])
        roof = mirror([(0.85, 0.36), (0.40, 0.86), (-0.55, 0.92), (-1.35, 0.78)])
        loft([[(x, y, z) for x, y in low], [(x, y, z + 0.20) for x, y in low], [(x, y, z + 0.62) for x, y in roof]], m, 0.04)
        block(1.28, 0.05, z + 0.12, 0.50, 0.42, 0.36, m, 0.05)
        gun(1.45, z + 0.32, 2.75, 0.068, y=0.05, mat="gunmetal")
        rod((3.95, 0.05, z + 0.375), (4.25, 0.05, z + 0.38), 0.095, "gunmetal", 0.13, 14)  # Flared flash hider
        hatch(-0.30, 0.42, z + 0.61, 0.30, m)
        hatch(-0.30, -0.42, z + 0.61, 0.28, m)
        block(0.30, -0.45, z + 0.56, 0.45, 0.40, 0.26, m, 0.04)
        block(0.54, -0.45, z + 0.60, 0.03, 0.30, 0.16, "glass", 0)
        for s in (-1, 1):
            smoke(-0.15, s * 1.08, z + 0.32, 6, s * 62, gap=0.13)
        block(-1.55, 0, z + 0.10, 0.35, 1.5, 0.34, "canvas", 0.08)
        marking(-0.95, 0, z + 0.61, 0.45, 1.25)
        aerial(-1.2, 0.65, z + 0.6)
        aerial(-1.2, -0.65, z + 0.6)


def msta_s_body():
    with metres():
        m = "ru_green"
        tracks(6.7, 3.40, 0.56, 6, 0.75, 0.92, skirt=6.2, skirt_mat=m, skirt_z=0.72, skirt_panels=6)
        side([(-3.3, 0.55), (-3.4, 1.15), (-3.2, 1.38), (2.1, 1.38), (3.45, 0.90), (3.0, 0.45), (-3.0, 0.42)], -1.15, 1.15, m)
        for s in (-1, 1):
            side([(-3.3, 1.0), (-3.3, 1.28), (2.2, 1.28), (3.4, 0.86), (3.3, 0.82)], s * 1.42 - 0.28, s * 1.42 + 0.28, m, 0.03)
            turned(3.0, s * 1.1, 1.05, [(0.11, 0), (0.11, 0.14), (0.05, 0.18)], "steel", 12)
        block(-2.85, 0, 1.37, 0.65, 2.1, 0.05, "grille", 0.01)
        hatch(2.0, 0.55, 1.34, 0.30, m)
        block(3.45, 0, 0.55, 0.12, 2.4, 0.42, m, 0.03)


def msta_s_turret():
    with metres():
        m, z = "ru_green", 1.39
        low = mirror([(1.35, 0.85), (0.85, 1.42), (-2.1, 1.48), (-2.45, 1.25)])
        roof = mirror([(0.78, 0.75), (0.50, 1.18), (-2.0, 1.28), (-2.35, 1.10)])
        loft([[(x, y, z) for x, y in low], [(x, y, z + 0.55) for x, y in low], [(x, y, z + 1.28) for x, y in roof]], m, 0.05)
        block(1.35, 0, z + 0.35, 0.75, 0.80, 0.62, m, 0.09)
        with metres(1, (1.5, 0, z + 0.68), (0, -7, 0)):  # The long 152 mm gun, raised a little
            gun(0, 0, 5.6, 0.115, mat=m, extractor=0.58)
            block(5.62, 0, 0.0, 0.62, 0.40, 0.27, "gunmetal", 0.05)
        hatch(-0.35, 0.72, z + 1.27, 0.34, m)
        machine_gun(-0.10, 0.78, z + 1.36, 8)
        hatch(-0.60, -0.72, z + 1.27, 0.30, m)
        block(0.15, -0.72, z + 1.22, 0.40, 0.42, 0.28, m, 0.04)
        turned(-1.75, -0.72, z + 1.26, [(0.30, 0), (0.30, 0.14), (0.20, 0.20)], m, 20)
        block(-2.62, 0, z + 0.25, 0.42, 1.6, 0.72, m, 0.05)
        for s in (-1, 1):
            smoke(1.0, s * 1.12, z + 0.72, 3, s * 30, gap=0.16)
        marking(-1.45, 0.18, z + 1.27, 0.95, 1.15)
        aerial(-2.1, 0.95, z + 1.2)

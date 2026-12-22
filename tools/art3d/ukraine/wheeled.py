"""Wheeled vehicles: armored cars, trucks, wheeled guns and the harvester."""
import math

import kit
from parts import (aerial, block, bricks, cab, gun, hatch, line, loft, machine_gun, marking, metres, mirror, rod, side, smoke, truck_frame,
                   truck_wheel, turned, wheeled_hull)


def kozak_2m_body():
    with metres(5.6):
        m = "ua_pixel"
        for x in (-1.55, 1.65):
            for s in (-1, 1):
                truck_wheel(x, s * 1.02, 0.52, 0.36)
        block(0, 0, 0.50, 5.0, 1.5, 0.30, "black", 0.04)
        cab(2.85, -2.75, 2.25, 0.78, 2.15, m, nose=1.15, slope=0.40, doors=3)
        block(2.25, 0, 1.52, 0.65, 1.1, 0.05, "grille", 0.01, rot=(0, 9, 0))
        block(-2.82, 0, 1.00, 0.10, 1.8, 0.95, m, 0.03)
        turned(-2.95, 0.55, 1.35, [(0.48, -0.12), (0.52, 0), (0.48, 0.12)], "rubber", 22, rot=(0, 90, 0))
        marking(-1.85, 0, 2.14, 0.95, 1.45)
        block(0.95, 0, 2.14, 0.35, 1.5, 0.08, m, 0.02)
        aerial(-2.4, 0.9, 2.1, 1.6)


def kozak_2m_turret():
    with metres(5.6):
        z = 2.16
        turned(0, 0, z, [(0.55, 0), (0.55, 0.10), (0.45, 0.12)], "ua_pixel", 24)
        for a in (-75, -25, 25, 75, 140, 220):  # Open shield around the gunner
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            block(0.56 * c, 0.56 * s, z + 0.08, 0.06, 0.46, 0.44, "ua_pixel", 0.015, rot=(0, 0, a))
        block(0.35, 0, z + 0.36, 0.85, 0.14, 0.18, "gunmetal", 0.02)
        rod((0.6, 0, z + 0.45), (1.70, 0, z + 0.49), 0.045, "gunmetal", sides=10)
        kit.ball(-0.08, 0, z + 0.45, 0.17, "cloth")


def tigr_m_body():
    with metres(5.6):
        m = "ru_green"
        for x in (-1.60, 1.70):
            for s in (-1, 1):
                truck_wheel(x, s * 1.0, 0.50, 0.34)
        block(0, 0, 0.48, 5.0, 1.5, 0.30, "black", 0.04)
        cab(2.80, -2.70, 2.20, 0.75, 1.98, m, nose=1.35, slope=0.30, doors=3)
        block(2.10, 0, 1.52, 0.75, 1.2, 0.05, m, 0.02, rot=(0, 9, 0))
        for s in (-1, 1):
            block(2.1, s * 0.3, 1.55, 0.45, 0.35, 0.05, "grille", 0.01, rot=(0, 9, 0))
        block(-2.80, 0.35, 0.95, 0.35, 1.0, 0.75, m, 0.05)
        turned(-2.90, -0.55, 1.25, [(0.46, -0.12), (0.50, 0), (0.46, 0.12)], "rubber", 22, rot=(0, 90, 0))
        marking(-1.80, 0, 1.97, 1.0, 1.4)
        aerial(-2.4, -0.9, 1.95, 1.7)


def tigr_m_turret():
    with metres(5.6):
        z = 1.99  # Arbalet remote weapon station
        turned(0, 0, z, [(0.46, 0), (0.46, 0.08), (0.30, 0.12)], "ru_green", 24)
        for s in (-1, 1):
            block(0, s * 0.24, z + 0.10, 0.36, 0.08, 0.50, "ru_green", 0.02)
        block(0.22, 0, z + 0.38, 1.0, 0.20, 0.22, "gunmetal", 0.02)
        rod((0.6, 0, z + 0.49), (1.75, 0, z + 0.53), 0.048, "gunmetal", sides=10)
        block(0.02, 0.45, z + 0.30, 0.42, 0.28, 0.32, "ru_green", 0.03)
        block(0.10, -0.42, z + 0.36, 0.34, 0.24, 0.26, "ru_green", 0.03)
        block(0.28, -0.42, z + 0.41, 0.03, 0.16, 0.16, "glass", 0)


def btr4_body():
    with metres():
        m = "ua_pixel"
        for x in (-2.55, -1.10, 0.75, 2.20):
            for s in (-1, 1):
                truck_wheel(x, s * 1.22, 0.56, 0.38)
        wheeled_hull(7.5, 2.80, 0.62, 1.92, m, 1.75, 0.15, 0.32)
        block(3.02, 0, 1.18, 0.06, 1.65, 0.30, "glass", 0.02, rot=(0, -58, 0))
        for s in (-1, 1):
            for i in range(5):  # Bolted side armor
                block(-2.75 + i * 1.02, s * 1.38, 1.02, 0.95, 0.12, 0.55, m, 0.03, rot=(s * 7, 0, 0))
            block(1.75, s * 1.18, 1.45, 0.55, 0.06, 0.30, "glass", 0.02, rot=(s * 16, 0, 0))
            block(3.25, s * 0.85, 1.10, 0.10, 0.22, 0.16, "steel", 0.02)
            block(-2.85, s * 0.45, 1.91, 1.05, 0.72, 0.07, m, 0.03)
            hatch(1.55, s * 0.55, 1.91, 0.28, m)
        block(-1.35, -0.62, 1.91, 0.85, 0.75, 0.06, "grille", 0.01)
        marking(-2.85, 0, 1.98, 0.85, 1.25)


def btr4_turret():
    with metres():
        m, z = "ua_pixel", 1.93  # Unmanned Parus module: 30 mm gun, missiles on one side
        turned(0, 0, z, [(0.85, 0), (0.85, 0.12), (0.70, 0.18)], m, 28)
        loft([[(x, y, z + 0.16) for x, y in mirror([(0.75, 0.30), (0.45, 0.62), (-0.85, 0.66), (-1.05, 0.45)])],
              [(x, y, z + 0.66) for x, y in mirror([(0.50, 0.24), (0.30, 0.46), (-0.80, 0.52), (-0.95, 0.38)])]], m, 0.04)
        gun(0.65, z + 0.45, 2.75, 0.052, mat="gunmetal", muzzle=True)
        block(1.0, 0, z + 0.34, 0.65, 0.24, 0.22, "gunmetal", 0.03)
        block(-0.10, 0.92, z + 0.22, 1.35, 0.50, 0.46, m, 0.04)
        for k in (-0.12, 0.12):
            rod((0.57, 0.92 + k, z + 0.45), (0.60, 0.92 + k, z + 0.45), 0.095, "black", sides=12)
        block(-0.05, -0.86, z + 0.25, 0.75, 0.36, 0.38, m, 0.04)
        turned(-0.45, 0, z + 0.65, [(0.18, 0), (0.18, 0.22), (0.12, 0.28)], m, 18)
        block(-0.30, 0, z + 0.72, 0.05, 0.20, 0.14, "glass", 0)
        for s in (-1, 1):
            smoke(0.45, s * 0.66, z + 0.24, 3, s * 35, gap=0.14)
        marking(-0.78, 0, z + 0.65, 0.32, 0.85)


def bohdana_body():
    with metres(7.4):
        m = "ua_pixel"
        truck_frame(9.0, (-3.4, -2.0, 1.55, 3.15), m, -0.2, 2.15, 0.62, 0.46, 0.80)
        cab(4.65, 2.05, 2.65, 1.00, 2.90, m, nose=0.0, slope=0.28, doors=2)
        block(3.2, 0, 2.88, 0.75, 0.75, 0.10, m, 0.03)
        for x, length in ((1.25, 1.35), (-0.25, 1.45)):  # Ammunition boxes behind the cab
            for s in (-1, 1):
                block(x, s * 0.92, 1.02, length, 0.75, 0.88, m, 0.05)
        block(-2.2, 0, 1.00, 4.3, 2.45, 0.12, m, 0.03)
        turned(-2.65, 0, 1.12, [(0.85, 0), (0.85, 0.16), (0.65, 0.22)], m, 28)
        for s in (-1, 1):
            side([(-3.35, 1.3), (-3.1, 2.35), (-2.4, 2.35), (-1.95, 1.3)], s * 0.55 - 0.08, s * 0.55 + 0.08, m, 0.04)
            rod((-4.35, s * 1.0, 1.55), (-4.55, s * 1.12, 0.35), 0.10, "gunmetal", sides=10)  # Spades for firing
            block(-4.60, s * 1.12, 0.22, 0.55, 0.55, 0.10, "gunmetal", 0.03)
            rod((-2.3, s * 0.32, 2.05), (0.2, s * 0.25, 2.42), 0.09, m, sides=12)
        block(-3.05, 0, 1.72, 1.15, 0.62, 0.62, "gunmetal", 0.05)
        with metres(1, (-2.5, 0, 2.05), (0, -8, 0)):  # 155 mm gun lying over the cab
            gun(0, 0, 7.4, 0.115, mat=m)
            rod((0.1, 0, 0), (2.4, 0, 0.02), 0.17, m, 0.14, 16)
            block(7.35, 0, 0.02, 0.60, 0.40, 0.26, "gunmetal", 0.05)
        for s in (-1, 1):
            marking(0.5, s * 0.92, 1.90, 2.3, 0.55)


def archer_body():
    with metres(7.4):
        m = "se_green"
        truck_frame(9.6, (-2.9, -1.25, 3.0), m, 0.0, 2.15, 0.78, 0.55, 0.95)
        cab(4.65, 2.15, 2.75, 1.15, 2.95, m, nose=0.75, slope=0.25, doors=1)
        block(2.95, -0.55, 2.93, 0.62, 0.62, 0.10, m, 0.02)
        machine_gun(3.0, -0.55, 3.0, 0)
        block(0.95, 0, 1.18, 1.65, 2.65, 0.75, m, 0.06)
        side([(-4.35, 1.15), (-4.45, 2.35), (-2.6, 2.62), (0.0, 2.35), (0.15, 1.15)], -1.32, 1.32, m, 0.09)  # Automatic gun house
        block(-2.95, 0, 2.52, 1.75, 0.65, 0.18, m, 0.05)
        block(1.55, 0, 2.28, 6.1, 0.72, 0.18, m, 0.04, rot=(0, -4, 0))  # Trough that protects the barrel on the road
        with metres(1, (-1.6, 0, 2.45), (0, -5, 0)):
            gun(0, 0, 6.6, 0.12, mat=m, extractor=0.45)
            block(6.6, 0, 0.0, 0.62, 0.42, 0.27, "gunmetal", 0.05)
        for s in (-1, 1):
            rod((-4.35, s * 1.0, 1.5), (-4.75, s * 1.05, 0.55), 0.10, "gunmetal", sides=10)
            marking(-1.85, s * 0.88, 2.50, 2.0, 0.52, rot=(0, 6, 0))
        block(-4.80, 0, 0.35, 0.18, 2.3, 0.45, "gunmetal", 0.04)


def m142_himars_body():
    with metres():
        m = "sand"
        truck_frame(6.8, (-2.35, -1.05, 2.25), m, 0.0, 1.95, 0.58, 0.42, 0.75)
        side([(1.10, 0.95), (1.10, 2.62), (2.75, 2.62), (3.45, 1.85), (3.52, 0.95)], -1.18, 1.18, m, 0.06)  # Armored cab
        for s in (-1, 1):
            block(3.14, s * 0.53, 1.92, 0.05, 0.88, 0.82, "glass", 0.015, rot=(0, -42, 0))
            block(1.95, s * 1.19, 1.85, 0.72, 0.05, 0.48, "glass", 0.01)
            block(3.52, s * 0.88, 1.15, 0.06, 0.28, 0.20, "steel", 0.02)
            block(0.15, s * 0.98, 0.90, 1.35, 0.42, 0.55, m, 0.04)
        for i in range(5):
            block(1.45 + i * 0.24, 0, 2.61, 0.12, 1.5, 0.05, m, 0.01)
        block(3.58, 0, 0.72, 0.16, 2.2, 0.26, "gunmetal", 0.03)
        block(0.62, 0, 1.0, 0.75, 2.1, 1.05, m, 0.05)
        block(-1.65, 0, 0.98, 3.6, 2.2, 0.14, m, 0.03)
        turned(-1.75, 0, 1.12, [(0.75, 0), (0.75, 0.16)], "gunmetal", 28)


def m142_himars_turret():
    with metres():
        m, z = "sand", 1.28
        block(-0.15, 0, z, 2.0, 1.65, 0.20, m, 0.04)
        with metres(1, (-1.35, 0, z + 0.15), (0, -14, 0)):  # Launcher frame that holds one pod of six rockets
            for s in (-1, 1):
                block(1.55, s * 1.12, 0.02, 3.6, 0.14, 1.15, m, 0.04)
            block(-0.10, 0, 0.02, 0.35, 2.3, 1.20, m, 0.05)
            block(1.55, 0, 1.12, 3.4, 2.3, 0.10, m, 0.03)
            block(1.75, 0, 0.12, 3.9, 1.95, 0.92, "canister", 0.03)
            for r in range(2):
                for k in range(3):
                    y, h = -0.60 + k * 0.60, 0.36 + r * 0.44
                    rod((3.70, y, h), (3.73, y, h), 0.20, "ru_green", sides=20)
                    rod((3.72, y, h), (3.75, y, h), 0.165, "rubber", sides=20)
            for x in (0.5, 1.45, 2.4):
                block(x, 0, 1.21, 0.10, 2.3, 0.05, m, 0.01)
            marking(0.98, 0, 1.21, 0.72, 1.7)
            marking(1.93, 0, 1.21, 0.72, 1.7)


def bm21_grad_body():
    with metres():
        m = "ru_green"
        truck_frame(7.0, (-2.55, -1.20, 2.35), m, 0.0, 1.95, 0.58, 0.40, 0.72)
        cab(3.55, 0.95, 2.35, 0.92, 2.40, m, nose=1.40, slope=0.12, doors=1)
        block(2.9, 0, 1.62, 0.85, 1.0, 0.06, "grille", 0.01, rot=(0, 7, 0))
        marking(1.55, 0, 2.39, 0.72, 1.7)
        block(-1.85, 0, 0.94, 3.4, 2.1, 0.14, m, 0.03)
        for s in (-1, 1):
            for x in (-2.55, -1.2):
                block(x, s * 1.05, 1.25, 1.2, 0.45, 0.05, m, 0.02)
        turned(-2.05, 0, 1.08, [(0.70, 0), (0.70, 0.22)], "gunmetal", 24)


def bm21_grad_turret():
    with metres():
        m, z = "ru_green", 1.30
        block(-0.1, 0, z, 1.5, 1.3, 0.35, m, 0.05)
        block(-0.2, 0.95, z + 0.1, 0.75, 0.45, 0.40, m, 0.05)
        with metres(1, (-0.95, 0, z + 0.45), (0, -16, 0)):  # Four rows of ten tubes
            for r in range(4):
                for k in range(10):
                    y, h = -0.79 + k * 0.176, r * 0.176
                    rod((-0.55, y, h), (2.45, y, h), 0.082, m, sides=10)
                    rod((2.44, y, h), (2.47, y, h), 0.062, "black", sides=8)
            for x in (-0.35, 0.75, 2.05):
                block(x, 0, -0.14, 0.09, 1.92, 0.80, "gunmetal", 0.02)
            marking(1.38, 0, 0.60, 0.80, 1.6)
            marking(0.18, 0, 0.60, 0.70, 1.6)


def command_vehicle_body():
    with metres(5.6):
        m = "ua_green"
        truck_frame(8.6, (-3.1, -1.7, 1.75, 3.15), m, 0.0, 2.15, 0.62, 0.46, 0.80)
        cab(4.45, 2.35, 2.70, 1.0, 2.75, m, slope=0.22, doors=1)
        block(3.3, 0, 2.74, 0.9, 1.9, 0.10, m, 0.03)
        block(-1.15, 0, 1.05, 6.2, 2.85, 0.16, "gunmetal", 0.03)
        block(-1.15, 0, 1.20, 6.0, 2.80, 1.95, m, 0.09)  # Command shelter
        for i in range(9):
            for s in (-1, 1):
                block(-3.85 + i * 0.67, s * 1.41, 1.32, 0.09, 0.05, 1.65, m, 0.01)
        for s in (-1, 1):
            block(-2.6, s * 1.42, 2.25, 0.85, 0.05, 0.42, "glass", 0.01)
            marking(-2.25, s * 0.75, 3.14, 2.9, 0.75)
        block(0.95, 0.55, 3.13, 0.85, 1.05, 0.32, "steel", 0.05)  # Air conditioning
        turned(0.95, 0.55, 3.45, [(0.32, 0), (0.32, 0.03)], "grille", 20)
        turned(0.8, -0.75, 3.13, [(0.16, 0), (0.14, 0.28)], "gunmetal", 14)
        turned(0.8, -0.75, 3.55, [(0.05, 0), (0.42, 0.14), (0.50, 0.28), (0.45, 0.28), (0.05, 0.18)], "steel", 28, rot=(18, 38, 0))
        rod((-3.75, 0, 3.1), (-3.75, 0, 5.4), 0.06, "gunmetal", 0.03, 8)
        for h in (4.3, 4.8, 5.2):
            rod((-3.75, -0.5, h), (-3.75, 0.5, h), 0.025, "steel", sides=6)
        block(-4.35, 0, 1.0, 0.30, 1.3, 1.4, m, 0.04)


def combine_harvester_body():
    with metres(6.2):
        body, dark = "combine_yellow", "combine_dark"
        for s in (-1, 1):
            truck_wheel(1.15, s * 1.45, 0.92, 0.72)
            truck_wheel(-2.55, s * 1.25, 0.58, 0.45)
        side([(-3.4, 1.35), (-3.55, 2.35), (-2.9, 3.0), (1.15, 3.0), (1.25, 1.1), (-1.8, 0.75)], -1.25, 1.25, body, 0.10)
        side([(-3.35, 1.55), (-3.4, 2.05), (0.9, 2.05), (0.9, 1.55)], -1.29, 1.29, "team", 0.02)
        block(-0.35, 0, 2.98, 2.3, 2.3, 0.30, body, 0.06, top=(1.12, 1.12))  # Grain tank, open and full
        block(-0.35, 0, 3.20, 2.3, 2.35, 0.10, "grain", 0.05, top=(0.5, 0.5))
        block(-2.35, 0, 2.98, 1.25, 1.9, 0.22, "team", 0.05)
        turned(-2.35, 0.45, 3.2, [(0.40, 0), (0.40, 0.04)], "grille", 22)
        rod((-2.0, -0.7, 3.1), (-2.0, -0.7, 3.75), 0.09, "gunmetal", sides=10)
        rod((0.6, 1.25, 2.95), (-3.3, 1.62, 3.05), 0.17, body, sides=14)  # Unloading pipe folded back
        side([(1.25, 1.75), (1.25, 3.25), (2.25, 3.25), (2.62, 2.5), (2.45, 1.75)], -0.95, 0.95, "glass", 0.07)  # Cab
        block(1.72, 0, 3.24, 1.25, 2.1, 0.13, body, 0.05)
        marking(1.72, 0, 3.36, 0.95, 1.7)
        side([(1.2, 1.1), (1.2, 1.7), (3.35, 0.95), (3.35, 0.45)], -0.55, 0.55, dark, 0.04)
        for y in (-2.72, 2.72):  # Header, 5.5 m wide
            side([(3.0, 0.15), (3.0, 0.95), (3.5, 1.05), (4.55, 0.25), (4.5, 0.12)], y - 0.05, y + 0.05, body, 0.02)
        block(3.15, 0, 0.18, 0.16, 5.4, 0.85, "team", 0.03)
        block(3.9, 0, 0.16, 1.35, 5.4, 0.08, dark, 0.02)
        rod((3.55, -2.6, 0.55), (3.55, 2.6, 0.55), 0.20, dark, sides=14)
        for k in range(6):  # Reel
            a = math.radians(k * 60 + 15)
            x, h = 4.15 + 0.52 * math.cos(a), 1.02 + 0.52 * math.sin(a)
            rod((x, -2.6, h), (x, 2.6, h), 0.035, "combine_red", sides=6)
            for y in (-2.6, -1.3, 0, 1.3, 2.6):
                rod((4.15, y, 1.02), (x, y, h), 0.028, "combine_red", sides=6)
        for i in range(26):
            block(4.62, -2.6 + i * 0.208, 0.18, 0.25, 0.05, 0.04, "steel", 0)
        for s in (-1, 1):
            block(-3.5, s * 0.95, 2.05, 0.06, 0.28, 0.16, "red_lamp", 0.01)

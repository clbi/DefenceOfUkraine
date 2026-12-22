"""Aircraft and drones. Drawn at ground level; the game raises them."""
import math

import kit
from parts import block, line, loft, marking, metres, mirror, plan, rod, side, turned


def _tube(sections, mat, soft=0.02, sides=20):
    """Fuselage from (x, half width, half height, z) sections."""
    loft([[(x, w * math.cos(math.tau * i / sides), z + h * math.sin(math.tau * i / sides)) for i in range(sides)]
          for x, w, h, z in sections], mat, soft)


def bayraktar_tb2_body():
    with metres(7.2):
        m = "ua_grey"
        _tube([(3.0, 0.05, 0.05, 0.95), (2.75, 0.28, 0.24, 0.97), (2.0, 0.42, 0.40, 1.02), (0.4, 0.45, 0.44, 1.05), (-0.9, 0.40, 0.38, 1.05),
               (-1.35, 0.18, 0.20, 1.05)], m)
        for s in (-1, 1):  # Long narrow wings, twelve metres across
            plan([(0.65, 0), (0.55, s * 3.2), (0.32, s * 6.0), (-0.18, s * 6.0), (-0.30, s * 3.2), (-0.42, 0)][::s], 1.18, 1.30, m, 0.03)
            plan([(0.38, s * 5.75), (0.32, s * 6.02), (-0.18, s * 6.02), (-0.22, s * 5.75)][::s], 1.28, 1.50, m, 0.02)
            marking(0.10, s * 3.9, 1.29, 0.62, 1.7)
            rod((-0.2, s * 1.25, 1.18), (-3.5, s * 1.25, 1.18), 0.075, m, 0.055, 12)  # Tail booms
            with metres(1, (-3.35, s * 1.25, 1.16), (s * 52, 0, 0)):  # Inverted V tail
                plan([(0.35, 0), (0.05, 1.95 * -s), (-0.35, 1.95 * -s), (-0.35, 0)][::-s], -0.03, 0.03, m, 0.01)
            rod((0.15, s * 2.0, 0.90), (1.05, s * 2.0, 0.90), 0.085, "gunmetal", sides=12)  # MAM-L bombs
            rod((1.05, s * 2.0, 0.90), (1.20, s * 2.0, 0.90), 0.085, "glass", 0.03, 12)
            for x in (0.2, 0.7):
                block(x, s * 2.0, 0.96, 0.18, 0.03, 0.22, m, 0)
            line([(0.0, s * 0.40, 0.9), (-0.1, s * 0.85, 0.12)], 0.035, "gunmetal")
            turned(-0.1, s * 0.90 - 0.05, 0.15, [(0.15, 0), (0.15, 0.10)], "rubber", 14, rot=(-90, 0, 0))
        marking(0.55, 0, 1.44, 1.1, 0.42)
        turned(1.75, 0, 0.42, [(0.10, 0), (0.20, 0.08), (0.20, 0.26), (0.12, 0.32)], "gunmetal", 18)
        rod((-1.35, 0, 1.05), (-1.55, 0, 1.05), 0.10, "gunmetal", 0.04, 12)
        for a in (25, 205):  # Pusher propeller
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            rod((-1.45, 0, 1.05), (-1.45, 0.82 * c, 1.05 + 0.82 * s), 0.05, "black", 0.03, 8)


def fpv_drone_body():
    with metres(0.62):  # Drawn far larger than life so that it can be seen
        f = "black"
        plan(mirror([(0.13, 0.035), (0.0, 0.045), (-0.12, 0.035)]), 0.085, 0.105, f, 0.004)
        for a in (45, 135, 225, 315):
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            x, y = 0.175 * c, 0.175 * s
            rod((0.03 * c, 0.03 * s, 0.095), (x, y, 0.095), 0.011, f, sides=8)
            turned(x, y, 0.09, [(0.018, 0), (0.018, 0.035), (0.010, 0.042)], "steel", 14)
            for k in range(3):
                t = math.radians(k * 120 + a * 1.7)
                block(x + 0.034 * math.cos(t), y + 0.034 * math.sin(t), 0.128, 0.068, 0.016, 0.004, "combine_red", 0, rot=(0, 0, math.degrees(t)))
        block(-0.01, 0, 0.105, 0.135, 0.050, 0.040, "team", 0.008)  # Battery, taped in the player color
        block(-0.01, 0, 0.146, 0.022, 0.056, 0.004, "rubber", 0)
        block(0.115, 0, 0.100, 0.03, 0.035, 0.035, "gunmetal", 0.005)
        rod((0.13, 0, 0.118), (0.142, 0, 0.12), 0.011, "glass", sides=10)
        rod((-0.12, 0, 0.055), (0.04, 0, 0.055), 0.016, "ru_green", sides=12)  # RPG warhead slung below
        rod((0.04, 0, 0.055), (0.10, 0, 0.055), 0.016, "ru_green", 0.040, 16)
        rod((0.10, 0, 0.055), (0.21, 0, 0.055), 0.040, "ru_green", 0.012, 16)
        rod((0.21, 0, 0.055), (0.24, 0, 0.055), 0.010, "steel", 0.006, 8)
        rod((-0.11, 0.02, 0.10), (-0.17, 0.035, 0.18), 0.004, f, sides=6)


def lancet_body():
    with metres(2.0):
        m = "ru_grey"
        rod((-0.72, 0, 0.30), (0.58, 0, 0.30), 0.075, m, sides=18)
        rod((0.58, 0, 0.30), (0.78, 0, 0.30), 0.075, "gunmetal", 0.045, 18)
        rod((0.78, 0, 0.30), (0.83, 0, 0.30), 0.045, "glass", 0.02, 14)
        for x, span, chord in ((0.28, 0.52, 0.17), (-0.50, 0.40, 0.15)):  # Two X-shaped sets of wings
            for a in (32, 148, 212, 328):
                with metres(1, (x, 0, 0.30), (a, 0, 0)):
                    plan([(chord / 2, 0.05), (chord / 2 - 0.03, span), (-chord / 2, span), (-chord / 2, 0.05)][::-1], -0.010, 0.010,
                         "team" if x > 0 and a in (32, 148) else m, 0.004)
        rod((-0.72, 0, 0.30), (-0.80, 0, 0.30), 0.045, "gunmetal", 0.02, 12)
        for a in (40, 220):
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            rod((-0.78, 0, 0.30), (-0.78, 0.17 * c, 0.30 + 0.17 * s), 0.014, "black", 0.008, 8)


def mi8_body():
    with metres(9.2, (0.22, 0, 0)):
        m = "ua_pixel"
        _tube([(5.0, 0.35, 0.35, 1.55), (4.75, 0.85, 0.80, 1.60), (4.0, 1.18, 1.10, 1.75), (2.6, 1.25, 1.20, 1.85), (-2.4, 1.25, 1.20, 1.85),
               (-4.2, 0.80, 0.85, 2.15), (-5.4, 0.42, 0.45, 2.50), (-10.6, 0.22, 0.25, 2.85)], m, 0.03, 22)
        for s in (-1, 1):
            for x, y, a, w in ((4.62, 0.35, 12, 0.60), (4.28, 0.88, 48, 0.70)):  # Cockpit glass
                block(x, s * y, 1.90, 0.10, w, 0.72, "glass", 0.03, rot=(0, -28, s * a))
            for i in range(5):
                turned(1.9 - i * 0.95, s * 1.22, 2.10, [(0.23, 0), (0.23, 0.06)], "glass", 16, rot=(-s * 78, 0, 0))
            rod((1.4, s * 1.42, 1.05), (-1.9, s * 1.42, 1.05), 0.34, m, sides=16)  # Outside fuel tanks
            rod((3.4, s * 0.48, 3.35), (1.4, s * 0.48, 3.35), 0.36, m, 0.42, 18)  # Engines
            rod((3.42, s * 0.48, 3.35), (3.72, s * 0.48, 3.35), 0.38, "gunmetal", 0.30, 18)
            rod((1.6, s * 0.75, 3.3), (1.3, s * 1.15, 3.35), 0.22, "gunmetal", sides=14)
            rod((-1.8, s * 1.0, 1.1), (-1.8, s * 2.0, 0.42), 0.08, "gunmetal", sides=8)
            turned(-1.8, s * 2.05 - 0.12, 0.42, [(0.42, 0), (0.42, 0.24)], "rubber", 18, rot=(-90, 0, 0))
        side([(1.8, 2.8), (1.6, 3.7), (-1.2, 3.75), (-3.2, 2.7)], -0.62, 0.62, m, 0.14)
        marking(-1.75, 0, 3.10, 1.5, 1.3, rot=(0, -26, 0))
        for s in (-1, 1):
            marking(-0.5, s * 0.9, 2.80, 2.6, 0.40, rot=(-s * 42, 0, 0))
        side([(-9.6, 2.9), (-11.2, 4.9), (-11.8, 4.9), (-11.0, 2.75)], -0.10, 0.10, m, 0.04)  # Tail fin
        plan(mirror([(-8.9, 0.1), (-9.1, 1.3), (-9.7, 1.3), (-9.7, 0.1)]), 2.85, 2.95, m, 0.02)
        for k in range(3):
            a = math.radians(k * 120 + 20)
            rod((-11.45, 0.35, 4.7), (-11.45 + 1.6 * math.cos(a), 0.35, 4.7 + 1.6 * math.sin(a)), 0.10, "black", 0.07, 6)
        turned(0.6, 0, 3.7, [(0.30, 0), (0.24, 0.55), (0.42, 0.60), (0.42, 0.78), (0.15, 0.85)], "gunmetal", 20)
        for k in range(5):  # Five main rotor blades, a little shorter than the real ones
            with metres(1, (0.6, 0, 4.36), (0, 0, k * 72 + 17)):
                block(4.6, 0, 0, 8.4, 0.46, 0.06, "black", 0.01)
                block(8.55, 0, 0.005, 0.5, 0.47, 0.06, "combine_yellow", 0)


def flamingo():
    """FP-5 cruise missile: long body, straight wings and a jet engine on its back. Lies along +x, in tiles."""
    m = "ua_grey"
    rod((-0.55, 0, 0.2), (0.46, 0, 0.2), 0.062, m, sides=24)
    turned(0.46, 0, 0.2, [(0.062, 0), (0.054, 0.06), (0.034, 0.12), (0.006, 0.16)], m, 24, rot=(0, 90, 0))
    rod((-0.62, 0, 0.2), (-0.55, 0, 0.2), 0.036, m, 0.062, 24)
    plan([(0.10, 0.52), (0.10, -0.52), (-0.06, -0.52), (-0.06, 0.52)], 0.19, 0.206, m, 0.004)
    plan([(-0.46, 0.20), (-0.46, -0.20), (-0.57, -0.20), (-0.57, 0.20)], 0.19, 0.203, m, 0.004)
    side([(-0.44, 0.24), (-0.52, 0.43), (-0.60, 0.43), (-0.58, 0.24)], -0.007, 0.007, m, 0.003)
    rod((-0.44, 0, 0.325), (-0.10, 0, 0.325), 0.056, "gunmetal", 0.062, 24)
    rod((-0.11, 0, 0.325), (-0.085, 0, 0.325), 0.052, "black", sides=24)
    block(-0.26, 0, 0.25, 0.18, 0.03, 0.05, m, 0.004)
    rod((-0.80, 0, 0.325), (-0.44, 0, 0.325), 0.004, "furnace", 0.045, 16)
    for y in (-0.44, 0.44):
        marking(0.02, y, 0.208, 0.15, 0.07, 0, 0.006)


def iskander():
    """9M723 ballistic missile: smooth cone with four small fins. Lies along +x, in tiles."""
    turned(-0.45, 0, 0.2, [(0.085, 0), (0.105, 0.02), (0.105, 0.62), (0.088, 0.80), (0.050, 1.02), (0.004, 1.20)], "ru_green", 28, rot=(0, 90, 0))
    for k in range(4):
        with metres(1, (0, 0, 0.2), (k * 90 + 45, 0, 0)):
            side([(-0.44, 0.09), (-0.46, 0.23), (-0.36, 0.23), (-0.24, 0.09)], -0.007, 0.007, "gunmetal", 0.003)
    turned(-0.02, 0, 0.2, [(0.107, 0), (0.107, 0.05)], "plaster", 28, rot=(0, 90, 0))
    rod((-0.50, 0, 0.2), (-0.45, 0, 0.2), 0.080, "black", sides=20)
    rod((-0.95, 0, 0.2), (-0.50, 0, 0.2), 0.006, "furnace", 0.075, 18)

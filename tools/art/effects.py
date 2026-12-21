"""Effects, projectiles and the sand creature. Every animation is a list of frames."""
import math

import numpy as np

import palette as P
from canvas import Sprite, darken, mix, polar

FIRE = [(255, 250, 214), (255, 214, 92), (246, 138, 36), (186, 62, 26), (74, 58, 54)]


def ramp(colors, t):
    t = max(0, min(0.9999, t)) * (len(colors) - 1)
    return mix(colors[int(t)], colors[int(t) + 1], t % 1)


def _explosion(size, count, blobs, seed, debris):
    rng = np.random.default_rng(seed)
    parts = [(rng.uniform(0, 360), rng.uniform(0.05, 0.62), rng.uniform(0.2, 0.42), rng.uniform(0, 0.25))
             for _ in range(blobs)]
    bits = [(rng.uniform(0, 360), rng.uniform(0.6, 0.95)) for _ in range(debris)]
    frames = []
    for i in range(count):
        t = i / (count - 1)
        s = Sprite(size, size, True)
        half = size / 2
        spread = 0.35 + 0.65 * math.sqrt(t)
        for angle, dist, radius, delay in parts:
            age = max(0, t - delay * 0.6) / (1 - delay * 0.6)
            r = half * radius * (0.6 + 1.1 * math.sqrt(age)) * (1 - max(0, age - 0.6) * 1.6)
            x, y = polar(0, 0, half * dist * spread, angle)
            alpha = round(255 * min(1, (1.05 - age) * 1.9))
            if r > 0.4 and alpha > 0:
                s.ellipse(x, y, r, color=(*ramp(FIRE, age * 1.1 + 0.12), alpha))
                if age < 0.6:
                    s.ellipse(x - r * 0.2, y - r * 0.2, r * 0.55, color=(*ramp(FIRE, age * 1.1), alpha))
        for angle, dist in bits:
            if 0 < t < 0.75:
                x, y = polar(0, 0, half * dist * (t / 0.75) ** 0.6, angle)
                s.ellipse(x, y, size * 0.018 + 0.5, color=FIRE[1] if t < 0.4 else FIRE[4])
        frames.append(s)
    return frames


def _puff(size, count, color, opacity, seed, blobs=6, loop=False):
    rng = np.random.default_rng(seed)
    parts = [(rng.uniform(0, 360), rng.uniform(0.1, 0.5), rng.uniform(0.25, 0.42)) for _ in range(blobs)]
    frames = []
    for i in range(count):
        t = i / count if loop else i / (count - 1)
        s = Sprite(size, size, True)
        for k, (angle, dist, radius) in enumerate(parts):
            if loop:  # Swirl in place and return to the start
                x, y = polar(0, 0, size / 2 * dist * (1 + 0.15 * math.sin(2 * math.pi * (t + k / blobs))),
                             angle + 14 * math.sin(2 * math.pi * t + k))
                r, alpha = size / 2 * radius * (1 + 0.12 * math.cos(2 * math.pi * t + k)), opacity
            else:
                x, y = polar(0, 0, size / 2 * dist * (0.4 + 0.8 * t), angle)
                r, alpha = size / 2 * radius * (0.5 + 0.9 * t), opacity * (1 - t) ** 0.8
            if alpha > 4:
                s.ellipse(x, y, r, color=(*color, round(alpha)))
                s.ellipse(x - r * 0.25, y - r * 0.25, r * 0.6, color=(*mix(color, (255, 255, 255), 0.3), round(alpha * 0.6)))
        frames.append(s)
    return frames


def fire():
    frames = []
    for i in range(8):
        s = Sprite(24, 24, True)
        for k in range(5):
            t = (i / 8 + k / 5) % 1
            x = 3.5 * math.sin(k * 2.3) + 1.4 * math.sin(2 * math.pi * t + k)
            r = 5.2 * (1 - t) + 0.6
            s.ellipse(x, 7 - 15 * t, r, color=(*ramp(FIRE, 0.1 + t * 0.8), round(240 * (1 - t * 0.7))))
        frames.append(s)
    return frames


def muzzle_flash():
    frames = []
    for r in (4, 7, 3):
        s = Sprite(16, 16, True)
        s.poly([(-7, -r * 0.25), (-4, -r * 0.7), (-7 + r * 2, 0), (-4, r * 0.7), (-7, r * 0.25)], FIRE[2])
        s.poly([(-7, -r * 0.15), (-5, -r * 0.4), (-7 + r * 1.4, 0), (-5, r * 0.4), (-7, r * 0.15)], FIRE[0])
        frames.append(s)
    return frames


def impact_spark():
    frames = []
    for i in range(4):
        s = Sprite(16, 16, True)
        for a in range(0, 360, 60):
            s.line([polar(0, 0, 0.5 + i * 1.5, a + 15), polar(0, 0, 2.5 + i * 1.5, a + 15)], 1.4 - i * 0.25,
                   (*FIRE[1], 255 - i * 50))
        frames.append(s)
    return frames


def repair_spark():
    frames = []
    for i in range(4):
        s = Sprite(16, 16, True)
        for a in range(0, 360, 90):
            s.line([(0, 0), polar(0, 0, (3, 7, 5, 2)[i], a + i * 22)], 1.1, (150, 236, 255))
        s.ellipse(0, 0, (1.5, 2.4, 1.8, 1)[i], color=(255, 255, 255))
        frames.append(s)
    return frames


def resonance_wave():
    frames = []
    for i in range(6):
        s = Sprite(48, 48, True)
        for k in range(3):
            r = 9 + (i / 6 + k) * 7
            alpha = round(230 * min(1, (30 - r) / 12, (r - 6) / 6))
            s.ring(-12, 0, r, 2.4, (128, 226, 240, max(0, alpha)), start=-38, end=38)
            s.ring(-12, 0, r - 0.6, 0.9, (255, 255, 255, max(0, alpha)), start=-34, end=34)
        frames.append(s)
    return frames


def stealth_shimmer():
    """Outline shimmer shown to the owner of a hidden Shade."""
    frames = []
    for i in range(6):
        s = Sprite(24, 24, True)
        for k in range(3):
            a = i * 20 + k * 120
            s.ring(0, 0, 9, 1.2, (190, 170, 255, 170), start=a, end=a + 60)
        frames.append(s)
    return frames


def projectiles():
    out = {}
    s = Sprite(8, 8, True)
    s.line([(-2.4, 0), (1.6, 0)], 1.6, FIRE[1])
    s.ellipse(1.6, 0, 1, color=FIRE[0])
    out["bullet"] = s
    s = Sprite(12, 12, True)
    s.line([(-4.4, 0), (0, 0)], 1.8, (*FIRE[2], 150))
    s.ellipse(1, 0, 3, 2.2, (58, 54, 52))
    s.ellipse(1.4, -0.5, 1.6, 0.9, P.LAMP)
    out["shell"] = s
    s = Sprite(16, 16, True)
    s.ellipse(1, 0, 6, 4.4, (52, 50, 52))
    s.ellipse(0, -1.2, 3.4, 1.7, P.METAL_LIGHT)
    s.rect(-5, -4, -3, 4, P.HAZARD)
    out["heavy_shell"] = s
    s = Sprite(16, 16, True)
    s.poly([(-5, -1), (-7.6, 0), (-5, 1)], FIRE[1])
    s.rect(-5, -1.3, 4, 1.3, P.METAL_LIGHT)
    s.poly([(4, -1.3), (7, 0), (4, 1.3)], (214, 70, 40))
    for k in (-1, 1):
        s.poly([(-5, k), (-5, k * 3.2), (-2, k)], P.STEEL_DARK)
    out["rocket"] = s
    s = Sprite(48, 48, True)
    s.poly([(-14, -3), (-23, 0), (-14, 3)], FIRE[2])
    s.poly([(-14, -1.6), (-19, 0), (-14, 1.6)], FIRE[0])
    s.rect(-14, -4.4, 11, 4.4, P.METAL_LIGHT)
    s.rect(-14, -4.4, 11, -2.4, (240, 238, 228))
    s.poly([(11, -4.4), (15, -3.4), (20, 0), (15, 3.4), (11, 4.4)], (196, 52, 36))
    s.rect(3, -4.4, 5.5, 4.4, P.HAZARD)
    for k in (-1, 1):
        s.poly([(-14, k * 4), (-17, k * 10), (-12, k * 10), (-6, k * 4)], P.STEEL_DARK)
    out["hammerfall_missile"] = s
    return out


# Ground marks ---------------------------------------------------------------

def _decal(seed, count, draw):
    return [draw(np.random.default_rng(seed + i)) for i in range(count)]


def scorch(rng):
    s = Sprite(32, 32, True)
    for a in range(0, 360, 24):
        s.poly([polar(0, 0, 4, a - 14), polar(0, 0, rng.uniform(8, 14), a), polar(0, 0, 4, a + 14)], (30, 22, 20, 60))
    s.ellipse(0, 0, 8, color=(24, 18, 16, 110))
    s.ellipse(0, 0, 4.4, color=(14, 10, 10, 120))
    return s


def rubble(rng):
    s = Sprite(32, 32, True)
    s.ellipse(0, 0, 14, color=(26, 20, 18, 120))
    for _ in range(14):
        x, y = rng.uniform(-11, 11, 2)
        r = rng.uniform(1.6, 4.2)
        a0 = rng.uniform(0, 90)
        c = (P.METAL, P.METAL_DARK, P.PLASTER, P.STEEL)[rng.integers(4)]
        pts = [polar(x, y, r * rng.uniform(0.7, 1.15), a0 + k * 72) for k in range(5)]
        s.poly([(px + 0.9, py + 1.1) for px, py in pts], P.OUTLINE)
        s.poly(pts, darken(c, rng.uniform(0.6, 1)))
    return s


def track_mark():
    s = Sprite(16, 24, True)
    for sign in (-1, 1):
        for x in range(-8, 8, 4):
            s.rect(x, sign * 8.5 - 2, x + 2, sign * 8.5 + 2, (70, 44, 24, 70))
    return s


def scaffold():
    """Covers one tile of a building under construction."""
    s = Sprite(32, 32)
    s.line([(1, 31), (31, 1)], 1.6, P.STEEL_DARK)
    s.line([(1, 1), (31, 31)], 1.6, P.STEEL_DARK)
    for p in (1.5, 30.5):
        s.line([(p, 0), (p, 32)], 2.4, P.HAZARD)
        s.line([(0, p), (32, p)], 2.4, P.HAZARD)
    s.ellipse(16, 16, 2.4, color=P.METAL_LIGHT)
    return s


# The Maw --------------------------------------------------------------------

CHITIN = (134, 74, 58)
FLESH = (92, 26, 40)


def maw_ripple():
    """Moving mound seen from above. Faces east, loops."""
    frames = []
    for i in range(8):
        t = i / 8
        s = Sprite(96, 96, True)
        for k in range(5):  # Wake arcs drift backward
            d = (k + t) * 9
            alpha = round(150 * (1 - d / 46))
            s.ring(-d + 14, 0, 10 + d * 0.62, 2.6, (*darken(P.SAND, 0.62), alpha), start=100, end=260)
            s.ring(-d + 15.4, 0, 10 + d * 0.62, 1.4, (*darken(P.SAND, 1.2), alpha), start=100, end=260)
        s.ellipse(14, 3, 17, 12, (*darken(P.SAND, 0.6), 150))
        for k in range(6):
            f = k / 6
            s.ellipse(14 - f * 3, -f * 4, 16 * (1 - f * 0.8), 11 * (1 - f * 0.8), darken(P.SAND, 0.9 + f * 0.32))
        for k in range(3):  # Back ridges breaking the surface
            x = 6 + k * 7 + 1.5 * math.sin(2 * math.pi * (t + k / 3))
            s.poly([(x - 2.5, 0), (x + 3, -3.4), (x + 4, 0), (x + 3, 2.6)], CHITIN)
        frames.append(s)
    return frames


def _pit(s, radius):
    s.ellipse(0, 0, radius + 5, color=(*darken(P.SAND, 1.15), 190))
    for k in range(6):
        f = k / 6
        s.ellipse(f * 0.8, f * 0.8, radius * (1 - f * 0.55), color=darken(P.SAND, 0.86 - f * 0.55))


def maw_warning():
    """The ground sinks under the target just before the strike."""
    frames = []
    for i in range(8):
        t = (i + 1) / 8
        s = Sprite(96, 96, True)
        _pit(s, 8 + 26 * t)
        for k in range(10):
            r = (8 + 26 * t) * (1 - ((k * 0.37 + t * 1.6) % 1) * 0.8)
            s.ellipse(*polar(0, 0, r, k * 36 + t * 80), 1.6, color=darken(P.SAND, 1.12))
        frames.append(s)
    return frames


def _jaws(s, opening, reach):
    """Five hooked jaw plates around a throat. opening: 0 shut, 1 wide."""
    s.ellipse(0, 0, 6 + 17 * opening, color=darken(FLESH, 0.45))
    s.ellipse(0, 0, 3 + 11 * opening, color=(18, 6, 12))
    for k in range(5):
        a = k * 72 - 90
        base, tip = reach, reach * (0.04 + 0.62 * opening)
        for width, tone, shift in ((25, 0.45, 1.6), (23, 1.0, 0), (12, 1.32, -0.8)):
            pts = [polar(0, 0, base * 0.9, a - width), polar(0, 0, base * 1.05, a),
                   polar(0, 0, base * 0.9, a + width), polar(0, 0, (base + tip) / 2, a + width * 0.75),
                   polar(0, 0, tip, a), polar(0, 0, (base + tip) / 2, a - width * 0.75)]
            s.poly([(x + shift, y + shift) for x, y in pts], darken(CHITIN, tone))
        for side in (-1, 1):  # Teeth along each plate
            for f in (0.3, 0.55):
                r = tip + (base - tip) * f
                b = a + side * 24 * (0.3 + f)
                s.poly([polar(0, 0, r + 2.4, b), polar(0, 0, r - 3.4, b + side * 7), polar(0, 0, r - 1.2, b - side * 2)],
                       (238, 224, 196))
        s.ellipse(*polar(0, 0, base * 0.86, a), 1.7, color=P.CRYSTAL_LIGHT)


def maw_bite():
    """Bursts out, snaps shut on frame 7 (swallow the unit here), then sinks."""
    opening = [0.25, 0.7, 1, 1, 0.92, 0.6, 0.25, 0, 0, 0.05, 0.1, 0.1]
    reach = [16, 26, 34, 37, 37, 36, 34, 33, 31, 25, 16, 0]
    frames = []
    for i, (o, r) in enumerate(zip(opening, reach)):
        s = Sprite(96, 96, True)
        _pit(s, 34 - max(0, i - 8) * 6)
        if r:
            _jaws(s, o, r)
        if i in (1, 2, 3, 7, 8):  # Thrown sand
            for k in range(14):
                d = 30 + (i % 7) * 3.5 + (k * 7 % 5)
                s.ellipse(*polar(0, 0, d, k * 25.7 + i * 9), 2.4 - (i % 7) * 0.3, color=darken(P.SAND, 1.12))
        frames.append(s)
    return frames


def build():
    """Return name -> (frames, fps, loops, outline)."""
    out = {
        "explosion_small": (_explosion(32, 8, 9, 101, 6), 20, False, False),
        "explosion_medium": (_explosion(64, 12, 15, 102, 12), 20, False, False),
        "explosion_large": (_explosion(128, 16, 26, 103, 22), 20, False, False),
        "muzzle_flash": (muzzle_flash(), 30, False, False),
        "impact_spark": (impact_spark(), 24, False, False),
        "repair_spark": (repair_spark(), 12, True, False),
        "smoke": (_puff(24, 8, (92, 86, 84), 190, 104), 10, False, False),
        "dust": (_puff(24, 6, darken(P.SAND, 1.1), 150, 105), 12, False, False),
        "gas_cloud": (_puff(64, 8, (112, 186, 84), 105, 106, 11, loop=True), 8, True, False),
        "fire": (fire(), 12, True, False),
        "resonance_wave": (resonance_wave(), 20, True, False),
        "shade_shimmer": (stealth_shimmer(), 10, True, False),
        "scorch": (_decal(200, 4, scorch), 0, False, False),
        "rubble": (_decal(300, 4, rubble), 0, False, False),
        "track_mark": ([track_mark()], 0, False, False),
        "scaffold": ([scaffold()], 0, False, False),
    }
    for name, sprite in projectiles().items():
        out[name] = ([sprite], 0, False, name != "bullet")
    return out


def sand_beast():
    return {
        "sand_beast_ripple": (maw_ripple(), 10, True, False),
        "sand_beast_warning": (maw_warning(), 8, False, False),
        "sand_beast_bite": (maw_bite(), 14, False, False),
    }

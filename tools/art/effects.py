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


def bullet():
    s = Sprite(8, 8, True)
    s.line([(-2.4, 0), (1.6, 0)], 1.6, FIRE[1])
    s.ellipse(1.6, 0, 1, color=FIRE[0])
    return s


def build():
    """Return name -> (frames, fps, loops, outline)."""
    return {
        "bullet": ([bullet()], 0, False, False),
        "explosion_small": (_explosion(32, 8, 9, 101, 6), 20, False, False),
        "explosion_medium": (_explosion(64, 12, 15, 102, 12), 20, False, False),
        "explosion_large": (_explosion(128, 16, 26, 103, 22), 20, False, False),
        "muzzle_flash": (muzzle_flash(), 30, False, False),
        "impact_spark": (impact_spark(), 24, False, False),
        "repair_spark": (repair_spark(), 12, True, False),
        "smoke": (_puff(24, 8, (92, 86, 84), 190, 104), 10, False, False),
        "dust": (_puff(24, 6, (214, 172, 112), 150, 105), 12, False, False),
        "gas_cloud": (_puff(64, 8, (112, 186, 84), 105, 106, 11, loop=True), 8, True, False),
        "fire": (fire(), 12, True, False),
        "resonance_wave": (resonance_wave(), 20, True, False),
        "shade_shimmer": (stealth_shimmer(), 10, True, False),
    }

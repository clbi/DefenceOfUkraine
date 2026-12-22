"""Ground pictures for Ukraine and western Russia in late summer. They repeat every 16 tiles."""
import sys
from pathlib import Path

import numpy as np

sys.path.append(str(Path(__file__).resolve().parents[1]))
from terrain import N, color, light, noise, smooth, stones  # noqa: E402

GRASS, DRY, EARTH, MUD, GRAVEL = (86, 86, 52), (126, 111, 70), (74, 60, 43), (62, 49, 36), (112, 106, 95)


def blades(seed, length=5.0):
    """Fine upright grain that reads as grass from above."""
    return 0.6 * noise(0.75, seed, length * 0.5) + 0.4 * noise(0.9, seed + 1, length * 0.28)


def grass():
    """Steppe: tufts of green and dry grass with bare spots of black soil."""
    tufts = noise(5, 101) * 0.6 + noise(2.2, 102) * 0.5
    grain = blades(103)
    h = tufts * 1.7 + grain * 0.8 + noise(60, 105) * 3
    b = light(h, 0.30, 0.5, 14, 0.30) * (1 + 0.10 * grain + 0.05 * noise(24, 106))
    dry = smooth(-0.3, 1.5, noise(46, 107) + 0.45 * noise(9, 108) + 0.25 * tufts)
    ground = color(GRASS, b, dry * 0.85, DRY)
    bare = smooth(1.15, 1.9, noise(20, 109) + 0.55 * noise(4, 110) - 0.2 * tufts)[..., None]
    soil = color(EARTH, light(stones(420, 1, 3, 111) + noise(3, 112) * 0.8, 0.3, 0.5, 8, 0.3))
    flowers = (noise(1.1, 113) > 3.3) & (noise(30, 114) > 0.4)
    ground[flowers] = (176, 164, 120)
    return ground * (1 - bare * 0.8) + soil * bare * 0.8


def mud():
    """Churned black soil with ruts full of water."""
    y, x = np.mgrid[0:N, 0:N]
    warp = noise(50, 121) * 1.5 + noise(14, 122) * 0.35
    across = np.sin(2 * np.pi * (x * 5 + y * 20) / N + warp)
    ruts = -np.exp(-((np.abs(across) - 0.55) / 0.16) ** 2) * smooth(0.0, 1.3, noise(55, 123))
    cleats = np.sin(2 * np.pi * (x * 128 - y * 32) / N) * (ruts < -0.45)
    h = ruts * 6 + noise(6, 124) * 2.0 + noise(2.0, 125) * 0.9 + cleats * 0.7 + noise(40, 126) * 3
    b = light(h, 0.34, 0.5, 16, 0.40) * (1 + 0.05 * noise(0.8, 127))
    out = color(MUD, b, 0.5 * smooth(0.2, 1.8, noise(34, 128)), (92, 74, 54))
    low = h - noise(22, 129) * 1.4
    wet = smooth(-6.0, -7.4, low)[..., None]
    sky = color((86, 94, 98), 1 + 0.16 * noise(18, 130, 6))
    return out * (1 - 0.8 * wet) + sky * 0.8 * wet


def yard():
    """Packed earth and gravel, firm enough to build on, with old tyre marks."""
    y, x = np.mgrid[0:N, 0:N]
    h = stones(5200, 0.9, 2.6, 141) + noise(2, 142) * 0.6 + noise(50, 143) * 3
    b = light(h, 0.32, 0.5, 8, 0.34) * (1 + 0.06 * noise(0.8, 144) + 0.05 * noise(12, 145))
    out = color(GRAVEL, b, 0.62 * smooth(-0.6, 1.5, noise(28, 146) + 0.4 * noise(5, 147)), (98, 82, 60))
    track = np.sin(2 * np.pi * (x * 3 + y * 1) / N + noise(90, 148) * 1.4)
    pressed = np.exp(-((np.abs(track) - 0.13) / 0.045) ** 2) * smooth(-0.2, 1.0, noise(70, 149))
    out *= (1 - 0.22 * pressed)[..., None]
    weeds = (smooth(1.2, 2.0, noise(13, 150) + 0.7 * noise(3, 151)) * 0.75)[..., None]
    return out * (1 - weeds) + color(GRASS, b * (1 + 0.12 * blades(152))) * weeds


def litter():
    """The floor under trees: fallen leaves, moss and roots."""
    h = noise(3, 161) * 1.6 + noise(1.1, 162) * 0.8 + stones(160, 1.5, 5, 163)
    b = light(h, 0.32, 0.5, 14, 0.4) * (1 + 0.10 * noise(0.8, 164))
    return color((54, 47, 32), b, 0.7 * smooth(-0.2, 1.4, noise(20, 165)), (50, 58, 30))


def debris():
    """Streets of a shelled town: cracked asphalt under brick dust and broken concrete."""
    chunks = stones(1500, 1.0, 5.5, 171)
    h = chunks + noise(4, 172) * 1.2 + noise(40, 173) * 3
    cracks = np.minimum(np.abs(noise(20, 174)), np.abs(noise(11, 175)) * 1.4)
    b = light(h, 0.36, 0.5, 14, 0.42) * (1 + 0.07 * noise(0.8, 176)) * (1 - 0.35 * (1 - smooth(0.0, 0.08, cracks)))
    out = color((86, 82, 77), b, 0.6 * smooth(0.0, 1.5, noise(16, 177) + 0.5 * noise(3, 178)), (116, 76, 58))
    burnt = (0.55 * smooth(0.9, 2.0, noise(34, 179)))[..., None]
    return out * (1 - burnt) + np.array((24, 22, 21), np.float32) * burnt


def bank():
    """Side of a river bank: layers of clay with roots."""
    return color((92, 72, 50), 1 + 0.16 * noise(26, 181, 2.4) + 0.14 * noise(3.0, 182, 14) + 0.06 * noise(0.8, 183))


def water():
    """Two sets of ripples in red and green for the moving water, depth variation in blue."""
    a = noise(5, 191, 2.6) * 0.6 + noise(2.2, 192, 1.3) * 0.45 + noise(14, 193, 8) * 0.5
    c = noise(4, 194, 6) * 0.5 + noise(1.8, 195, 2.4) * 0.5 + noise(12, 196, 16) * 0.5
    return np.dstack([np.clip(128 + 40 * p, 0, 255) for p in (a, c, noise(60, 197))])


# File name -> picture. The first six replace the desert's, the others belong to new terrain kinds.
GROUND = {"sand": grass, "dunes": mud, "rock": yard, "mountain": litter, "cliff": bank, "town": debris, "water": water}


def strip(tiles, rgb, seed):
    """Part of a road, 16 tiles long and lying along x: color, and distance from the middle in tiles."""
    y, x = np.mgrid[0:tiles * 64, 0:N]
    across = (y + 0.5) / 64 - tiles / 2
    part = slice(0, tiles * 64)
    cracks = np.minimum(np.abs(noise(24, seed)), np.abs(noise(15, seed + 1)) * 1.5)[part]
    b = (1 + 0.07 * noise(0.8, seed + 2) + 0.06 * noise(7, seed + 3) + 0.06 * noise(46, seed + 4))[part]
    b = b * (1 - 0.28 * (1 - smooth(0.0, 0.05, cracks)))
    return np.array(rgb, np.float32) * b[..., None], x / 64, across, part


def paint_line(out, mask, seed, strength=0.75, rgb=(205, 203, 192)):
    """Worn road paint."""
    worn = np.clip(mask * strength * (0.75 + 0.35 * noise(3, seed)[:out.shape[0]]), 0, 1)[..., None]
    return out * (1 - worn) + np.array(rgb, np.float32) * worn


def frayed(out, across, half, part, seed):
    """Mud and grass creep in over the edges."""
    rim = half - np.abs(across) + 0.10 * noise(5, seed)[part] + 0.05 * noise(1.6, seed + 1)[part]
    dirt = (0.65 * (1 - smooth(0.05, 0.45, rim)))[..., None]
    out = out * (1 - dirt) + np.array((82, 70, 50), np.float32) * dirt
    return np.clip(np.dstack([out, 255 * smooth(0.0, 0.10, rim)]), 0, 255)


def highway():
    """Asphalt with a dashed line in the middle, four tiles wide with its verge."""
    out, x, across, part = strip(4, (88, 87, 85), 301)
    for lane in (-0.95, -0.42, 0.42, 0.95):  # Wheel tracks
        out *= (1 - 0.13 * np.exp(-((across - lane) / 0.15) ** 2))[..., None]
    out = paint_line(out, (np.abs(across) < 0.045) & (x % 2 < 1.15), 311)
    out = paint_line(out, np.abs(np.abs(across) - 1.42) < 0.035, 312)
    return frayed(out, across, 1.72, part, 321)


def runway():
    """Concrete plates with a broad dashed line, six tiles wide."""
    out, x, across, part = strip(6, (128, 126, 119), 331)
    joint = np.minimum(np.abs((x + 0.5) % 1 - 0.5), np.abs((across + 0.5) % 1 - 0.5))
    out *= (1 - 0.30 * (1 - smooth(0.012, 0.045, joint)))[..., None]
    rubber = np.exp(-((np.abs(across) - 0.45) / 0.35) ** 2) * smooth(-0.4, 1.4, noise(60, 341)[part])
    out *= (1 - 0.32 * rubber)[..., None]
    out = paint_line(out, (np.abs(across) < 0.09) & (x % 4 < 2.4), 342, 0.9)
    out = paint_line(out, np.abs(np.abs(across) - 2.55) < 0.06, 343, 0.9)
    return frayed(out, across, 2.85, part, 351)


ROADS = {"highway": highway, "runway": runway}


def slabs():
    """Four tiles of precast road plates, 64 px each, with mud in the joints and one broken corner."""
    out = np.zeros((64, 256, 4), np.float32)
    grain, stain, rag = noise(0.8, 71), noise(9, 72), noise(2.2, 73)
    crack = np.abs(noise(26, 74))
    y, x = np.mgrid[0:64, 0:64] - 31.5
    for v in range(4):
        part = (slice(v * 200, v * 200 + 64), slice(v * 130, v * 130 + 64))
        joint = np.abs(x) if v % 2 else np.abs(y)  # Two plates side by side, or one above the other
        rim = np.minimum(31.5 - np.maximum(np.abs(x), np.abs(y)), joint)
        light = 1 + 0.045 * grain[part] + 0.075 * stain[part] - 0.20 * (1 - smooth(0.0, 0.035, crack[part])) * (v in (1, 2))
        light *= 0.72 + 0.28 * smooth(0.3, 2.2, rim)
        light += 0.07 * (smooth(1.6, 2.6, rim) - smooth(3.0, 4.2, rim))
        across, along = (y, x) if v % 2 else (x, y)
        for a in (-20, 20):  # Lifting eyes
            for b in (-16, 16):
                light -= 0.30 * (1 - smooth(1.2, 2.2, np.hypot(across - a, along - b)))
        broken = smooth(0, 5, np.hypot(x - 32, y + 32) - 13 - 2.5 * rag[part]) if v == 3 else 1
        mud = np.clip((1 - smooth(-0.5, 3.0, rim + rag[part] * 1.1)) * 0.75 + 0.20 * smooth(0.6, 1.8, stain[part]) + (1 - broken), 0, 1)[..., None]
        rgb = np.array([122, 119, 111], np.float32) * light[..., None]
        out[:, v * 64:v * 64 + 64, :3] = rgb * (1 - mud) + np.array([72, 63, 50], np.float32) * (1 + 0.10 * grain[part][..., None]) * mud
        out[:, v * 64:v * 64 + 64, 3] = 255 * (0.35 + 0.65 * smooth(0, 2.0, rim + rag[part] * 0.8 + 0.4 + (joint < 3) * 3)) * (0.3 + 0.7 * broken)
    return np.clip(out, 0, 255)

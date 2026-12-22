"""Ground pictures for the terrain shader. Everything repeats seamlessly every 16 tiles."""
from pathlib import Path

import numpy as np
from PIL import Image

ART_UI = Path(__file__).resolve().parents[2] / "game/assets/art/ui"
N = 1024  # 16 tiles of 64 px
LIGHT = (0.93, 0.37)  # Direction the light travels on screen: right and a little down

SAND, DUNE, ROCK, MOUNTAIN, CLIFF = (150, 117, 82), (163, 127, 87), (88, 77, 71), (70, 60, 57), (78, 58, 48)


def noise(sx, seed, sy=None):
    """Smooth noise with mean 0 and deviation 1."""
    sy = sy or sx
    f = np.fft.fftfreq(N)
    white = np.fft.fft2(np.random.default_rng(seed).standard_normal((N, N)))
    out = np.fft.ifft2(white * np.exp(-2 * np.pi**2 * ((f[None] * sx) ** 2 + (f[:, None] * sy) ** 2))).real
    return ((out - out.mean()) / out.std()).astype(np.float32)


def ridged(scale, seed, octaves=4):
    """Sharp mountain ridges."""
    total = sum((1 - np.minimum(np.abs(noise(scale / 2**i, seed + i)), 1.6)) / 1.8**i for i in range(octaves))
    return total.astype(np.float32)


def smooth(lo, hi, x):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def light(height, strength=0.36, slope=0.55, reach=48, shadow=0.45):
    """Shade a height map in pixels: slope light, cast shadows and dark hollows."""
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / 2
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / 2
    lit = 1 + np.clip((gx * LIGHT[0] + gy * LIGHT[1]) * strength, -0.5, 0.6)
    blocked = np.zeros_like(height)
    for step in range(2, reach, 2):
        shifted = np.roll(height, (round(step * LIGHT[1]), round(step * LIGHT[0])), (0, 1))
        blocked = np.maximum(blocked, shifted - height - step * slope)
    lit *= 1 - shadow * smooth(0, 3, blocked)
    f = np.fft.fftfreq(N)
    blur = np.exp(-2 * np.pi**2 * 14**2 * (f[None] ** 2 + f[:, None] ** 2))
    hollow = np.fft.ifft2(np.fft.fft2(height) * blur).real - height
    return lit * (1 - 0.35 * np.clip(hollow / 12, -0.4, 1))


def stones(count, lo, hi, seed):
    """Height map of scattered stones."""
    rng = np.random.default_rng(seed)
    h = np.zeros((N, N), np.float32)
    for x, y, r, k in zip(rng.integers(0, N, count), rng.integers(0, N, count), lo + (hi - lo) * rng.random(count) ** 3,
                          rng.uniform(0.55, 1.0, count)):
        n = int(r) + 2
        g = np.arange(-n, n + 1)
        d = 1 - (g[None] / r) ** 2 - (g[:, None] / (r * k)) ** 2
        iy, ix = np.ix_((y + g) % N, (x + g) % N)
        h[iy, ix] = np.maximum(h[iy, ix], r * np.sqrt(np.clip(d, 0, 1)))
    return h


def color(base, brightness, tint=0.0, toward=(0, 0, 0)):
    base, toward = np.array(base, np.float32), np.array(toward, np.float32)
    t = np.broadcast_to(np.asarray(tint, np.float32), (N, N))[..., None]
    return np.clip((base * (1 - t) + toward * t) * brightness[..., None], 0, 255)


def sand():
    y, x = np.mgrid[0:N, 0:N]
    warp = noise(44, 1) * 1.8 + noise(15, 2) * 0.5
    ripple = np.sin(2 * np.pi * (x * 12 + y * 44) / N + warp * 2.2) * smooth(-0.6, 1.0, noise(60, 6))
    h = noise(70, 3) * 6 + ripple * 1.0 + stones(150, 1.2, 5, 5) + noise(1.0, 7) * 0.12
    b = light(h) * (1 + 0.035 * noise(0.8, 8) + 0.05 * noise(24, 4))
    return color(SAND, b, 0.40 * smooth(0.0, 1.8, noise(80, 9)), (112, 84, 62))


def dunes():
    y, x = np.mgrid[0:N, 0:N]
    phase = (x * 5 + y * 9) / N + noise(56, 21) * 0.30 + noise(20, 22) * 0.05
    t = phase % 1
    crest = np.where(t < 0.74, (t / 0.74) ** 1.4, (1 - t) / 0.26)
    ripple = np.sin(2 * np.pi * (x * 60 - y * 22) / N + noise(30, 24) * 2)
    b = light(crest * 26 + ripple * 0.5 * (t < 0.74), 0.30, 0.6, 60, 0.35)
    return color(DUNE, b * (1 + 0.03 * noise(0.8, 23)), 0.3 * smooth(0, 1.6, noise(70, 25)), (120, 90, 64))


def rock():
    h = ridged(46, 11, 5) * 9 + noise(80, 16) * 5 + stones(260, 1.5, 9, 18)
    cracks = np.minimum(np.abs(noise(26, 51)), np.abs(noise(17, 52)) * 1.3)
    b = light(h, 0.34, 0.5) * (1 + 0.05 * noise(0.8, 17) + 0.06 * noise(5, 15))
    b *= 1 - 0.28 * (1 - smooth(0.0, 0.10, cracks)) * smooth(0.0, 1.2, noise(40, 53))
    dust = smooth(0.1, 1.9, noise(40, 19) + 0.35 * noise(6, 20)) * 0.60
    return color(ROCK, b, dust, (134, 105, 76))


def mountain():
    h = ridged(64, 31, 6) * 34 + noise(90, 37) * 10
    b = light(h, 0.26, 0.55, 90, 0.55) * (1 + 0.05 * noise(0.8, 33))
    top = smooth(30, 75, h)
    b *= 0.80 + 0.45 * top
    return color(MOUNTAIN, b, 0.35 * smooth(0.4, 1.8, noise(30, 34)) * (1 - top), (120, 94, 70))


def cliff():
    """Strata and vertical cracks for the south faces."""
    b = 1 + 0.16 * noise(26, 41, 2.4) + 0.20 * noise(3.4, 42, 24) + 0.06 * noise(0.8, 43)
    return color(CLIFF, b)


def wobble():
    """Red and green bend the terrain borders, blue is large-scale variation."""
    parts = [noise(13, 61) * 0.7 + noise(4, 62) * 0.4, noise(30, 63), noise(100, 64)]
    return np.dstack([np.clip(128 + 42 * p, 0, 255) for p in parts])


def slabs():
    """Four worn foundation plates of one tile, with ragged edges."""
    out = np.zeros((64, 256, 4), np.float32)
    grain, stain, rag = noise(0.8, 71), noise(7, 72), noise(2.2, 73)
    crack = np.minimum(np.abs(noise(16, 74)), np.abs(noise(9, 75)) * 1.5)
    g = np.abs(np.arange(64) - 31.5)
    edge = np.maximum(g[None], g[:, None]) + 0.6 * np.minimum(g[None], g[:, None]) * (np.minimum(g[None], g[:, None]) > 26)
    for v in range(4):
        part = (slice(v * 200, v * 200 + 64), slice(v * 130, v * 130 + 64))
        b = 1 + 0.05 * grain[part] + 0.13 * stain[part] - 0.35 * (1 - smooth(0.02, 0.10, crack[part]))
        b *= 1 - 0.30 * smooth(26, 31, edge)
        b[2:4, 4:60] *= 1.22
        dust = (smooth(20, 32, edge + rag[part] * 3) * 0.6)[..., None]
        rgb = np.array([92, 88, 83], np.float32) * (1 - dust) + np.array([128, 101, 74], np.float32) * dust
        out[:, v * 64:v * 64 + 64, :3] = rgb * b[..., None]
        out[:, v * 64:v * 64 + 64, 3] = 255 * (1 - 0.8 * smooth(29.5, 32.5, edge + rag[part] * 1.3))
    return np.clip(out, 0, 255)


def scorch():
    """Four burn marks, 96 px each."""
    out = np.zeros((96, 384, 4), np.float32)
    y, x = np.mgrid[0:96, 0:96] - 47.5
    for v in range(4):
        n1 = noise(6, 81)[v * 200:v * 200 + 96, v * 200:v * 200 + 96]
        n2 = noise(2, 82)[v * 200:v * 200 + 96, v * 200:v * 200 + 96]
        d = np.hypot(x, y) / 44 + 0.13 * n1 + 0.05 * n2
        out[:, v * 96:v * 96 + 96, :3] = (18, 13, 11)
        out[:, v * 96:v * 96 + 96, 3] = 205 * (1 - smooth(0.25, 0.95, d))
    return out


def track_mark():
    out = np.zeros((48, 32, 4), np.float32)
    out[..., :3] = (46, 31, 21)
    for row in (6, 34):
        for x in range(0, 32, 8):
            out[row:row + 8, x:x + 4, 3] = 70
            out[row + 1:row + 7, x + 4:x + 8, 3] = 34
    return out


GROUND = {"sand": sand, "dunes": dunes, "rock": rock, "mountain": mountain, "cliff": cliff, "wobble": wobble}


def picture(array):
    return Image.fromarray(np.clip(array, 0, 255).astype(np.uint8))

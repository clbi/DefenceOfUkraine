"""Terrain atlases built from noise that repeats every 128 px (4x4 tiles)."""
import numpy as np
from PIL import Image, ImageDraw

import palette as P
from canvas import darken, mix

T, N = 32, 128
LIGHT = np.array([-0.7071, -0.7071])


def noise(sigma_x, seed, sigma_y=None):
    """Seamless smooth noise, mean 0 and deviation 1."""
    sigma_y = sigma_y or sigma_x
    white = np.random.default_rng(seed).standard_normal((N, N))
    f = np.fft.fftfreq(N)
    blur = np.exp(-2 * np.pi**2 * ((f[None, :] * sigma_x) ** 2 + (f[:, None] * sigma_y) ** 2))
    out = np.fft.ifft2(np.fft.fft2(white) * blur).real
    return (out - out.mean()) / out.std()


def smooth(lo, hi, x):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def relief(height):
    """Light a height map from the north-west."""
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / 2
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / 2
    return gx * -LIGHT[0] + gy * -LIGHT[1]


def colorize(base, brightness):
    return np.array(base, float)[None, None] * brightness[..., None]


def sand_texture():
    y, x = np.mgrid[0:N, 0:N]
    ripple = np.sin(2 * np.pi * (x + 3 * y) / 32 + noise(9, 2) * 1.6)
    b = 1 + 0.028 * noise(14, 1) + 0.02 * ripple + 0.018 * noise(0.5, 3)
    return colorize(P.SAND, b)


def rock_texture():
    cracks = np.abs(noise(5, 11))
    b = 1 + 0.05 * noise(8, 12) + 0.05 * relief(noise(2, 13) * 3) + 0.03 * noise(0.5, 14)
    b -= 0.16 * (1 - smooth(0.02, 0.09, cracks))
    return colorize(P.ROCK, b)


def dune_texture():
    y, x = np.mgrid[0:N, 0:N]
    phase = (x + 2 * y) / 32 + noise(12, 21) * 0.22
    t = phase % 1
    crest = np.where(t < 0.72, t / 0.72, (1 - t) / 0.28)  # Long lit slope, short dark lee
    b = 0.9 + 0.2 * crest - 0.17 * smooth(0.74, 0.86, t) * (1 - smooth(0.9, 1.0, t)) + 0.015 * noise(0.5, 23)
    return colorize(P.DUNE, b)


def mountain_texture():
    ridges = -np.abs(noise(8, 31)) * 9 - np.abs(noise(4, 32)) * 4
    b = np.clip(1 + 0.42 * relief(ridges), 0.45, 1.75) + 0.04 * noise(0.5, 33)
    b += 0.25 * smooth(-1.6, 0, ridges)
    return colorize(P.MOUNTAIN, b)


def _corner_field(mask):
    """Blend the four corner cells and return the field and its gradient."""
    u = (np.arange(T) + 0.5) / T
    w = u * u * (3 - 2 * u)
    dw = 6 * u * (1 - u) / T
    tl, tr, bl, br = (float(bool(mask & b)) for b in (1, 2, 4, 8))
    wx, wy = w[None, :], w[:, None]
    f = (tl * (1 - wx) + tr * wx) * (1 - wy) + (bl * (1 - wx) + br * wx) * wy
    gx = dw[None, :] * ((tr - tl) * (1 - wy) + (br - bl) * wy)
    gy = dw[:, None] * ((bl - tl) * (1 - wx) + (br - tr) * wx)
    return f, gx, gy


def dual_grid(paint):
    """Atlas of 16 corner masks (4x4 groups), each with 4x4 texture positions."""
    atlas = np.zeros((16 * T, 16 * T, 4))
    for mask in range(1, 16):
        field = _corner_field(mask)
        for ty in range(4):
            for tx in range(4):
                region = (slice(ty * T, ty * T + T), slice(tx * T, tx * T + T))
                x, y = (mask % 4 * 4 + tx) * T, (mask // 4 * 4 + ty) * T
                atlas[y:y + T, x:x + T] = paint(field, region)
    return Image.fromarray(np.clip(atlas, 0, 255).astype(np.uint8), "RGBA")


def raised(texture, rim, strength, shadow, wobble_seed):
    """Overlay with a lit edge, used for ground that stands above the sand."""
    wobble = noise(3.5, wobble_seed) * 0.075

    def paint(field, region):
        f, gx, gy = field
        f = f + wobble[region] * 4 * f * (1 - f)
        lit = (gx + gy) * 0.7071 * 24
        edge = 1 - smooth(0.5, 0.5 + rim, f)
        rgb = texture[region] * (1 + strength * edge * lit)[..., None]
        solid = smooth(0.47, 0.53, f)
        cast = shadow * smooth(0.2, 0.5, f) * np.clip(-lit, 0, 1)
        alpha = solid + (1 - solid) * cast
        rgb = rgb * (solid / np.maximum(alpha, 1e-6))[..., None]
        return np.dstack([rgb, alpha * 255])

    return dual_grid(paint)


def hidden(color, opacity, lo, hi):
    """Soft-edged cover for shroud and fog."""
    wobble = noise(5, 41) * 0.05

    def paint(field, region):
        f = field[0]
        alpha = smooth(lo, hi, f + wobble[region] * 4 * f * (1 - f)) * opacity
        return np.dstack([np.broadcast_to(np.array(color, float), (T, T, 3)), alpha * 255])

    return dual_grid(paint)


def crystals(count, size, light, mid, dark, seed):
    """Loose crystals. Each stays inside its tile, so edges never cut one."""
    rng = np.random.default_rng(seed)
    atlas = Image.new("RGBA", (16 * T, 16 * T))
    k = 8
    glow = noise(4, seed) * 0.1
    layout = [[(rng.uniform(5, 27), rng.uniform(9, 28), rng.uniform(0.75, 1.25) * size,
                rng.uniform(-0.35, 0.35)) for _ in range(count)] for _ in range(16)]
    for mask in range(1, 16):
        f = _corner_field(mask)[0]
        for pos in range(16):
            tx, ty = pos % 4, pos // 4
            region = (slice(ty * T, ty * T + T), slice(tx * T, tx * T + T))
            ground = np.zeros((T, T, 4), np.uint8)
            ground[..., :3] = mix(P.SAND, mid, 0.62)
            ground[..., 3] = 150 * smooth(0.35, 0.75, f + glow[region] * 4 * f * (1 - f))
            tile = Image.fromarray(ground, "RGBA")
            big = Image.new("RGBA", (T * k, T * k))
            d = ImageDraw.Draw(big)
            for x, y, h, lean in sorted(layout[pos], key=lambda c: c[1]):
                if f[int(y), int(x)] < 0.5:
                    continue
                w = h * 0.36
                tip = (x + lean * h, y - h)
                d.ellipse([c * k for c in (x - w, y - w * 0.6, x + w * 1.8, y + w * 0.7)], fill=(40, 20, 50, 90))
                left, right, low = (x - w, y - h * 0.3), (x + w, y - h * 0.25), (x, y + h * 0.08)
                rim = 0.7
                d.polygon([(c[0] * k, c[1] * k) for c in
                           ((tip[0], tip[1] - rim), (right[0] + rim, right[1]), (low[0], low[1] + rim),
                            (left[0] - rim, left[1]))], fill=darken(dark, 0.6))
                for pts, c in (((tip, left, low), light), ((tip, right, low), dark),
                               ((tip, (x - w * 0.1, y - h * 0.3), (x + w * 0.45, y - h * 0.3)), mid)):
                    d.polygon([(a * k, b * k) for a, b in pts], fill=c)
            tile.alpha_composite(big.convert("RGBa").resize((T, T), Image.BOX).convert("RGBA"))
            atlas.paste(tile, ((mask % 4 * 4 + tx) * T, (mask // 4 * 4 + ty) * T))
    return atlas


def concrete():
    """Four slab variants in a row, one cell each."""
    out = Image.new("RGBA", (4 * T, T))
    speck = noise(0.6, 51)
    stain = noise(5, 52)
    for v in range(4):
        part = (slice(0, T), slice(v * T, v * T + T))
        rgb = colorize(P.CONCRETE, 1 + 0.03 * speck[part] + 0.035 * stain[part])
        tile = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.full((T, T), 255)]).astype(np.uint8), "RGBA")
        d = ImageDraw.Draw(tile)
        hi, lo = darken(P.CONCRETE, 1.2), darken(P.CONCRETE, 0.68)
        d.line([(0, 31), (31, 31), (31, 0)], fill=lo)
        d.line([(0, 30), (0, 0), (30, 0)], fill=hi)
        if v % 2:
            d.line([(16, 1), (16, 30)], fill=darken(P.CONCRETE, 0.84))
        if v >= 2:
            d.line([(1, 16), (30, 16)], fill=darken(P.CONCRETE, 0.84))
        for x, y in ((3, 3), (28, 3), (3, 28), (28, 28)):
            d.point((x, y), fill=lo)
        out.paste(tile, (v * T, 0))
    return out


def to_image(texture):
    return Image.fromarray(np.clip(texture, 0, 255).astype(np.uint8)).convert("RGBA")


def build():
    """Return name -> (image, layout)."""
    violet = (P.CRYSTAL_LIGHT, P.CRYSTAL, P.CRYSTAL_DARK)
    rich = ((236, 255, 250), (64, 222, 226), (16, 104, 150))
    out = {
        "sand": (to_image(sand_texture()), "position_4x4"),
        "rock": (raised(rock_texture(), 0.3, 0.75, 0.42, 61), "dual_grid"),
        "dunes": (raised(dune_texture(), 0.2, 0.16, 0.12, 62), "dual_grid"),
        "mountain": (raised(mountain_texture(), 0.4, 0.9, 0.55, 63), "dual_grid"),
        "concrete": (concrete(), "variants_4x1"),
        "shroud": (hidden((10, 8, 12), 1.0, 0.25, 0.6), "dual_grid"),
        "fog": (hidden((14, 12, 30), 0.5, 0.2, 0.7), "dual_grid"),
    }
    for kind, colors, seed in (("crystal", violet, 71), ("rich_crystal", rich, 81)):
        for level, count, size in (("low", 3, 6), ("medium", 6, 8), ("high", 9, 10)):
            out[f"{kind}_{level}"] = (crystals(count, size, *colors, seed), "dual_grid")
    return out

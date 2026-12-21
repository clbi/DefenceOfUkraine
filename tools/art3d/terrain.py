"""Ground painted at 64 px per tile from noise that repeats every 16 tiles."""
import numpy as np

T, N = 64, 1024


def noise(sx, seed, sy=None):
    sy = sy or sx
    f = np.fft.fftfreq(N)
    white = np.fft.fft2(np.random.default_rng(seed).standard_normal((N, N)))
    out = np.fft.ifft2(white * np.exp(-2 * np.pi**2 * ((f[None] * sx) ** 2 + (f[:, None] * sy) ** 2))).real
    return ((out - out.mean()) / out.std()).astype(np.float32)


def smooth(lo, hi, x):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def relief(h):
    """Light from the west-north-west."""
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2
    return gx * 0.93 + gy * 0.37


def stones(count, lo, hi, seed):
    """Height map of scattered pebbles, wrapping at the edges."""
    rng = np.random.default_rng(seed)
    h = np.zeros((N, N), np.float32)
    for x, y, r, k in zip(rng.integers(0, N, count), rng.integers(0, N, count), rng.uniform(lo, hi, count),
                          rng.uniform(0.6, 1.0, count)):
        n = int(r) + 2
        g = np.arange(-n, n + 1)
        d = 1 - (g[None] / r) ** 2 - (g[:, None] / (r * k)) ** 2
        iy, ix = np.ix_((y + g) % N, (x + g) % N)
        h[iy, ix] = np.maximum(h[iy, ix], r * np.sqrt(np.clip(d, 0, 1)))
    return h


def paint(texture, color):
    return np.array(color, np.float32)[None, None] * texture[..., None]


def sand():
    y, x = np.mgrid[0:N, 0:N]
    warp = noise(40, 1) * 1.8 + noise(14, 2) * 0.5
    ripple = np.sin(2 * np.pi * (x * 12 + y * 44) / N + warp * 2.2)
    big = noise(110, 3)
    peb = stones(170, 1.3, 3.4, 5)
    b = 1 + 0.07 * big + 0.05 * noise(24, 4) + 0.05 * ripple * smooth(-0.8, 0.8, noise(60, 6)) + 0.035 * noise(0.8, 7)
    b += np.clip(relief(peb) * 0.38, -0.42, 0.42)
    b -= 0.20 * (np.roll(peb, (2, 4), (0, 1)) > 0.5) * (peb < 0.5)
    rgb = paint(b, (184, 138, 88))
    rgb += (smooth(0.2, 1.8, noise(70, 8)) * 14)[..., None] * np.array([0.6, -0.5, -1.0], np.float32)
    return rgb


def rock():
    h = noise(30, 11) * 8 + noise(9, 12) * 2.8 - np.abs(noise(16, 22)) * 4 + noise(3, 13) * 0.9
    cracks = np.minimum(np.abs(noise(22, 14)), np.abs(noise(15, 15)) * 1.3)
    b = 1 + np.clip(relief(h) * 0.42, -0.45, 0.45) + 0.06 * noise(70, 16) + 0.05 * noise(0.8, 17)
    b *= 1 - 0.30 * (1 - smooth(0.0, 0.16, cracks)) * smooth(0.2, 1.4, noise(36, 21))
    peb = stones(420, 1.5, 6, 18)
    b += np.clip(relief(peb) * 0.4, -0.42, 0.42) - 0.22 * (np.roll(peb, (2, 4), (0, 1)) > 0.5) * (peb < 0.5)
    rgb = paint(b, (116, 95, 84))
    dust = smooth(0.4, 1.6, noise(34, 19) + 0.4 * noise(5, 20))[..., None] * 0.55
    return rgb * (1 - dust) + paint(b, (158, 122, 86)) * dust


def cliff():
    """Strata and vertical cracks for the south faces."""
    b = 1 + 0.16 * noise(26, 31, 2.2) + 0.20 * noise(3.2, 32, 22) + 0.05 * noise(0.8, 33)
    return paint(b, (104, 74, 60))


def scene(cells):
    """Paint a map section. cells: bool array, true where there is rock."""
    rows, cols = cells.shape
    pad = np.pad(cells.astype(np.float32), 1, mode="edge")
    Y, X = np.mgrid[0:rows * T, 0:cols * T]
    u, v = (X + 0.5) / T + 0.5, (Y + 0.5) / T + 0.5
    i, j = u.astype(int), v.astype(int)
    fx, fy = u - i, v - j
    wx, wy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    f = ((pad[j, i] * (1 - wx) + pad[j, i + 1] * wx) * (1 - wy) + (pad[j + 1, i] * (1 - wx) + pad[j + 1, i + 1] * wx) * wy)
    gy, gx = np.gradient(f)
    length = np.hypot(gx, gy) + 1e-5
    south, east, west = np.clip(-gy / length, 0, 1), np.clip(-gx / length, 0, 1), np.clip(gx / length, 0, 1)

    def tile(a):
        return a[Y % N, X % N]

    f = f + 4 * f * (1 - f) * (0.085 * tile(noise(13, 41)) + 0.045 * tile(noise(4, 42)))
    lit = gx / length * 0.93 + gy / length * 0.37
    rim = 0.07 + 0.36 * south
    s = (f - 0.5) / rim  # 0 at the foot of the cliff, 1 at the top edge
    ground = tile(sand())
    cast = smooth(0.02, 0.5, f) * np.clip(east * 1.0 + south * 0.55, 0, 1) * 0.62
    ground = ground * (1 - cast)[..., None]
    face = tile(cliff()) * (0.55 + 0.55 * np.clip(s, 0, 1) + 0.45 * west - 0.32 * east)[..., None]
    top = tile(rock())
    lip = np.exp(-((s - 1.1) / 0.28) ** 2) * (0.30 + 0.28 * lit)
    top = top * (1 + lip)[..., None]
    body = np.where((s < 1)[..., None], face, top)
    a = smooth(0.485, 0.515, f)[..., None]
    return np.clip(ground * (1 - a) + body * a, 0, 255).astype(np.uint8), f

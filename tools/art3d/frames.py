"""Draw the buttons and panels of the menus: worn metal with soft, rounded edges.

Usage: python3 frames.py
The game stretches the pictures in nine parts, see MenuTheme.cs. Only needs NumPy and Pillow.
"""
import numpy as np
from PIL import Image

from terrain import ART_UI, noise, smooth


def distance(width, height, radius, inset):
    """How far each pixel lies inside a rounded rectangle, negative outside."""
    y, x = np.mgrid[0:height, 0:width] + 0.5
    qx = np.abs(x - width / 2) - (width / 2 - inset - radius)
    qy = np.abs(y - height / 2) - (height / 2 - inset - radius)
    return radius - np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) - np.minimum(np.maximum(qx, qy), 0)


def metal(width, height, radius, top, bottom, rim, inset=6, alpha=1.0, glow=0.0, sunken=False):
    d = distance(width, height, radius, inset)
    y = np.linspace(0, 1, height)[:, None]
    grain = noise(1.1, 5)[:height, :width] * 0.018 + noise(4, 6)[:height, :width] * 0.028
    color = (np.array(top) * (1 - y[..., None]) + np.array(bottom) * y[..., None]) * (1 + grain)[..., None]
    light = (y - 0.5) * 2 if sunken else (0.5 - y) * 2
    edge = np.exp(-(((d - 1.6) / 1.5) ** 2))
    worn = 0.75 + 0.5 * smooth(-0.6, 0.9, noise(5, 8)[:height, :width])
    color += np.array(rim) * (edge * worn * (0.62 + 0.38 * light))[..., None]
    color *= (1 - 0.35 * np.exp(-np.clip(d - 3, 0, None) / 5))[..., None]
    color += np.array((255, 150, 58)) * (glow * 0.35 * np.exp(-np.clip(d, 0, None) / 11))[..., None]
    solid = np.clip(d + 0.5, 0, 1) * alpha
    halo = np.exp(-np.clip(-d, 0, None) / 2.6) * (1 - np.clip(d + 0.5, 0, 1)) * 0.55 * smooth(-inset - 0.5, -inset + 3, d)
    dark = np.array((255, 140, 50)) * glow
    whole = solid + halo * (1 - solid)
    color = (color * solid[..., None] + dark * (halo * (1 - solid))[..., None]) / np.maximum(whole, 1e-3)[..., None]
    return picture(color, whole)


def picture(color, alpha):
    return Image.fromarray(np.clip(np.dstack([color, alpha * 255]), 0, 255).astype(np.uint8), "RGBA")


def entry(width, height, strength, lit):
    """A line in the main menu: a dark brush stroke that fades out to the right."""
    x = np.linspace(0, 1, width)[None, :]
    y = np.linspace(-1, 1, height)[:, None]
    ragged = noise(26, 11, 3)[:height, :width] * 0.07
    fade = smooth(0.0, 0.05, x + ragged * 0.2) * smooth(1.0, 0.15, x + ragged) * smooth(1.0, 0.72, np.abs(y) + ragged * 0.6)
    color = np.ones((height, width, 3)) * np.array((22, 15, 14))
    if lit:
        color += np.array((150, 70, 22)) * (np.exp(-x / 0.35) * 0.9)[..., None]
        bar = np.exp(-(((x * width - 7) / 2.2) ** 2)) * smooth(1.0, 0.7, np.abs(y))
        color = color * (1 - bar[..., None]) + np.array((255, 178, 84)) * bar[..., None]
        fade = np.maximum(fade * strength, bar)
        return picture(color, fade)
    return picture(color, fade * strength)


def seat(width, height):
    """Row of a player. Pale at the left, so that the game can give it the player color, and fading out."""
    d = distance(width, height, 18, 4)
    x = np.linspace(0, 1, width)[None, :]
    grain = 1 + noise(1.1, 5)[:height, :width] * 0.03 + noise(4, 6)[:height, :width] * 0.05
    glow = np.exp(-x / 0.22)
    tone = (62 + 150 * glow) * grain + 60 * np.exp(-(((d - 1.6) / 1.4) ** 2)) * (0.35 + glow)
    alpha = np.clip(d + 0.5, 0, 1) * (0.30 + 0.55 * np.exp(-x / 0.45))
    return picture(np.repeat(tone[..., None], 3, 2), alpha)


def main():
    dark, deep, rim = (70, 60, 54), (38, 31, 29), (92, 76, 62)
    amber = (205, 128, 52)
    out = {
        "button": metal(96, 64, 15, dark, deep, rim, alpha=0.94),
        "button_hover": metal(96, 64, 15, (98, 78, 62), (54, 41, 34), (150, 104, 60), glow=0.8),
        "button_pressed": metal(96, 64, 15, (44, 34, 30), (66, 50, 40), (140, 92, 50), glow=0.5, sunken=True),
        "button_disabled": metal(96, 64, 15, (44, 38, 36), (32, 27, 26), (28, 24, 22), alpha=0.66),
        "primary": metal(96, 64, 15, (214, 140, 62), (150, 82, 32), (120, 96, 60)),
        "primary_hover": metal(96, 64, 15, (240, 170, 88), (184, 106, 44), (130, 110, 80), glow=0.9),
        "primary_pressed": metal(96, 64, 15, (140, 78, 32), (190, 116, 50), amber, sunken=True),
        "field": metal(96, 64, 13, (24, 19, 18), (36, 29, 27), (56, 46, 38), alpha=0.92, sunken=True),
        "panel": metal(160, 160, 26, (40, 33, 31), (24, 19, 19), (74, 60, 50), alpha=0.90),
        "row": metal(96, 64, 14, (62, 51, 45), (44, 36, 33), (22, 18, 16), alpha=0.62),
        "seat": seat(320, 80),
        "entry": entry(420, 66, 0.72, False),
        "entry_hover": entry(420, 66, 0.92, True),
    }
    for name, image in out.items():
        target = ART_UI / f"frames/{name}.png"
        target.parent.mkdir(parents=True, exist_ok=True)
        image.save(target)


if __name__ == "__main__":
    main()

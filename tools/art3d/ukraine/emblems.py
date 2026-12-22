"""Draw the shields of the two sides. Only needs NumPy and Pillow."""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from terrain import ART_UI, noise  # noqa: E402

SIZE, FINE = 96, 1024


def shield(inset):
    k = FINE / 128
    left, right, top = 16 + inset, 112 - inset, 10 + inset
    curve = [(right - (right - 64) * t ** 2.4, 66 + (118 - inset * 1.3 - 66) * t) for t in np.linspace(0, 1, 40)]
    points = [(left, top + 4), (64, top), (right, top + 4), *curve, *[(128 - x, y) for x, y in curve[::-1]]]
    return [(x * k, y * k) for x, y in points]


def trident(draw, color):
    k = FINE / 128

    def poly(points):
        for s in (1, -1):
            draw.polygon([((64 + s * x) * k, y * k) for x, y in points], fill=color)
    poly([(0, 26), (5.5, 40), (4, 62), (8, 72), (0, 78)])
    poly([(28, 34), (28, 86), (6, 86), (0, 100), (0, 91), (3, 79), (21, 79), (21, 70), (17, 62), (20, 46)])
    poly([(3, 64), (13, 60), (21, 66), (21, 72), (12, 67), (4, 72)])


def star(draw, color):
    k = FINE / 128
    points = []
    for i in range(10):
        r, a = (27 if i % 2 == 0 else 11.5), np.pi * i / 5 - np.pi / 2
        points.append(((64 + r * np.cos(a)) * k, (58 + r * np.sin(a)) * k))
    draw.polygon(points, fill=color)


def emblem(bands, sign, sign_color):
    out = Image.new("RGBA", (FINE, FINE))
    draw = ImageDraw.Draw(out)
    draw.polygon(shield(0), fill=(28, 28, 27, 255))
    draw.polygon(shield(2), fill=(150, 143, 126, 255))
    draw.polygon(shield(5), fill=(24, 24, 24, 255))
    face = Image.new("RGBA", out.size)
    paint = ImageDraw.Draw(face)
    for i, c in enumerate(bands):
        paint.rectangle((0, FINE * (0.10 + 0.76 * i / len(bands)) if i else 0, FINE, FINE), fill=c)
    mask = Image.new("L", out.size)
    ImageDraw.Draw(mask).polygon(shield(6.5), fill=255)
    out.paste(face, (0, 0), mask)
    shade = Image.new("RGBA", out.size)
    sign(ImageDraw.Draw(shade), (0, 0, 0, 170))
    out.alpha_composite(shade.filter(ImageFilter.GaussianBlur(12)))
    sign(draw, sign_color)
    a = np.asarray(out).astype(np.float32).copy()
    y, x = np.mgrid[0:FINE, 0:FINE] / FINE
    worn = 1.10 - 0.42 * y - 0.16 * x + 0.05 * noise(60, 201) + 0.05 * noise(9, 202)
    worn *= 1 - 0.35 * (noise(5, 203) + 0.6 * noise(40, 204) > 1.7)
    a[..., :3] *= worn[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").resize((SIZE, SIZE), Image.LANCZOS)


def main():
    folder = ART_UI.parent / "ukraine/ui/factions"
    folder.mkdir(parents=True, exist_ok=True)
    emblem([(38, 92, 172, 255), (226, 184, 44, 255)], trident, (244, 216, 110, 255)).save(folder / "ukraine.png")
    emblem([(206, 204, 198, 255), (38, 70, 146, 255), (172, 36, 32, 255)], star, (222, 190, 112, 255)).save(folder / "russia.png")


if __name__ == "__main__":
    main()

"""Draw the icon for money: an ear of wheat in place of Sandbreaker's crystal. Only needs Pillow."""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

SIZE, FINE = 32, 512
DARK, GOLD, LIGHT = (92, 58, 14, 255), (224, 164, 44, 255), (250, 214, 112, 255)


def grain(draw, x, y, turn, length=112, wide=50):
    """One kernel, pointed at the far end, with a light side."""
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    for grow, color, side in ((9, DARK, 0), (0, GOLD, 0), (-9, LIGHT, -0.22)):
        points = []
        for i in range(40):
            t = math.tau * i / 40
            u = (length / 2 + grow) * math.cos(t)
            v = (wide / 2 + grow) * math.sin(t) * (1 - 0.35 * math.cos(t)) * (0.55 if side else 1) + side * wide
            points.append((x + u * c - v * s, y + u * s + v * c))
        draw.polygon(points, fill=color)


def wheat():
    out = Image.new("RGBA", (FINE, FINE))
    draw = ImageDraw.Draw(out)
    for color, width in ((DARK, 34), (GOLD, 18)):
        draw.line([(256, 500), (256, 300)], fill=color, width=width)
    for y in (390, 300, 210, 130):
        for s in (-1, 1):
            grain(draw, 256 + s * 58, y - 22, -90 + s * 32)
    grain(draw, 256, 66, -90)
    return out.resize((SIZE, SIZE), Image.LANCZOS)


if __name__ == "__main__":
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[3] / "game/assets/art/ukraine/ui/icons"
    folder.mkdir(parents=True, exist_ok=True)
    wheat().save(folder / "credits.png")

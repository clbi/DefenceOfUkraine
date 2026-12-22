"""Render the shields of the two sides in the same enamel and worn metal as ../emblems.py.

Usage: python3 ukraine/emblems.py [output folder]
"""
import importlib.util
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
_spec = importlib.util.spec_from_file_location("shared_emblems", HERE.parent / "emblems.py")
shared = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(shared)
from kit import prism  # noqa: E402

OUTLINE = [(0.0, 0.94), (0.30, 0.88), (0.58, 0.76), (0.82, 0.70), (0.83, 0.30), (0.78, -0.06), (0.64, -0.40), (0.40, -0.70), (0.0, -0.97)]


def _cut(points, y, keep_above):
    """The part of a polygon on one side of a horizontal line."""
    out = []
    for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
        inside = (y0 >= y) == keep_above
        if inside:
            out.append((x0, y0))
        if inside != ((y1 >= y) == keep_above):
            out.append((x0 + (x1 - x0) * (y - y0) / (y1 - y0), y))
    return out


def shield(bands):
    """Curved shield in horizontal bands: (color, lower edge) from the top."""
    outline = OUTLINE + [(-x, y) for x, y in OUTLINE[-2:0:-1]]
    prism(outline, 0, 0.12, shared.metal("rim", "#6d6a66"), 0.035)
    field, top = [(x * 0.86, y * 0.86) for x, y in outline], 1.0
    for color, low in bands:
        prism(_cut(_cut(field, top, False), low, True), 0.10, 0.15, shared.enamel(f"field {color}", color), 0.008)
        top = low


def ukraine():
    """Golden trident on blue and yellow."""
    shield([("#1f55a8", -0.06), ("#d9a91c", -1.0)])
    gold = shared.metal("gold", "#f0cf72")

    def both(points, height):
        for s in (1, -1):
            prism([(s * x, y) for x, y in points][::s], 0.13, height, gold, 0.014)
    both([(0.40, 0.55), (0.40, -0.40), (0.10, -0.40), (0.10, -0.29), (0.29, -0.29), (0.29, -0.10), (0.21, 0.02), (0.27, 0.30)], 0.26)
    both([(0.0, -0.04), (0.10, 0.06), (0.24, 0.06), (0.31, -0.04), (0.31, -0.15), (0.18, -0.06), (0.09, -0.10), (0.0, -0.22)], 0.25)
    prism([(0.0, 0.70), (0.085, 0.46), (0.055, 0.12), (0.11, -0.10), (0.05, -0.62), (0.0, -0.74),
           (-0.05, -0.62), (-0.11, -0.10), (-0.055, 0.12), (-0.085, 0.46)][::-1], 0.13, 0.30, gold, 0.02)


def russia():
    """Golden star on white, blue and red."""
    shield([("#d2d0ca", 0.27), ("#274a9c", -0.20), ("#a8211d", -1.0)])
    gold = shared.metal("gold", "#d9b25e")
    points = [((0.56 if i % 2 == 0 else 0.225) * math.cos(math.radians(90 + 36 * i)),
               0.06 + (0.56 if i % 2 == 0 else 0.225) * math.sin(math.radians(90 + 36 * i))) for i in range(10)]
    for i in range(10):  # Ten slopes that meet in a raised middle
        (ax, ay), (bx, by) = points[i], points[(i + 1) % 10]
        shared.kit._mesh([(ax, ay, 0.15), (bx, by, 0.15), (0, 0.06, 0.36), (0, 0.06, 0.14)], [(0, 1, 2), (1, 0, 3), (0, 2, 3), (2, 1, 3)], gold, 0.006)


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else shared.ART / "ukraine/ui/factions"
    for emblem in (ukraine, russia):
        shared.shoot(emblem, out / f"{emblem.__name__}.png")


if __name__ == "__main__":
    main()

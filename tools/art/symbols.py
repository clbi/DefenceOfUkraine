"""Shapes of the player symbols, used by the flat symbols and by the metal badges.

Each has its own silhouette (wide, round, crossed, slanted), so that players can be told apart without color.
x points right and y up, both from -1 to 1.
"""
import math

from PIL import Image, ImageDraw


def _mirrored(half):
    """Complete a shape from its right half, listed from the top to the bottom."""
    return half + [(-x, y) for x, y in half[::-1] if x > 0]


def _oval(x, y, a, b, n=20):
    return [(x + a * math.cos(2 * math.pi * k / n), y + b * math.sin(2 * math.pi * k / n)) for k in range(n)]


def _sword(degrees):
    """Points along the blade as (length, half width), turned from pointing up."""
    side = [(1.08, 0), (0.88, 0.125), (-0.40, 0.125), (-0.40, 0.36), (-0.58, 0.36), (-0.58, 0.09), (-0.82, 0.09), (-0.88, 0.16), (-1.02, 0.16), (-1.08, 0)]
    outline = side + [(t, -w) for t, w in side[-2:0:-1]]
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    return [(w * c + t * s, t * c - w * s) for t, w in outline]


# name -> (solid shapes, holes in them)
SHAPES = {
    "falcon": ([_mirrored([(0, 0.66), (0.13, 0.58), (0.17, 0.38), (0.30, 0.30), (0.62, 0.52), (0.92, 0.78), (0.92, 0.40), (0.80, 0.37),
                           (0.82, 0.06), (0.66, 0.06), (0.58, -0.22), (0.43, -0.18), (0.32, -0.40), (0.20, -0.36), (0.36, -0.86), (0.14, -0.76), (0, -0.95)])], []),
    "skull": ([_mirrored([(0, 0.94), (0.32, 0.89), (0.60, 0.70), (0.76, 0.40), (0.76, 0.06), (0.64, -0.24), (0.44, -0.36), (0.42, -0.84), (0.20, -0.92), (0, -0.92)])],
              [_oval(-0.34, 0.08, 0.21, 0.23), _oval(0.34, 0.08, 0.21, 0.23), [(0, -0.12), (0.12, -0.36), (-0.12, -0.36)],
               [(-0.19, -0.60), (-0.10, -0.60), (-0.10, -0.95), (-0.19, -0.95)], [(0.10, -0.60), (0.19, -0.60), (0.19, -0.95), (0.10, -0.95)]]),
    "swords": ([_sword(45), _sword(-45)], []),
    "bolt": ([[(0.02, 1.0), (-0.62, -0.14), (-0.12, -0.14), (-0.40, -1.0), (0.64, 0.24), (0.14, 0.24), (0.52, 1.0)]], []),
}


def mask(name, size, reach):
    """Gray picture of size x size pixels where the shape is white. reach is the share of the picture it fills."""
    picture = Image.new("L", (size, size))
    draw = ImageDraw.Draw(picture)
    solid, holes = SHAPES[name]
    for shapes, tone in ((solid, 255), (holes, 0)):
        for points in shapes:
            draw.polygon([(size / 2 * (1 + x * reach), size / 2 * (1 - y * reach)) for x, y in points], fill=tone)
    return picture

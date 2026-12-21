"""Small vector canvas: draws oversized, then shrinks to clean game pixels.

Every sprite has a color layer and a team layer. Shapes drawn with team=True
also land in the team layer, which the game multiplies by the player color.
Later shapes cover earlier ones in both layers.
"""
import math

import numpy as np
from PIL import Image, ImageDraw

import palette as P

S = 8  # Oversampling factor


def darken(color, factor):
    return tuple(max(0, min(255, round(c * factor))) for c in color[:3])


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


class Sprite:
    def __init__(self, width, height, centered=False):
        self.width, self.height = width, height
        self.ox, self.oy = (width / 2, height / 2) if centered else (0, 0)
        self.image = Image.new("RGBA", (width * S, height * S))
        self.team = Image.new("L", self.image.size)

    def _paint(self, draw_shape, color, team):
        if len(color) == 4 and color[3] < 255:
            layer = Image.new("RGBA", self.image.size)
            draw_shape(ImageDraw.Draw(layer), color)
            self.image.alpha_composite(layer)
            return
        draw_shape(ImageDraw.Draw(self.image), color)
        draw_shape(ImageDraw.Draw(self.team), 255 if team else 0)

    def _pt(self, x, y):
        return ((x + self.ox) * S, (y + self.oy) * S)

    def poly(self, points, color, team=False):
        pts = [self._pt(*p) for p in points]
        self._paint(lambda d, c: d.polygon(pts, fill=c), color, team)

    def rect(self, x0, y0, x1, y1, color, team=False, r=0):
        a, b = self._pt(x0, y0), self._pt(x1, y1)
        box = (a[0], a[1], b[0] - 1, b[1] - 1)
        self._paint(lambda d, c: d.rounded_rectangle(box, r * S, fill=c), color, team)

    def ellipse(self, cx, cy, rx, ry=None, color=None, team=False):
        ry = rx if ry is None else ry
        a, b = self._pt(cx - rx, cy - ry), self._pt(cx + rx, cy + ry)
        self._paint(lambda d, c: d.ellipse((*a, b[0] - 1, b[1] - 1), fill=c), color, team)

    def ring(self, cx, cy, r, width, color, team=False, start=0, end=360):
        a, b = self._pt(cx - r, cy - r), self._pt(cx + r, cy + r)
        w = max(1, round(width * S))
        self._paint(lambda d, c: d.arc((*a, *b), start, end, fill=c, width=w), color, team)

    def line(self, points, width, color, team=False):
        pts = [self._pt(*p) for p in points]
        w = max(1, round(width * S))

        def draw(d, c):
            d.line(pts, fill=c, width=w, joint="curve")
            for x, y in pts:
                d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=c)

        self._paint(draw, color, team)

    def plate(self, x0, y0, x1, y1, color, team=False, r=1, edge=0.8):
        """Flat panel with a lit top-left edge and a dark bottom-right edge."""
        self.rect(x0, y0, x1, y1, darken(color, 0.72), team, r)
        self.rect(x0, y0, x1 - edge, y1 - edge, darken(color, 1.18), team, r)
        self.rect(x0 + edge, y0 + edge, x1 - edge, y1 - edge, color, team, r)

    def block(self, x0, y0, x1, y1, color, height=5, team=False, r=1):
        """Building volume: cast shadow, south wall, then the roof."""
        self.rect(x0 + 3, y0 + 3, x1 + 3, y1 + 2, (0, 0, 0, 80), r=r)
        self.rect(x0, y1 - height - 2, x1, y1, darken(color, 0.5), r=r)
        self.plate(x0, y0, x1, y1 - height, color, team, r)

    def dome(self, cx, cy, r, color, team=False):
        self.ellipse(cx + 2, cy + 2, r, color=(0, 0, 0, 80))
        for i, f in enumerate((0.62, 0.84, 1.0, 1.2)):
            k = i / 4
            self.ellipse(cx - r * k * 0.35, cy - r * k * 0.35, r * (1 - k * 0.85),
                         color=darken(color, f), team=team)

    def render(self, scale=1, outline=True):
        """Return (color, team) images at `scale` output pixels per unit."""
        size = (round(self.width * scale), round(self.height * scale))
        color = _shrink(self.image, size)
        gray = np.asarray(self.image.convert("L"))
        mask = np.asarray(self.team)
        layer = np.dstack([gray, gray, gray, mask])
        team = _shrink(Image.fromarray(layer, "RGBA"), size)
        if outline:
            color = add_outline(color)
        return color, team


def _shrink(image, size):
    # "RGBa" is premultiplied alpha, so clear pixels do not darken the edges.
    return image.convert("RGBa").resize(size, Image.BOX).convert("RGBA")


def add_outline(image, color=P.OUTLINE, strength=0.85):
    """One dark pixel around solid shapes, so sprites read on any terrain."""
    a = np.asarray(image)[..., 3].astype(float) / 255
    solid = np.where(a > 0.45, a, 0)  # Skips translucent shadows
    pad = np.pad(solid, 1)
    grown = np.maximum.reduce([pad[:-2, 1:-1], pad[2:, 1:-1], pad[1:-1, :-2], pad[1:-1, 2:], solid])
    under = np.zeros((*a.shape, 4), np.uint8)
    under[..., :3] = color
    under[..., 3] = (grown * strength * 255).astype(np.uint8)
    out = Image.fromarray(under, "RGBA")
    out.alpha_composite(image)
    return out


def sheet(frames):
    """Join equal frames left to right."""
    w, h = frames[0].size
    out = Image.new("RGBA", (w * len(frames), h))
    for i, frame in enumerate(frames):
        out.paste(frame, (i * w, 0))
    return out


def tint(team, color):
    """What the game does with the team layer: multiply by the player color."""
    a = np.asarray(team).astype(float)
    a[..., :3] *= np.array(color[:3]) / 255
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def polar(cx, cy, r, degrees):
    t = math.radians(degrees)
    return cx + r * math.cos(t), cy + r * math.sin(t)

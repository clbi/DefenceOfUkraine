"""Render the faction emblems and the players' badges: enamel and worn metal seen from above.

Usage: python3 emblems.py [output folder]
"""
import json
import math
import sys
from pathlib import Path

import bpy
from PIL import Image

import kit
from build import ART
from kit import ball, lathe, material, prism, std

SIZE = 256


def enamel(name, color, wear=0.55):
    return material(name, color, metallic=0.35, rough=0.34, wear=wear, dirt=0.9, rust=0.12, dust=0.0)


def metal(name, color):
    return material(name, color, metallic=0.8, rough=0.36, wear=0.9, dirt=1.0, rust=0.12, dust=0.0)


def turned(points, degrees):
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    return [(x * c - y * s, x * s + y * c) for x, y in points]


def shield(color):
    """Curved shield with a metal rim."""
    side = [(0.0, 0.94), (0.30, 0.88), (0.58, 0.76), (0.82, 0.70), (0.83, 0.30), (0.78, -0.06), (0.64, -0.40), (0.40, -0.70), (0.0, -0.97)]
    outline = side + [(-x, y) for x, y in side[-2:0:-1]]
    prism(outline, 0, 0.12, metal("rim", "#6d6a66"), 0.035)
    prism([(x * 0.86, y * 0.86) for x, y in outline], 0.10, 0.15, enamel(f"field {color}", color), 0.02)


def halcyon():
    """Winged sun."""
    shield("#2b4c86")
    gold = metal("gold", "#c99638")
    for s in (-1, 1):
        for k in range(4):
            feather = [(0.14, -0.02 - k * 0.12), (0.64 - k * 0.11, 0.50 - k * 0.22), (0.60 - k * 0.11, 0.28 - k * 0.20), (0.20, -0.14 - k * 0.12)]
            prism([(s * x, y) for x, y in feather], 0.14, 0.24 - k * 0.012, gold, 0.02)
    prism([(-0.075, -0.20), (0.075, -0.20), (0.0, -0.76)], 0.14, 0.24, gold, 0.02)
    lathe(0, 0.12, [(0.27, 0.12), (0.27, 0.24), (0.22, 0.28), (0.20, 0.25)], gold, 40, bevel=0.01)
    ball(0, 0.12, 0.20, 0.20, metal("sun", "#f0d692"), 0.7, 40)


def sirocco():
    """Three wind curls around a hidden eye."""
    shield("#1f6a5d")
    pale = metal("bone", "#c9cba6")
    for k in range(3):
        turn = k * 120 + 90
        steps = [i / 26 for i in range(27)]
        outer, inner = [], []
        for t in steps:
            a, r, half = math.radians(-60 + 255 * t), 0.27 + 0.03 * t, 0.012 + 0.082 * math.sin(math.pi * min(1, 0.12 + t * 0.95)) ** 0.8
            for line, w in ((outer, half), (inner, -half)):
                line.append((0.36 + (r + w) * math.cos(a), (r + w) * math.sin(a)))
        prism(turned(outer + inner[::-1], turn), 0.13, 0.25 + 0.012 * k, pale, 0.018, loc=(0, 0.10, 0))
    lathe(0, 0.10, [(0.15, 0.12), (0.15, 0.27), (0.11, 0.29), (0.10, 0.25)], std("dark"), 32, bevel=0.01)
    ball(0, 0.10, 0.24, 0.085, material("ember", "#f0a030", glow=1.2), 0.8, 24)


def korrath():
    """Hammer over a gear."""
    shield("#77241f")
    iron, steel = metal("iron", "#4a4643"), metal("hammer", "#a39d95")
    teeth = []
    for k in range(10):
        for a, r in ((-11, 0.46), (-7, 0.58), (7, 0.58), (11, 0.46)):
            q = math.radians(k * 36 + a)
            teeth.append((r * math.cos(q), r * math.sin(q)))
    prism(teeth, 0.12, 0.21, iron, 0.02, loc=(0, 0.08, 0))
    lathe(0, 0.08, [(0.34, 0.20), (0.34, 0.225), (0.31, 0.215)], enamel("well", "#3a1210"), 40)
    prism([(-0.075, -0.74), (0.075, -0.74), (0.06, 0.40), (-0.06, 0.40)], 0.20, 0.31, metal("shaft", "#6b4a32"), 0.02)
    prism([(-0.40, 0.18), (-0.34, 0.14), (0.24, 0.14), (0.44, 0.26), (0.44, 0.36), (0.24, 0.48), (-0.34, 0.48), (-0.40, 0.44)], 0.22, 0.40, steel, 0.035)


def badge(color, symbol):
    """Round enamel plate in the player color with a raised symbol."""
    light = sum(v * int(color[i:i + 2], 16) for i, v in ((1, 0.3), (3, 0.59), (5, 0.11))) > 115
    lathe(0, 0, [(0.93, 0), (0.95, 0.05), (0.92, 0.15), (0.84, 0.17), (0.79, 0.12)], metal("rim", "#6d6a66"), 64)
    lathe(0, 0, [(0.78, 0.08), (0.78, 0.135), (0.62, 0.165), (0.3, 0.18), (0.01, 0.185)], enamel("face", color, 0.25), 64)
    mark = metal("mark", "#1d1a19" if light else "#efe9df")
    mark.node_tree.nodes["Lit"].inputs["Metallic"].default_value = 0.1
    top = 0.28
    if symbol == "triangle":
        prism([(0, 0.50), (0.48, -0.31), (-0.48, -0.31)], 0.08, top, mark, 0.03)
    elif symbol == "square":
        prism([(-0.32, -0.32), (0.32, -0.32), (0.32, 0.32), (-0.32, 0.32)], 0.08, top, mark, 0.03)
    elif symbol == "cross":
        a, b = 0.16, 0.50
        prism([(-a, -b), (a, -b), (a, -a), (b, -a), (b, a), (a, a), (a, b), (-a, b), (-a, a), (-b, a), (-b, -a), (-a, -a)], 0.08, top, mark, 0.03)
    elif symbol == "ring":
        lathe(0, 0, [(0.48, 0.08), (0.48, top - 0.02), (0.45, top), (0.30, top), (0.27, top - 0.02), (0.27, 0.15)], mark, 48)
    else:
        raise ValueError(f"No badge is drawn for the symbol {symbol}.")


def shoot(build, target):
    kit.reset(64)
    build()
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (-0.75, 0.75, 1.0), 4.6, (1.0, 0.90, 0.76), 4)
    kit._light("Fill", (0.7, -0.6, 1.0), 1.1, (0.75, 0.82, 1.0), 30)
    bpy.context.scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    camera, r = bpy.context.scene.camera, bpy.context.scene.render
    camera.location, camera.rotation_euler, camera.data.ortho_scale = (0, 0, 10), (0, 0, 0), 2.0
    r.resolution_x, r.resolution_y, r.pixel_aspect_x, r.pixel_aspect_y = SIZE, SIZE, 1, 1
    r.filepath = f"{kit.TEMP}/emblem.png"
    bpy.ops.render.render(write_still=True)
    target.parent.mkdir(parents=True, exist_ok=True)
    Image.open(r.filepath).convert("RGBA").save(target, optimize=True)


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else ART / "ui"
    for emblem in (halcyon, sirocco, korrath):
        shoot(emblem, out / f"factions/{emblem.__name__}.png")
    for player in json.loads((ART / "art_manifest.json").read_text())["players"]:
        shoot(lambda: badge(player["color"], player["symbol"]), out / f"badges/{player['id']}.png")


if __name__ == "__main__":
    main()

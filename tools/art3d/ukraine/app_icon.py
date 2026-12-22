"""Render the icon of the program: a Leopard in the wheat at dawn, in a frame of worn metal.

Usage: python3 ukraine/app_icon.py [share of the full size, for a quick look] [output folder]
Writes ui/app_icon.png for the window and ui/app_icon.ico for the Windows program. The sizes up to
32 pixels have their own picture, closer to the turret and with less in it. One unit is one metre here.
"""
import importlib.util
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE)]

import bpy  # noqa: E402
import kit  # noqa: E402
import nature  # noqa: E402
import numpy as np  # noqa: E402
import parts  # noqa: E402
from mathutils import Vector  # noqa: E402
from PIL import Image, ImageFilter  # noqa: E402

import armor  # noqa: E402

_spec = importlib.util.spec_from_file_location("field_menu", HERE / "menu.py")
field = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(field)
desert = field.desert

SIZE = 1024
SMALL = (16, 20, 24, 32)
LARGE = (40, 48, 64, 128, 256)
EDGE, CORNER = 0.955, 0.24  # Outside of the frame and the radius of its corners, where 1 is half the picture


def rounded(half, radius, steps=14):
    points = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for i in range(steps + 1):
            a = math.radians(90 * k + 90 * i / steps)
            points.append((sx * (half - radius) + radius * math.cos(a), sy * (half - radius) + radius * math.sin(a)))
    return points


def frame(size, width):
    """A rounded ring of dark metal seen from above, lit from the upper left."""
    kit.reset(64)
    metal = kit.material("frame", "#5b5752", metallic=0.8, rough=0.38, wear=0.9, dirt=1.0, rust=0.15, dust=0.0)
    rings = []
    for inset, height in ((0, 0), (0, 0.07), (width * 0.28, 0.12), (width * 0.72, 0.12), (width, 0.05), (width, 0)):
        rings.append([(x, y, height) for x, y in rounded(EDGE - inset, CORNER * 2 - inset)])
    k = len(rings[0])
    verts = [p for ring in rings for p in ring]
    faces = [(j * k + i, j * k + (i + 1) % k, (j + 1) * k + (i + 1) % k, (j + 1) * k + i) for j in range(len(rings) - 1) for i in range(k)]
    kit._mesh(verts, faces, metal, 0, True)
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (-0.75, 0.75, 0.8), 4.6, (1.0, 0.88, 0.70), 4)
    kit._light("Fill", (0.7, -0.6, 1.0), 0.9, (0.70, 0.80, 1.0), 30)
    bpy.context.scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.5
    camera = bpy.context.scene.camera
    camera.location, camera.rotation_euler, camera.data.ortho_scale = (0, 0, 10), (0, 0, 0), 2.0
    return desert.shoot(size, size, "icon_frame")


def tank(size, samples, small):
    kit.reset(samples)
    barrel = armor.gun
    if small:  # Thick enough to be seen in a few pixels
        armor.gun = lambda x, z, length, r, **more: barrel(x, z, length * 0.92, r * 2.1, **more)
    field.place(field.vehicle(armor.leopard_2a6_body, armor.leopard_2a6_turret, 14), 0, 0, -58, parts.TILE, 0)
    armor.gun, parts.ZOOM[0] = barrel, 1.0
    dirt = kit.material("dirt", "#c98f2c", metallic=0.0, rough=0.9, wear=0.0, rust=0.0) if small else field.soil()
    kit.box(0, 60, -0.3, 300, 160, 0.3, dirt, 0)
    if not small:
        rnd = np.random.default_rng(5)
        spots = [(x + rnd.uniform(-.1, .1), y, rnd.choice((0, math.pi)), 1.35 * rnd.uniform(.92, 1.08))
                 for y in (-7.6, -6.1) for x in np.arange(-6, 8, 1.15)]
        spots += [(x, y, 0, 2.3) for y in np.arange(9, 48, 2.2) for x in np.arange(-4 - y * 0.5, 4 + y * 0.5, 2.2)]
        land, field.land = field.land, lambda x, y: 0
        field.scatter(lambda v: nature.wheat(v + 1, 3), 4, spots, 1.4)
        field.land = land
    camera = bpy.context.scene.camera
    camera.data.type, camera.data.lens = "PERSP", 60
    camera.location = (0.6, -15.5, 0.9 if small else 1.75)
    aim = Vector((0.75, 0, 1.95))
    if small:
        camera.data.lens = 68
        aim = Vector((0.75, 0, 1.70))
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (-0.7, 0.65, 0.45), 6.5, (1.0, 0.68, 0.36), 2)
    kit._light("Front", (-0.55, -0.8, 0.75), 5.5 if small else 2.6, (1.0, 0.86, 0.68), 12)
    kit._light("Fill", (0.8, -0.6, 0.6), 0.7, (0.55, 0.70, 1.0), 40)
    background = bpy.context.scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value, background.inputs[1].default_value = (0.44, 0.56, 0.80, 1), 0.6
    return desert.shoot(size, size, "icon_tank")


def sky(size, small):
    """Blue above and gold at the horizon, with the sun behind the turret."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    stops = np.array([(16, 42, 92), (30, 78, 150), (92, 128, 160), (238, 178, 84), (255, 206, 104)], np.float32)
    at = np.clip(y / 0.58, 0, 1) ** 1.25 * 4
    low = np.clip(at.astype(int), 0, 3)
    part = (at - low)[..., None]
    out = stops[low] * (1 - part) + stops[low + 1] * part
    away = np.hypot(x - 0.36, (y - 0.46) * 1.15)[..., None]
    if not small:
        clouds = desert.noise(150, 131, 34) + 0.6 * desert.noise(70, 132, 17) + 0.34 * desert.noise(30, 133, 8)
        cover = desert.stretched(clouds[:900, :900], size, size)
        under = desert.stretched(np.roll(clouds, -9, 0)[:900, :900], size, size)
        thick = np.clip((cover + 0.05) * 0.6, 0, 1)[..., None]
        out = out * (1 - 0.45 * thick) + np.array((52, 60, 84)) * 0.45 * thick
        out += np.clip(cover - under + 0.1, 0, 1)[..., None] * (20 + 110 * np.exp(-((away / 0.5) ** 1.3))) * np.array((1.0, 0.72, 0.44))
    return out + np.array((255, 190, 100)) * 0.95 * np.exp(-((away / 0.27) ** 1.2))


def picture(size, samples, small):
    front = tank(size, samples, small)
    alpha = front[..., 3:] / 255
    out = front[..., :3] * alpha + sky(size, small) * (1 - alpha)
    glow = Image.fromarray(np.clip(out - 190, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(size / 50))
    out += np.asarray(glow).astype(np.float32) * 0.5
    y, x = np.mgrid[0:size, 0:size] / size - 0.5
    if not small:
        out *= (1 - 0.55 * np.clip((np.hypot(x, y) - 0.25) * 2.2, 0, 1) ** 1.5)[..., None]
    width = 0.10 if small else 0.085
    ring = frame(size, width)
    inside = np.hypot(np.clip(np.abs(x) * 2 - (EDGE - CORNER * 2), 0, None), np.clip(np.abs(y) * 2 - (EDGE - CORNER * 2), 0, None))
    mask = np.clip((CORNER * 2 - width / 2 - inside) * size / 2, 0, 1)[..., None]
    shade = Image.fromarray(ring[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(size / 60))
    out *= 1 - 0.7 * (np.asarray(shade).astype(np.float32) / 255)[..., None]
    over = ring[..., 3:] / 255
    out = np.clip(out, 0, 255) * (1 - over) + ring[..., :3] * over
    whole = np.concatenate([out, np.maximum(mask, over) * 255], -1)
    return Image.fromarray(np.clip(whole, 0, 255).astype(np.uint8), "RGBA")


def shrunk(image, size):
    small = image.resize((size, size), Image.LANCZOS)
    rgb = small.convert("RGB").filter(ImageFilter.UnsharpMask(0.6, 60 if size < 64 else 30, 0))
    rgb.putalpha(small.getchannel("A"))
    return rgb


def main():
    share = float(sys.argv[1]) if len(sys.argv) > 1 else 1.0
    art = desert.ART if len(sys.argv) < 3 else Path(sys.argv[2])
    (art / "ui").mkdir(parents=True, exist_ok=True)
    size, samples = round(SIZE * share), 96 if share == 1 else 16
    large, small = picture(size, samples, False), picture(size, samples, True)
    shrunk(large, 256).save(art / "ui/app_icon.png", optimize=True)
    sizes = [shrunk(small, n) for n in SMALL] + [shrunk(large, n) for n in LARGE]
    sizes[-1].save(art / "ui/app_icon.ico", sizes=[i.size for i in sizes], append_images=sizes[:-1])


if __name__ == "__main__":
    main()

"""Render the menu background and the picture for the choice of game: a column on a field road at dawn.

Usage: python3 ukraine/menu.py [share of the full size, for a quick look] [output folder]
One unit is one metre here.
"""
import importlib.util
import math
import random
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE)]

import bpy  # noqa: E402
import kit  # noqa: E402
import nature  # noqa: E402
import numpy as np  # noqa: E402
import parts  # noqa: E402
import soldiers  # noqa: E402
from mathutils import Vector, noise as smooth_noise  # noqa: E402
from PIL import Image, ImageFilter  # noqa: E402

import air  # noqa: E402
import armor  # noqa: E402
import wheeled  # noqa: E402

_spec = importlib.util.spec_from_file_location("desert_menu", HERE.parent / "menu.py")
_models = sys.modules.pop("models", None)
desert = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(desert)

SUN = (0.40, 0.42)
HAZE = (196, 150, 104)
FAR = desert.FAR


def land(x, y):
    """Flat steppe with slow swells and low hills far away. The road is worn into it."""
    swell = 0.5 * smooth_noise.noise(Vector((x * 0.012, y * 0.012, 3)))
    hills = min(1.0, max(0.0, (y - 220) / 260)) * 15 * (0.5 + smooth_noise.noise(Vector((x * 0.004, y * 0.003, 8))))
    off = abs(x - road(y))
    rut = -0.10 * math.exp(-((abs(off - 1.35)) / 0.35) ** 2) + 0.03 * smooth_noise.noise(Vector((x * 2.1, y * 0.9, 1)))
    return (swell + hills) * min(1, max(0, (y - 14) / 40)) + (rut if off < 4 else 0)


def road(y):
    return -1.6 + 0.02 * y + 9.0 * math.sin(max(0, y - 6) * 0.034)


def soil():
    mat = bpy.data.materials.new("Field")
    mat.use_nodes = True
    n, link = mat.node_tree.nodes, mat.node_tree.links.new
    shade = n["Principled BSDF"]
    shade.inputs["Roughness"].default_value = 0.9
    place = n.new("ShaderNodeNewGeometry").outputs["Position"]
    big, fine = n.new("ShaderNodeTexNoise"), n.new("ShaderNodeTexNoise")
    big.inputs["Scale"].default_value, big.inputs["Detail"].default_value = 0.35, 9
    fine.inputs["Scale"].default_value, fine.inputs["Detail"].default_value = 9, 9
    ramp, bump = n.new("ShaderNodeValToRGB"), n.new("ShaderNodeBump")
    ramp.color_ramp.elements[0].color = (*kit.srgb("#3a2d20"), 1)
    ramp.color_ramp.elements[1].color = (*kit.srgb("#7a6443"), 1)
    bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = 0.8, 0.05
    for node in (big, fine):
        link(place, node.inputs["Vector"])
    link(big.outputs[0], ramp.inputs[0])
    link(fine.outputs[0], bump.inputs["Height"])
    link(ramp.outputs[0], shade.inputs["Base Color"])
    link(bump.outputs[0], shade.inputs["Normal"])
    return mat


def ground():
    columns, rows = 420, 420
    verts = []
    for j in range(rows + 1):
        y = -6 + 700 * (j / rows) ** 2.8
        half = 12 + (y + 6) * 1.05
        for i in range(columns + 1):
            x = (i / columns * 2 - 1) * half + road(y) * 0.5
            verts.append((x, y, land(x, y)))
    k = columns + 1
    kit._mesh(verts, [(j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i) for j in range(rows) for i in range(columns)], soil(), 0, True)


def scatter(build, count, places, tall=1.0):
    """Builds a few variants and puts copies that share their meshes at (x, y, turn, size)."""
    variants = []
    for v in range(count):
        before = set(bpy.data.objects)
        build(v)
        variants.append([o for o in bpy.data.objects if o not in before and o.type == "MESH"])
    for i, (x, y, turn, size) in enumerate(places):
        holder = bpy.data.objects.new("copy", None)
        bpy.context.scene.collection.objects.link(holder)
        holder.location, holder.rotation_euler, holder.scale = (x, y, land(x, y)), (0, 0, turn), (size, size, size * tall)
        for source in variants[i % count]:
            copy = bpy.data.objects.new("copy", source.data)
            copy.parent, copy.matrix_parent_inverse = holder, holder.matrix_world.inverted()
            copy.matrix_parent_inverse.identity()
            copy.matrix_local = source.matrix_world
            bpy.context.scene.collection.objects.link(copy)
    for group in variants:
        for o in group:
            o.hide_render = True


def crops():
    rnd = random.Random(4)
    wheat, flowers = [], []
    size = 2.3
    y = 1.2
    while y < 150:
        step = size * (0.94 if y < 60 else 1.0)
        half = 8 + y * 0.75
        x = -half
        while x < half + road(y):
            off = x - road(y)
            clear = 3.6 if y > 5 else 4.2
            if abs(off) > clear and not (y < 7 and -1.2 < x < 5.4):
                spot = (x + rnd.uniform(-0.1, 0.1), y + rnd.uniform(-0.1, 0.1), rnd.choice((0, math.pi)), size * rnd.uniform(0.94, 1.06))
                (flowers if off < -clear and y < 34 else wheat).append(spot)
            x += step
        y += step
    scatter(lambda v: nature.wheat(v + 1, 3), 4, wheat, 1.5)
    scatter(lambda v: parts.merged(lambda: nature.sunflowers(v + 1, 3))(), 4, flowers, 1.55)


def trees():
    rnd = random.Random(9)
    line = [(x + rnd.uniform(-2, 2), 170 + rnd.uniform(-5, 5) + 0.10 * x, rnd.uniform(0, 6), rnd.uniform(9, 14)) for x in range(-210, 220, 6)]
    line += [(-34 - i * 1.5 + rnd.uniform(-2, 2), 62 + i * 5.5, rnd.uniform(0, 6), rnd.uniform(9, 13)) for i in range(18)]
    line = [t for t in line if abs(t[0] - road(t[1])) > 6]
    scatter(lambda v: nature.tree(("oak", "birch", "oak")[v], v * 2), 3, line)


def place(build, x, y, turn, size, z=None):
    parts.ZOOM[0] = 1 / size if size != 1 else 1.0
    spot = (x, y, land(x, y) if z is None else z)
    before = set(bpy.data.objects)
    with kit.group(spot, (0, 0, turn) if z is None else (0, -4, turn)) as holder:
        build()
    holder.scale = (size,) * 3
    return before


def vehicle(body, turret=None, aim=0):
    def build():
        body()
        if turret:
            with kit.group((0, 0, 0), (0, 0, aim)):
                turret()
    return build


def on_road(build, y, side=0.0, turn=0.0):
    way = math.degrees(math.atan2(1, road(y + 1) - road(y)))
    place(build, road(y) + side, y, way + turn, parts.TILE)


def scene():
    ground()
    crops()
    trees()
    on_road(vehicle(armor.leopard_2a6_body, armor.leopard_2a6_turret, 10), 21)
    on_road(vehicle(armor.m2a2_bradley_body, armor.m2a2_bradley_turret, -14), 34)
    on_road(vehicle(armor.t64bv_body, armor.t64bv_turret, 22), 47)
    on_road(vehicle(wheeled.kozak_2m_body, wheeled.kozak_2m_turret), 60)
    place(vehicle(wheeled.m142_himars_body, wheeled.m142_himars_turret), -13, 40, 62, parts.TILE)
    for i, (x, y) in enumerate(((-66, 176), (-44, 184), (-88, 190), (66, 205))):
        place(lambda s=i: nature.apartments(s), x, y, 8 * i, 13)
    place(air.bayraktar_tb2_body, -9, 62, 62, 7.2, 17)
    for x, y, z in ((40, 150, 36), (62, 180, 48)):
        place(air.mi8_body, x, y, 165, 9.2, z)
    parts.ZOOM[0] = 1.0
    for x, y, turn, kind, pose, seed in ((2.05, 1.5, 78, "rifleman", "stand", 1), (0.75, 5.4, 88, "missile", "walk_1", 4),
                                         (-2.3, 8.6, 84, "rifleman", "walk_3", 6)):
        with kit.group((x, y, land(x, y)), (0, 0, turn)):
            soldiers.soldier("ukraine", kind, pose, seed, 14 if seed == 1 else 0, marks=False)
            tape(kind)


def tape(kind):
    """Blue tape on the arms and a small flag on the pack."""
    blue = kit.material("tape", "#2358a8", metallic=0.0, rough=0.8, wear=0.0, dirt=0.4, rust=0.0, dust=0.0)
    yellow = kit.material("tape_yellow", "#d9b126", metallic=0.0, rough=0.8, wear=0.0, dirt=0.4, rust=0.0, dust=0.0)
    kit.tube((-0.017, -0.234, 1.342), (-0.037, -0.268, 1.238), 0.094, blue, 0.088, 24)
    kit.tube((0.058, 0.227, 1.342), (0.126, 0.253, 1.238), 0.094, blue, 0.088, 24)
    if kind == "rifleman":
        kit.box(-0.432, 0, 1.385, 0.012, 0.13, 0.042, blue, 0)
        kit.box(-0.432, 0, 1.343, 0.012, 0.13, 0.042, yellow, 0)


def lights():
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (-0.32, 1.0, 0.26), 6.0, (1.0, 0.66, 0.36), 1.0)
    kit._light("Fill", (0.4, -0.9, 0.9), 0.75, (0.60, 0.72, 1.0), 40)
    background = bpy.context.scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value, background.inputs[1].default_value = (0.44, 0.56, 0.80, 1), 0.55


def sky(width, height):
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    x, y = x / width, y / height
    stops = np.array([(28, 46, 78), (52, 82, 122), (104, 126, 146), (196, 168, 130), (246, 196, 118)], np.float32)
    at = np.clip(y / 0.52, 0, 1) ** 1.35 * 4
    low = np.clip(at.astype(int), 0, 3)
    part = (at - low)[..., None]
    out = stops[low] * (1 - part) + stops[low + 1] * part
    big = desert.noise(150, 131, 34) + 0.6 * desert.noise(70, 132, 17) + 0.34 * desert.noise(30, 133, 8) + 0.2 * desert.noise(12, 134, 4)
    cover = desert.stretched(big[:640], width, height)
    under = desert.stretched(np.roll(big, -9, 0)[:640], width, height)
    thick = np.clip((cover + 0.05) * 0.62, 0, 1)[..., None]
    edge = np.clip(cover - under + 0.12, 0, 1)[..., None]
    away = np.hypot((x - SUN[0]) * 16 / 9, (y - SUN[1]) * 1.2)[..., None]
    near = np.exp(-((away / 0.62) ** 1.3))
    out = out * (1 - 0.50 * thick) + np.array((58, 66, 84)) * 0.50 * thick
    out += edge * (22 + 120 * near) * np.array((1.0, 0.72, 0.44))
    out += np.array((255, 190, 110)) * (0.50 * np.exp(-((away / 0.20) ** 1.1)) + 0.12 * near)
    return out


def smoke(out, width, height, depth):
    """Dark columns of smoke behind the town, bent by the wind."""
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    x, y = x / width, y / height
    rough = desert.stretched((desert.noise(34, 141) + 0.7 * desert.noise(14, 142) + 0.5 * desert.noise(6, 143))[:576], width, height)
    for foot, base, wide, dark, bend in ((0.135, 0.50, 0.012, 0.85, 0.16), (0.235, 0.505, 0.008, 0.70, 0.10), (0.80, 0.50, 0.007, 0.55, 0.12)):
        up = np.clip((base - y) / base, 0, 1)
        middle = foot + bend * up ** 1.5 + 0.010 * rough * up
        spread = wide + 0.075 * up ** 1.1
        d = np.abs(x - middle) / spread + 0.28 * rough * np.clip(up * 5, 0.2, 1)
        a = np.clip((1 - d) * 1.6, 0, 1) * np.clip(up * 14, 0, 1) * np.clip(1.15 - up * 1.05, 0, 1) * dark
        a = (a * (depth[..., 0] > 165))[..., None]
        tone = np.array((46, 43, 46)) + np.clip(-(x - middle) / spread * 0 + rough, -1, 1.5)[..., None] * np.array((13, 10, 9))
        out = out * (1 - a) + tone * a
    return out


def picture(width, height, share):
    front = desert.shoot(width, height, "ua_menu")
    layer, scene_ = bpy.context.view_layer, bpy.context.scene
    layer.material_override = desert.distance()
    before = scene_.cycles.samples
    scene_.cycles.samples, scene_.cycles.use_denoising, scene_.view_settings.view_transform = 8, False, "Raw"
    depth = (desert.shoot(width, height, "ua_menu_depth")[..., :1] / 255) ** 2 * FAR
    layer.material_override = None
    scene_.cycles.samples, scene_.cycles.use_denoising, scene_.view_settings.view_transform = before, True, "Standard"

    alpha = front[..., 3:] / 255
    depth = np.where(alpha > 0.5, depth, FAR)
    thick = 1 - np.exp(-np.clip(depth - 12, 0, None) / 210)
    y, x = np.mgrid[0:height, 0:width]
    away = np.hypot((x / width - SUN[0]) * width / height, y / height - SUN[1])[..., None]
    haze = np.array(HAZE) * (0.66 + 0.50 * np.exp(-((away / 0.45) ** 1.3)))
    out = (front[..., :3] * (1 - thick) + haze * thick) * alpha + sky(width, height) * (1 - alpha)
    out = smoke(out, width, height, depth)
    out += np.array((255, 176, 92)) * 0.20 * np.exp(-((away / 0.26) ** 1.2))
    bright = Image.fromarray(np.clip(out - 185, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(width / 80))
    out += np.asarray(bright).astype(np.float32) * 0.5
    out *= (1 - 0.50 * np.clip(np.hypot(x / width - 0.5, y / height - 0.5) * 1.3, 0, 1) ** 2)[..., None]
    out += np.random.default_rng(3).normal(0, 1.8, (height, width, 1))
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))


def main():
    share = float(sys.argv[1]) if len(sys.argv) > 1 else 1.0
    art = desert.ART if len(sys.argv) < 3 else Path(sys.argv[2])
    kit.reset(80 if share == 1 else 16)
    scene()
    camera = bpy.context.scene.camera
    camera.data.type = "PERSP"
    camera.data.lens, camera.data.clip_end = 30, 3000
    camera.location = (0.4, -3.6, 2.35)
    camera.rotation_euler = Vector((0.0, 1.0, -0.045)).to_track_quat("-Z", "Y").to_euler()
    lights()
    width, height = round(desert.WIDTH * share), round(desert.HEIGHT * share)
    out = picture(width, height, share)
    for path in ("ukraine/ui/menu_background.png", "ui/games/ukraine.png"):
        (art / path).parent.mkdir(parents=True, exist_ok=True)
    out.save(art / "ukraine/ui/menu_background.png")
    left = round(width * 0.17)  # The part with the sun, the tank and the soldiers, in the shape of the choice of game
    out.crop((left, 0, left + round(height * 4 / 3), height)).resize((1200, 900), Image.LANCZOS).save(art / "ui/games/ukraine.png")


if __name__ == "__main__":
    main()

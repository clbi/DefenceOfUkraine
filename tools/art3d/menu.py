"""Render the menu background: an army and its base in the evening light.

Usage: python3 menu.py [share of the full size, for a quick look] [output file]
"""
import math
import random
import sys

import bpy
import numpy as np
from mathutils import Vector
from PIL import Image, ImageFilter

import kit
import models as m
from build import ART
from terrain import noise

WIDTH, HEIGHT = 1920, 1080
SUN = (0.64, 0.49)  # Place in the picture
HAZE = (188, 96, 48)
FAR = 60.0  # Distance where the haze has swallowed everything


def dune(x, y):
    """Height of the desert. Flat where the army and the base stand."""
    far = 1 / (1 + math.exp(-(y - 17) / 2.5))
    roll = 0.10 * math.sin(x * 0.9 + 0.5 * math.sin(y * 0.5)) + 0.07 * math.sin(y * 1.1 + x * 0.4)
    ridge = 1.7 * (1 - abs(math.sin(x * 0.12 + y * 0.10 + 0.6))) + 1.1 * (1 - abs(math.sin(x * 0.07 - y * 0.16)))
    return 0.35 * roll + far * ridge


def ground():
    sand = kit.material("evening_sand", "#7d5a38", metallic=0.0, rough=0.95, wear=0.0, dirt=0.4, rust=0.0)
    xs = [-34 + i * 0.25 for i in range(273)]
    ys = [-6 + 66 * (j / 260) ** 1.6 for j in range(261)]
    n = len(xs)
    verts = [(x, y, dune(x, y)) for y in ys for x in xs]
    faces = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(len(ys) - 1) for i in range(n - 1)]
    kit._mesh(verts, faces, sand, 0, True)


def place(build, x, y, turn, size=1.0):
    before = set(bpy.data.objects)
    with kit.group((x, y, dune(x, y)), (0, 0, turn)):
        build()
    for obj in set(bpy.data.objects) - before:
        if obj.type == "EMPTY" and obj.parent == kit._root[0]:
            obj.scale = (size,) * 3


def vehicle(name, aim=0):
    body, turret, pivot = m.VEHICLES[name]

    def build():
        body()
        if turret:
            with kit.group((pivot, 0, 0), (0, 0, aim)):
                turret()
    return build


def scene():
    ground()
    for name, x, y, turn, size in (("palace", 6.6, 11.5, 0, 1.5), ("heavy_factory", 1.8, 14.0, 0, 1.3), ("spaceport", 12.5, 13.5, 0, 1.4),
                                   ("power_plant", -2.4, 16.0, 0, 1.4), ("radar", 9.8, 9.2, 0, 1.1)):
        place(m.BUILDINGS[name][0], x, y, turn, size)
    place(vehicle("colossus_tank", 12), 3.0, 1.9, -142, 1.0)
    place(vehicle("battle_tank", -10), 5.3, 3.6, -146)
    place(vehicle("battle_tank", 14), 0.9, 4.3, -138)
    place(vehicle("battle_tank", 5), 3.9, 6.2, -140)
    place(vehicle("rocket_truck"), 7.4, 5.6, -140)
    place(vehicle("harvester"), -3.2, 9.4, -35)
    rnd = random.Random(4)
    for i in range(9):
        place(lambda: m.soldier("trooper", rnd.choice(m.SOLDIER_FRAMES[1:5])), 0.1 + (i % 3) * 0.55 + rnd.uniform(-0.1, 0.1),
              0.9 + (i // 3) * 0.6 + rnd.uniform(-0.1, 0.1), -138 + rnd.uniform(-12, 12))
    for i in range(16):
        x, y = rnd.uniform(-5.6, -3.3), rnd.uniform(4.0, 7.5)
        place(lambda: m.crystal_cluster(i, False, rnd.uniform(0.6, 1.3)), x, y, 0)


def lights(camera):
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (0.45, 1.0, 0.27), 7.0, (1.0, 0.50, 0.22), 2.0)
    kit._light("Fill", (-0.8, -0.8, 0.9), 0.75, (0.52, 0.52, 0.95), 40)
    sky = bpy.context.scene.world.node_tree.nodes["Background"]
    sky.inputs[0].default_value, sky.inputs[1].default_value = (0.62, 0.36, 0.34, 1), 0.38


def distance():
    """Material that shows how far away things are."""
    mat = bpy.data.materials.new("Distance")
    mat.use_nodes = True
    n, link = mat.node_tree.nodes, mat.node_tree.links.new
    n.clear()
    view, scale = n.new("ShaderNodeCameraData"), n.new("ShaderNodeMapRange")
    scale.inputs[2].default_value = FAR
    light, out = n.new("ShaderNodeEmission"), n.new("ShaderNodeOutputMaterial")
    link(view.outputs["View Distance"], scale.inputs[0])
    link(scale.outputs[0], light.inputs[0])
    link(light.outputs[0], out.inputs[0])
    return mat


def shoot(width, height, name):
    r = bpy.context.scene.render
    r.resolution_x, r.resolution_y, r.filepath = width, height, f"{kit.TEMP}/{name}.png"
    bpy.ops.render.render(write_still=True)
    return np.asarray(Image.open(r.filepath).convert("RGBA")).astype(np.float32)


def sky(width, height):
    y, x = np.mgrid[0:height, 0:width]
    x, y = x / width, y / height
    stops = np.array([(28, 20, 34), (74, 36, 42), (150, 70, 42), (214, 120, 58)], np.float32)
    at = np.clip(y / 0.56, 0, 1) ** 1.15 * 3
    low = np.clip(at.astype(int), 0, 2)
    part = (at - low)[..., None]
    out = stops[low] * (1 - part) + stops[low + 1] * part
    clouds = Image.fromarray((noise(120, 31, 11) * 127 + 128).clip(0, 255).astype(np.uint8)).resize((width, height), Image.BICUBIC)
    clouds = np.asarray(clouds).astype(np.float32)[..., None] / 255
    out *= 0.80 + 0.42 * clouds
    away = np.hypot((x - SUN[0]) * WIDTH / HEIGHT, y - SUN[1])[..., None]
    out += np.array((255, 150, 70)) * 0.55 * np.exp(-((away / 0.30) ** 1.3))
    disc = np.clip((0.062 - away) * height / 3, 0, 1)
    return out * (1 - disc) + np.array((255, 226, 168)) * disc


def main():
    share = float(sys.argv[1]) if len(sys.argv) > 1 else 1.0
    target = sys.argv[2] if len(sys.argv) > 2 else ART / "ui/menu_background.png"
    width, height = round(WIDTH * share), round(HEIGHT * share)
    kit.reset(96 if share == 1 else 24)
    scene()
    camera = bpy.context.scene.camera
    camera.data.type = "PERSP"
    camera.data.lens = 34
    camera.location = (0.6, -4.6, 1.55)
    camera.rotation_euler = Vector((0.10, 1.0, 0.03)).to_track_quat("-Z", "Y").to_euler()
    lights(camera)
    picture = shoot(width, height, "menu")
    layer = bpy.context.view_layer
    layer.material_override = distance()
    scene_ = bpy.context.scene
    scene_.cycles.samples, scene_.cycles.use_denoising = 8, False
    scene_.view_settings.view_transform = "Raw"
    depth = shoot(width, height, "menu_depth")[..., :1] / 255 * FAR

    alpha = picture[..., 3:] / 255
    thick = 1 - np.exp(-np.clip(depth - 5, 0, None) / 17)
    y, x = np.mgrid[0:height, 0:width]
    near_sun = np.exp(-(np.hypot((x / width - SUN[0]) * 1.78, y / height - SUN[1]) / 0.42) ** 1.4)[..., None]
    haze = np.array(HAZE) * (0.72 + 0.75 * near_sun)
    front = picture[..., :3] * (1 - thick) + haze * thick
    out = front * alpha + sky(width, height) * (1 - alpha)
    bright = Image.fromarray(np.clip(out - 150, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(width / 60))
    out += np.asarray(bright).astype(np.float32) * 0.8
    out *= (1 - 0.42 * np.clip(np.hypot(x / width - 0.5, y / height - 0.5) * 1.35, 0, 1) ** 2.2)[..., None]
    out += np.random.default_rng(3).normal(0, 1.6, (height, width, 1))
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(target)


if __name__ == "__main__":
    main()

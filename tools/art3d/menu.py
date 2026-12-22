"""Render the menu background: scouts on a ridge, looking out over a base at dusk.

Usage: python3 menu.py [share of the full size, for a quick look] [output file]
One unit is one meter here, so the models from models.py are placed about six times as large.
"""
import math
import random
import sys

import bpy
import numpy as np
from mathutils import Vector, noise as smooth_noise
from PIL import Image, ImageFilter

import hero
import kit
import models as m
from build import ART
from terrain import noise

WIDTH, HEIGHT = 1920, 1080
SUN = (0.545, 0.375)  # Place in the picture
HAZE = (170, 88, 46)
FAR = 900.0  # Distance where the depth picture ends
TILE = 6.0  # Meters per tile


def dune(x, y):
    """Height of the desert: a ridge under the scouts, a valley with the base, then dunes."""
    ridge = 5.2 / (1 + math.exp((y - 7.0 - 0.9 * math.sin(x * 0.22)) / 1.5))
    small = 0.10 * smooth_noise.noise(Vector((x * 0.35, y * 0.35, 1))) + 0.035 * smooth_noise.noise(Vector((x * 1.3, y * 1.1, 4)))
    back = min(1.0, max(0.0, (y - 130) / 170)) ** 1.3
    crest = 1 - abs(smooth_noise.noise(Vector((x * 0.0075 + 3.1, y * 0.010, 2)))) * 1.7
    fine = 1 - abs(smooth_noise.noise(Vector((x * 0.028, y * 0.035 + x * 0.008, 7)))) * 1.6
    low = 1.2 * smooth_noise.noise(Vector((x * 0.04, y * 0.04, 9))) * min(1, max(0, (y - 12) / 20))
    return ridge + small + low + back * (17 * crest + 7 * fine)


def sand():
    mat = bpy.data.materials.new("Dusk sand")
    mat.use_nodes = True
    n, link = mat.node_tree.nodes, mat.node_tree.links.new
    shade = n["Principled BSDF"]
    shade.inputs["Roughness"].default_value = 0.95
    place = n.new("ShaderNodeNewGeometry").outputs["Position"]
    patches, grain, wave = n.new("ShaderNodeTexNoise"), n.new("ShaderNodeTexNoise"), n.new("ShaderNodeTexWave")
    patches.inputs["Scale"].default_value, patches.inputs["Detail"].default_value = 0.6, 8
    grain.inputs["Scale"].default_value, grain.inputs["Detail"].default_value = 38, 4
    wave.bands_direction = "Y"
    wave.inputs["Scale"].default_value, wave.inputs["Distortion"].default_value = 1.1, 14.0
    wave.inputs["Detail"].default_value, wave.inputs["Detail Scale"].default_value = 3, 0.45
    for node in (patches, grain, wave):
        link(place, node.inputs["Vector"])
    ramp = n.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (*kit.srgb("#5d432c"), 1)
    ramp.color_ramp.elements[1].color = (*kit.srgb("#967048"), 1)
    link(patches.outputs[0], ramp.inputs[0])
    link(ramp.outputs[0], shade.inputs["Base Color"])
    ripples, rough = n.new("ShaderNodeBump"), n.new("ShaderNodeBump")
    ripples.inputs["Strength"].default_value, ripples.inputs["Distance"].default_value = 0.30, 0.04
    rough.inputs["Strength"].default_value, rough.inputs["Distance"].default_value = 0.5, 0.006
    link(wave.outputs["Fac"], ripples.inputs["Height"])
    link(grain.outputs[0], rough.inputs["Height"])
    link(ripples.outputs[0], rough.inputs["Normal"])
    link(rough.outputs[0], shade.inputs["Normal"])
    return mat


def ground():
    mat = sand()
    columns, rows = 340, 420
    verts = []
    for j in range(rows + 1):
        y = -5 + 640 * (j / rows) ** 3.0
        half = 14 + (y + 5) * 1.05
        verts += [((i / columns * 2 - 1) * half + 0.3 * y * 0, y, 0) for i in range(columns + 1)]
    verts = [(x, y, dune(x, y)) for x, y, _ in verts]
    k = columns + 1
    kit._mesh(verts, [(j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i) for j in range(rows) for i in range(columns)], mat, 0, True)


def place(build, x, y, turn, size=1.0, sink=0.0):
    before = set(bpy.data.objects)
    with kit.group((x, y, dune(x, y) - sink), (0, 0, turn)):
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


def the_maw():
    """The animal far away, rising out of the dunes. Seen as a shadow in the haze."""
    chitin = kit.std("chitin")
    path = [Vector((-26 + 9 * t - 0.6 * t * t, 0, -10 + 33 * math.sin(min(1.0, t / 5.2) * 1.75) )) for t in [i * 0.2 for i in range(28)]]
    for i, (a, b) in enumerate(zip(path, path[1:])):
        r = 5.6 - 0.05 * i
        ring = kit.lathe(0, 0, [(r * 0.86, 0), (r, 0.45), (r * 1.02, 1.2), (r * 0.88, 2.1)], chitin, 28)
        ring.location, ring.rotation_euler = a, (b - a).to_track_quat("Z", "Y").to_euler()
        if i % 2 == 0:
            side = (b - a).normalized().cross(Vector((0, 1, 0)))
            kit.tube(tuple(a - side * r * 0.9), tuple(a - side * (r + 3.4) - (b - a).normalized() * 2.4), 1.0, chitin, 0.05, sides=8)
    tip, way = path[-1], (path[-1] - path[-2]).normalized()
    up = way.cross(Vector((0, 1, 0)))
    for k in range(6):
        q = k * math.pi / 3 + 0.4
        out = Vector((0, 1, 0)) * math.cos(q) + up * math.sin(q)
        points = [tip + out * 3.8, tip + out * 7.6 + way * 4.5, tip + out * 7.0 + way * 9.5, tip + out * 3.2 + way * 13.0]
        for (a, b), (ra, rb) in zip(zip(points, points[1:]), ((1.7, 1.35), (1.35, 0.8), (0.8, 0.05))):
            kit.tube(tuple(a), tuple(b), ra, chitin, rb, sides=12)
            kit.ball(*a, ra * 1.02, chitin)


def scene():
    ground()
    place(lambda: hero.soldier("stand", 0.75, 1, 16), 1.35, 1.2, 68)
    place(lambda: hero.soldier("walk", 0.6, 4, -10), 0.35, 7.2, 96)
    place(lambda: hero.soldier("stand", 0.9, 7, 25), -0.95, 5.4, 80)
    for name, x, y, turn, size in (("palace", 26, 118, 0, 1.5), ("heavy_factory", 58, 112, 0, 1.3), ("power_plant", 0, 126, 0, 1.3),
                                   ("radar", 44, 92, 0, 1.2), ("refinery", 82, 126, 0, 1.4), ("spaceport", 74, 88, 0, 1.2), ("barracks", 8, 98, 0, 1.1)):
        place(m.BUILDINGS[name][0], x, y, turn, TILE * size, 0.4)
    column = ("battle_tank", "battle_tank", "rocket_truck", "battle_tank", "armored_car", "battle_tank", "armored_car")
    for i, name in enumerate(column):
        place(vehicle(name, (6, -8, 0, 5)[i % 4]), -9.0 + i * 4.0 + 0.8 * math.sin(i * 2), 40 + i * 9, 70 - i * 2, TILE * 0.95)
    place(vehicle("colossus_tank", 14), 4.6, 45, 80, TILE)
    for i, (x, z) in enumerate(((-6, 34), (12, 44), (-26, 47))):
        with kit.group((x, 110 + i * 34, z), (3, 8, 62)):
            m.VEHICLES["skylift"][0]()
    for obj in bpy.data.objects:
        if obj.type == "EMPTY" and obj.parent == kit._root[0] and obj.location.z > 25:
            obj.scale = (TILE,) * 3
    with kit.group((-22, 235, dune(-22, 235) - 3), (0, 0, 12)):
        the_maw()


def lights():
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (-0.10, 1.0, 0.20), 6.5, (1.0, 0.47, 0.20), 1.2)
    kit._light("Rim", (-0.95, 0.35, 0.35), 1.3, (1.0, 0.42, 0.20), 12)
    kit._light("Fill", (0.55, -0.9, 0.8), 0.42, (0.50, 0.55, 0.95), 40)
    sky = bpy.context.scene.world.node_tree.nodes["Background"]
    sky.inputs[0].default_value, sky.inputs[1].default_value = (0.55, 0.34, 0.36, 1), 0.30


def distance():
    """Material that shows how far away things are, as the square root to keep detail up close."""
    mat = bpy.data.materials.new("Distance")
    mat.use_nodes = True
    n, link = mat.node_tree.nodes, mat.node_tree.links.new
    n.clear()
    view, scale, root = n.new("ShaderNodeCameraData"), n.new("ShaderNodeMapRange"), n.new("ShaderNodeMath")
    scale.inputs[2].default_value = FAR
    root.operation = "SQRT"
    light, out = n.new("ShaderNodeEmission"), n.new("ShaderNodeOutputMaterial")
    link(view.outputs["View Distance"], scale.inputs[0])
    link(scale.outputs[0], root.inputs[0])
    link(root.outputs[0], light.inputs[0])
    link(light.outputs[0], out.inputs[0])
    return mat


def shoot(width, height, name):
    r = bpy.context.scene.render
    r.resolution_x, r.resolution_y, r.filepath = width, height, f"{kit.TEMP}/{name}.png"
    bpy.ops.render.render(write_still=True)
    return np.asarray(Image.open(r.filepath).convert("RGBA")).astype(np.float32)


def stretched(field, width, height):
    low, high = field.min(), field.max()
    picture = Image.fromarray(((field - low) / (high - low) * 255).astype(np.uint8)).resize((width, height), Image.BICUBIC)
    return np.asarray(picture).astype(np.float32) / 255 * (high - low) + low


def sky(width, height):
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    x, y = x / width, y / height
    stops = np.array([(17, 15, 24), (40, 26, 36), (96, 48, 40), (176, 90, 48), (222, 136, 70)], np.float32)
    at = np.clip(y / 0.52, 0, 1) ** 1.25 * 4
    low = np.clip(at.astype(int), 0, 3)
    part = (at - low)[..., None]
    out = stops[low] * (1 - part) + stops[low + 1] * part
    # Torn clouds, long and thin near the horizon, lit from below by the sun
    big = noise(190, 31, 30) + 0.55 * noise(110, 32, 12) + 0.26 * noise(60, 33, 5) + 0.12 * noise(26, 34, 2.5)
    cover = stretched(big[:560], width, height)
    under = stretched(np.roll(big, -7, 0)[:560], width, height)
    thick = np.clip((cover + 0.15) * 0.75, 0, 1)[..., None]
    edge = np.clip(cover - under + 0.10, 0, 1)[..., None]
    away = np.hypot((x - SUN[0]) * WIDTH / HEIGHT, (y - SUN[1]) * 1.25)[..., None]
    near = np.exp(-((away / 0.55) ** 1.3))
    out = out * (1 - 0.55 * thick) + np.array((34, 20, 26)) * 0.42 * thick
    out += edge * (16 + 190 * near) * np.array((1.0, 0.46, 0.20))
    out += np.array((255, 140, 62)) * (0.62 * np.exp(-((away / 0.24) ** 1.1)) + 0.22 * near)
    disc = np.clip((0.034 - away) * height / 3, 0, 1)
    return out * (1 - disc) + np.array((255, 236, 190)) * disc


def main():
    share = float(sys.argv[1]) if len(sys.argv) > 1 else 1.0
    target = sys.argv[2] if len(sys.argv) > 2 else ART / "ui/menu_background.png"
    width, height = round(WIDTH * share), round(HEIGHT * share)
    kit.reset(96 if share == 1 else 24)
    scene()
    camera = bpy.context.scene.camera
    camera.data.type = "PERSP"
    camera.data.lens, camera.data.clip_end = 32, 3000
    camera.location = (0.0, -2.6, dune(0, -2.6) + 1.35)
    camera.rotation_euler = Vector((0.0, 1.0, -0.035)).to_track_quat("-Z", "Y").to_euler()
    lights()
    picture = shoot(width, height, "menu")
    bpy.context.view_layer.material_override = distance()
    scene_ = bpy.context.scene
    scene_.cycles.samples, scene_.cycles.use_denoising = 8, False
    scene_.view_settings.view_transform = "Raw"
    depth = (shoot(width, height, "menu_depth")[..., :1] / 255) ** 2 * FAR

    alpha = picture[..., 3:] / 255
    thick = 1 - np.exp(-np.clip(depth - 9, 0, None) / 125)
    y, x = np.mgrid[0:height, 0:width]
    away = np.hypot((x / width - SUN[0]) * 1.78, y / height - SUN[1])[..., None]
    near_sun = np.exp(-((away / 0.40) ** 1.3))
    haze = np.array(HAZE) * (0.62 + 0.80 * near_sun)
    front = picture[..., :3] * (1 - thick) + haze * thick
    out = front * alpha + sky(width, height) * (1 - alpha)
    # Dust drifts through the valley, and the sun spills over the edges in front of it
    drift = stretched((noise(120, 51, 20) + 0.5 * noise(40, 52, 9))[:600], width, height)[..., None]
    valley = np.exp(-(((y / height - 0.60) / 0.09) ** 2))[..., None] * np.clip((depth - 14) / 40, 0, 1) * alpha
    out += np.clip(drift + 0.6, 0, 2) * valley * np.array((70, 36, 18))
    out += np.array((255, 128, 54)) * 0.20 * np.exp(-((away / 0.26) ** 1.2))
    bright = Image.fromarray(np.clip(out - 165, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(width / 70))
    out += np.asarray(bright).astype(np.float32) * 0.7
    out *= (1 - 0.55 * np.clip(np.hypot(x / width - 0.55, y / height - 0.5) * 1.3, 0, 1) ** 2)[..., None]
    out += np.random.default_rng(3).normal(0, 2.0, (height, width, 1))
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(target)


if __name__ == "__main__":
    main()

"""Modeling and rendering kit for the pre-rendered sprites (Blender's bpy module).

One Blender unit is one map tile. +x is east on the screen, +y is north, z is up.
The camera looks north and down, tilted so that the ground stays square on
screen while a point at height h tiles is drawn h * RISE tiles higher.
"""
import math
import os
import tempfile

import bpy
import numpy as np
from mathutils import Vector
from PIL import Image, ImageFilter

RISE = 0.75
TILT = math.atan(RISE)
DENSITY = 64  # Image pixels per tile
TEMP = os.path.join(tempfile.gettempdir(), "sandbreaker-art")
SOFTNESS = 2.2  # How much every edge is rounded
PAINT = 0.86  # Strength of the player color; the rest is faded metal

_materials = {}
_root = [None]


def reset(samples=48):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _materials.clear()
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    c = scene.cycles
    c.samples = samples
    c.use_denoising = True
    c.max_bounces = 5
    c.device = "CPU"
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Sky")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.50, 0.56, 0.75, 1)
    bg.inputs[1].default_value = 0.27
    _light("Sun", (-0.80, 0.30, 1.05), 4.9, (1.0, 0.85, 0.66), 1.5)
    _light("Fill", (0.35, -1.0, 0.55), 0.5, (0.62, 0.74, 1.0), 25)
    cam = bpy.data.cameras.new("Camera")
    cam.type = "ORTHO"
    cam.sensor_fit = "HORIZONTAL"
    obj = bpy.data.objects.new("Camera", cam)
    scene.collection.objects.link(obj)
    scene.camera = obj
    obj.rotation_euler = (TILT, 0, 0)
    obj.location = Vector((0, -math.sin(TILT), math.cos(TILT))) * 40
    _root[0] = bpy.data.objects.new("Model", None)
    scene.collection.objects.link(_root[0])


def _light(name, toward, strength, color, angle):
    data = bpy.data.lights.new(name, "SUN")
    data.energy, data.color, data.angle = strength, color, math.radians(angle)
    obj = bpy.data.objects.new(name, data)
    obj.rotation_euler = Vector(toward).to_track_quat("Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(obj)


# Materials --------------------------------------------------------------------

def srgb(hex_color):
    c = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


def material(name, color, metallic=0.3, rough=0.55, wear=0.6, dirt=0.75, glow=0.0, team=False, panels=0.0, rust=0.45, fade=None, dust=0.6):
    """Painted metal, or a glowing lamp when glow is set.

    fade=(a, b, start, power) makes the picture transparent toward the edge of a
    rounded footprint with half sizes a and b, so that it melts into the ground.

    Painted metal: chipped bright edges, grime in corners, dust near the ground."""
    if name in _materials:
        return _materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    t = mat.node_tree
    n, link = t.nodes, t.links.new
    n.clear()
    out = n.new("ShaderNodeOutputMaterial")
    out.name = "Out"
    base = (*srgb(color), 1)
    if glow:
        e = n.new("ShaderNodeEmission")
        e.inputs[0].default_value, e.inputs[1].default_value = base, glow
        final = e
    else:
        def mix(a, b, fac, mode="MIX"):
            m = n.new("ShaderNodeMix")
            m.data_type, m.blend_type = "RGBA", mode
            for sock, value in ((m.inputs[6], a), (m.inputs[7], b), (m.inputs[0], fac)):
                if hasattr(value, "links"):
                    link(value, sock)
                else:
                    sock.default_value = value
            return m.outputs[2]

        def ramp(value, lo, hi):
            r = n.new("ShaderNodeMapRange")
            link(value, r.inputs[0])
            r.inputs[1].default_value, r.inputs[2].default_value = lo, hi
            return r.outputs[0]

        def mul(a, b):
            m = n.new("ShaderNodeMath")
            m.operation = "MULTIPLY"
            for sock, value in zip(m.inputs, (a, b)):
                if hasattr(value, "links"):
                    link(value, sock)
                else:
                    sock.default_value = value
            return m.outputs[0]

        coord = n.new("ShaderNodeTexCoord").outputs["Object"]

        def noise(scale, detail=4):
            x = n.new("ShaderNodeTexNoise")
            link(coord, x.inputs["Vector"])
            x.inputs["Scale"].default_value, x.inputs["Detail"].default_value = scale, detail
            return x.outputs[0]

        geo = n.new("ShaderNodeNewGeometry")
        bevel = n.new("ShaderNodeBevel")
        bevel.inputs[0].default_value = 0.022
        dot = n.new("ShaderNodeVectorMath")
        dot.operation = "DOT_PRODUCT"
        link(bevel.outputs[0], dot.inputs[0])
        link(geo.outputs["Normal"], dot.inputs[1])
        edge = mul(ramp(dot.outputs["Value"], 0.995, 0.90), ramp(noise(14), 0.38, 0.55))
        ao = n.new("ShaderNodeAmbientOcclusion")
        ao.inputs["Distance"].default_value = 0.16
        ao.samples = 8
        corner = ramp(ao.outputs["AO"], 0.95, 0.35)

        c = mix(base, tuple(v * 0.42 for v in base[:3]) + (1,), ramp(noise(6, 8), 0.38, 0.72))
        c = mix(c, tuple(v * 0.30 for v in base[:3]) + (1,), mul(ramp(noise(26, 3), 0.56, 0.70), 0.7))
        if team:
            spots, broad = ramp(noise(11, 8), 0.66, 0.50), ramp(noise(2.6, 3), 0.72, 0.38)
            keep = n.new("ShaderNodeMapRange")
            link(mul(spots, broad), keep.inputs[0])
            keep.inputs[3].default_value, keep.inputs[4].default_value = 0.30, 1.0
            paint = keep.outputs[0]
            c = mix(tuple(v * 0.45 for v in base[:3]) + (1,), c, paint)
        if not team:  # Rust blooms and streaks that run down the sides
            c = mix(c, (*srgb("#5a3320"), 1), mul(ramp(noise(4.3, 7), 0.55, 0.68), 0.8 * rust))
            squash = n.new("ShaderNodeMapping")
            link(coord, squash.inputs[0])
            squash.inputs["Scale"].default_value = (30, 30, 2.5)
            streak = n.new("ShaderNodeTexNoise")
            link(squash.outputs[0], streak.inputs["Vector"])
            c = mix(c, (0.012, 0.010, 0.009, 1), mul(ramp(streak.outputs[0], 0.56, 0.72), 0.55 * min(1, rust * 2)))
        if panels:
            brick = n.new("ShaderNodeTexBrick")
            link(coord, brick.inputs["Vector"])
            brick.inputs["Scale"].default_value = panels
            brick.offset = 0.0
            brick.inputs["Mortar Size"].default_value = 0.012
            brick.inputs["Color1"].default_value = (1, 1, 1, 1)
            brick.inputs["Color2"].default_value = (0.80, 0.80, 0.80, 1)
            brick.inputs["Mortar"].default_value = (0.22, 0.22, 0.22, 1)
            c = mix(c, brick.outputs[0], 0.85, "MULTIPLY")
        bright = (0.62, 0.62, 0.62, 1) if team else tuple(min(1, v * 1.6 + 0.26) for v in base[:3]) + (1,)
        c = mix(c, bright, mul(edge, wear))
        c = mix(c, (0.10, 0.10, 0.10, 1) if team else (0.018, 0.013, 0.010, 1), mul(corner, dirt))
        if not team:
            sep = n.new("ShaderNodeSeparateXYZ")
            link(geo.outputs["Position"], sep.inputs[0])
            low = mul(ramp(sep.outputs[2], 0.16, 0.0), ramp(noise(9), 0.3, 0.7))
            c = mix(c, (*srgb("#b98a50"), 1), mul(low, dust))
        final = n.new("ShaderNodeBsdfPrincipled")
        link(c, final.inputs["Base Color"])
        final.inputs["Metallic"].default_value = metallic
        final.inputs["Roughness"].default_value = rough
    final.name = "Lit"
    link(final.outputs[0], out.inputs[0])
    flat = n.new("ShaderNodeEmission")  # Mask render: red = team color, green = glow
    flat.name = "Mask"
    flat.inputs[0].default_value = (float(team), float(bool(glow)), 0, 1)
    if team:  # Paint that has flaked and faded lets the metal through
        shade = n.new("ShaderNodeCombineColor")
        link(mul(paint, PAINT), shade.inputs[0])
        link(shade.outputs[0], flat.inputs[0])
    if fade:  # Mask render: blue = how transparent the surface is
        a, b, start, power = fade
        split = n.new("ShaderNodeSeparateXYZ")
        link(coord, split.inputs[0])

        def term(sock, half):
            m = n.new("ShaderNodeMath")
            m.operation = "ABSOLUTE"
            link(mul(sock, 1 / half), m.inputs[0])
            q = n.new("ShaderNodeMath")
            q.operation = "POWER"
            link(m.outputs[0], q.inputs[0])
            q.inputs[1].default_value = power
            return q.outputs[0]

        total = n.new("ShaderNodeMath")
        total.operation = "ADD"
        link(term(split.outputs[0], a), total.inputs[0])
        link(term(split.outputs[1], b), total.inputs[1])
        uneven = n.new("ShaderNodeMath")
        uneven.operation = "MULTIPLY_ADD"
        link(noise(4.5, 5), uneven.inputs[0])
        uneven.inputs[1].default_value, uneven.inputs[2].default_value = 0.9, -0.45
        edge = n.new("ShaderNodeMath")
        edge.operation = "ADD"
        link(total.outputs[0], edge.inputs[0])
        link(uneven.outputs[0], edge.inputs[1])
        shade = n.new("ShaderNodeCombineColor")
        link(ramp(edge.outputs[0], start, 1.0), shade.inputs[2])
        link(shade.outputs[0], flat.inputs[0])
    _materials[name] = mat
    return mat


def std(name):
    """The shared set of materials."""
    return material(name, **{
        "hull": dict(color="#5b6066", metallic=0.45, panels=0),
        "plate": dict(color="#484d55", metallic=0.45, panels=2),
        "dark": dict(color="#2c2f35", metallic=0.5, rough=0.5),
        "black": dict(color="#141517", metallic=0.2, rough=0.7, wear=0.25),
        "steel": dict(color="#8b8e93", metallic=0.8, rough=0.35),
        "rust": dict(color="#64402b", metallic=0.4, rough=0.7),
        "tan": dict(color="#6f624f", metallic=0.2, panels=2),
        "concrete": dict(rust=0.15, color="#57544f", metallic=0.0, rough=0.9, wear=0.3, panels=1),
        "hazard": dict(color="#c08414", metallic=0.2),
        "cloth": dict(rust=0.1, color="#4e4839", metallic=0.0, rough=0.9, wear=0.2),
        "skin": dict(color="#a87a5a", rust=0.0, metallic=0.0, rough=0.8, wear=0.0),
        "team": dict(color="#c4c4c4", metallic=0.25, rough=0.42, team=True, wear=0.6, dirt=1.0),
        "glass": dict(color="#123848", metallic=0.6, rough=0.08, wear=0.0, dirt=0.3, rust=0.0),
        "chitin": dict(dust=0.0, color="#4a2a24", metallic=0.15, rough=0.45, wear=0.8, dirt=1.0, rust=0.2),
        "bone": dict(dust=0.0, color="#b8a78a", metallic=0.0, rough=0.5, wear=0.3, dirt=1.0, rust=0.2),
        "flesh": dict(dust=0.0, color="#4c1016", metallic=0.0, rough=0.35, wear=0.0, dirt=1.0, rust=0.0),
        "lamp": dict(color="#ffd27a", glow=1.3),
        "cyan": dict(color="#3fc4f0", glow=1.0),
        "red_lamp": dict(color="#ff3a20", glow=1.6),
        "furnace": dict(color="#ff7a1e", glow=1.35),
        "furnace_dim": dict(color="#b8430c", glow=0.8),
        "toxic_glow": dict(color="#7dff4a", glow=0.9),
        "plasma": dict(color="#3f7dff", glow=1.1),
        "violet": dict(color="#a040ff", glow=1.0),
        "warhead": dict(color="#b8371f", metallic=0.2),
    }[name])


# Shapes -----------------------------------------------------------------------

class group:
    """Everything built inside the with block moves and turns together."""

    def __init__(self, loc=(0, 0, 0), rot=(0, 0, 0)):
        self.loc, self.rot = loc, rot

    def __enter__(self):
        obj = bpy.data.objects.new("Group", None)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent, self.outer = _root[0], _root[0]
        obj.location, obj.rotation_euler = self.loc, [math.radians(a) for a in self.rot]
        _root[0] = obj
        return obj

    def __exit__(self, *_):
        _root[0] = self.outer


def _mesh(verts, faces, mat, bevel=0.0, smooth=False, parent=None, loc=(0, 0, 0), rot=(0, 0, 0)):
    me = bpy.data.meshes.new("m")
    me.from_pydata(verts, [], faces)
    me.validate()
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(std(mat) if isinstance(mat, str) else mat)
    if smooth:
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    obj = bpy.data.objects.new("m", me)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent or _root[0]
    obj.location, obj.rotation_euler = loc, [math.radians(a) for a in rot]
    if bevel:
        b = obj.modifiers.new("b", "BEVEL")
        size = min(max(v[k] for v in verts) - min(v[k] for v in verts) for k in range(3))
        b.width, b.segments, b.limit_method = min(max(bevel * SOFTNESS, size * 0.22), size * 0.45), 4, "ANGLE"
        b.use_clamp_overlap = True
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        w = obj.modifiers.new("w", "WEIGHTED_NORMAL")
        w.keep_sharp = False
    return obj


def box(x, y, z, sx, sy, sz, mat="hull", bevel=0.015, top=(1, 1), shift=(0, 0), rot=(0, 0, 0)):
    """Box centered on x, y with its bottom at z. top scales the upper face."""
    a, b = sx / 2, sy / 2
    p, q = a * top[0], b * top[1]
    u, v = shift
    verts = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0),
             (u - p, v - q, sz), (u + p, v - q, sz), (u + p, v + q, sz), (u - p, v + q, sz)]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return _mesh(verts, faces, mat, bevel, loc=(x, y, z), rot=rot)


def prism(points, z0, z1, mat="hull", bevel=0.015, axis="z", loc=(0, 0, 0), rot=(0, 0, 0), top=1.0):
    """Extrude a polygon. axis z: points are (x, y). axis y: points are (x, z)."""
    k = len(points)
    lower = [(a, b, z0) for a, b in points]
    upper = [(a * top, b * top, z1) for a, b in points]
    verts = lower + upper
    if axis == "y":
        verts = [(a, c, b) for a, b, c in verts]
    faces = [tuple(range(k))[::-1], tuple(range(k, 2 * k))]
    faces += [(i, (i + 1) % k, (i + 1) % k + k, i + k) for i in range(k)]
    return _mesh(verts, faces, mat, bevel, loc=loc, rot=rot)


def lathe(x, y, profile, mat="hull", sides=32, rot=(0, 0, 0), z=0.0, smooth=True, bevel=0.0):
    """Turn a (radius, height) profile around the z axis."""
    verts, faces = [], []
    for r, h in profile:
        verts += [(r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides), h) for i in range(sides)]
    for j in range(len(profile) - 1):
        for i in range(sides):
            k = (i + 1) % sides
            faces.append((j * sides + i, j * sides + k, (j + 1) * sides + k, (j + 1) * sides + i))
    faces += [tuple(range(sides))[::-1], tuple(range((len(profile) - 1) * sides, len(profile) * sides))]
    obj = _mesh(verts, faces, mat, bevel, smooth, loc=(x, y, z), rot=rot)
    if smooth:
        mod = obj.modifiers.new("e", "EDGE_SPLIT")
        mod.split_angle = math.radians(35)
    return obj


def tube(a, b, r, mat="dark", r2=None, sides=20):
    """Cylinder or cone from point a to point b."""
    a, b = Vector(a), Vector(b)
    obj = lathe(0, 0, [(r, 0), (r2 if r2 is not None else r, (b - a).length)], mat, sides)
    obj.location = a
    obj.rotation_euler = (b - a).to_track_quat("Z", "Y").to_euler()
    return obj


def pipe(points, r, mat="steel"):
    for a, b in zip(points, points[1:]):
        tube(a, b, r, mat, sides=12)
    for p in points[1:-1]:
        ball(*p, r * 1.15, mat)


def ball(x, y, z, r, mat="hull", squash=1.0, sides=24):
    n = 10
    prof = [(max(1e-3, r * math.sin(math.pi * i / n)), -r * squash * math.cos(math.pi * i / n)) for i in range(n + 1)]
    return lathe(x, y, prof, mat, sides, z=z)


# Rendering ----------------------------------------------------------------------

def _shoot(width, height, path):
    r = bpy.context.scene.render
    r.resolution_x, r.resolution_y, r.resolution_percentage = width, height, 100
    r.pixel_aspect_x, r.pixel_aspect_y = 1 / math.cos(TILT), 1
    bpy.context.scene.camera.data.ortho_scale = width / DENSITY
    r.filepath = path
    bpy.ops.render.render(write_still=True)
    return Image.open(path).convert("RGBA")


def _crisp(image, faded=None):
    """Sharpen, and darken the silhouette except where the picture fades out."""
    alpha = image.getchannel("A")
    sharp = image.convert("RGB").filter(ImageFilter.UnsharpMask(1.2, 60, 0))
    inner = np.asarray(alpha.filter(ImageFilter.MinFilter(3)), np.float32) / 255
    rim = 0.32 * (1 - inner) * (1 if faded is None else 1 - faded)
    rgb = np.asarray(sharp, np.float32) * (1 - rim)[..., None]
    out = Image.fromarray(rgb.astype(np.uint8)).convert("RGBA")
    out.putalpha(alpha)
    return out


def _wire(node):
    for m in _materials.values():
        t = m.node_tree
        t.links.new(t.nodes[node].outputs[0], t.nodes["Out"].inputs[0])


def _models():
    return [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name != "Ground"]


def _ground(catcher):
    g = bpy.data.objects.get("Ground")
    if not g:
        me = bpy.data.meshes.new("Ground")
        me.from_pydata([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)])
        g = bpy.data.objects.new("Ground", me)
        bpy.context.scene.collection.objects.link(g)
        mat = bpy.data.materials.new("Sand")
        mat.use_nodes = True
        mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*srgb("#b98a50"), 1)
        me.materials.append(mat)
    g.is_shadow_catcher = catcher
    g.visible_camera = catcher
    return g


def render(width, height, heading=0.0, shadow=True, floor=0.0, ghosts=()):
    """Render the model. The image center is the model's ground origin.

    Returns color, team, glow and shadow images. heading turns clockwise on screen.
    floor is the height of the ground that bounces light; lower it for pits.
    ghosts are objects that only show up in the shadow.
    """
    os.makedirs(TEMP, exist_ok=True)
    stem = f"{TEMP}/{os.getpid()}"
    scene = bpy.context.scene
    _root[0].rotation_euler = (0, 0, -math.radians(heading))
    samples = scene.cycles.samples
    _ground(False).location.z = floor
    for o in ghosts:
        o.hide_render = True
    color = _shoot(width, height, f"{stem}_c.png")
    _wire("Mask")
    scene.cycles.samples, scene.cycles.use_denoising = 12, False
    mask = _shoot(width, height, f"{stem}_m.png")
    _wire("Lit")
    shade = None
    for o in ghosts:
        o.hide_render = False
    if shadow:
        _ground(True)
        for o in _models():
            o.visible_camera = False
        scene.cycles.samples, scene.cycles.use_denoising = 32, True
        shade = _shoot(width, height, f"{stem}_s.png")
        a = np.asarray(shade).copy()
        a[..., :3] = (18, 10, 20)
        shade = Image.fromarray(a, "RGBA")
        for o in _models():
            o.visible_camera = True
        _ground(False)
    scene.cycles.samples, scene.cycles.use_denoising = samples, True
    parts = np.asarray(mask) / 255.0
    pixels = np.asarray(_crisp(color, parts[..., 2])).copy()
    pixels[..., 3] = (pixels[..., 3] * (1 - parts[..., 2])).astype(np.uint8)
    color = Image.fromarray(pixels, "RGBA")
    team, glow = pixels.copy(), pixels.copy()
    team[..., 3] = (pixels[..., 3] * parts[..., 0]).astype(np.uint8)
    gray = np.asarray(color.convert("L")).astype(float) * 1.15
    team[..., :3] = np.clip(gray, 0, 255).astype(np.uint8)[..., None]
    glow[..., 3] = (pixels[..., 3] * parts[..., 1]).astype(np.uint8)
    return color, Image.fromarray(team, "RGBA"), Image.fromarray(glow, "RGBA"), shade


def portrait(width, height, span, lift=0.3, turn=0.0):
    """Close-up for the build menu, on dark ground. Returns color and team images."""
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    _root[0].rotation_euler = (0, 0, -math.radians(turn))
    ground = _ground(False)
    ground.visible_camera = True
    ground.active_material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.05, 0.036, 0.028, 1)
    tilt = math.radians(54)
    cam.rotation_euler = (tilt, 0, 0)
    cam.location = Vector((0, -math.sin(tilt), math.cos(tilt))) * 30 + Vector((0, 0, lift))
    r = scene.render
    r.resolution_x, r.resolution_y, r.pixel_aspect_x, r.pixel_aspect_y = width, height, 1, 1
    cam.data.ortho_scale = span

    def shoot(name):
        r.filepath = f"{TEMP}/{os.getpid()}_{name}.png"
        bpy.ops.render.render(write_still=True)
        return Image.open(r.filepath).convert("RGBA")

    color = _crisp(shoot("p"))
    _wire("Mask")
    ground.visible_camera = False
    scene.cycles.samples, scene.cycles.use_denoising = 12, False
    mask = np.asarray(shoot("q")) / 255.0
    pixels = np.asarray(color)
    team = np.empty_like(pixels)
    team[..., :3] = np.clip(np.asarray(color.convert("L")) * 1.15, 0, 255).astype(np.uint8)[..., None]
    team[..., 3] = (255 * mask[..., 0] * mask[..., 3]).astype(np.uint8)
    y, x = np.mgrid[0:height, 0:width]
    dim = 1 - 0.55 * np.clip(np.hypot(x / width - 0.5, y / height - 0.45) * 1.5, 0, 1) ** 2
    shown = pixels.copy()
    shown[..., :3] = (pixels[..., :3] * dim[..., None]).astype(np.uint8)
    shown[..., 3] = 255
    return Image.fromarray(shown, "RGBA"), Image.fromarray(team, "RGBA")

"""Materials and shapes for the models of real vehicles in Defence of Ukraine.

Models are written in metres, inside `with metres():`, facing +x with z up. Everything here
sits on top of ../kit.py, which owns the camera, the lights and the render passes.
"""
import math
import sys
from pathlib import Path

import bpy
from PIL import ImageFilter

sys.path.append(str(Path(__file__).resolve().parents[1]))
import kit  # noqa: E402

TILE = 6.4  # Metres per map tile for vehicles
MUD = "#4a3b2a"
ZOOM = [1.0]  # Size of the patterns in the paint; the menu picture is built in metres and changes it


class metres(kit.group):
    """Everything built inside is measured in metres."""

    def __init__(self, tile=TILE, loc=(0, 0, 0), rot=(0, 0, 0)):
        super().__init__(loc, rot)
        self.tile = tile

    def __enter__(self):
        super().__enter__()
        kit._root[0].scale = (1 / self.tile,) * 3


_plain_ground = kit._ground


def _ground(catcher):
    """The light that bounces off grass and soil is less orange than desert light."""
    ground = _plain_ground(catcher)
    ground.active_material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*kit.srgb("#6b6446"), 1)
    # The shadow pass only needs the outline of the model, so skip its costly materials and bounces
    scene = bpy.context.scene
    plain = bpy.data.materials.get("Plain") or bpy.data.materials.new("Plain")
    scene.view_layers[0].material_override = plain if catcher else None
    scene.cycles.max_bounces = 0 if catcher else 5
    return ground


def _shoot(width, height, path):
    """A slight blur cleans up a shadow far faster than the denoiser does."""
    scene = bpy.context.scene
    scene.render.use_persistent_data = True
    if not scene.view_layers[0].material_override:
        return _plain_shoot(width, height, path)
    scene.cycles.samples, scene.cycles.use_denoising = 12, False
    return _plain_shoot(width, height, path).filter(ImageFilter.GaussianBlur(1.1))


_plain_shoot = kit._shoot
kit._ground, kit._shoot = _ground, _shoot


# Materials --------------------------------------------------------------------

def paint(name, colors, scale=7.0, pattern="blotch", metallic=0.1, rough=0.62, wear=0.35, mud=0.8, streaks=0.35, dirt=0.75):
    """Painted armor. With several colors they form a camouflage pattern.

    pattern: blotch for soft patches, pixel for digital camouflage, bands for wide stripes."""
    if name in kit._materials:
        return kit._materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    n, link = mat.node_tree.nodes, mat.node_tree.links.new
    n.clear()

    def node(kind, *inputs, **props):
        x = n.new(kind)
        for key, value in props.items():
            setattr(x, key, value)
        for i, value in enumerate(inputs):
            if value is None:
                continue
            if hasattr(value, "links"):
                link(value, x.inputs[i])
            else:
                x.inputs[i].default_value = value
        return x

    def mix(a, b, fac):
        m = node("ShaderNodeMix", data_type="RGBA")
        for i, value in ((0, fac), (6, a), (7, b)):
            if hasattr(value, "links"):
                link(value, m.inputs[i])
            else:
                m.inputs[i].default_value = value
        return m.outputs[2]

    def ramp(value, lo, hi):
        return node("ShaderNodeMapRange", value, lo, hi).outputs[0]

    def mul(a, b):
        return node("ShaderNodeMath", a, b, operation="MULTIPLY").outputs[0]

    # Coordinates follow the whole model, so that the pattern runs across its parts
    whole = n.new("ShaderNodeTexCoord")
    whole.object = bpy.data.objects.get("Model")
    place = node("ShaderNodeMapping", whole.outputs["Object"], None, None, (ZOOM[0],) * 3).outputs[0]

    def noise(size, detail=3, at=None, shift=0.0):
        moved = node("ShaderNodeVectorMath", at or place, (shift, shift * 1.7, 0), operation="ADD").outputs[0]
        return node("ShaderNodeTexNoise", moved, None, size, detail).outputs[0]

    base = [(*kit.srgb(c), 1) for c in colors]
    c = base[0]
    at = place
    if pattern == "pixel":
        at = node("ShaderNodeVectorMath", place, (0.022,) * 3, operation="SNAP").outputs[0]
    elif pattern == "bands":
        at = node("ShaderNodeMapping", place, None, (0, 0, 0.6), (1.0, 0.45, 1.0)).outputs[0]
    for i, other in enumerate(base[1:]):
        c = mix(c, other, ramp(noise(scale, 2 if pattern != "pixel" else 4, at, 3.1 * (i + 1)), 0.52, 0.535))
    c = mix(c, (0.30, 0.29, 0.25, 1), mul(ramp(noise(5, 6), 0.45, 0.80), 0.35))  # Faded by the sun
    shade = node("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    link(ramp(noise(16, 7), 0.35, 0.65), shade.inputs[0])
    if hasattr(c, "links"):
        link(c, shade.inputs[6])
    else:
        shade.inputs[6].default_value = c
    shade.inputs[7].default_value = (0.70, 0.68, 0.64, 1)
    c = shade.outputs[2]

    geo = n.new("ShaderNodeNewGeometry")
    if streaks:
        run = node("ShaderNodeMapping", place, None, None, (60, 60, 4)).outputs[0]
        c = mix(c, (0.035, 0.024, 0.016, 1), mul(ramp(noise(1, 3, run), 0.56, 0.76), streaks))
    bevel = node("ShaderNodeBevel", 0.008)
    bevel.samples = 2
    dot = node("ShaderNodeVectorMath", bevel.outputs[0], geo.outputs["Normal"], operation="DOT_PRODUCT").outputs["Value"]
    c = mix(c, (0.36, 0.34, 0.29, 1), mul(mul(ramp(dot, 0.995, 0.90), ramp(noise(30), 0.36, 0.60)), wear))
    ao = n.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.07
    ao.samples = 3
    c = mix(c, (0.014, 0.012, 0.009, 1), mul(ramp(ao.outputs["AO"], 0.92, 0.35), dirt))
    if mud:
        z = node("ShaderNodeSeparateXYZ", geo.outputs["Position"]).outputs[2]
        c = mix(c, (*kit.srgb(MUD), 1), mul(mul(ramp(z, 0.17, 0.02), ramp(noise(14, 5), 0.30, 0.62)), mud))
    lit = node("ShaderNodeBsdfPrincipled", name="Lit")
    link(c, lit.inputs["Base Color"])
    lit.inputs["Metallic"].default_value, lit.inputs["Roughness"].default_value = metallic, rough
    out = node("ShaderNodeOutputMaterial", lit.outputs[0], name="Out")
    out.name, lit.name = "Out", "Lit"
    flat = node("ShaderNodeEmission", (0, 0, 0, 1))
    flat.name = "Mask"
    kit._materials[name] = mat
    return mat


def look(name):
    """The materials the models share."""
    if not isinstance(name, str):
        return name
    if name in ("team", "lamp", "red_lamp", "skin", "furnace"):
        return kit.std(name)
    return paint(name, **{
        "track": dict(colors=["#34302b"], metallic=0.5, rough=0.6, wear=0.9, mud=1.0),
        "rubber": dict(colors=["#201f1e"], metallic=0.0, rough=0.9, wear=0.1, mud=1.0, streaks=0),
        "black": dict(colors=["#171818"], rough=0.7, wear=0.15, mud=0.3, streaks=0),
        "gunmetal": dict(colors=["#3a3c3a"], metallic=0.6, rough=0.45, wear=0.6, mud=0),
        "steel": dict(colors=["#7d7f7e"], metallic=0.7, rough=0.4, mud=0.3),
        "grille": dict(colors=["#23241f"], metallic=0.3, rough=0.7, wear=0.7, mud=0),
        "wood": dict(colors=["#6b4d30", "#54402b"], scale=20, rough=0.95, wear=0, mud=0.5),
        "canvas": dict(colors=["#6a6448", "#575238"], scale=12, rough=1.0, wear=0, mud=0.3),
        "glass": dict(colors=["#16242a"], metallic=0.5, rough=0.1, wear=0, mud=0.1, streaks=0, dirt=0.3),
        # Ukraine: digital camouflage on own vehicles, plain green or sand on Western ones
        "ua_pixel": dict(colors=["#6f7352", "#4b5a3a", "#8d8863", "#343a2b"], scale=9, pattern="pixel"),
        "ua_green": dict(colors=["#56603e"]),
        "nato_green": dict(colors=["#4c5a3d", "#4b3a2b", "#23251f"], scale=4.6),
        "sand": dict(colors=["#8d8464"]),
        "se_green": dict(colors=["#4f6040", "#2c3a2c", "#7c7a58"], scale=5.5),
        "ua_grey": dict(colors=["#9aa0a0"], mud=0, streaks=0.1),
        # Russia: dark plain green, on newer vehicles with sand and black
        "ru_green": dict(colors=["#465034"]),
        "ru_camo": dict(colors=["#4c5638", "#8b7a55", "#262822"], scale=4.2, pattern="bands"),
        "era_green": dict(colors=["#3e472f"], wear=0.6),
        "canister": dict(colors=["#6f6d55"], wear=0.5),
        "combine_red": dict(colors=["#8e2a1c"], metallic=0.2, rough=0.5),
        "combine_dark": dict(colors=["#3a3b3a"], metallic=0.3),
        "combine_yellow": dict(colors=["#c9992c"], mud=0.2),
        "grain": dict(colors=["#c79a45", "#a87c30"], scale=30, rough=1.0, wear=0, mud=0, streaks=0),
        # Bases
        "sandbag": dict(colors=["#8d8062", "#776b50"], scale=30, metallic=0, rough=1.0, wear=0, mud=0.4, streaks=0.1),
        "basket": dict(colors=["#8f8568", "#7a7057"], scale=16, metallic=0, rough=1.0, wear=0.1, mud=0.5, streaks=0.3),
        "earth": dict(colors=["#5c4a35"], metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "gravel": dict(colors=["#6b6760", "#565149"], scale=40, metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "trench_floor": dict(colors=["#3a2c1f", "#2f2419"], scale=14, metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "trench_bank": dict(colors=["#66523a", "#54422e", "#75624a"], scale=18, metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "trench_wood": dict(colors=["#6e5a41", "#5a4833"], scale=22, metallic=0, rough=0.95, wear=0.1, mud=0.4, streaks=0.2),
        "crate": dict(colors=["#6a6a45", "#59593a"], scale=20, metallic=0, rough=0.9, wear=0.3, mud=0.3),
        "galvanized": dict(colors=["#9ba09f", "#868b8a"], scale=9, metallic=0.55, rough=0.45, wear=0.2, mud=0.5, streaks=0.5),
        "insulator": dict(colors=["#6e3b28"], metallic=0, rough=0.3, wear=0, mud=0, streaks=0),
        "net_a": dict(colors=["#4e5836"], metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "net_b": dict(colors=["#3c452a"], metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "net_c": dict(colors=["#756a48"], metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "net_metal": dict(colors=["#3b4330"], metallic=0.3, rough=0.7, wear=0, mud=0),
        # Infantry
        "cloth_ua": dict(colors=["#7b7a58", "#59633f", "#96906e", "#3f4431"], scale=26, pattern="pixel", metallic=0, rough=0.95, wear=0, mud=0.5),
        "vest_ua": dict(colors=["#5d5f42"], metallic=0, rough=0.9, wear=0.1, mud=0, streaks=0.1),
        "helmet_ua": dict(colors=["#6c6d4b", "#565c3c"], scale=30, metallic=0, rough=0.9, wear=0.1, mud=0, streaks=0),
        "cloth_ru": dict(colors=["#4d5a3b", "#3b442c", "#6d5c40", "#23271c"], scale=26, pattern="pixel", metallic=0, rough=0.95, wear=0, mud=0.5),
        "vest_ru": dict(colors=["#3c4631"], metallic=0, rough=0.9, wear=0.1, mud=0, streaks=0.1),
        "helmet_ru": dict(colors=["#46523a", "#39422d"], scale=30, metallic=0, rough=0.9, wear=0.1, mud=0, streaks=0),
        "boots": dict(colors=["#4d3d2b"], metallic=0, rough=0.9, wear=0.2, mud=1.0, streaks=0),
        "glove": dict(colors=["#4a4233"], metallic=0, rough=0.95, wear=0.1, mud=0, streaks=0),
        "face": dict(colors=["#c28f6e"], metallic=0, rough=0.7, wear=0, mud=0.15, streaks=0),
        "strap": dict(colors=["#2f2f25"], metallic=0, rough=0.9, wear=0, mud=0, streaks=0),
        "hair": dict(colors=["#2a1d14"], metallic=0, rough=1.0, wear=0, mud=0, streaks=0),
        "gun_black": dict(colors=["#1f2021"], metallic=0.3, rough=0.5, wear=0.4, mud=0, streaks=0),
        "gun_tan": dict(colors=["#7b6c4d"], metallic=0.1, rough=0.7, wear=0.3, mud=0, streaks=0),
        "gun_wood": dict(colors=["#5b3522"], metallic=0, rough=0.6, wear=0.3, mud=0, streaks=0.2),
        "nlaw": dict(colors=["#6f7448"], metallic=0, rough=0.8, wear=0.2, mud=0, streaks=0.1),
        "javelin": dict(colors=["#4b523a"], metallic=0, rough=0.8, wear=0.3, mud=0, streaks=0.1),
        # Nature, towns and bridges
        "straw": dict(colors=["#9a8148"], rough=1.0, wear=0, streaks=0),
        "stalk": dict(colors=["#5c6e34"], rough=1.0, wear=0, streaks=0, mud=0),
        "petal": dict(colors=["#f0b91c", "#e0a015"], scale=30, rough=0.9, wear=0, streaks=0, mud=0, dirt=0.4),
        "seeds": dict(colors=["#3a2413"], rough=1.0, wear=0, streaks=0, mud=0),
        "bark": dict(colors=["#4b3a2a"], rough=1.0, wear=0, mud=0),
        "bark_white": dict(colors=["#b9b4a8", "#4a463f"], scale=26, rough=1.0, wear=0, mud=0),
        "brick": dict(colors=["#83493a", "#6d3a2e"], scale=22, metallic=0, rough=0.95, wear=0.5, mud=0.4),
        "plaster": dict(colors=["#a39a88", "#7e7466"], metallic=0, rough=0.95, wear=0.4, mud=0.5, streaks=0.6),
        "plaster_blue": dict(colors=["#7d95a0", "#7e7466"], metallic=0, rough=0.95, wear=0.4, mud=0.5, streaks=0.6),
        "plaster_yellow": dict(colors=["#b09a62", "#7e7466"], metallic=0, rough=0.95, wear=0.4, mud=0.5, streaks=0.6),
        "panel": dict(colors=["#8c8980", "#6e6b64"], metallic=0, rough=0.95, wear=0.4, mud=0.5, streaks=0.7),
        "panel_pale": dict(colors=["#a49a82", "#857c69"], metallic=0, rough=0.95, wear=0.4, mud=0.5, streaks=0.7),
        "concrete_old": dict(colors=["#85817a"], metallic=0, rough=0.95, wear=0.4, mud=0.4, streaks=0.4),
        "slate": dict(colors=["#6d6f6c", "#565a56"], scale=16, metallic=0, rough=0.9, mud=0),
        "tin": dict(colors=["#7a4a38", "#6b6a62"], scale=9, metallic=0.4, rough=0.6, mud=0),
        "roofing": dict(colors=["#44423f", "#33312f"], metallic=0, rough=0.95, mud=0),
        "charred": dict(colors=["#221d19"], metallic=0, rough=1.0, wear=0.1, mud=0),
        "burnt": dict(colors=["#292421"], metallic=0, rough=1.0, wear=0.2, mud=0.2),
        "asphalt": dict(colors=["#4d4c4a", "#444341"], scale=3, metallic=0, rough=0.95, wear=0, mud=0),
        "road_paint": dict(colors=["#b5b2a6"], metallic=0, rough=0.9, mud=0),
        "rail": dict(colors=["#7f8483"], metallic=0.5, rough=0.5, mud=0),
        "ru_grey": dict(colors=["#6f7778"], mud=0, streaks=0.1),
    }[name])


# Shapes in metres ---------------------------------------------------------------

def soften(obj, width=0.03, segments=2):
    b = obj.modifiers.new("b", "BEVEL")
    b.width, b.segments, b.limit_method, b.use_clamp_overlap = width, segments, "ANGLE", True
    obj.data.polygons.foreach_set("use_smooth", [True] * len(obj.data.polygons))
    obj.modifiers.new("w", "WEIGHTED_NORMAL").keep_sharp = False
    return obj


def block(x, y, z, sx, sy, sz, mat, soft=0.03, **shape):
    """Box centered on x, y that stands on z."""
    obj = kit.box(x, y, z, sx, sy, sz, look(mat), 0, **shape)
    return soften(obj, soft) if soft else obj


def side(points, y0, y1, mat, soft=0.04):
    """A side view, points (x, z), given thickness from y0 to y1."""
    return soften(kit.prism(points, y0, y1, look(mat), 0, axis="y"), soft)


def plan(points, z0, z1, mat, soft=0.04, top=1.0, loc=(0, 0, 0), rot=(0, 0, 0)):
    """A top view, points (x, y), given height from z0 to z1."""
    return soften(kit.prism(points, z0, z1, look(mat), 0, loc=loc, rot=rot, top=top), soft)


def loft(rings, mat, soft=0.04):
    """Skin over outlines with equally many points, each ring a list of (x, y, z)."""
    k = len(rings[0])
    verts = [p for ring in rings for p in ring]
    faces = [tuple(range(k))[::-1], tuple(range(len(verts) - k, len(verts)))]
    faces += [(j * k + i, j * k + (i + 1) % k, (j + 1) * k + (i + 1) % k, (j + 1) * k + i)
              for j in range(len(rings) - 1) for i in range(k)]
    return soften(kit._mesh(verts, faces, look(mat)), soft)


def mirror(points):
    """Completes a half outline given with y >= 0, from front to back."""
    return points + [(x, -y) for x, y in reversed(points) if y > 0]


def rod(a, b, r, mat, r2=None, sides=14):
    return kit.tube(a, b, r, look(mat), r2, sides)


def turned(x, y, z, profile, mat, sides=28, **more):
    return kit.lathe(x, y, profile, look(mat), sides, z=z, **more)


def line(points, r, mat):
    for a, b in zip(points, points[1:]):
        rod(a, b, r, mat, sides=8)


def tracks(length, gauge, width, wheels, wheel, height=0.85, x=0.0, skirt=None, skirt_mat="rubber", front=0.55, rear=0.55,
           skirt_z=0.45, skirt_panels=7, skirt_top=None):
    """Running gear on both sides. gauge is the distance between the outer edges of the tracks."""
    half = length / 2
    for s in (-1, 1):
        y = s * (gauge / 2 - width / 2)
        run = [(-half + rear * 0.9, 0.0), (half - front * 1.25, 0.0), (half - 0.12, height * 0.55), (half, height * 0.72),
               (half - 0.12, height), (-half + 0.12, height), (-half, height * 0.72), (-half + 0.10, height * 0.50)]
        run = [(x + a, b) for a, b in run]
        side(run, y - width / 2, y + width / 2, "track", 0.05)
        n = int(length / 0.17)
        for i in range(n):  # Track links along the top and up the front and back
            block(x - half + 0.2 + i * (length - 0.4) / (n - 1), y, height, 0.09, width * 0.98, 0.035, "track", 0)
        for i in range(5):
            t = i / 4
            for a, b, c, d in ((half - 0.02, height * 0.70, half - front * 1.2, 0.05),):
                block(x + a + (c - a) * t, y, b + (d - b) * t, 0.07, width, 0.05, "track", 0, rot=(0, 45, 0))
        out = s * width / 2
        for i in range(wheels):
            w = x - half + rear + 0.45 + i * (length - rear - front - 0.95) / (wheels - 1)
            rod((w, y + out * 0.7, wheel / 2 + 0.05), (w, y + out * 1.10, wheel / 2 + 0.05), wheel / 2, "rubber", sides=20)
            rod((w, y + out * 1.05, wheel / 2 + 0.05), (w, y + out * 1.18, wheel / 2 + 0.05), wheel * 0.32, "ua_green", sides=14)
        if skirt:
            top = skirt_top or height + 0.10
            step = skirt / skirt_panels
            for i in range(skirt_panels):
                block(x - skirt / 2 + (i + 0.5) * step, s * (gauge / 2 + 0.05), skirt_z, step * 0.97, 0.05, top - skirt_z,
                      skirt_mat, 0.012)


def truck_wheel(x, y, r=0.6, w=0.4):
    s = math.copysign(1, y)
    turned(x, y - s * w / 2, r, [(r * 0.90, 0), (r, 0.05), (r, w - 0.05), (r * 0.90, w)], "rubber", 24, rot=(-90 * s, 0, 0))
    rod((x, y + s * w * 0.4, r), (x, y + s * w * 0.55, r), r * 0.52, "ua_green", r * 0.40, 14)
    rod((x, y + s * w * 0.5, r), (x, y + s * w * 0.68, r), r * 0.18, "gunmetal", sides=10)


def bricks(x0, x1, y0, y1, z, nx, ny, mat, height=0.09, slope=0.0, gap=0.04):
    """A field of reactive armor bricks. z at x0, sinking slope per metre toward x1."""
    dx, dy = (x1 - x0) / nx, (y1 - y0) / ny
    for i in range(nx):
        for j in range(ny):
            x = x0 + (i + 0.5) * dx
            block(x, y0 + (j + 0.5) * dy, z - slope * (x - x0), abs(dx) - gap, abs(dy) - gap, height, mat, 0.015,
                  rot=(0, math.degrees(math.atan(slope)), 0))


def gun(x, z, length, r, y=0.0, sleeve=None, muzzle=False, extractor=None, mat="gunmetal", tip=None):
    """A gun barrel that points forward from x."""
    rise = 0.02 * length
    end = (x + length, y, z + rise)
    rod((x, y, z), end, r * 1.12, mat, r, 18)
    if extractor:
        at = x + length * extractor
        zz = z + rise * extractor
        rod((at - 0.40, y, zz), (at + 0.40, y, zz), r * 1.75, mat, r * 1.6, 18)
    if sleeve:
        for k in range(1, 5):
            at = x + length * k / 5
            rod((at, y, z + rise * k / 5), (at + 0.07, y, z + rise * k / 5), r * 1.4, sleeve, sides=16)
    if muzzle:
        rod((x + length - 0.45, y, z + rise), (x + length + 0.05, y, z + rise), r * 1.8, mat, sides=14)
    if tip:
        rod((x + length - 0.06, y, z + rise), (x + length + 0.02, y, z + rise), r * 1.25, "black", sides=16)


def machine_gun(x, y, z, heading=0.0, shield=None):
    with kit.group((x, y, z), (0, 0, heading)):
        rod((0, 0, 0), (0, 0, 0.32), 0.05, "gunmetal", sides=8)
        block(0.05, 0, 0.28, 0.75, 0.11, 0.15, "gunmetal", 0.015)
        rod((0.4, 0, 0.36), (1.35, 0, 0.40), 0.030, "gunmetal", sides=8)
        block(0.0, 0.17, 0.25, 0.32, 0.20, 0.22, "ua_green", 0.015)
        if shield:
            block(0.35, 0, 0.12, 0.04, 0.9, 0.5, shield, 0.01)


def hatch(x, y, z, r=0.33, mat="ua_green"):
    turned(x, y, z, [(r * 1.15, 0), (r * 1.15, 0.07), (r, 0.08), (r * 0.9, 0.13)], mat, 22)
    block(x - r * 0.3, y, z + 0.12, 0.25, 0.08, 0.05, "gunmetal", 0.01)


def smoke(x, y, z, count, heading, mat="gunmetal", up=30, gap=0.16):
    """A row of smoke grenade launchers."""
    with kit.group((x, y, z), (0, 0, heading)):
        for i in range(count):
            t = (i - (count - 1) / 2) * gap
            rod((0, t, 0), (0.32 * math.cos(math.radians(up)), t, 0.32 * math.sin(math.radians(up))), 0.055, mat, sides=10)


def aerial(x, y, z, height=1.9, lean=0.25):
    rod((x, y, z), (x - lean, y, z + height), 0.022, "black", 0.012, 6)


def marking(x, y, z, sx, sy, soft=0.02, thick=0.05, **shape):
    """Identification panel in the player color."""
    block(x, y, z, sx, sy, thick, "team", soft, **shape)


def truck_frame(length, axles, mat, x=0.0, width=2.0, radius=0.6, wheel=0.42, z=0.75):
    """Chassis with wheels. axles are x positions."""
    block(x, 0, z, length, 0.95, 0.22, "black", 0.03)
    for a in axles:
        for s in (-1, 1):
            truck_wheel(a, s * (width / 2 + 0.05), radius, wheel)
        rod((a, -width / 2, radius), (a, width / 2, radius), 0.10, "black", sides=8)


def cab(front, back, width, floor, roof, mat, nose=0.0, slope=0.25, doors=1):
    """A truck cab with windows. nose is the length of the hood in front of the windshield."""
    if nose:
        side([(front, floor), (front + 0.02, floor + 0.62), (front - nose, floor + 0.80), (front - nose, floor)],
             -width / 2 * 0.86, width / 2 * 0.86, mat, 0.07)
        for s in (-1, 1):
            side([(front - 0.05, floor - 0.05), (front - 0.10, floor + 0.32), (front - nose, floor + 0.40), (front - nose, floor)],
                 s * width / 2 - 0.16, s * width / 2 + 0.16, mat, 0.06)
    w = front - nose
    belt = floor + (roof - floor) * 0.52
    side([(back, floor), (back, roof), (w - slope, roof), (w, belt), (w, floor)], -width / 2, width / 2, mat, 0.07)
    dx, dz = -slope, roof - belt
    length = math.hypot(dx, dz)
    tilt = math.degrees(math.atan2(slope, dz))
    for s in (-1, 1):  # Windshield in two halves, and side windows
        block(w + 0.01, s * width * 0.235, belt + 0.06, 0.05, width * 0.42, length - 0.16, "glass", 0.01, rot=(0, -tilt, 0))
        step = (w - slope - back) / doors
        for i in range(doors):
            block(back + (i + 0.5) * step, s * (width / 2), belt + 0.04, step * 0.68, 0.05, (roof - belt) * 0.72, "glass", 0.01)
        block(w - 0.25, s * (width / 2 + 0.22), belt + 0.1, 0.10, 0.26, 0.36, "black", 0.02)
        block(front + 0.03, s * width * 0.36, floor + 0.12, 0.06, 0.26, 0.20, "steel", 0.02)
    block(front + 0.10, 0, floor - 0.12, 0.18, width * 0.95, 0.24, "gunmetal", 0.03)


def wheeled_hull(length, width, floor, roof, mat, nose, tail=0.25, tuck=0.35):
    """Boat-shaped hull of an armored car: sides lean in both above and below the belt line."""
    f, b = length / 2, -length / 2
    belt = floor + (roof - floor) * 0.45
    w = width / 2

    def ring(z, front, back, half):
        return [(front, half * 0.72, z), (front - nose * 0.35, half, z), (back, half, z), (back, -half, z),
                (front - nose * 0.35, -half, z), (front, -half * 0.72, z)]
    loft([ring(floor, f - 0.55, b + 0.15, w - tuck), ring(belt, f, b, w), ring(roof, f - nose, b + tail, w - tuck * 0.8)], mat, 0.05)
    return belt


def merged(build):
    """Runs a build function and joins what it makes into one object, which renders many times faster."""
    def run():
        import numpy as np
        before = set(bpy.data.objects)
        build()
        bpy.context.view_layer.update()
        graph = bpy.context.evaluated_depsgraph_get()
        new = [o for o in bpy.data.objects if o not in before]
        root = kit._root[0]
        home = root.matrix_world.inverted()
        points, loops, sizes, mats, smooth, normals, slots, shift = [], [], [], [], [], [], [], 0
        for o in new:
            if o.type != "MESH":
                continue
            real = o.evaluated_get(graph)
            me = real.to_mesh()
            turn = home @ o.matrix_world
            m = np.array(turn, np.float64)
            co = np.empty(len(me.vertices) * 3)
            me.vertices.foreach_get("co", co)
            points.append(co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3])
            index = np.empty(len(me.loops), np.int64)
            me.loops.foreach_get("vertex_index", index)
            nor = np.array([c.vector for c in me.corner_normals]) @ np.linalg.inv(m[:3, :3])
            normals.append(nor / np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9))
            loops.append(index + shift)
            count = np.empty(len(me.polygons), np.int64)
            me.polygons.foreach_get("loop_total", count)
            sizes.append(count)
            mat = o.data.materials[0]  # The evaluated mesh only has copies
            if mat not in slots:
                slots.append(mat)
            mats.append(np.full(len(count), slots.index(mat)))
            shift += len(me.vertices)
            real.to_mesh_clear()
        sizes, index = np.concatenate(sizes), np.concatenate(loops)
        me = bpy.data.meshes.new("merged")
        me.vertices.add(shift)
        me.vertices.foreach_set("co", np.concatenate(points).ravel())
        me.loops.add(len(index))
        me.loops.foreach_set("vertex_index", index)
        me.polygons.add(len(sizes))
        me.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(sizes)[:-1]]))
        for mat in slots:
            me.materials.append(mat)
        me.polygons.foreach_set("material_index", np.concatenate(mats))
        me.polygons.foreach_set("use_smooth", np.ones(len(sizes), bool))
        me.update(calc_edges=True)
        me.normals_split_custom_set(np.concatenate(normals))
        for o in new:
            bpy.data.objects.remove(o)
        obj = bpy.data.objects.new("merged", me)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent = root
        return obj
    return run

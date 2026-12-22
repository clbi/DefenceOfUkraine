"""Render the game's name in worn metal for the main menu.

Usage: python3 title.py FONT.ttf [output file] [name]
The game uses Saira Stencil One, which is free under the SIL Open Font License.
"""
import sys

import bpy
import numpy as np
from PIL import Image, ImageFilter

import kit
from build import ART
from terrain import noise

WIDTH, HEIGHT = 1280, 260


def main():
    font, target = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else ART / "ui/title.png"
    kit.reset(64)
    curve = bpy.data.curves.new("Title", "FONT")
    curve.body, curve.font = sys.argv[3] if len(sys.argv) > 3 else "SANDBREAKER", bpy.data.fonts.load(font)
    curve.align_x, curve.align_y = "CENTER", "CENTER"
    curve.extrude, curve.bevel_depth, curve.bevel_resolution, curve.space_character = 0.06, 0.018, 3, 1.04
    text = bpy.data.objects.new("Title", curve)
    bpy.context.scene.collection.objects.link(text)
    curve.materials.append(kit.material("title", "#a8957c", metallic=0.55, rough=0.42, wear=1.0, dirt=1.0, rust=0.55, dust=0.0))
    bpy.context.view_layer.update()
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    kit._light("Sun", (0.9, -0.5, 0.75), 4.2, (1.0, 0.60, 0.32), 3)
    kit._light("Fill", (-0.6, 0.9, 1.2), 2.2, (0.80, 0.82, 1.0), 20)
    camera, r = bpy.context.scene.camera, bpy.context.scene.render
    camera.location, camera.rotation_euler = (0, 0, 10), (0, 0, 0)
    camera.data.ortho_scale = text.dimensions.x * 1.06
    r.resolution_x, r.resolution_y, r.pixel_aspect_x, r.pixel_aspect_y = WIDTH, HEIGHT, 1, 1
    r.filepath = f"{kit.TEMP}/title.png"
    bpy.ops.render.render(write_still=True)
    picture = np.asarray(Image.open(r.filepath).convert("RGBA")).astype(np.float32)
    # Sand has worn the lower edge away
    alpha = picture[..., 3] / 255
    rows = np.nonzero(alpha.max(1) > 0.5)[0]
    low = (np.arange(HEIGHT) - rows[0]) / (rows[-1] - rows[0])
    grain = noise(9, 71)[:HEIGHT, :1024] * 0.10 + noise(2.2, 72)[:HEIGHT, :1024] * 0.05
    grain = np.concatenate([grain, grain[:, ::-1]], 1)[:, :WIDTH]
    keep = np.clip((1.10 - low[:, None] + grain) / 0.30, 0, 1)
    picture[..., 3] *= keep
    face = Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8), "RGBA")
    shade = Image.new("RGBA", face.size)
    shade.putalpha(face.getchannel("A").filter(ImageFilter.GaussianBlur(9)).point(lambda v: int(v * 0.75)))
    out = Image.new("RGBA", face.size)
    out.alpha_composite(shade, (3, 5))
    out.alpha_composite(face)
    out.save(target)


if __name__ == "__main__":
    main()

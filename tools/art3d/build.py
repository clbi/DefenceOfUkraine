"""Render every model to sprite sheets in game/assets/art and update art_manifest.json.

Usage: python3 build.py [name ...]
Needs Python 3.13 with bpy, NumPy and Pillow (see README.md). Without names it renders everything,
which takes half an hour or more on four cores. With names, such as `battle_tank palace`, it renders
only those sheets and their build-menu pictures.
"""
import json
import math
import os
import pickle
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "game/assets/art"
CACHE = Path(os.environ.get("ART_CACHE", "/tmp/sandbreaker-art/frames"))
SCALE = 0.5
UNIT_DIRECTIONS, SOLDIER_DIRECTIONS, RIPPLE_FRAMES = 32, 16, 6
LAYERS = ("image", "team", "glow", "shadow")
CAMEO = (192, 144)
CRYSTALS = {"crystal": False, "rich_crystal": True}
CRYSTAL_VARIANTS = 6
RADAR_TOWER = 0.36  # Tiles north of the middle of the radar station


def sheets():
    """name -> list of (build function, width, height, heading, options), one per cell in reading order."""
    import kit
    import models as m

    out = {}

    def with_turret(body, turret, pivot):
        def build():
            import bpy
            body()
            before = set(bpy.data.objects)
            if turret:
                with kit.group((pivot, 0, 0)):
                    turret()
            return [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
        return build

    for name, (body, turret, pivot) in m.VEHICLES.items():
        turns = [i * 360 / UNIT_DIRECTIONS for i in range(UNIT_DIRECTIONS)]
        out[f"units/{name}"] = [(with_turret(body, turret, pivot), 176, 176, a, {}) for a in turns]
        if turret:
            out[f"units/{name}_turret"] = [(turret, 176, 176, a, {"shadow": False}) for a in turns]
    for name in m.INFANTRY:
        poses = [lambda n=name, f=f: m.soldier(n, f) for f in m.SOLDIER_FRAMES]
        out[f"units/{name}"] = [(pose, 88, 104, i * 360 / SOLDIER_DIRECTIONS, {})
                                for pose in poses for i in range(SOLDIER_DIRECTIONS)]
    for name, (body, turret, (w, h)) in m.BUILDINGS.items():
        out[f"buildings/{name}"] = [(with_turret(body, turret, 0), w * 64 + 128, h * 64 + 160, 0, {})]
        if turret:
            out[f"buildings/{name}_turret"] = [(turret, 144, 176, i * 360 / UNIT_DIRECTIONS, {"shadow": False})
                                               for i in range(UNIT_DIRECTIONS)]
    out["buildings/radar_dish"] = [(m.radar_dish, 144, 240, i * 360 / UNIT_DIRECTIONS, {"shadow": False})
                                   for i in range(UNIT_DIRECTIONS)]
    out["buildings/wall"] = [(lambda k=k: m.wall(k), 128, 128, 0, {}) for k in range(16)]
    pit = {"shadow": False, "floor": -3}
    swims = [lambda k=k: m.maw_ripple(k / RIPPLE_FRAMES) for k in range(RIPPLE_FRAMES)]
    out["sand_beast/sand_beast_ripple"] = [(swim, 200, 200, i * 22.5, pit) for swim in swims for i in range(16)]
    out["sand_beast/sand_beast_warning"] = [(lambda k=k: m.maw_warning((k + 1) / 8), 232, 232, 0, pit) for k in range(8)]
    out["sand_beast/sand_beast_bite"] = [(lambda k=k: m.maw_bite(k), 232, 264, 0, pit) for k in range(len(m.MAW_BITE))]
    out["effects/rubble"] = [(lambda k=k: m.rubble(k + 3), 112, 112, 0, {}) for k in range(4)]
    out["effects/scaffold"] = [(m.scaffold, 136, 144, 0, {})]
    for name in ("rocket", "shell", "heavy_shell", "hammerfall_missile"):
        out[f"effects/{name}"] = [(getattr(m, name), 128, 96, 0, {"shadow": False})]
    for name, rich in CRYSTALS.items():
        out[f"terrain/{name}"] = [(lambda v=v, l=l, r=rich: m.crystal_field(v + 1, l, r), 96, 128, 0, {"lift": 16})
                                  for l in (1, 2, 3) for v in range(CRYSTAL_VARIANTS)]

    def close_up(build, span, lift, turn):
        return [(build, *CAMEO, turn, {"portrait": (span, lift)})]

    for name, (body, turret, pivot) in m.VEHICLES.items():
        size = {"scout": 1.25, "armored_car": 1.35, "base_crawler": 2.3, "skylift": 2.4, "colossus_tank": 2.1, "siege_vehicle": 2.0,
                "harvester": 1.95}.get(name, 1.6)
        out[f"ui/cameos/{name}"] = close_up(with_turret(body, turret, pivot), size, size * 0.12, 40)
    for name in m.INFANTRY:
        out[f"ui/cameos/{name}"] = close_up(lambda n=name: m.soldier(n), 0.98, 0.35, 55)
    for name, (body, turret, (w, h)) in m.BUILDINGS.items():
        def station(b=body, t=turret, n=name):
            b()
            if t:
                with kit.group((0, 0, 0), (0, 0, -35)):
                    t()
            if n == "radar":
                with kit.group((0, RADAR_TOWER, 0), (0, 0, -50)):
                    m.radar_dish()
        out[f"ui/cameos/{name}"] = close_up(station, w * 1.36 + 0.35, 0.12 + 0.17 * h, 0)
    out["ui/cameos/wall"] = close_up(lambda: [kit_group_wall(kit, m, x) for x in (-1, 0, 1)], 2.2, 0.15, 25)
    out["ui/cameos/foundation_slab"] = close_up(m.slab_stack, 1.7, 0.1, 25)
    out["ui/cameos/hammerfall_missile"] = close_up(m.hammerfall_missile, 1.6, 0.2, -25)
    return out


def kit_group_wall(kit, models, x):
    with kit.group((x, 0, 0)):
        models.wall(10)


def render_part(part, parts, names):
    """Worker: render every parts-th cell and store the pictures."""
    import bpy
    import kit

    jobs = [(name, i, cell) for name, cells in sheets().items() if not names or name in names for i, cell in enumerate(cells)]
    last = None
    for name, i, (build, width, height, heading, options) in jobs[part::parts]:
        target = CACHE / name.replace("/", "+") / f"{i:03}.pkl"
        if target.exists():
            continue
        if last is not build:
            kit.reset(40)
            render = bpy.context.scene.render
            render.threads_mode, render.threads = "FIXED", 1
            ghosts = build() or ()
            ghosts = ghosts if isinstance(ghosts, list) and "ui/" not in name else ()
            last = build
        if "portrait" in options:
            pictures = kit.portrait(width, height, *options["portrait"], heading)
        else:
            lift = options.get("lift", 0)
            extra = {k: v for k, v in options.items() if k in ("shadow", "floor")}
            pictures = kit.render(width, height + 2 * lift, heading, ghosts=[g for g in ghosts if g], **extra)
            if lift:  # Keep the ground point `lift` pixels below the middle
                pictures = [p and p.crop((0, 0, width, height)) for p in pictures]
        target.parent.mkdir(parents=True, exist_ok=True)
        target.with_suffix(".tmp").write_bytes(pickle.dumps(pictures))
        target.with_suffix(".tmp").rename(target)


def load(name):
    folder = CACHE / name.replace("/", "+")
    return [pickle.loads(p.read_bytes()) for p in sorted(folder.glob("*.pkl"))]


def save(image, path):
    target = ART / path
    target.parent.mkdir(parents=True, exist_ok=True)
    image.save(target, optimize=True)
    return path


def assemble(name, columns, layers=LAYERS, density=1):
    """Crop all cells alike, write one sheet per layer and return the manifest fields.

    A density below 1 saves smaller pictures that are drawn larger, for things too big for the atlas."""
    cells = load(name)
    order = ("image", "team", "glow", "shadow")
    used = {}
    box = None
    for k, layer in enumerate(order):
        if layer not in layers or cells[0][k] is None:
            continue
        pictures = [c[k] for c in cells]
        if layer == "shadow":  # Thin haze far from the model only costs space
            pictures = [thin(p) for p in pictures]
        if density != 1:
            pictures = [p.resize((round(p.width * density), round(p.height * density)), Image.LANCZOS) for p in pictures]
        bounds = [p.getchannel("A").point(lambda v: 255 if v > 5 else 0).getbbox() for p in pictures]
        bounds = [b for b in bounds if b]
        if not bounds:
            continue
        used[layer] = pictures
        for b in bounds:
            box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    full = next(iter(used.values()))[0]
    box = (max(0, box[0] - 1), max(0, box[1] - 1), min(full.width, box[2] + 1), min(full.height, box[3] + 1))
    w, h = box[2] - box[0], box[3] - box[1]
    entry = {}
    for layer, pictures in used.items():
        sheet = Image.new("RGBA", (w * columns, h * math.ceil(len(pictures) / columns)))
        for i, p in enumerate(pictures):
            sheet.paste(p.crop(box), (i % columns * w, i // columns * h))
        entry[layer] = save(sheet, f"{name}{'' if layer == 'image' else '_' + layer}.png")
    return {**entry, "frameSize": [w, h], "anchor": [full.width / 2 - box[0], full.height / 2 - box[1]], "scale": SCALE / density}


def brighten(picture):
    """Dark metal has to be readable in a small picture on a dark panel."""
    return picture.convert("RGB").point(lambda v: min(255, round(275 * (v / 255) ** 0.78)))


def thin(picture):
    a = np.asarray(picture).copy()
    a[..., 3] = np.clip((a[..., 3].astype(int) - 14) * 1.0, 0, 215)
    return Image.fromarray(a, "RGBA")


def write_manifest(names):
    import models as m
    import terrain

    path = ART / "art_manifest.json"
    manifest = json.loads(path.read_text())
    manifest["filter"] = "linear"

    def wanted(name):
        return not names or name in names

    for name, (_, turret, pivot) in m.VEHICLES.items():
        entry = manifest["units"].get(name, {})
        if wanted(f"units/{name}"):
            old = entry
            entry = {"kind": "aircraft" if name == "skylift" else "vehicle", **assemble(f"units/{name}", UNIT_DIRECTIONS),
                     "directions": UNIT_DIRECTIONS}
            side = load(f"units/{name}")[0][0].getchannel("A").getbbox()
            entry["radius"] = round((side[2] - side[0]) * SCALE / 2)
            if "turret" in old:
                entry["turret"] = old["turret"]
        if turret and wanted(f"units/{name}_turret"):
            turns = [2 * math.pi * i / UNIT_DIRECTIONS for i in range(UNIT_DIRECTIONS)]
            entry["turret"] = {**assemble(f"units/{name}_turret", UNIT_DIRECTIONS), "directions": UNIT_DIRECTIONS,
                               "pivots": [[round(pivot * 32 * math.cos(a), 2), round(pivot * 32 * math.sin(a), 2)] for a in turns]}
        manifest["units"][name] = entry
    for name in m.INFANTRY:
        if wanted(f"units/{name}"):
            manifest["units"][name] = {
                "kind": "infantry", **assemble(f"units/{name}", SOLDIER_DIRECTIONS), "directions": SOLDIER_DIRECTIONS,
                "radius": 8, "frames": m.SOLDIER_FRAMES,
                "animations": {"idle": [0], "walk": [1, 2, 3, 4], "fire": [5], "dead": [6]}, "walkFps": 8}
    for name, (_, turret, footprint) in m.BUILDINGS.items():
        old = manifest["buildings"].get(name, {})
        if wanted(f"buildings/{name}"):
            manifest["buildings"][name] = {**assemble(f"buildings/{name}", 1), "footprint": list(footprint),
                                           **{k: old[k] for k in ("turret", "spinner") if k in old}}
        if turret and wanted(f"buildings/{name}_turret"):
            manifest["buildings"][name]["turret"] = {**assemble(f"buildings/{name}_turret", UNIT_DIRECTIONS),
                                                     "directions": UNIT_DIRECTIONS, "pivot": [0, 0]}
    if wanted("buildings/radar_dish"):
        manifest["buildings"]["radar"]["spinner"] = {
            **assemble("buildings/radar_dish", UNIT_DIRECTIONS), "directions": UNIT_DIRECTIONS,
            "pivot": [0, -RADAR_TOWER * 32], "degreesPerSecond": 45}
    if wanted("buildings/wall"):
        manifest["buildings"]["wall"] = {**assemble("buildings/wall", 4), "footprint": [1, 1], "layout": "neighbors_4x4"}

    beast = manifest["sand_beast"]
    if wanted("sand_beast/sand_beast_ripple"):
        beast["sand_beast_ripple"] = {**assemble("sand_beast/sand_beast_ripple", 16, ("image",)), "directions": 16, "fps": 8,
                                      "loop": True}
    for name, fps in (("sand_beast_warning", 8), ("sand_beast_bite", 12)):
        if wanted(f"sand_beast/{name}"):
            count = len(load(f"sand_beast/{name}"))
            beast[name] = {**assemble(f"sand_beast/{name}", count, ("image",)), "frameCount": count, "fps": fps, "loop": False}
    beast["sand_beast_bite"]["swallowFrame"] = 7

    effects = manifest["effects"]
    for name in ("rubble", "scaffold", "rocket", "shell", "heavy_shell", "hammerfall_missile"):
        if wanted(f"effects/{name}"):
            count = len(load(f"effects/{name}"))
            flatten = name in ("rubble", "scaffold")
            entry = assemble_flat(f"effects/{name}", count) if flatten else assemble(f"effects/{name}", count, ("image",))
            effects[name] = {**entry, "frameCount": count, "fps": 0, "loop": False}
    if not names:
        for name, picture, size in (("scorch", terrain.scorch(), [96, 96]), ("track_mark", terrain.track_mark(), [32, 48])):
            image = terrain.picture(picture)
            effects[name] = {"image": save(image, f"effects/{name}.png"), "frameSize": size, "scale": SCALE,
                             "frameCount": image.width // size[0], "fps": 0, "loop": False}
        manifest["terrain"] = {name: {"image": save(terrain.picture(paint()), f"terrain/{name}.png"), "layout": "ground"}
                               for name, paint in terrain.GROUND.items()}
        manifest["terrain"]["foundation_slab"] = {
            "image": save(terrain.picture(terrain.slabs()), "terrain/foundation_slab.png"), "layout": "variants_4x1", "scale": SCALE}
    for name in CRYSTALS:
        if wanted(f"terrain/{name}"):
            cells = [flat(c) for c in load(f"terrain/{name}")]
            w, h = cells[0].size
            sheet = Image.new("RGBA", (w * CRYSTAL_VARIANTS, h * 3))
            for i, c in enumerate(cells):
                sheet.paste(c, (i % CRYSTAL_VARIANTS * w, i // CRYSTAL_VARIANTS * h))
            manifest["terrain"][name] = {"image": save(sheet, f"terrain/{name}.png"), "layout": "crystal_6x3",
                                         "frameSize": [w, h], "scale": SCALE}

    cameos = manifest["ui"]["cameos"]
    for name in [n for n in sheets() if n.startswith("ui/cameos/") and wanted(n)]:
        color, team = load(name)[0]
        color = brighten(color)
        key = name.split("/")[-1]
        cameos[key] = {"image": save(color, f"{name}.png"), "team": save(team, f"{name}_team.png")}
        for alias, source in (("oathguard_call", "oathguard"), ("shade_infiltration", "shade")):
            if key == source:
                cameos[alias] = {"image": save(color, f"ui/cameos/{alias}.png"),
                                 "team": save(team, f"ui/cameos/{alias}_team.png")}
    path.write_text(json.dumps(manifest, indent=2) + "\n")


def flat(pictures):
    """Shadow and color in one picture, for things drawn as part of the ground."""
    out = thin(pictures[3])
    out.alpha_composite(pictures[0])
    return out


def assemble_flat(name, columns):
    cells = [flat(c) for c in load(name)]
    w, h = cells[0].size
    sheet = Image.new("RGBA", (w * columns, h))
    for i, c in enumerate(cells):
        sheet.paste(c, (i * w, 0))
    return {"image": save(sheet, f"{name}.png"), "frameSize": [w, h], "scale": SCALE}


def main():
    if sys.argv[1:2] == ["--part"]:
        render_part(int(sys.argv[2]), int(sys.argv[3]), sys.argv[4:])
        return
    names = [n for n in sheets() if {n.split("/")[-1], n.split("/")[-1].removesuffix("_turret")} & set(sys.argv[1:])]
    if sys.argv[1:] and not names:
        sys.exit("Nothing is called " + ", ".join(sys.argv[1:]))
    for name in names or [""]:
        shutil.rmtree(CACHE / name.replace("/", "+"), ignore_errors=True)
    workers = os.cpu_count() or 1
    running = [subprocess.Popen([sys.executable, __file__, "--part", str(i), str(workers), *names], stdout=subprocess.DEVNULL)
               for i in range(workers)]
    if any([p.wait() for p in running]):
        sys.exit("A render worker failed.")
    write_manifest(names)


if __name__ == "__main__":
    main()

"""Render the models of Defence of Ukraine into game/assets/art/ukraine and write its art_manifest.json.

Usage: python3 ukraine/build.py [name ...]   (names as in ../build.py, --manifest only writes the manifest)
Uses the kit and the sheet tools of ../build.py.
"""
import json
import math
import os
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
import importlib.util  # noqa: E402

_spec = importlib.util.spec_from_file_location("sheet_tools", HERE.parent / "build.py")
tools = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(tools)
TURNS = [i * 360 / tools.UNIT_DIRECTIONS for i in range(tools.UNIT_DIRECTIONS)]


def with_turret(body, turret, pivot=0.0, turn=0.0):
    import bpy
    import kit
    from parts import merged

    def build():
        merged(body)()
        if not turret:
            return []
        with kit.group((pivot, 0, 0), (0, 0, turn)):
            return [merged(turret)()]
    return build


def sheets():
    """name -> list of (build function, width, height, heading, options), one per cell."""
    import models as m
    import nature
    import soldiers
    from parts import merged

    out = {}
    for name, (body, turret, pivot, span) in m.VEHICLES.items():
        size = m.WIDE.get(name, 176)
        out[f"ukraine/units/{name}"] = [(both, size, size, a, {}) for both in [with_turret(body, turret, pivot)] for a in TURNS]
        if turret:
            out[f"ukraine/units/{name}_turret"] = [(top, size, size, a, {"shadow": False}) for top in [merged(turret)] for a in TURNS]
        out[f"ukraine/ui/cameos/{name}"] = [(with_turret(body, turret, pivot), *tools.CAMEO, 40, {"portrait": (span, span * 0.10)})]
    for name, (side, kind) in m.INFANTRY.items():
        poses = [merged(lambda s=side, k=kind, f=f: soldiers.sprite(s, k, f)) for f in soldiers.FRAMES]
        out[f"ukraine/units/{name}"] = [(pose, 96, 112, i * 360 / tools.SOLDIER_DIRECTIONS, {})
                                        for pose in poses for i in range(tools.SOLDIER_DIRECTIONS)]
        out[f"ukraine/ui/cameos/{name}"] = [(lambda s=side, k=kind: soldiers.sprite(s, k, "idle"), *tools.CAMEO, 55, {"portrait": (1.05, 0.36)})]
    for name, crop in CROPS.items():
        out[f"ukraine/terrain/{name}"] = [(lambda v=v, l=l, c=crop: getattr(nature, c)(v + 1, l), 96, 128, 0, {"lift": 16})
                                          for l in (1, 2, 3) for v in range(tools.CRYSTAL_VARIANTS)]
    for name, (cells, _, (w, h), lift) in SCENERY.items():
        out[f"ukraine/terrain/{name}"] = [(lambda c=c: getattr(nature, c[0])(*c[1:]) and None, w, h, 0, {"lift": lift}) for c in cells]
    for name, along_x in (("bridge_ew", True), ("bridge_ns", False)):
        size = (256, 320) if along_x else (320, 256)
        out[f"ukraine/terrain/{name}"] = [(merged_plain(lambda a=along_x: nature.bridge(a)), *size, 0, {"shadow": False, "floor": -3})]
    return out


def merged_plain(build):
    from parts import merged
    return lambda: merged(build)() and None


tools.sheets = sheets
CROPS = {"crystal": "wheat", "rich_crystal": "sunflowers"}
# Pictures that stand on tiles: name -> (models, columns, cell size, pixels from the middle of the cell down to the ground point)
SCENERY = {
    "trees": ([("tree", kind, seed) for kind, seeds in (("oak", (2, 3, 4, 6)), ("birch", (2, 5, 8)), ("pine", (2, 3, 4, 5, 6))) for seed in seeds],
              12, (160, 160), 24),
    "houses": ([("house", seed) for seed in range(8)], 8, (144, 144), 16),
    "blocks": ([("apartments", seed) for seed in range(6)], 6, (240, 240), 16),
}


def main():
    args = sys.argv[1:]
    if args[:1] == ["--part"]:
        tools.render_part(int(args[1]), int(args[2]), args[3:])
        return
    if args != ["--manifest"]:
        names = [n for n in sheets() if not args or {n.split("/")[-1], n.split("/")[-1].removesuffix("_turret")} & set(args)]
        if not names:
            sys.exit("Nothing is called " + ", ".join(args))
        for name in names:
            shutil.rmtree(tools.CACHE / name.replace("/", "+"), ignore_errors=True)
        workers = os.cpu_count() or 1
        running = [subprocess.Popen([sys.executable, __file__, "--part", str(i), str(workers), *names], stdout=subprocess.DEVNULL)
                   for i in range(workers)]
        if any([p.wait() for p in running]):
            sys.exit("A render worker failed.")


def write_terrain(manifest, names):
    import ground
    import terrain

    for name, paint in ground.GROUND.items():
        if not names or name in names:
            picture = terrain.picture(paint())
            manifest["terrain"][name] = {"image": tools.save(picture, f"ukraine/terrain/{name}.png"), "layout": "ground"}
    for name in CROPS:
        path = f"ukraine/terrain/{name}"
        if tools.load(path):
            cells = [tools.flat(c) for c in tools.load(path)]
            manifest["terrain"][name] = {"image": tools.save(grid(cells, tools.CRYSTAL_VARIANTS), f"{path}.png"), "layout": "crystal_6x3",
                                         "frameSize": [96, 128], "scale": tools.SCALE}
    for name, (_, columns, size, lift) in SCENERY.items():
        path = f"ukraine/terrain/{name}"
        if tools.load(path):
            cells = [tools.flat(c) for c in tools.load(path)]
            manifest["terrain"][name] = {"image": tools.save(grid(cells, columns), f"{path}.png"), "layout": "scenery", "frameSize": list(size),
                                         "scale": tools.SCALE}
    for name in ("bridge_ew", "bridge_ns"):
        path = f"ukraine/terrain/{name}"
        if tools.load(path):
            manifest["terrain"][name] = {"image": tools.save(tools.load(path)[0][0], f"{path}.png"), "layout": "bridge", "scale": tools.SCALE}


def grid(cells, columns):
    from PIL import Image
    w, h = cells[0].size
    sheet = Image.new("RGBA", (w * columns, h * math.ceil(len(cells) / columns)))
    for i, c in enumerate(cells):
        sheet.paste(c, (i % columns * w, i // columns * h))
    return sheet


if __name__ == "__main__":
    main()

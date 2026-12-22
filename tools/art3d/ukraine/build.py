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
FRAMES = ["idle", "walk_1", "walk_2", "walk_3", "walk_4", "fire", "dead"]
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
    import air
    import buildings
    import kit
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
        poses = [merged(lambda s=side, k=kind, f=f: soldiers.sprite(s, k, f)) for f in FRAMES]
        out[f"ukraine/units/{name}"] = [(pose, 96, 112, i * 360 / tools.SOLDIER_DIRECTIONS, {})
                                        for pose in poses for i in range(tools.SOLDIER_DIRECTIONS)]
        out[f"ukraine/ui/cameos/{name}"] = [(lambda s=side, k=kind: soldiers.sprite(s, k, "idle"), *tools.CAMEO, 55, {"portrait": (1.05, 0.36)})]
    for name, (body, turret, (w, h)) in m.BUILDINGS.items():
        def ground(b=body, n=name, size=(w, h)):
            merged(b)()
            if n not in m.EMPLACEMENTS:
                buildings.pad(*size)

        def close_up(g=ground, t=turret, n=name):
            g()
            if t:
                with kit.group((0, 0, 0), (0, 0, -35)):
                    merged(t)()
            if n == "radar_station":
                with kit.group((0, m.RADAR_TOWER, 0), (0, 0, -50)):
                    merged(buildings.radar_antenna)()
        out[f"ukraine/buildings/{name}"] = [(ground, w * 64 + 128, h * 64 + 160, 0, {})]
        if turret:
            out[f"ukraine/buildings/{name}_turret"] = [(top, 144, 176, a, {"shadow": False}) for top in [merged(turret)] for a in TURNS]
        out[f"ukraine/ui/cameos/{name}"] = [(close_up, *tools.CAMEO, 0, {"portrait": (w * 1.36 + 0.35, 0.12 + 0.17 * h)})]
    out["ukraine/buildings/radar_antenna"] = [(top, 144, 240, a, {"shadow": False}) for top in [merged(buildings.radar_antenna)] for a in TURNS]
    out["ukraine/buildings/concrete_barrier"] = [(merged_plain(lambda k=k: buildings.concrete_barrier(k)), 128, 128, 0, {}) for k in range(16)]

    def barriers():
        for x in (-1, 0, 1):
            with kit.group((x, 0, 0)):
                buildings.concrete_barrier(10)
    out["ukraine/ui/cameos/concrete_barrier"] = [(barriers, *tools.CAMEO, 25, {"portrait": (2.2, 0.15)})]
    out["ukraine/ui/cameos/foundation"] = [(buildings.foundation_stack, *tools.CAMEO, 25, {"portrait": (1.7, 0.1)})]
    for side, name in m.MISSILES.items():
        out[f"ukraine/effects/{name}"] = [(merged_plain(getattr(air, name)), 144, 112, 0, {"shadow": False})]
        out[f"ukraine/ui/cameos/palace_{side}"] = [(getattr(air, name), *tools.CAMEO, -25, {"portrait": (1.75, 0.2)})]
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
        write_manifest({n.split("/")[-1] for n in names} if args else set())
    else:
        write_manifest(set())


def write_manifest(names):
    """Describe every rendered sheet. names: only these, or everything when empty."""
    import models as m

    path = tools.ART / "ukraine/art_manifest.json"
    manifest = json.loads(path.read_text())

    def wanted(folder, name):
        return (not names or name in names) and (tools.CACHE / f"ukraine+{folder}+{name}").is_dir()

    def turning(folder, name):
        return {**tools.assemble(f"ukraine/{folder}/{name}", len(TURNS), density=m.DENSITY.get(name, 1)), "directions": len(TURNS)}

    units, buildings = manifest["units"], manifest["buildings"]
    for name, (_, turret, pivot, _) in m.VEHICLES.items():
        if wanted("units", name):
            side = tools.load(f"ukraine/units/{name}")[0][0].getchannel("A").getbbox()
            units[name] = {**{k: v for k, v in units.get(name, {}).items() if k == "turret"},
                           "kind": "aircraft" if name in m.AIRCRAFT else "vehicle", **turning("units", name),
                           "radius": round((side[2] - side[0]) * tools.SCALE / 2)}
        if turret and wanted("units", f"{name}_turret"):
            units[name]["turret"] = {**turning("units", f"{name}_turret"),
                                     "pivots": [[round(pivot * 32 * f(math.radians(a)), 2) for f in (math.cos, math.sin)] for a in TURNS]}
    for name in m.INFANTRY:
        if wanted("units", name):
            units[name] = {"kind": "infantry", **tools.assemble(f"ukraine/units/{name}", tools.SOLDIER_DIRECTIONS),
                           "directions": tools.SOLDIER_DIRECTIONS, "radius": 8, "frames": FRAMES,
                           "animations": {"idle": [0], "walk": [1, 2, 3, 4], "fire": [5], "dead": [6]}, "walkFps": 8}
    for name, (_, turret, footprint) in m.BUILDINGS.items():
        if wanted("buildings", name):
            tops = {k: v for k, v in buildings.get(name, {}).items() if k in ("turret", "spinner")}
            buildings[name] = {**tools.assemble(f"ukraine/buildings/{name}", 1), "footprint": list(footprint), **tops}
        if turret and wanted("buildings", f"{name}_turret"):
            buildings[name]["turret"] = {**turning("buildings", f"{name}_turret"), "pivot": [0, 0]}
    if wanted("buildings", "radar_antenna"):
        buildings["radar_station"]["spinner"] = {**turning("buildings", "radar_antenna"), "pivot": [0, -m.RADAR_TOWER * 32],
                                                 "degreesPerSecond": 45}
    if wanted("buildings", "concrete_barrier"):
        buildings["concrete_barrier"] = {**tools.assemble("ukraine/buildings/concrete_barrier", 4), "footprint": [1, 1],
                                         "layout": "neighbors_4x4"}
    for name in m.MISSILES.values():
        if wanted("effects", name):
            manifest["effects"][name] = {**tools.assemble(f"ukraine/effects/{name}", 1, ("image",)), "frameCount": 1, "fps": 0, "loop": False}
    manifest["weaponEffects"].update(m.WEAPON_LOOKS)
    for key in (n for n in sheets() if n.startswith("ukraine/ui/cameos/")):
        name = key.split("/")[-1]
        if wanted("ui+cameos", name):
            color, team = tools.load(key)[0]
            manifest["ui"]["cameos"][name] = {"image": tools.save(tools.brighten(color), f"{key}.png"), "team": tools.save(team, f"{key}_team.png")}
    write_terrain(manifest, names)
    path.write_text(json.dumps(manifest, indent=2) + "\n")


def write_terrain(manifest, names):
    import ground
    import terrain

    for name, paint in ground.GROUND.items():
        if not names or name in names:
            picture = terrain.picture(paint())
            manifest["terrain"][name] = {"image": tools.save(picture, f"ukraine/terrain/{name}.png"), "layout": "ground"}
    if not names or "foundation_slab" in names:
        manifest["terrain"]["foundation_slab"] = {"image": tools.save(terrain.picture(ground.slabs()), "ukraine/terrain/foundation_slab.png"),
                                                  "layout": "variants_4x1", "scale": tools.SCALE}
    for name, paint in ground.ROADS.items():
        if not names or name in names:
            manifest["terrain"][name] = {"image": tools.save(terrain.picture(paint()), f"ukraine/terrain/{name}.png"), "layout": "road", "scale": tools.SCALE}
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

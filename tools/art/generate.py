"""Draw all Sandbreaker art into game/assets/art and write art_manifest.json.

Usage: python3 generate.py [output folder]
Needs Python 3.10+, Pillow and NumPy. The output is the same on every run.
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops

import buildings
import effects
import palette as P
import terrain
import ui
import units
from canvas import sheet

ROOT = Path(__file__).resolve().parents[2]
INFANTRY_SCALE = 1.2
CAMEO = (96, 72)


class Output:
    def __init__(self, folder):
        self.folder = folder
        self.manifest = {"formatVersion": 1, "tileSize": 32}

    def save(self, image, path):
        target = self.folder / path
        target.parent.mkdir(parents=True, exist_ok=True)
        image.save(target)
        return path

    def pair(self, path, sprites, scale=1):
        """Save color and team sheets. Returns the manifest fields."""
        rendered = [s.render(scale) for s in sprites]
        color = self.save(sheet([c for c, _ in rendered]), f"{path}.png")
        team = self.save(sheet([t for _, t in rendered]), f"{path}_team.png")
        return {"image": color, "team": team, "frameSize": list(rendered[0][0].size)}


def cameo(parts, area):
    """Color and team build-menu pictures. parts: (sprite, offset), back to front."""
    scale = min((CAMEO[0] - 12) / area[0], (CAMEO[1] - 10) / area[1], 3)
    images, team = [], Image.new("RGBA", CAMEO)
    for sprite, (x, y) in parts:
        color, layer = sprite.render(scale)
        images.append((color, (x * scale, y * scale)))
        spot = (round(CAMEO[0] / 2 + x * scale - color.width / 2), round(CAMEO[1] / 2 + y * scale - color.height / 2))
        cover, over = Image.new("L", CAMEO), Image.new("RGBA", CAMEO)
        cover.paste(color.getchannel("A"), spot)
        over.paste(layer, spot)
        # Parts in front hide the team areas behind them
        team.putalpha(ImageChops.multiply(team.getchannel("A"), ImageChops.invert(cover)))
        team.alpha_composite(over)
    return ui.cameo(images, CAMEO), team


def build_units(out, cameos):
    table = out.manifest["units"] = {}
    for name, (draw, pivot) in units.VEHICLES.items():
        body, turret = draw()
        entry = table[name] = {"kind": "aircraft" if name == "skylift" else "vehicle",
                               **out.pair(f"units/{name}", [body])}
        parts = [(body, (0, 0))]
        if turret:
            entry["turret"] = {**out.pair(f"units/{name}_turret", [turret]), "pivot": list(pivot)}
            parts.append((turret, pivot))
        cameos[name] = cameo(parts, (body.width, body.height - 6))
    for name, draw in units.INFANTRY.items():
        frames = draw()
        table[name] = {"kind": "infantry", **out.pair(f"units/{name}", frames, INFANTRY_SCALE),
                       "frames": units.INFANTRY_FRAMES,
                       "animations": {"idle": [0], "walk": [1, 2, 3, 4], "fire": [5], "dead": [6]}, "walkFps": 8}
        cameos[name] = cameo([(frames[0], (0, 0))], (20, 18))


def build_buildings(out, cameos):
    table = out.manifest["buildings"] = {}
    for name, (draw, footprint) in buildings.BUILDINGS.items():
        drawn = draw()
        body, turret = drawn if isinstance(drawn, tuple) else (drawn, None)
        entry = table[name] = {**out.pair(f"buildings/{name}", [body]), "footprint": list(footprint)}
        parts = [(body, (0, 0))]
        if turret:
            entry["turret"] = {**out.pair(f"buildings/{name}_turret", [turret]), "pivot": [0, 0]}
            parts.append((turret, (0, 0)))
        if name == "radar":
            dish = buildings.radar_dish()
            entry["spinner"] = {**out.pair("buildings/radar_dish", [dish]), "pivot": [0, -11], "degreesPerSecond": 45}
            parts.append((dish, (0, -11)))
        cameos[name] = cameo(parts, (body.width + 2, body.height + 2))
    atlas = [Image.new("RGBA", (128, 128)) for _ in range(2)]
    for mask in range(16):
        for target, image in zip(atlas, buildings.wall(mask).render(outline=False)):
            target.paste(image, (mask % 4 * 32, mask // 4 * 32))
    table["wall"] = {"image": out.save(atlas[0], "buildings/wall.png"),
                     "team": out.save(atlas[1], "buildings/wall_team.png"),
                     "frameSize": [32, 32], "footprint": [1, 1], "layout": "neighbors_4x4"}
    cameos["wall"] = cameo([(buildings.wall(10), (0, 0))], (32, 32))


def build_terrain(out, cameos):
    table = out.manifest["terrain"] = {}
    for name, (image, layout) in terrain.build().items():
        name = "foundation_slab" if name == "concrete" else name
        table[name] = {"image": out.save(image, f"terrain/{name}.png"), "layout": layout}
        if name == "foundation_slab":
            big = image.crop((0, 0, 64, 32)).resize((112, 56), Image.NEAREST).crop((0, 0, 56, 56))
            cameos[name] = (ui.cameo([(big, (0, 0))], CAMEO), Image.new("RGBA", CAMEO))


def build_effects(out):
    for group, table in (("effects", effects.build()), ("sand_beast", effects.sand_beast())):
        entries = out.manifest[group] = {}
        for name, (frames, fps, loops, outline) in table.items():
            images = [f.render(outline=outline)[0] for f in frames]
            entries[name] = {"image": out.save(sheet(images), f"{group}/{name}.png"),
                             "frameSize": list(images[0].size), "frameCount": len(images), "fps": fps, "loop": loops}
    out.manifest["sand_beast"]["sand_beast_bite"]["swallowFrame"] = 7
    out.manifest["weaponEffects"] = {
        weapon: {"projectile": shot, "muzzle": muzzle, "impact": impact} for weapon, shot, muzzle, impact in (
            ("rifle", "bullet", "muzzle_flash", "impact_spark"),
            ("shoulder_rocket", "rocket", "smoke", "explosion_small"),
            ("scout_gun", "bullet", "muzzle_flash", "impact_spark"),
            ("twin_autocannon", "bullet", "muzzle_flash", "impact_spark"),
            ("tank_cannon", "shell", "muzzle_flash", "explosion_small"),
            ("hailstorm_rockets", "rocket", "smoke", "explosion_small"),
            ("siege_shell", "heavy_shell", "muzzle_flash", "explosion_medium"),
            ("resonance_wave", "resonance_wave", None, None),
            ("turncoat_gas", "gas_cloud", None, "gas_cloud"),
            ("colossus_cannon", "heavy_shell", "muzzle_flash", "explosion_medium"),
            ("oathguard_rifle", "bullet", "muzzle_flash", "impact_spark"),
            ("shade_charge", None, None, "explosion_large"),
            ("turret_cannon", "shell", "muzzle_flash", "explosion_small"),
            ("turret_rockets", "rocket", "smoke", "explosion_small"),
            ("hammerfall_warhead", "hammerfall_missile", None, "explosion_large"),
        )}


def build_ui(out, cameos):
    table = out.manifest["ui"] = {}

    def group(name, sprites, folder, scale=1, outline=True):
        table[name] = {key: out.save(s.render(scale, outline)[0], f"ui/{folder}/{key}.png")
                       for key, s in sprites.items()}

    group("icons", ui.icons(), "icons")
    group("symbols", ui.SYMBOLS, "symbols")
    group("factions", {k: f() for k, f in ui.FACTIONS.items()}, "factions")
    table["cursors"] = {name: {"image": out.save(s.render()[0], f"ui/cursors/{name}.png"), "hotspot": list(spot)}
                        for name, (s, spot) in ui.cursors().items()}
    table["markers"] = {}
    for name, (frames, fps, loops) in ui.markers().items():
        images = [f.render(outline=False)[0] for f in frames]
        table["markers"][name] = {"image": out.save(sheet(images), f"ui/markers/{name}.png"),
                                  "frameSize": list(images[0].size), "frameCount": len(images),
                                  "fps": fps, "loop": loops}
    table["markers"]["rally_flag"] = out.pair("ui/markers/rally_flag", [ui.rally_flag()])

    missile = effects.projectiles()["hammerfall_missile"]
    cameos["hammerfall_missile"] = cameo([(missile, (0, 0))], (48, 30))
    cameos["oathguard_call"], cameos["shade_infiltration"] = cameos["oathguard"], cameos["shade"]
    table["cameos"] = {name: {"image": out.save(color, f"ui/cameos/{name}.png"),
                              "team": out.save(team, f"ui/cameos/{name}_team.png")}
                       for name, (color, team) in cameos.items()}
    icon = ui.app_icon()
    table["appIcon"] = out.save(icon.render(4, outline=False)[0], "ui/app_icon.png")
    icon.render(4, outline=False)[0].save(out.folder / "ui/app_icon.ico",
                                          sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])
    table["menuBackground"] = out.save(ui.menu_background(), "ui/menu_background.png")


def check_ids(manifest):
    """Every unit, building and weapon in the balance data must have art."""
    known = {"units": manifest["units"], "weapons": manifest["weaponEffects"],
             "buildings": {**manifest["buildings"], "foundation_slab": 1}}
    missing = []
    for kind, have in known.items():
        path = ROOT / f"game/data/balance/{kind}.json"
        if path.exists():
            data = json.loads(path.read_text())[kind]
            ids = data.keys() if isinstance(data, dict) else [entry["id"] for entry in data]
            missing += [f"{kind}: {i}" for i in ids if i not in have]
    if missing:
        sys.exit("No art for " + ", ".join(missing))


def main():
    out = Output(Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "game/assets/art")
    cameos = {}
    out.manifest["players"] = [{"id": i, "color": "#%02x%02x%02x" % c, "symbol": s} for i, c, s in P.PLAYERS]
    build_units(out, cameos)
    build_buildings(out, cameos)
    build_terrain(out, cameos)
    build_effects(out)
    build_ui(out, cameos)
    check_ids(out.manifest)
    (out.folder / "art_manifest.json").write_text(json.dumps(out.manifest, indent=2) + "\n")
    print(f"Art written to {out.folder}")


if __name__ == "__main__":
    main()

"""Draw the flat art: icons, cursors, emblems, markers and small effects.

Units, buildings, ground, the Maw and build-menu pictures come from tools/art3d. This script
leaves them and their manifest entries alone.

Usage: python3 generate.py [output folder]
Needs Python 3.10+, Pillow and NumPy. The output is the same on every run.
"""
import json
import sys
from pathlib import Path

import effects
import palette as P
import ui
from canvas import sheet

ROOT = Path(__file__).resolve().parents[2]


class Output:
    def __init__(self, folder):
        self.folder = folder
        self.manifest = json.loads((folder / "art_manifest.json").read_text())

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


def build_effects(out):
    for name, (frames, fps, loops, outline) in effects.build().items():
        images = [f.render(outline=outline)[0] for f in frames]
        out.manifest["effects"][name] = {
            "image": out.save(sheet(images), f"effects/{name}.png"),
            "frameSize": list(images[0].size), "frameCount": len(images), "fps": fps, "loop": loops}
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


def build_ui(out):
    table = out.manifest["ui"]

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

    icon = ui.app_icon()
    table["appIcon"] = out.save(icon.render(4, outline=False)[0], "ui/app_icon.png")
    icon.render(4, outline=False)[0].save(out.folder / "ui/app_icon.ico",
                                          sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])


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
    out.manifest["players"] = [{"id": i, "color": "#%02x%02x%02x" % c, "symbol": s} for i, c, s in P.PLAYERS]
    build_effects(out)
    build_ui(out)
    check_ids(out.manifest)
    (out.folder / "art_manifest.json").write_text(json.dumps(out.manifest, indent=2) + "\n")
    print(f"Art written to {out.folder}")


if __name__ == "__main__":
    main()

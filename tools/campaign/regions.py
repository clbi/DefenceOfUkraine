#!/usr/bin/env python3
"""Builds the campaign battlefields and the named places on them. See docs/campaign/README.md.

Writes game/data/maps/campaign/<map id>.json and game/data/campaign/regions.json.
The output is reproducible. Edit the functions below, never the JSON.

Usage, with only the Python standard library:
  python3 tools/campaign/regions.py                     Build everything
  python3 tools/campaign/regions.py preview FOLDER      Also draw a picture of every map
"""

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT / "tools" / "maps"))

import mapkit  # noqa: E402
from mapkit import CRYSTAL, DUNE, MOUNTAIN, RICH, ROCK, SAND, MapBuilder  # noqa: E402

mapkit.SYMMETRIES["none"] = lambda x, y, m: [(x, y)]
mapkit.OUTPUT = ROOT / "game" / "data" / "maps" / "campaign"
LOOSE = SAND + DUNE


class Field(MapBuilder):
    """A battlefield without symmetry, with named places."""

    def __init__(self, size, seed, dunes=0.55):
        super().__init__(size, "none", seed)
        self.points = {}
        self.dunes(dunes, 8)

    def place(self, **points):
        self.points.update(points)

    def rock(self, x, y, rx, ry=None):
        self.blob(ROCK, x, y, rx, ry or rx, 1.2)

    def base(self, name, x, y, radius=13):
        self.rock(x, y, radius)
        self.place(**{name: (x, y)})

    def crystal(self, x, y, radius, rich=False):
        self.clear_dunes(x, y, radius + 3)
        self.blob(RICH if rich else CRYSTAL, x, y, radius, radius, 0.8, only=LOOSE)

    def wall(self, *points, thick=4):
        self.ridge(MOUNTAIN, points, thick, 1)

    def frame(self, thick=3):
        last = self.size - 1
        self.wall((0, 0), (last, 0), (last, last), (0, last), (0, 0), thick=thick)


def high_vigil():
    m = Field(128, 101)
    m.frame()
    m.rock(35, 35, 27)
    m.wall((8, 62), (30, 63))
    m.wall((42, 63), (56, 57), (63, 46))
    m.wall((64, 32), (62, 8))
    m.base("vigil", 32, 32, 20)
    m.base("southeast", 102, 102, 16)
    m.base("northeast", 104, 22, 14)
    m.rock(26, 104, 10)
    m.rock(80, 68, 6)
    m.crystal(82, 104, 6)
    m.crystal(104, 80, 6)
    m.crystal(104, 44, 6)
    m.crystal(82, 20, 5)
    m.crystal(46, 48, 4)
    m.crystal(72, 46, 5)
    m.crystal(34, 76, 6)
    m.crystal(50, 100, 6, rich=True)
    m.place(east_ramp=(59, 39), south_ramp=(36, 59), sirocco_landing=(104, 22))
    m.maws = [{"x": 74, "y": 84}, {"x": 84, "y": 32}]
    return m


def saltmere_reach():
    m = Field(64, 102, 0.75)
    m.base("west", 12, 32, 10)
    m.rock(40, 9, 4.5)
    m.rock(56, 34, 4.5)
    m.rock(38, 55, 4.5)
    m.rock(30, 24, 2.5)
    m.rock(44, 40, 2.5)
    m.rock(26, 44, 2.5)
    m.crystal(26, 15, 4)
    m.crystal(14, 50, 4)
    m.crystal(48, 22, 3.5)
    m.place(beacon_north=(40, 9), beacon_east=(56, 34), beacon_south=(38, 55))
    m.maws = [{"x": 36, "y": 32}]
    return m


def lantern_shelf():
    m = Field(96, 103)
    m.frame()
    m.ridge(ROCK, [(10, 16), (46, 14), (80, 16)], 15)
    m.base("northeast", 79, 20, 15)
    m.base("southwest", 17, 77, 15)
    m.wall((34, 28), (50, 27), (62, 31))
    m.wall((44, 84), (46, 70))
    m.crystal(42, 48, 5.5)
    m.crystal(24, 50, 5)
    m.crystal(74, 46, 5.5)
    m.crystal(60, 62, 4.5, rich=True)
    m.crystal(38, 88, 4)
    m.rock(78, 78, 8)
    m.crystal(64, 80, 5)
    m.place(lamp_a=(12, 16), lamp_b=(27, 14), lamp_c=(42, 13), lamp_d=(56, 15), basin=(48, 50))
    m.maws = [{"x": 50, "y": 54}]
    return m


def glasswind():
    m = Field(96, 104, 0.8)
    m.frame()
    m.ridge(DUNE, [(48, 18), (48, 78)], 24)
    m.base("west", 17, 48, 15)
    m.base("east", 78, 48, 15)
    m.wall((48, 30), (47, 40), thick=5)
    m.wall((48, 56), (49, 66), thick=5)
    m.crystal(20, 22, 5)
    m.crystal(20, 74, 5)
    m.crystal(76, 22, 5)
    m.crystal(76, 74, 5)
    m.crystal(48, 48, 4, rich=True)
    m.place(west_north=(6, 9), west_south=(6, 86), north_road=(48, 9), south_road=(48, 86))
    m.maws = [{"x": 40, "y": 16}]
    return m


def pale_shallows():
    m = Field(64, 105, 0.85)
    m.base("west", 11, 32, 10)
    m.rock(55, 31, 7)
    m.rock(33, 33, 2.5)
    m.crystal(27, 18, 4.5)
    m.crystal(25, 47, 4.5)
    m.crystal(43, 46, 4)
    m.crystal(43, 16, 4)
    m.place(patrol_north=(34, 9), patrol_middle=(41, 32), patrol_south=(33, 55), east=(55, 31))
    m.maws = [{"x": 46, "y": 32}]
    return m


def cairn_steps():
    m = Field(96, 106)
    m.frame()
    m.rock(48, 13, 30, 12)
    m.ridge(ROCK, [(8, 34), (88, 34)], 7)
    m.ridge(ROCK, [(8, 50), (88, 50)], 7)
    m.ridge(ROCK, [(8, 64), (88, 64)], 6)
    m.rock(48, 82, 26, 11)
    m.wall((2, 41), (24, 42))
    m.wall((40, 42), (62, 42))
    m.wall((78, 42), (94, 41))
    m.wall((2, 57), (12, 57))
    m.wall((28, 57), (52, 57), thick=3)
    m.wall((68, 57), (94, 57), thick=3)
    m.crystal(14, 24, 5)
    m.crystal(82, 24, 5)
    m.crystal(14, 76, 5)
    m.crystal(82, 76, 5.5)
    m.crystal(86, 88, 4)
    m.place(north=(46, 12), south=(48, 82), line_1a=(22, 64), line_1b=(60, 64), line_2a=(32, 50), line_2b=(70, 50),
            line_3a=(36, 34), line_3b=(60, 34), survey=(48, 84))
    m.maws = [{"x": 48, "y": 72}]
    return m


def broken_causeway():
    m = Field(96, 107, 0.65)
    m.base("west", 14, 48, 13)
    m.base("east", 81, 48, 13)
    m.ridge(ROCK, [(33, 48), (40, 48)], 9)
    m.ridge(ROCK, [(49, 48), (52, 48)], 9)
    m.ridge(ROCK, [(61, 48), (66, 48)], 9)
    m.wall((34, 34), (60, 30))
    m.wall((36, 64), (62, 66))
    m.wall((2, 10), (30, 2))
    m.wall((66, 94), (94, 84))
    m.crystal(20, 24, 5)
    m.crystal(18, 74, 5)
    m.crystal(74, 24, 5)
    m.crystal(76, 72, 5)
    m.crystal(48, 18, 5, rich=True)
    m.place(relay=(50, 48), forward=(63, 48), east_edge=(92, 48), east_edge_north=(90, 22),
            wall_top=(38, 43), wall_bottom=(38, 53), turrets=(34, 48))
    m.maws = [{"x": 48, "y": 80}]
    return m


def meridian():
    m = Field(128, 108)
    m.rock(64, 64, 11)
    for a, b in (((44, 40), (54, 50)), ((84, 40), (74, 50)), ((44, 88), (54, 78)), ((84, 88), (74, 78)),
                 ((34, 64), (48, 64)), ((80, 58), (92, 54))):
        m.wall(a, b, thick=5)
    m.base("northwest", 22, 24, 16)
    m.base("northeast", 105, 22, 16)
    m.base("southwest", 22, 104, 16)
    m.base("southeast", 105, 105, 15)
    m.base("south", 64, 109, 14)
    m.base("east", 110, 66, 14)
    for x, y in ((46, 20), (20, 50), (82, 18), (104, 44), (20, 78), (44, 106), (84, 106), (106, 86)):
        m.crystal(x, y, 5)
    m.crystal(64, 40, 5, rich=True)
    m.crystal(64, 88, 5, rich=True)
    m.place(center=(64, 64), center_north=(64, 57), center_south=(64, 71), center_west=(57, 64), center_east=(71, 64))
    m.maws = [{"x": 64, "y": 28}, {"x": 40, "y": 76}]
    return m


def singing_basin():
    m = Field(96, 109, 0.8)
    m.frame()
    m.wall((2, 36), (12, 48), (6, 60))
    m.wall((36, 4), (50, 9), (66, 6))
    m.wall((80, 74), (90, 66))
    m.base("northwest", 18, 19, 13)
    m.base("southwest", 17, 77, 13)
    m.base("south", 50, 84, 13)
    m.base("east", 80, 42, 14)
    m.rock(48, 36, 3.5)
    m.rock(54, 50, 3)
    m.rock(46, 62, 3)
    m.crystal(34, 48, 5.5, rich=True)
    m.crystal(62, 28, 5)
    m.crystal(36, 26, 5)
    m.crystal(30, 64, 4.5)
    m.crystal(66, 68, 5)
    m.crystal(76, 18, 5)
    m.place(stranded=(48, 36), south_rim=(50, 80), circle_west=(28, 38), circle_east=(64, 44), circle_north=(48, 18))
    m.maws = [{"x": 40, "y": 48}]
    return m


def thornback_ridge():
    m = Field(96, 110)
    m.frame()
    m.wall((48, 0), (50, 24), (46, 46), (50, 78), thick=11)
    m.base("east", 77, 32, 15)
    m.base("west", 20, 32, 16)
    m.crystal(74, 60, 5.5)
    m.crystal(62, 14, 4)
    m.crystal(20, 60, 5.5)
    m.crystal(66, 82, 5)
    m.crystal(30, 82, 5)
    m.place(radar=(32, 32), ridge=(48, 34), pass_west=(26, 45))
    m.maws = [{"x": 50, "y": 88}]
    return m


def veil_market():
    m = Field(64, 111)
    m.frame()
    m.base("center", 28, 34, 13)
    m.crystal(11, 34, 3.2)
    m.crystal(53, 30, 5)
    m.wall((42, 8), (44, 18))
    m.wall((43, 46), (42, 58))
    m.place(near_field=(11, 34), far_field=(53, 30))
    m.maws = [{"x": 52, "y": 50}]
    return m


def tallow_fields():
    m = Field(96, 112, 0.75)
    m.ridge(ROCK, [(9, 10), (13, 48), (9, 86)], 20)
    m.ridge(ROCK, [(86, 10), (82, 48), (86, 86)], 20)
    m.crystal(34, 26, 6)
    m.crystal(61, 26, 6)
    m.crystal(33, 68, 6)
    m.crystal(62, 68, 6)
    m.crystal(47, 47, 6, rich=True)
    m.rock(47, 10, 4)
    m.rock(48, 86, 4)
    m.place(west=(12, 46), east=(83, 48), silos_north=(9, 13), silos_center=(13, 63), silos_south=(9, 83))
    m.maws = [{"x": 47, "y": 34}]
    return m


def rustwater():
    m = Field(96, 113)
    m.base("north", 48, 13, 13)
    m.base("south", 48, 81, 15)
    m.base("outpost_west", 16, 40, 9)
    m.base("outpost_center", 46, 44, 7)
    m.base("outpost_east", 80, 46, 11)
    m.wall((28, 24), (32, 32))
    m.wall((62, 28), (68, 36))
    m.wall((24, 58), (36, 60))
    m.wall((58, 58), (68, 62))
    m.crystal(24, 14, 5)
    m.crystal(74, 16, 5)
    m.crystal(22, 78, 5)
    m.crystal(75, 80, 5)
    m.crystal(32, 47, 4)
    m.crystal(62, 47, 4)
    m.place(works_nw=(71, 38), works_sw=(71, 54), pumps=(80, 46))
    m.maws = [{"x": 30, "y": 68}]
    return m


def anvil_gate():
    m = Field(128, 114)
    m.wall((0, 68), (14, 67))
    m.wall((26, 66), (57, 65))
    m.wall((71, 65), (104, 66))
    m.wall((116, 67), (127, 68))
    m.base("fortress", 64, 96, 23)
    m.base("northwest", 22, 24, 16)
    m.base("northeast", 104, 24, 15)
    m.crystal(46, 22, 6)
    m.crystal(22, 48, 5)
    m.crystal(82, 20, 5)
    m.crystal(104, 48, 5)
    m.crystal(28, 88, 6)
    m.crystal(100, 90, 6)
    m.crystal(28, 112, 5)
    m.crystal(64, 42, 6, rich=True)
    m.rock(64, 72, 7)
    m.place(gate=(64, 74), gate_west=(59, 72), gate_east=(69, 72))
    m.maws = [{"x": 62, "y": 24}, {"x": 20, "y": 78}]
    return m


def slagfall():
    m = Field(64, 115)
    m.wall((6, 14), (30, 5), (42, 12))
    m.wall((56, 28), (56, 46), (40, 60), (12, 58), (4, 40), (6, 14))
    m.base("center", 30, 38, 12)
    m.crystal(18, 20, 4.5)
    m.crystal(54, 12, 5)
    m.place(inner_field=(18, 20), outer_field=(54, 12))
    m.maws = [{"x": 58, "y": 20}]
    return m


def long_furrow():
    m = Field(96, 116, 0.75)
    m.base("southwest", 17, 78, 14)
    m.base("northeast", 79, 19, 14)
    m.base("north", 28, 11, 8)
    m.wall((4, 40), (18, 48))
    m.wall((78, 50), (92, 56))
    m.rock(70, 78, 6)
    m.clear_dunes(48, 48, 40)
    m.ridge(CRYSTAL, [(44, 10), (50, 34), (45, 60), (49, 86)], 5, 1, only=LOOSE)
    m.place(field_north=(46, 20), field_middle=(48, 46), field_south=(46, 72))
    m.maws = [{"x": 62, "y": 48}]
    return m


def dry_anchorage():
    m = Field(64, 117, 0.15)
    m.frame()
    m.wall((22, 44), (30, 50))
    m.wall((46, 18), (50, 28))
    m.rock(14, 28, 4)
    m.rock(35, 11, 4)
    m.rock(38, 35, 4.5)
    m.rock(8, 55, 4)
    m.place(southwest=(8, 55), wreck_west=(14, 28), wreck_north=(35, 11), wreck_center=(38, 35), east_road=(58, 46))
    m.maws = [{"x": 30, "y": 24}]
    return m


# Region id, column, row, battlefield.
REGIONS = [
    ("high_vigil", 0, 0, high_vigil), ("saltmere_reach", 1, 0, saltmere_reach), ("lantern_shelf", 2, 0, lantern_shelf),
    ("glasswind", 3, 0, glasswind), ("pale_shallows", 4, 0, pale_shallows), ("quiet_harbor", 5, 0, None),
    ("cairn_steps", 0, 1, cairn_steps), ("broken_causeway", 1, 1, broken_causeway), ("meridian", 2, 1, meridian),
    ("singing_basin", 3, 1, singing_basin), ("thornback_ridge", 4, 1, thornback_ridge), ("veil_market", 5, 1, veil_market),
    ("tallow_fields", 0, 2, tallow_fields), ("rustwater", 1, 2, rustwater), ("anvil_gate", 2, 2, anvil_gate),
    ("slagfall", 3, 2, slagfall), ("long_furrow", 4, 2, long_furrow), ("dry_anchorage", 5, 2, dry_anchorage),
]


def main():
    regions = []
    for region, column, row, draw in REGIONS:
        entry = {"id": region, "column": column, "row": row, "map": "", "points": {}}
        if draw:
            field = draw()
            map_id = region.replace("_", "-")
            names = sorted(field.points)
            field.starts = [{"x": x, "y": y} for x, y in list(field.points.values())[:1]]
            field.save(map_id)
            path = mapkit.OUTPUT / f"{map_id}.json"
            document = json.loads(path.read_text(encoding="utf-8"))
            document["nameKey"] = f"campaign.region.{region}"
            document["descriptionKey"] = ""
            path.write_text(json.dumps(document, indent=2) + "\n", encoding="utf-8", newline="\n")
            entry["map"] = map_id
            entry["points"] = {name: dict(zip("xy", field.points[name])) for name in names}
            if sys.argv[1:2] == ["preview"]:
                document["startPositions"] = list(entry["points"].values())
                path_text = path.read_text(encoding="utf-8")
                path.write_text(json.dumps(document), encoding="utf-8")
                mapkit.preview(map_id, Path(sys.argv[2]) / f"{map_id}.png")
                path.write_text(path_text, encoding="utf-8", newline="\n")
        regions.append(entry)
    lines = ",\n".join("    " + json.dumps(entry) for entry in regions)
    target = ROOT / "game" / "data" / "campaign" / "regions.json"
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text('{\n  "schemaVersion": 1,\n  "regions": [\n' + lines + "\n  ]\n}\n", encoding="utf-8", newline="\n")
    print(f"Built {sum(1 for entry in regions if entry['map'])} battlefields")


if __name__ == "__main__":
    main()

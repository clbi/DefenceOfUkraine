#!/usr/bin/env python3
"""Builds the battlefields of the Defence of Ukraine campaign. See docs/campaign/ukraine.md.

Writes game/data/ukraine/maps/campaign/<map id>.json and game/data/ukraine/campaign/regions.json.
The output is reproducible. Edit the functions below, never the JSON.

Usage, with only the Python standard library:
  python3 tools/campaign/ukraine.py                     Build everything
  python3 tools/campaign/ukraine.py preview FOLDER      Also draw a picture of every map
"""

import sys

sys.dont_write_bytecode = True
import regions  # noqa: E402
from regions import DATA, Field, mapkit  # noqa: E402
from mapkit import FOREST, ROCK, SAND, TOWN, WATER  # noqa: E402


class Country(Field):
    """A battlefield with rivers, woods and towns."""

    def woods(self, *points, thick=3):
        self.ridge(FOREST, points, thick, 0.5)

    def river(self, *points, thick=7):
        self.ridge(WATER, points, thick, 0.8)

    def town(self, *blocks):
        for x, y, width, height in blocks:
            self.rect(TOWN, x, y, width, height, 0.4)

    def road(self, *points, thick=6):
        """Open ground through woods and towns."""
        self.ridge(SAND, points, thick, 0.4, only=FOREST + TOWN)


def kozelets():
    """The highway from the north comes down between woods towards Kyiv."""
    m = Country(96, 201)
    m.woods((34, 0), (44, 18), (40, 34), (22, 38), (0, 34), thick=11)
    m.woods((95, 44), (76, 48), (68, 62), (74, 78), (95, 84), thick=11)
    m.woods((58, 26), (52, 40), thick=3)
    m.base("city", 22, 74, 14)
    m.rock(76, 18, 8)
    m.town((42, 54, 6, 5), (50, 50, 5, 7), (44, 45, 5, 4), (4, 90, 8, 8), (4, 60, 6, 9))
    m.crystal(40, 72, 5.5)
    m.crystal(22, 52, 5)
    m.crystal(50, 88, 5)
    m.crystal(66, 34, 5)
    m.place(post=(76, 18), highway=(86, 8), crossroads=(54, 58))
    return m


def konotop():
    """A column is stuck on the only road through the woods. Infantry can walk in from the side."""
    m = Country(96, 202)
    m.woods((62, 0), (66, 28), (62, 52), (66, 74), thick=30)
    m.road((63, -4), (67, 16), (62, 34), (66, 52), (62, 68), (58, 95), thick=7)
    m.base("west", 17, 48, 14)
    m.rock(59, 88, 4.5)
    m.town((40, 88, 6, 5), (48, 90, 5, 6), (90, 88, 7, 7))
    m.woods((0, 20), (16, 22), thick=4)
    m.woods((0, 76), (18, 74), thick=4)
    m.crystal(22, 28, 5.5)
    m.crystal(22, 70, 5.5)
    m.crystal(38, 80, 5)
    m.crystal(38, 14, 5)
    m.crystal(90, 40, 5)
    m.place(column_1=(66, 14), column_2=(64, 28), column_3=(65, 48), column_4=(63, 62), column_5=(60, 78), south_end=(59, 88))
    return m


def voznesensk():
    """Two bridges over the Southern Bug, with the town on the north bank."""
    m = Country(96, 203)
    m.river((-4, 52), (20, 46), (48, 48), (74, 44), (100, 50), thick=9)
    m.base("north", 46, 17, 14)
    m.rock(47, 35, 6)
    m.town((36, 38, 5, 5), (60, 36, 6, 5), (28, 33, 5, 5), (68, 31, 5, 6))
    m.woods((0, 30), (14, 32), (18, 26), thick=4)
    m.woods((30, 66), (42, 70), thick=4)
    m.woods((58, 72), (72, 66), thick=4)
    m.town((44, 62, 5, 4), (54, 64, 4, 5))
    m.rock(72, 84, 7)
    m.crystal(22, 14, 5.5)
    m.crystal(72, 14, 5.5)
    m.crystal(84, 32, 4.5)
    m.crystal(20, 72, 5)
    m.crystal(86, 74, 5)
    m.bridge(48, 47.5, 5, 17)
    m.bridge(80, 45.5, 5, 17)
    m.place(bridge=(47, 35), bridge_road=(48, 40), east_bridge=(80, 34), forward=(72, 84),
            south_west=(24, 90), south=(48, 90), south_east=(86, 90))
    return m


def balakliia():
    """Wide fields with treelines between them, and a small river with three crossings."""
    m = Country(96, 204, 0.45)
    m.base("southwest", 18, 76, 14)
    m.base("northeast", 77, 20, 15)
    m.river((-4, 40), (18, 44), (34, 38), (50, 48), (62, 62), (84, 60), (100, 66), thick=5)
    m.woods((26, 60), (40, 66), thick=3)
    m.woods((48, 74), (54, 88), thick=3)
    m.woods((44, 20), (54, 32), thick=3)
    m.woods((62, 40), (78, 42), thick=3)
    m.woods((8, 26), (24, 24), thick=3)
    m.town((42, 58, 5, 5), (34, 48, 4, 4), (60, 50, 5, 4))
    m.rock(36, 27, 6)
    m.crystal(14, 54, 5)
    m.crystal(40, 82, 5.5)
    m.crystal(54, 16, 5)
    m.crystal(84, 44, 5)
    m.crystal(18, 14, 5)
    m.crystal(80, 82, 5)
    m.crystal(47, 38, 4, rich=True)
    m.bridge(26, 41.5, 5, 13)
    m.bridge(56, 55, 5, 17)
    m.bridge(84, 60.5, 5, 13)
    m.place(gun_line=(36, 27), crossing=(56, 66))
    return m


def zelenodolsk():
    """Steppe that is almost nothing but wheat."""
    m = Country(96, 205, 0.7)
    m.base("west", 15, 48, 14)
    m.rock(80, 24, 6)
    m.rock(80, 72, 6)
    m.woods((34, 34), (56, 34), thick=3)
    m.woods((34, 62), (56, 62), thick=3)
    m.woods((68, 40), (68, 56), thick=3)
    m.town((92, 48, 6, 8), (6, 90, 7, 6))
    m.crystal(34, 48, 6)
    m.crystal(30, 22, 6)
    m.crystal(30, 76, 6)
    m.crystal(56, 48, 6, rich=True)
    m.crystal(58, 20, 6)
    m.crystal(58, 78, 6)
    m.place(depot_north=(80, 24), depot_south=(80, 72), north_edge=(70, 4), east_edge=(88, 40), south_edge=(70, 91), fields=(36, 48))
    return m


def snihurivka():
    """A railway town. Whoever holds the terminal decides what rolls."""
    m = Country(96, 206)
    m.base("northwest", 18, 19, 14)
    m.base("southeast", 78, 78, 15)
    m.rock(48, 47, 9)
    m.town((36, 40, 5, 6), (38, 55, 6, 5), (58, 38, 6, 5), (61, 54, 5, 6), (47, 34, 6, 4), (49, 61, 6, 4))
    m.woods((0, 48), (18, 50), thick=4)
    m.woods((78, 44), (95, 46), thick=4)
    m.woods((48, 0), (46, 14), thick=4)
    m.woods((50, 82), (48, 95), thick=4)
    m.crystal(38, 18, 5.5)
    m.crystal(16, 40, 5)
    m.crystal(60, 80, 5.5)
    m.crystal(82, 56, 5)
    m.crystal(80, 16, 5.5)
    m.crystal(16, 80, 5.5)
    m.place(terminal=(48, 47), terminal_north=(48, 41), terminal_west=(42, 48), terminal_east=(55, 48))
    return m


def serebrianka():
    """Pine forest north of the Siverskyi Donets, cut by a few sandy roads."""
    m = Country(96, 207, 0.35)
    m.woods((0, 50), (95, 44), thick=30)
    m.woods((40, 24), (52, 30), thick=12)
    m.base("northwest", 18, 17, 14)
    m.base("southeast", 74, 82, 14)
    m.rock(16, 58, 7)
    m.rock(50, 50, 7)
    m.rock(80, 40, 7)
    m.road((16, 26), (16, 74), thick=8)
    m.road((34, 24), (46, 42), (52, 52), (54, 76), thick=8)
    m.road((80, 20), (80, 70), thick=8)
    m.road((16, 58), (50, 50), (80, 40), thick=6)
    m.crystal(36, 12, 5.5)
    m.crystal(62, 14, 5.5)
    m.crystal(84, 14, 5)
    m.crystal(24, 82, 5.5)
    m.crystal(50, 84, 5.5)
    m.place(radar_west=(16, 58), radar_center=(50, 50), radar_east=(80, 40), supply_road=(30, 8))
    return m


def orikhiv():
    """Open steppe, with a fortified line from edge to edge and four gaps in the treelines behind it."""
    m = Country(128, 208, 0.6)
    m.base("north", 80, 24, 16)
    m.base("northwest", 26, 22, 15)
    m.base("south", 64, 106, 17)
    m.ridge(ROCK, [(-4, 66), (132, 66)], 6)
    m.woods((0, 76), (16, 76), thick=3)
    m.woods((28, 76), (50, 76), thick=3)
    m.woods((78, 76), (100, 76), thick=3)
    m.woods((112, 76), (127, 76), thick=3)
    m.woods((54, 6), (54, 34), thick=3)
    m.woods((20, 48), (44, 48), thick=3)
    m.woods((84, 50), (104, 50), thick=3)
    m.town((58, 48, 5, 5), (66, 46, 5, 4), (12, 90, 6, 6), (110, 92, 6, 6))
    m.crystal(104, 28, 6)
    m.crystal(80, 46, 5)
    m.crystal(28, 42, 5)
    m.crystal(6, 28, 5)
    m.crystal(92, 98, 6)
    m.crystal(34, 100, 6)
    m.crystal(64, 86, 5, rich=True)
    m.crystal(118, 56, 5)
    m.place(line_west=(1, 64), line_a=(33, 64), line_b=(45, 64), line_c=(83, 64), line_d=(95, 64), line_east=(126, 64),
            guns_west=(39, 67), guns_center=(64, 67), guns_east=(89, 67), beyond=(64, 78), west_road=(4, 8), north_road=(80, 6))
    return m


def melitopol():
    """The last hills before the Sea of Azov."""
    m = Country(128, 209)
    m.river((-4, 126), (40, 122), (80, 124), (132, 118), thick=14)
    m.river((44, 132), (42, 100), (30, 84), (34, 66), thick=6)
    m.base("northwest", 24, 26, 17)
    m.base("city", 80, 92, 22)
    m.base("east", 108, 34, 15)
    m.woods((44, 56), (62, 60), thick=4)
    m.woods((78, 58), (98, 60), thick=4)
    m.woods((58, 8), (62, 30), thick=4)
    m.woods((4, 56), (20, 58), thick=4)
    m.town((66, 68, 6, 5), (78, 65, 5, 4), (90, 68, 6, 5), (110, 78, 6, 6), (108, 90, 5, 7), (12, 104, 8, 6))
    m.crystal(48, 24, 6)
    m.crystal(24, 50, 5.5)
    m.crystal(82, 22, 5.5)
    m.crystal(112, 58, 6)
    m.crystal(54, 88, 6)
    m.crystal(112, 104, 5.5)
    m.crystal(14, 80, 6)
    m.crystal(64, 44, 6, rich=True)
    m.bridge(37, 91, 17, 5)
    m.rock(72, 72, 4)
    m.rock(86, 74, 4)
    m.place(gate_west=(72, 72), gate_east=(86, 74), shore=(60, 112), west_road=(4, 12))
    return m


# The picture of the country: west, east, south and north edge in degrees.
WEST, EAST, SOUTH, NORTH = 21.6, 40.7, 44.0, 52.7


def place(longitude, latitude):
    """Where a town is on the picture of the country, in thousandths of its width and height."""
    return round((longitude - WEST) / (EAST - WEST) * 1000), round((NORTH - latitude) / (NORTH - SOUTH) * 1000)


# Region id, place on the picture, battlefield.
REGIONS = [
    ("kyiv", *place(30.52, 50.45), None),
    ("kozelets", *place(31.12, 50.91), kozelets),
    ("konotop", *place(33.20, 51.24), konotop),
    ("voznesensk", *place(31.33, 47.57), voznesensk),
    ("balakliia", *place(36.84, 49.46), balakliia),
    ("zelenodolsk", *place(33.65, 47.57), zelenodolsk),
    ("snihurivka", *place(32.80, 47.07), snihurivka),
    ("serebrianka", *place(38.10, 48.98), serebrianka),
    ("orikhiv", *place(35.79, 47.57), orikhiv),
    ("melitopol", *place(35.37, 46.85), melitopol),
]


if __name__ == "__main__":
    folder = DATA / "ukraine"
    regions.write(REGIONS, folder / "campaign", folder / "maps" / "campaign", mapkit.UKRAINE_COLORS)

#!/usr/bin/env python3
"""Builds and previews the multiplayer maps of both games. See docs/maps.md.

A recipe in tools/maps/recipes paints shapes that are repeated through a
symmetry, so all start positions get identical surroundings. The output is
reproducible: building an unchanged recipe rewrites the same file.

Usage, with only the Python standard library:
  python3 tools/maps/mapkit.py build [ID ...]        Build all recipes, or some
  python3 tools/maps/mapkit.py preview ID FILE.png   Draw a map as a picture
"""

import importlib.util
import json
import math
import struct
import sys
import zlib
from pathlib import Path

SAND, ROCK, DUNE, MOUNTAIN, CRYSTAL, RICH = ".", "#", "~", "^", "c", "C"
WATER, BRIDGE, FOREST, TOWN, ROAD = "w", "=", "f", "t", "r"
CLOSED = (MOUNTAIN, WATER, FOREST, TOWN)  # To vehicles
DATA = Path(__file__).resolve().parents[2] / "game" / "data"
RECIPES = Path(__file__).resolve().parent / "recipes"
# The recipes of each game and the folder that its maps are written to.
GAMES = {RECIPES: DATA / "maps", RECIPES / "ukraine": DATA / "ukraine" / "maps"}

# Each symmetry maps a tile to all of its counterparts, itself first. The start positions get the
# same order, so with teams the first half of them belongs to one side of the map.
SYMMETRIES = {
    "rotate4": lambda x, y, m: [(x, y), (m - y, x), (m - x, m - y), (y, m - x)],
    "mirror4": lambda x, y, m: [(x, y), (m - x, y), (m - x, m - y), (x, m - y)],
    "mirror4-sides": lambda x, y, m: [(x, y), (x, m - y), (m - x, m - y), (m - x, y)],
    "rotate2": lambda x, y, m: [(x, y), (m - x, m - y)],
}


def lattice(seed, x, y):
    """Hash of a lattice point, from 0 up to 1."""
    h = (seed * 374761393 + x * 668265263 + y * 2147483647) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 16)) * 2246822519) & 0xFFFFFFFF
    return ((h ^ (h >> 13)) & 0xFFFF) / 65536


def value_noise(seed, x, y, scale):
    gx, gy = x / scale, y / scale
    ix, iy = math.floor(gx), math.floor(gy)
    fx, fy = gx - ix, gy - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    top = lattice(seed, ix, iy) * (1 - fx) + lattice(seed, ix + 1, iy) * fx
    low = lattice(seed, ix, iy + 1) * (1 - fx) + lattice(seed, ix + 1, iy + 1) * fx
    return top * (1 - fy) + low * fy


class MapBuilder:
    def __init__(self, size, symmetry, seed):
        self.size = size
        self.seed = seed
        self.images = lambda x, y: SYMMETRIES[symmetry](x, y, size - 1)
        self.tiles = [[SAND] * size for _ in range(size)]
        self.edge = self.noise_field(1, 5)
        self.starts = []
        self.maws = []
        self.roads = []

    def noise_field(self, salt, scale):
        """Noise from about -1 to 1 that has the symmetry of the map."""
        def at(x, y):
            # Sorted, so that rounding is the same for every counterpart.
            values = sorted(value_noise(self.seed + salt, px, py, scale) for px, py in self.images(x, y))
            mean = sum(values) / len(values)
            return (mean - 0.5) * 2 * math.sqrt(len(values))
        return [[at(x, y) for x in range(self.size)] for y in range(self.size)]

    def paint(self, tile, distance, roughness, only=None):
        """Paints where distance(x, y), in tiles outside the shape, is negative."""
        for y in range(self.size):
            for x in range(self.size):
                if only is not None and self.tiles[y][x] not in only:
                    continue
                nearest = min(distance(px, py) for px, py in self.images(x, y))
                if nearest + self.edge[y][x] * roughness < 0:
                    self.tiles[y][x] = tile

    def blob(self, tile, cx, cy, rx, ry, roughness=1.5, only=None):
        scale = min(rx, ry)
        self.paint(tile, lambda x, y: (math.hypot((x - cx) / rx, (y - cy) / ry) - 1) * scale, roughness, only)

    def rect(self, tile, cx, cy, width, height, roughness=0.5, only=None):
        def distance(x, y):
            return max(abs(x - cx) - width / 2, abs(y - cy) - height / 2)
        self.paint(tile, distance, roughness, only)

    def bridge(self, cx, cy, width, height):
        """A straight bridge. Its ends must lie on land, which is cleared for the road."""
        along = (0, 8) if height > width else (8, 0)
        self.rect(SAND, cx, cy, width + along[0], height + along[1], 0, only=FOREST + TOWN + DUNE)
        self.rect(BRIDGE, cx, cy, width, height, 0)

    def ridge(self, tile, points, thickness, roughness=1.2, only=None):
        """A thick line through the points."""
        def distance(x, y):
            best = math.inf
            for (ax, ay), (bx, by) in zip(points, points[1:]):
                dx, dy = bx - ax, by - ay
                t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
                best = min(best, math.hypot(x - ax - t * dx, y - ay - t * dy))
            return best - thickness / 2
        self.paint(tile, distance, roughness, only)

    def road(self, *points, width=4, kind="highway"):
        """A paved road with straight stretches. The game draws it as one picture along the line, so it needs a map without symmetry."""
        self.ridge(ROAD, points, width - 1, 0)
        self.roads.append({"kind": kind, "width": width, "points": [{"x": x, "y": y} for x, y in points]})

    def dunes(self, threshold, scale=9):
        field = self.noise_field(2, scale)
        for y in range(self.size):
            for x in range(self.size):
                if field[y][x] > threshold and self.tiles[y][x] == SAND:
                    self.tiles[y][x] = DUNE

    def clear_dunes(self, cx, cy, radius):
        self.blob(SAND, cx, cy, radius, radius, only=DUNE)

    def start(self, x, y):
        self.starts = [{"x": px, "y": py} for px, py in self.images(x, y)]

    def tidy(self):
        """Removes specks, then fills pockets that vehicles cannot reach."""
        size = self.size
        for _ in range(3):
            before = [row[:] for row in self.tiles]
            for y in range(size):
                for x in range(size):
                    around = [before[ny][nx] for ny in range(max(0, y - 1), min(size, y + 2))
                              for nx in range(max(0, x - 1), min(size, x + 2)) if (nx, ny) != (x, y)]
                    if before[y][x] != SAND and around.count(before[y][x]) < 3:
                        self.tiles[y][x] = SAND
                    elif before[y][x] in (SAND, DUNE):
                        for solid in (ROCK, *CLOSED):
                            if around.count(solid) >= 6:
                                self.tiles[y][x] = solid
        first = self.starts[0]
        reached = {(first["x"], first["y"])}
        frontier = list(reached)
        while frontier:
            x, y = frontier.pop()
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if (0 <= nx < size and 0 <= ny < size and (nx, ny) not in reached
                        and self.tiles[ny][nx] not in CLOSED):
                    reached.add((nx, ny))
                    frontier.append((nx, ny))
        pockets = {(x, y) for y in range(size) for x in range(size)
                   if (x, y) not in reached and self.tiles[y][x] not in CLOSED}
        while pockets:
            filled = {}
            for x, y in pockets:
                around = [self.tiles[ny][nx] for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
                          if 0 <= nx < size and 0 <= ny < size]
                solid = max(CLOSED, key=around.count)
                if solid in around:
                    filled[x, y] = solid
            for (x, y), solid in filled.items():
                self.tiles[y][x] = solid
            pockets -= filled.keys()

    def save(self, map_id, folder):
        self.tidy()
        document = {
            "formatVersion": 1,
            "id": map_id,
            "nameKey": f"map.{map_id}.name",
            "descriptionKey": f"map.{map_id}.description",
            "width": self.size,
            "height": self.size,
            "maxPlayers": len(self.starts),
            "startPositions": self.starts,
            "mawSpawns": self.maws,
            **({"roads": self.roads} if self.roads else {}),
            "terrain": ["".join(row) for row in self.tiles],
        }
        folder.mkdir(parents=True, exist_ok=True)
        text = json.dumps(document, indent=2) + "\n"
        (folder / f"{map_id}.json").write_text(text, encoding="utf-8", newline="\n")


PREVIEW_COLORS = {
    SAND: (222, 184, 120), DUNE: (196, 150, 85), ROCK: (120, 110, 105),
    MOUNTAIN: (70, 45, 35), CRYSTAL: (120, 90, 220), RICH: (230, 60, 200),
}
UKRAINE_COLORS = {
    SAND: (142, 150, 92), DUNE: (92, 78, 58), ROCK: (150, 146, 138), CRYSTAL: (226, 196, 96), RICH: (255, 214, 0),
    WATER: (70, 110, 140), BRIDGE: (215, 210, 200), FOREST: (42, 70, 38), TOWN: (150, 84, 66), ROAD: (90, 90, 94),
}
START_COLOR, MAW_COLOR = (255, 255, 255), (220, 0, 0)


def recipe_folder(map_id):
    for folder in GAMES:
        if (folder / f"{map_id}.py").exists():
            return folder
    sys.exit(f"There is no recipe for {map_id}")


def build(map_id):
    source = recipe_folder(map_id)
    spec = importlib.util.spec_from_file_location("recipe", source / f"{map_id}.py")
    recipe = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(recipe)
    recipe.build().save(map_id, GAMES[source])
    print(f"Built {map_id}")


def preview(map_id, target):
    """Writes a PNG with white start positions and red Maw spawns, each 3x3 tiles."""
    folder = next(folder for folder in GAMES.values() if (folder / f"{map_id}.json").exists())
    colors = PREVIEW_COLORS if folder == DATA / "maps" else UKRAINE_COLORS
    draw(json.loads((folder / f"{map_id}.json").read_text(encoding="utf-8")), colors, target)


def draw(document, colors, target):
    """Writes the PNG of a map document."""
    pixels = [[colors[tile] for tile in row] for row in document["terrain"]]
    for key, color in (("mawSpawns", MAW_COLOR), ("startPositions", START_COLOR)):
        for spot in document[key]:
            for y in range(max(0, spot["y"] - 1), min(document["height"], spot["y"] + 2)):
                for x in range(max(0, spot["x"] - 1), min(document["width"], spot["x"] + 2)):
                    pixels[y][x] = color
    zoom = max(1, 1024 // max(document["width"], document["height"]))
    lines = b"".join((b"\0" + b"".join(bytes(color) * zoom for color in row)) * zoom for row in pixels)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", document["width"] * zoom, document["height"] * zoom, 8, 2, 0, 0, 0)
    Path(target).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
                             + chunk(b"IDAT", zlib.compress(lines)) + chunk(b"IEND", b""))


def main(arguments):
    if arguments[:1] == ["build"]:
        for map_id in arguments[1:] or sorted(path.stem for folder in GAMES for path in folder.glob("*.py")):
            build(map_id)
    elif arguments[:1] == ["preview"] and len(arguments) == 3:
        preview(*arguments[1:])
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    sys.dont_write_bytecode = True
    main(sys.argv[1:])

#!/usr/bin/env python3
"""Draws the map of Ukraine that the campaign of Defence of Ukraine is played on.

Writes game/assets/art/ukraine/ui/campaign_map.png. Needs Pillow and numpy, and a folder with these files
from https://github.com/nvkelso/natural-earth-vector (geojson folder, public domain):
  ne_10m_admin_0_countries_ukr.geojson      Countries with the borders that Ukraine and the UN recognize
  ne_10m_admin_1_states_provinces.geojson
  ne_10m_rivers_lake_centerlines.geojson
  ne_10m_lakes.geojson

Usage: python3 tools/campaign/country.py FOLDER
"""

import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.dont_write_bytecode = True
from ukraine import DATA, EAST, NORTH, SOUTH, WEST  # noqa: E402

TARGET = DATA.parent / "assets" / "art" / "ukraine" / "ui" / "campaign_map.png"
WIDTH, HEIGHT = 1456, 1000
SCALE = 2  # Drawn larger and then reduced, for smooth edges
SEA, ABROAD, LAND, WATER = (30, 45, 56), (45, 43, 40), (122, 118, 74), (44, 70, 86)


def rings(geometry):
    if geometry["type"] == "Polygon":
        return [geometry["coordinates"]]
    return geometry["coordinates"] if geometry["type"] == "MultiPolygon" else []


def lines(geometry):
    if geometry["type"] == "LineString":
        return [geometry["coordinates"]]
    return geometry["coordinates"] if geometry["type"] == "MultiLineString" else []


def project(points):
    return [((p[0] - WEST) / (EAST - WEST) * WIDTH * SCALE, (NORTH - p[1]) / (NORTH - SOUTH) * HEIGHT * SCALE) for p in points]


def mask(shapes):
    image = Image.new("L", (WIDTH * SCALE, HEIGHT * SCALE))
    pen = ImageDraw.Draw(image)
    for shape in shapes:
        for index, ring in enumerate(shape):
            pen.polygon(project(ring), fill=0 if index else 255)
    return image


def noise(seed, cells, strength):
    values = np.random.default_rng(seed).integers(0, 256, (cells * HEIGHT // WIDTH, cells), dtype=np.uint8)
    image = Image.fromarray(values).resize((WIDTH * SCALE, HEIGHT * SCALE), Image.Resampling.BICUBIC)
    return image.point([round(128 + (value - 128) * strength) for value in range(256)])


def main(folder):
    def load(name):
        return json.loads((Path(folder) / f"{name}.geojson").read_text(encoding="utf-8"))["features"]

    countries = load("ne_10m_admin_0_countries_ukr")
    world = mask(shape for item in countries for shape in rings(item["geometry"]))
    ukraine = mask(shape for item in countries if item["properties"]["ADM0_A3"] == "UKR" for shape in rings(item["geometry"]))

    picture = Image.new("RGB", world.size, SEA)
    picture.paste(ABROAD, mask=world)
    glow = ukraine.resize((WIDTH // 4, HEIGHT // 4)).filter(ImageFilter.GaussianBlur(5)).resize(world.size, Image.Resampling.BICUBIC)
    picture.paste((14, 13, 12), mask=glow.point([value * 7 // 10 for value in range(256)]))
    picture.paste(LAND, mask=ukraine)

    borders = Image.new("L", world.size)
    pen = ImageDraw.Draw(borders)
    for item in load("ne_10m_admin_1_states_provinces"):
        for shape in rings(item["geometry"]):
            for ring in shape:
                if any(WEST < x < EAST and SOUTH < y < NORTH for x, y, *_ in ring):
                    pen.line(project(ring), fill=80, width=2 * SCALE)
    picture.paste((40, 36, 24), mask=ImageChops.multiply(borders, ukraine))

    water = mask(shape for item in load("ne_10m_lakes") for shape in rings(item["geometry"]))
    pen = ImageDraw.Draw(water)
    for item in load("ne_10m_rivers_lake_centerlines"):
        if item["geometry"] and item["properties"]["scalerank"] <= 7:
            wide = 5 if item["properties"]["scalerank"] <= 4 else 2
            for line in lines(item["geometry"]):
                pen.line(project(line), fill=255, width=wide * SCALE, joint="curve")
    picture.paste(WATER, mask=ImageChops.multiply(water, ukraine))

    for seed, cells, strength in ((1, 24, 0.22), (2, 130, 0.20), (3, 700, 0.14)):
        grain = noise(seed, cells, strength)
        picture = ImageChops.overlay(picture, Image.merge("RGB", (grain,) * 3))
    edge = ImageChops.subtract(ukraine.filter(ImageFilter.MaxFilter(5)), ukraine.filter(ImageFilter.MinFilter(5)))
    picture.paste((226, 190, 88), mask=edge.point([value * 8 // 10 for value in range(256)]))
    TARGET.parent.mkdir(parents=True, exist_ok=True)
    picture.resize((WIDTH, HEIGHT), Image.Resampling.LANCZOS).save(TARGET, optimize=True)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])

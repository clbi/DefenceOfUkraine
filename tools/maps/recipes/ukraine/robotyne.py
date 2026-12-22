"""Robotyne: open steppe where long treelines are the only cover.

Ukraine comes from the north and Russia holds the south.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 47)
    m.dunes(0.35, 7)
    m.ridge(FOREST, [(0, 23), (15, 23)], 3, 0.4)        # Treelines with gaps between the fields
    m.ridge(FOREST, [(23, 23), (40, 23)], 3, 0.4)
    m.ridge(FOREST, [(48, 23), (56, 23)], 3, 0.4)
    m.ridge(FOREST, [(45, 0), (45, 7)], 3, 0.4)
    m.rect(TOWN, 14, 31.5, 4, 4, 0.5)                   # The village
    m.rect(TOWN, 20, 30, 3, 3, 0.4)
    m.blob(ROCK, 29, 9, 12, 8, 1)
    m.blob(ROCK, 55, 8, 6, 5, 1)                        # Expansion in the corner
    m.clear_dunes(12, 16, 5)
    m.rect(CRYSTAL, 11, 14, 7, 6, 0.5, only=SAND + DUNE)
    m.rect(CRYSTAL, 57, 18, 7, 5, 0.5, only=SAND + DUNE)
    m.clear_dunes(31.5, 31.5, 8)
    m.blob(RICH, 31.5, 31.5, 5, 4, 0.8)
    m.start(29, 9)
    return m

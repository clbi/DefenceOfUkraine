"""Avdiivka: the ruins of the coke plant, long halls with narrow yards between them.

Ukraine holds the south-west and Russia the north-east.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 179)
    m.dunes(0.4, 6)
    m.rect(TOWN, 24, 13, 4, 12, 0.4)                    # Halls
    m.rect(TOWN, 32, 14, 5, 9, 0.4)
    m.rect(TOWN, 40, 12, 4, 13, 0.4)
    m.rect(TOWN, 22, 27, 3, 7, 0.4)
    m.rect(TOWN, 22, 37, 3, 5, 0.4)
    m.rect(TOWN, 31, 22, 9, 3, 0.4)
    m.ridge(FOREST, [(0, 14), (9, 14)], 3, 0.4)
    m.blob(FOREST, 32, 1, 7, 3, 1)
    m.blob(ROCK, 10, 44, 8.5, 10, 1)
    m.blob(ROCK, 8, 6, 6, 4.5, 1)                       # Expansion on the north side, behind the treeline
    m.clear_dunes(13, 27, 5)
    m.rect(CRYSTAL, 12, 27, 7, 6, 0.5, only=SAND + DUNE)
    m.rect(CRYSTAL, 16, 8, 5, 7, 0.5, only=SAND + DUNE)
    m.clear_dunes(31.5, 31.5, 8)
    m.blob(RICH, 31.5, 31.5, 5, 4.5, 0.8)
    m.start(10, 44)
    return m

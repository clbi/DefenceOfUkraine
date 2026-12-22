"""Krynky: the marshes below the Dnipro, where every road runs between two lakes.

Ukraine holds the north-west and Russia the south-east.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, WATER, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 149)
    m.dunes(0.25, 7)
    m.ridge(WATER, [(0, 41), (9, 39)], 6, 1)            # Lakes from the south-west to the north-east
    m.ridge(WATER, [(18, 42), (22, 36)], 6, 1)
    m.ridge(WATER, [(30, 21), (32, 14)], 5, 1)
    m.blob(WATER, 8, 57, 5, 3, 0.8)
    m.blob(FOREST, 24, 51, 4, 3, 1)
    m.blob(FOREST, 3, 29, 4, 3, 1)
    m.rect(TOWN, 20, 28, 4, 3, 0.4)
    m.blob(ROCK, 12, 12, 10, 9.5, 1)
    m.blob(ROCK, 47, 7, 6, 4.5, 1)                      # Expansion beyond the first lake
    m.clear_dunes(14, 28, 5)
    m.rect(CRYSTAL, 12, 29, 7, 6, 0.5, only=SAND + DUNE)
    m.rect(CRYSTAL, 35, 5, 6, 5, 0.5, only=SAND + DUNE)
    m.clear_dunes(31.5, 31.5, 7)
    m.blob(RICH, 31.5, 31.5, 5, 4, 0.8, only=SAND + DUNE)
    m.start(12, 12)
    return m

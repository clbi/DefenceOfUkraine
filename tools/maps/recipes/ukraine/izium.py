"""Izium: the winding Siverskyi Donets with two bridges, and pine woods along the banks.

Ukraine holds the south-west and Russia the north-east.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, WATER, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 31)
    m.dunes(0.5, 7)
    m.ridge(WATER, [(-3, 12), (8, 15), (18, 21), (25, 25), (31.5, 31.5)], 5, 0.8)
    m.ridge(FOREST, [(0, 21), (6, 23)], 5, 0.8)
    m.ridge(FOREST, [(25, 60), (26, 49)], 3, 0.5)
    m.blob(FOREST, 59, 60, 6, 4, 1)
    m.blob(ROCK, 12, 50, 9.5, 10, 1)
    m.blob(ROCK, 42, 57, 7, 4.5, 1)                     # Expansion across the woods
    m.rect(TOWN, 21, 33, 4, 4, 0.4)
    m.clear_dunes(24, 41, 6)
    m.rect(CRYSTAL, 26, 41, 7, 6, 0.5, only=SAND + DUNE)
    m.rect(CRYSTAL, 37, 47, 6, 5, 0.5, only=SAND + DUNE)
    m.blob(RICH, 28, 35, 4, 3, 0.6, only=SAND + DUNE)   # On both banks
    m.bridge(13, 17.5, 5, 10)
    m.start(12, 50)
    return m

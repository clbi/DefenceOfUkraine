"""Kreminna: the Serebrianskyi forest, with three tracks through it that meet in one clearing.

Ukraine holds the south-west and Russia the north-east.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 163)
    m.rect(FOREST, 31.5, 31.5, 22, 66, 2.5)             # The forest
    m.blob(SAND, 31.5, 31.5, 9, 8, 1)                   # The clearing
    m.ridge(SAND, [(16, 24), (24, 26), (31.5, 31.5)], 5, 0.6)
    m.ridge(SAND, [(16, 9), (27, 7), (34, 12), (48, 10)], 5, 0.6)  # A track past the clearing
    m.ridge(SAND, [(32, 11), (30, 26)], 5, 0.6)
    m.dunes(0.35, 6)
    m.blob(FOREST, 3, 62, 6, 4, 1)
    m.blob(ROCK, 10, 45, 8.5, 10, 1)
    m.blob(ROCK, 8, 8, 6, 5, 1)                         # Expansion north of the base
    m.clear_dunes(12, 28, 5)
    m.rect(CRYSTAL, 12, 29, 7, 6, 0.5, only=SAND + DUNE)
    m.rect(CRYSTAL, 16, 15, 6, 6, 0.5, only=SAND + DUNE)
    m.clear_dunes(31.5, 31.5, 8)
    m.blob(RICH, 31.5, 31.5, 5, 4, 0.8)
    m.start(10, 45)
    return m

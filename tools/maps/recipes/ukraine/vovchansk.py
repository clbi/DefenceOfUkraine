"""Vovchansk: a ruined town on both banks of the narrow Vovcha, with six bridges.

Russia comes from the north and Ukraine holds the south.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, WATER, MapBuilder


def build():
    m = MapBuilder(128, "mirror4", 101)
    m.dunes(0.45)
    m.rect(WATER, 63.5, 63.5, 130, 7, 0.8)              # The river
    blocks = [                                          # South bank, with streets of at least three tiles
        (29, 73, 5, 5), (41, 74, 5, 6), (29, 83, 6, 5), (41, 84, 6, 5), (63.5, 84, 6, 6),
    ]
    for block in blocks:
        m.rect(TOWN, *block, 0.6)
    m.blob(FOREST, 6, 72, 8, 5)                         # Woods outside the town
    m.blob(FOREST, 2, 88, 7, 5)
    m.ridge(FOREST, [(63.5, 100), (63.5, 112)], 4, 0.6)
    m.blob(FOREST, 63.5, 126, 9, 4)
    m.blob(ROCK, 35, 108, 14, 13)
    m.blob(ROCK, 9, 116, 7, 7)                          # Expansion in the corner
    m.clear_dunes(52, 94, 7)
    m.rect(CRYSTAL, 52, 93, 9, 7, only=SAND + DUNE)
    m.rect(CRYSTAL, 13, 99, 9, 7, only=SAND + DUNE)
    m.clear_dunes(63.5, 71, 9)
    m.blob(RICH, 63.5, 71, 8, 5, 0.8, only=SAND + DUNE)  # Gardens on both banks
    m.bridge(18, 63.5, 5, 13)
    m.bridge(35, 63.5, 5, 13)
    m.bridge(50, 63.5, 5, 13)
    m.start(35, 108)
    return m

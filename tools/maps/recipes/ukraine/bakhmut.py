"""Bakhmut: a ruined town in the middle, with fields to the north and south of it.

Ukraine holds the west and Russia the east.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, MapBuilder


def build():
    m = MapBuilder(128, "mirror4-sides", 73)
    m.dunes(0.3, 8)
    blocks = [                                          # With streets of at least three tiles between them
        (43, 32, 6, 5), (53, 30, 7, 7), (63.5, 32, 6, 5),
        (45, 42, 9, 7), (55, 41, 5, 8), (63.5, 40, 6, 5),
        (43, 51, 5, 6), (52, 51, 7, 5), (63.5, 48, 8, 4),
        (47, 59, 6, 4),
    ]
    for block in blocks:
        m.rect(TOWN, *block, 0.6)
    m.ridge(FOREST, [(30, 4), (30, 16)], 3, 0.5)        # Treelines between the fields
    m.ridge(FOREST, [(42, 17), (58, 17)], 3, 0.5)
    m.ridge(FOREST, [(0, 63.5), (10, 63.5)], 4, 0.6)
    m.blob(FOREST, 63.5, 3, 9, 4)
    m.blob(ROCK, 17, 37, 13, 14)
    m.blob(ROCK, 11, 9, 9, 6)                           # Expansion in the corner
    m.clear_dunes(30, 57, 8)
    m.rect(CRYSTAL, 29, 57, 10, 8, only=SAND + DUNE)
    m.rect(CRYSTAL, 46, 9, 11, 7, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 13)
    m.blob(RICH, 63.5, 63.5, 8, 7, 1)
    m.start(17, 37)
    return m

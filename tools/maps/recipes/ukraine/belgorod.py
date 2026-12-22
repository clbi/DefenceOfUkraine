"""Farmland outside Belgorod: a lattice of treelines around rich fields, with a gap at every crossing.

Russia holds the north and Ukraine comes from the south.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, MapBuilder


def build():
    m = MapBuilder(128, "mirror4", 131)
    m.dunes(0.5, 8)
    for y in (74, 90):                                  # Treelines from west to east
        for left, right in ((0, 14), (24, 38), (48, 57)):
            m.ridge(FOREST, [(left, y), (right, y)], 3, 0.4)
    for x in (14, 49):                                  # And from south to north
        m.ridge(FOREST, [(x, 78), (x, 86)], 3, 0.4)
    m.ridge(FOREST, [(14, 63.5), (14, 70)], 3, 0.4)
    m.ridge(FOREST, [(63.5, 94), (63.5, 104)], 4, 0.4)
    m.rect(TOWN, 30, 63.5, 7, 6, 0.6)                   # Villages
    m.rect(TOWN, 39, 63.5, 4, 4, 0.5)
    m.rect(TOWN, 63.5, 82, 6, 5, 0.5)
    m.blob(ROCK, 32, 109, 15, 13)
    m.blob(ROCK, 63.5, 117, 7, 7)                       # Expansion that both allies can reach
    m.clear_dunes(50, 98, 7)
    m.rect(CRYSTAL, 52, 98, 9, 7, only=SAND + DUNE)
    m.rect(CRYSTAL, 8, 98, 9, 8, only=SAND + DUNE)
    m.rect(CRYSTAL, 30, 82, 13, 7, only=SAND + DUNE)
    m.rect(CRYSTAL, 7, 82, 9, 7, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 13)
    m.rect(RICH, 63.5, 63.5, 20, 13, 0.6)
    m.start(32, 109)
    return m

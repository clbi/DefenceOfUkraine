"""The border at Sudzha in the Kursk region: deep woods that vehicles can only pass on three roads.

Ukraine comes from the south and Russia holds the north.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, MapBuilder


def build():
    m = MapBuilder(128, "mirror4", 89)
    m.dunes(0.45)
    m.ridge(FOREST, [(20, 72), (34, 70), (46, 75)], 13, 2.5)  # The border woods
    m.ridge(FOREST, [(0, 73), (4, 73)], 11, 2)
    m.blob(FOREST, 63.5, 88, 6, 5)                      # Woods between the allies
    m.ridge(FOREST, [(63.5, 108), (63.5, 127)], 5, 1)
    m.blob(FOREST, 4, 125, 13, 7, 2)
    m.blob(FOREST, 7, 91, 5, 4)
    m.blob(ROCK, 35, 107, 15, 13)
    m.blob(ROCK, 8, 106, 6, 8)                          # Expansion on the edge
    m.rect(TOWN, 49, 63.5, 4, 6, 0.6)                   # Villages on the border road
    m.rect(TOWN, 25, 63.5, 5, 3, 0.4)
    m.clear_dunes(50, 90, 8)
    m.rect(CRYSTAL, 49, 89, 10, 8, only=SAND + DUNE)
    m.rect(CRYSTAL, 19, 88, 9, 7, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 13)
    m.blob(RICH, 63.5, 63.5, 9, 7, 1)
    m.start(35, 107)
    return m

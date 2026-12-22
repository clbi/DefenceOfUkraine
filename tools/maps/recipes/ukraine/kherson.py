"""The Dnipro at Kherson: two road bridges, and an island in midstream with bridges of its own.

Ukraine holds the north bank and Russia the south bank.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, WATER, MapBuilder


def build():
    m = MapBuilder(128, "mirror4", 61)
    m.dunes(0.5)
    m.rect(WATER, 63.5, 63.5, 130, 13, 1.2)             # The river
    m.blob(WATER, 63.5, 63.5, 36, 19, 1.2)              # It widens around the island
    m.blob(SAND, 63.5, 63.5, 27, 11, 1)
    m.ridge(FOREST, [(41, 63.5), (44, 63.5)], 6, 0.8)   # Willows on the tips of the island
    m.blob(FOREST, 4, 50, 8, 5)                         # Marsh woods along the bank
    m.blob(FOREST, 32, 48, 5, 3)
    m.ridge(FOREST, [(63.5, 0), (63.5, 13)], 4, 0.6)    # Treelines between the allies
    m.ridge(FOREST, [(63.5, 25), (63.5, 36)], 4, 0.6)
    m.ridge(FOREST, [(2, 36), (14, 36)], 3, 0.5)
    m.blob(ROCK, 37, 18, 15, 13)
    m.blob(ROCK, 8, 20, 6, 8)                           # Expansion on the edge
    m.rect(TOWN, 56, 36, 6, 6, 0.5)                     # Kherson and Oleshky, by the island bridges
    m.rect(TOWN, 46, 37, 7, 4, 0.5)
    m.rect(TOWN, 42, 44, 5, 4, 0.4)
    m.rect(TOWN, 13, 46, 5, 5, 0.4)
    m.clear_dunes(22, 38, 8)
    m.rect(CRYSTAL, 24, 38, 11, 7, only=SAND + DUNE)
    m.rect(CRYSTAL, 9, 5, 9, 6, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 14)
    m.blob(RICH, 63.5, 63.5, 10, 6, 1)
    m.bridge(20, 63.5, 5, 22)                           # Road bridge from bank to bank
    m.bridge(51, 49.5, 5, 13)                           # From the bank to the island
    m.start(37, 18)
    return m

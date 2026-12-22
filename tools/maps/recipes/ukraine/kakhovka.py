"""Kakhovka: the bed of the emptied reservoir, kilometres of mud with three dry roads across.

Ukraine holds the north shore and Russia the south shore.
"""

from mapkit import CRYSTAL, DUNE, FOREST, RICH, ROCK, SAND, TOWN, WATER, MapBuilder


def build():
    m = MapBuilder(128, "mirror4", 113)
    m.rect(DUNE, 63.5, 63.5, 130, 36, 2.5)              # The bed
    m.ridge(SAND, [(27, 36), (24, 50), (27, 63.5)], 7, 0.8)  # Dry roads
    m.ridge(SAND, [(63.5, 40), (63.5, 63.5)], 6, 0.8)
    m.blob(WATER, 9, 63.5, 8, 5)                        # What is left of the water
    m.blob(WATER, 42, 63.5, 6, 6)
    m.blob(WATER, 45, 50, 4, 3)
    m.blob(FOREST, 12, 49, 5, 4)                        # Willows that grew up on the bed
    m.blob(FOREST, 36, 52, 4, 4)
    m.blob(FOREST, 54, 50, 4, 3)
    m.rect(TOWN, 14, 34, 6, 5, 0.5)                     # Villages on the old shore
    m.rect(TOWN, 40, 38, 6, 5, 0.5)
    m.rect(TOWN, 51, 41, 6, 4, 0.5)
    m.rect(TOWN, 18, 40, 5, 4, 0.5)
    m.ridge(FOREST, [(63.5, 0), (63.5, 12)], 4, 0.6)
    m.ridge(FOREST, [(63.5, 24), (63.5, 33)], 4, 0.6)
    m.blob(ROCK, 37, 17, 14, 13)
    m.blob(ROCK, 8, 11, 6, 8)                           # Expansion on the edge
    m.rect(CRYSTAL, 24, 36, 9, 7, only=SAND + DUNE)
    m.rect(CRYSTAL, 9, 26, 9, 7, only=SAND + DUNE)
    m.blob(SAND, 63.5, 63.5, 14, 10)                    # A dry bank in the middle
    m.blob(RICH, 63.5, 63.5, 10, 7, 1)
    m.start(37, 17)
    return m

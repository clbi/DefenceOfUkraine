"""West against east across a ridge with three passes."""

from mapkit import CRYSTAL, DUNE, MOUNTAIN, RICH, ROCK, SAND, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 19)
    m.dunes(0.4, 7)
    m.ridge(MOUNTAIN, [(0, 16), (0, 48)], 3)
    m.ridge(MOUNTAIN, [(32, 11), (30, 22)], 5, 0.8)     # Upper half of the ridge
    m.ridge(MOUNTAIN, [(22, 29), (22, 34)], 3, 0.6)
    m.blob(ROCK, 11, 31.5, 9, 12.5, 1)
    m.blob(ROCK, 14, 7, 7, 4.5, 1)                      # Expansion north of the base
    m.clear_dunes(23, 20, 6)
    m.blob(CRYSTAL, 23, 20, 3.5, 3.5, 0.8, only=SAND + DUNE)
    m.blob(CRYSTAL, 10, 53, 4, 3, 0.8, only=SAND + DUNE)
    m.clear_dunes(31.5, 31.5, 8)
    m.blob(RICH, 31.5, 31.5, 4, 5, 0.8)
    m.start(11, 31)
    m.maws = [{"x": 32, "y": 32}]
    return m

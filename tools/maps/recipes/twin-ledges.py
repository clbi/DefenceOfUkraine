"""Two corner bases and an open field between them."""

from mapkit import CRYSTAL, DUNE, MOUNTAIN, RICH, ROCK, SAND, MapBuilder


def build():
    m = MapBuilder(64, "rotate2", 5)
    m.dunes(0.45, 7)
    m.ridge(MOUNTAIN, [(0, 0), (30, 0)], 3)
    m.ridge(MOUNTAIN, [(0, 0), (0, 30)], 3)
    m.ridge(MOUNTAIN, [(26, 8), (27, 15)], 4, 0.8)
    m.ridge(MOUNTAIN, [(8, 27), (15, 27)], 4, 0.8)
    m.blob(ROCK, 13, 13, 10.5, 10.5, 1)
    m.blob(ROCK, 52, 11, 6, 6, 1)                       # Expansion in the free corners
    m.clear_dunes(22, 23, 6)
    m.blob(CRYSTAL, 23, 23, 3.5, 3.5, 0.8, only=SAND + DUNE)
    m.blob(CRYSTAL, 41, 7, 3, 3, 0.8, only=SAND + DUNE)
    m.clear_dunes(31.5, 31.5, 8)
    m.blob(RICH, 31.5, 31.5, 4.5, 4.5, 0.8)
    m.start(13, 13)
    m.maws = [{"x": 32, "y": 32}]
    return m

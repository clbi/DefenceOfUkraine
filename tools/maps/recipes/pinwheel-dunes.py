"""Bases on the edges, with curved ridges and deep dunes between them."""

from mapkit import CRYSTAL, DUNE, MOUNTAIN, RICH, ROCK, SAND, MapBuilder


def build():
    m = MapBuilder(128, "rotate4", 43)
    m.dunes(0.2, 11)
    m.ridge(MOUNTAIN, [(40, 0), (88, 0)], 5)
    m.ridge(MOUNTAIN, [(84, 10), (86, 24), (80, 36), (72, 42)], 6)  # Curved arm
    m.ridge(MOUNTAIN, [(42, 12), (42, 22)], 5)
    m.ridge(MOUNTAIN, [(57, 38), (63, 40)], 5)
    m.blob(ROCK, 63.5, 19, 16, 14)
    m.blob(ROCK, 17, 17, 9, 9)                          # Expansion in each corner
    m.clear_dunes(47, 34, 9)
    m.blob(CRYSTAL, 47, 35, 5, 5, only=SAND + DUNE)
    m.blob(CRYSTAL, 30, 10, 4, 5, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 13)
    m.blob(RICH, 63.5, 63.5, 8.5, 8.5)
    m.start(63, 19)
    m.maws = [{"x": 36, "y": 36}, {"x": 91, "y": 91}]
    return m

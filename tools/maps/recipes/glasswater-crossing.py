"""Neighbours share a side, which suits two against two."""

from mapkit import CRYSTAL, DUNE, MOUNTAIN, RICH, ROCK, SAND, MapBuilder


def build():
    m = MapBuilder(128, "mirror4", 27)
    m.dunes(0.4)
    m.ridge(MOUNTAIN, [(0, 0), (50, 0)], 5)
    m.ridge(MOUNTAIN, [(0, 0), (0, 36)], 5)
    m.ridge(MOUNTAIN, [(42, 10), (45, 24)], 5)
    m.ridge(MOUNTAIN, [(10, 44), (30, 46), (38, 43)], 6)  # Between north and south
    m.ridge(MOUNTAIN, [(63.5, 24), (63.5, 40)], 5)      # Between the neighbours
    m.blob(ROCK, 21, 20, 16, 14)
    m.blob(ROCK, 14, 63.5, 7, 8)                        # Expansion on the west and east edge
    m.clear_dunes(36, 34, 9)
    m.blob(CRYSTAL, 37, 33, 5, 5, only=SAND + DUNE)
    m.blob(CRYSTAL, 63.5, 11, 6, 5, only=SAND + DUNE)
    m.blob(CRYSTAL, 28, 58, 4, 4, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 13)
    m.blob(RICH, 63.5, 63.5, 11, 7)
    m.start(21, 20)
    m.maws = [{"x": 63, "y": 48}, {"x": 64, "y": 79}]
    return m

"""Corner bases around a walled basin with a pass on every side."""

from mapkit import CRYSTAL, DUNE, MOUNTAIN, RICH, ROCK, SAND, MapBuilder


def build():
    m = MapBuilder(128, "rotate4", 11)
    m.dunes(0.42)
    m.ridge(MOUNTAIN, [(0, 0), (44, 0)], 5)
    m.ridge(MOUNTAIN, [(0, 0), (0, 44)], 5)
    m.ridge(MOUNTAIN, [(40, 14), (40, 24)], 5)          # East of the base
    m.ridge(MOUNTAIN, [(14, 40), (24, 40)], 5)          # South of the base
    m.ridge(MOUNTAIN, [(38, 50), (43, 43), (50, 38)], 6)  # Basin rim
    m.blob(ROCK, 20, 20, 15, 15)
    m.blob(ROCK, 63.5, 19, 9, 6)                        # Expansion on each edge
    m.clear_dunes(36, 34, 9)
    m.blob(CRYSTAL, 34, 34, 5, 5, only=SAND + DUNE)
    m.blob(CRYSTAL, 76, 8, 5, 4, only=SAND + DUNE)
    m.clear_dunes(63.5, 63.5, 12)
    m.blob(RICH, 63.5, 63.5, 8, 8)
    m.start(20, 20)
    m.maws = [{"x": 63, "y": 38}, {"x": 64, "y": 89}]
    return m

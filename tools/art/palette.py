"""Shared colors. Change a value here and regenerate to restyle everything."""

# Materials
METAL_LIGHT = (186, 183, 172)
OUTLINE = (28, 24, 24)
HAZARD = (240, 188, 40)
CRYSTAL = (176, 92, 240)
CRYSTAL_LIGHT = (232, 188, 255)
CRYSTAL_DARK = (98, 42, 158)

# Team layer shades. They are multiplied by the player color in the game.
TEAM = (232, 232, 232)
TEAM_DARK = (172, 172, 172)

# Terrain
SAND = (146, 114, 80)
ROCK = (91, 78, 70)
DUNE = (150, 117, 80)
MOUNTAIN = (48, 41, 38)
CONCRETE = (87, 79, 71)

# Player slots: id, color, symbol. `python3 check_colors.py` verifies the colors.
PLAYERS = [
    ("blue", (30, 84, 214), "triangle"),
    ("red", (198, 12, 8), "square"),
    ("white", (246, 246, 250), "ring"),
    ("lime", (110, 240, 20), "cross"),
]

"""Shared colors. Change a value here and regenerate to restyle everything."""

# Materials
METAL = (150, 148, 140)
METAL_LIGHT = (186, 183, 172)
METAL_DARK = (98, 97, 94)
STEEL = (92, 104, 116)
STEEL_DARK = (58, 67, 78)
PLASTER = (201, 186, 158)
RUBBER = (44, 42, 42)
TREAD = (70, 66, 62)
OUTLINE = (28, 24, 24)
GLASS = (112, 206, 224)
HAZARD = (240, 188, 40)
LAMP = (255, 236, 150)
CRYSTAL = (176, 92, 240)
CRYSTAL_LIGHT = (232, 188, 255)
CRYSTAL_DARK = (98, 42, 158)
SKIN = (214, 168, 128)

# Team layer shades. They are multiplied by the player color in the game.
TEAM = (232, 232, 232)
TEAM_LIGHT = (255, 255, 255)
TEAM_DARK = (172, 172, 172)

# Terrain
SAND = (216, 172, 108)
ROCK = (146, 116, 96)
DUNE = (229, 186, 118)
MOUNTAIN = (104, 82, 72)
CONCRETE = (140, 140, 138)

# Player slots: id, color, symbol. `python3 check_colors.py` verifies the colors.
PLAYERS = [
    ("blue", (30, 84, 214), "triangle"),
    ("red", (198, 12, 8), "square"),
    ("white", (246, 246, 250), "ring"),
    ("lime", (110, 240, 20), "cross"),
]

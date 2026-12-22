# 3D art

Every unit, building, crystal and the Maw is a small 3D model written in Python. Blender renders the models from the game's tilted view into the sprite sheets in `game/assets/art`. The models are our own work.

## Setup

Blender is used as a Python module, so no separate installation is needed. It wants the Python version that the `bpy` package was built for (3.13 for `bpy` 5).

```
python3.13 -m venv .venv
.venv/bin/pip install bpy numpy pillow
```

## Commands

| Command | What it does |
|---|---|
| `python build.py battle_tank palace` | Renders those sheets and their build-menu pictures. Under a minute for a building, a few minutes for a unit. |
| `python build.py` | Renders everything. Half an hour or more on four cores. |
| `python menu.py` | Renders the menu background. About five minutes. |
| `python title.py FONT.ttf` | Renders the name of the game. The font is Saira Stencil One, free under the SIL Open Font License. |
| `python emblems.py` | Renders the faction emblems and the badges of the players. Under a minute. |
| `python frames.py` | Draws the buttons and panels of the menus. |

Afterwards, run `godot --headless --path game --import`.

## Files

- `models.py`: the models, one function each. The tables near the end list what is rendered.
- `kit.py`: materials, shapes, lights and camera. `SOFTNESS` rounds every edge, `PAINT` is the strength of the player color, and `std` holds the shared materials with their wear, rust and dust.
- `terrain.py`: the ground pictures. They repeat after 16 tiles. The shader `game/assets/art/terrain/ground.gdshader` blends them and draws the cliffs.
- `build.py`: sheet sizes, directions and the manifest.
- `menu.py`: the scene behind the menus.
- `hero.py`: infantry with human proportions, for the menu background and for the units.

## Adding a model

Write a function that builds the model at the origin, facing east (+x), with z up. One unit is one map tile. Add it to `VEHICLES`, `INFANTRY` or `BUILDINGS` in `models.py`, then run `build.py` with its name. Use the material `team` for parts that take the player color.

Icons, cursors and small effects are flat drawings and come from `tools/art`.

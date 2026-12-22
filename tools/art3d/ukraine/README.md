# Art for Defence of Ukraine

Models of real vehicles, soldiers, buildings and landscape for the second game. They use the camera, the lights and the sheet tools of the folder above, and the same Python setup (see `../README.md`).

| Command | What it does |
|---|---|
| `python ukraine/build.py t90m bmp2` | Renders those sheets and their build-menu pictures into `game/assets/art/ukraine` and updates its manifest. About a minute for a vehicle on four cores. |
| `python ukraine/build.py` | Renders everything. |
| `python ukraine/build.py --manifest` | Only cuts the sheets again from frames that are already rendered. |
| `python ukraine/menu.py` | Renders the menu background and the picture for the choice of game. |

Afterwards, run `godot --headless --path game --import`. New ground and scenery pictures need `mipmaps/generate=true` in their `.import` file.

## Files

- `parts.py`: materials with camouflage, and shapes in metres such as tracks, truck cabs, guns and hatches.
- `armor.py`, `wheeled.py`, `air.py`: vehicles and aircraft, built from the measures of the real ones.
- `soldiers.py`: infantry on the body from `../hero.py`.
- `nature.py`: crops, trees, ruined houses and bridges.
- `ground.py`: the ground pictures. `game/assets/art/ukraine/terrain/ground.gdshader` blends them and draws the rivers.
- `models.py`: the list of what is rendered, with the ids from `game/data`.

Vehicles are drawn at 6.4 metres per tile, a little smaller or larger where that reads better. Soldiers and drones are larger than life so that they can be seen. Parts with the material `team` take the player color.

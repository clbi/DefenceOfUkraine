# Sandbreaker art

Original placeholder art. `art_manifest.json` lists every file with its frame size, frame count, speed and pivots. File names match the ids in `game/data/balance/`.

## Replacing art

- **One picture:** overwrite the PNG. Keep the same frame size, or change `frameSize` in the manifest.
- **Everything in one style:** edit `tools/art/palette.py` or the drawing code, then run `python3 tools/art/generate.py` (needs Pillow and NumPy). This overwrites every PNG in this folder, including hand-made ones.
- **Player colors:** edit `PLAYERS` in `tools/art/palette.py` and run `python3 tools/art/check_colors.py`. It fails if two players, or a player and the ground, look too alike with any common type of color blindness.

## Drawing rules

- **Scale:** one pixel is one world pixel, and a tile is 32x32. Use nearest-neighbor filtering.
- **Player color:** draw `NAME.png`, then `NAME_team.png` on top with `modulate` set to the player color.
- **Direction:** units, turrets and projectiles face east, which is rotation 0 in Godot. Rotate the sprite.
- **Turrets:** draw body, body team layer, turret, turret team layer. `pivot` is the turret's position from the center of the body, before rotation. A turret sprite rotates around its own center.
- **Shadows:** buildings have theirs. For units, draw the same sprite in black at about 30 % opacity, offset by (2, 2), or by about (14, 18) for the flying Skylift.
- **Sheets:** frames run left to right.
- **The Maw:** play `ripple` while it moves (rotate it), `warning` before the strike, then `bite`. Remove the unit at `swallowFrame`.

## Tile layouts

| Layout | Atlas coordinates for map position (x, y) |
|---|---|
| `position_4x4` | `(x % 4, y % 4)` |
| `variants_4x1` | `(any of 0-3, 0)` |
| `dual_grid` | `(mask % 4 * 4 + x % 4, mask / 4 * 4 + y % 4)` |
| `neighbors_4x4` | `(mask % 4, mask / 4)`, where mask = north 1 + east 2 + south 4 + west 8 |

`dual_grid` layers sit half a tile up and to the left, at (-16, -16), and need one extra row and column. For the tile at (x, y), mask = cell (x-1, y-1) 1 + cell (x, y-1) 2 + cell (x-1, y) 4 + cell (x, y) 8, counting the cells that have that terrain. Mask 0 is empty. Cells outside the map should copy the nearest cell inside it.

Layer order from the bottom: sand, dunes, crystal, rock, mountain, foundation slab, ground marks, buildings and units, effects, fog, shroud. Treat mountain cells as rock too if the mountain should rise out of rock.

## Made in the engine

Fire, smoke, sparks, debris, dust, muzzle light, tracers and the glow of crystals are particles, built in `Pyrotechnics.cs` and `LightLayer.cs`. The fog of war and the drifting sand are shaders in `FogView.cs` and `GroundShade.cs`. The pictures for those effects in this folder are only used where the code asks for them by name.

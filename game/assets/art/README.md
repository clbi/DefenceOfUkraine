# Sandbreaker art

Original art. `art_manifest.json` lists every file with its frame size, frame count, speed and pivots. File names match the ids in `game/data/balance/`.

## Replacing art

- **One picture:** overwrite the PNG. Keep the same frame size, or change `frameSize` and `anchor` in the manifest.
- **Units, buildings, crystals, ground, the Maw and build-menu pictures:** edit the 3D models in `tools/art3d` and render them again. See `tools/art3d/README.md`.
- **Icons, cursors, emblems, markers and small effects:** edit the drawing code in `tools/art`, then run `python3 tools/art/generate.py` (needs Pillow and NumPy). It leaves the 3D pictures alone.
- **Player colors:** edit `PLAYERS` in `tools/art/palette.py` and run `python3 tools/art/check_colors.py`. It fails if two players, or a player and the ground, look too alike with any common type of color blindness.

Both tools overwrite hand-made files with the same names.

## Drawing rules

- **Scale:** a tile is 32x32 world pixels. The 3D pictures have 64 picture pixels per tile (`scale` 0.5).
- **View:** the ground is seen square from above, and a height of one tile reaches 24 world pixels up. The sun is in the west-northwest, so shadows fall to the right.
- **Player color:** draw `NAME.png`, then `NAME_team.png` on top with `modulate` set to the player color.
- **Direction:** art without drawn directions faces east, which is rotation 0 in Godot, and is rotated.
- **Sheets:** frames run left to right, then down.
- **The Maw:** play `ripple` while it moves, `warning` before the strike, then `bite`. Remove the unit at `swallowFrame`.

## Sprites with drawn directions and height

Units, turrets, buildings and effects can use these optional manifest keys. An entry without them works as described above.

| Key | Meaning |
|---|---|
| `directions` | Number of drawn directions. Columns are directions, starting in the east and going clockwise. Rows are frames. `frameSize` is one cell. |
| `scale` | World pixels per picture pixel. 0.5 means the art has double density. |
| `anchor` | The pixel in the cell that stands on the ground at the center of the unit or footprint. The middle of the cell if missing. |
| `shadow` | Sheet with the same cells, black with alpha. All shadows are drawn before everything that stands on the ground. Replaces the shadow the game makes. |
| `glow` | Sheet with the same cells that adds light, for lamps and engines. |
| `pivots` | On a turret or spinner: its place from the anchor of the body in world pixels, one pair for each direction of the body. |
| `radius` | Half the length of a unit in world pixels, for selection. Guessed from the cell if missing. |

`"filter": "linear"` at the top of the manifest scales everything smoothly, for art with double density. Without it pixels stay sharp.

The game sorts by depth: units by their place on the ground and buildings by the bottom edge of the footprint, so a tall building covers what is behind it. The repair pad is always under the units. Empty space around a picture costs no video memory, but all pictures together must fit in 4096x8192 pixels.

## Ground

| Layout | What it is |
|---|---|
| `ground` | A 1024x1024 picture that repeats after 16 tiles. `ground.gdshader` blends them by the kind of each tile and draws the cliffs. `cliff` is the side of rocks, and `wobble` is noise that bends the borders. |
| `crystal_6x3` | Six variants across, and three rows from nearly mined out to full. The middle of the tile is 16 picture pixels below the middle of the cell. |
| `variants_4x1` | Any of four tiles. |
| `neighbors_4x4` | `(mask % 4, mask / 4)`, where mask = north 1 + east 2 + south 4 + west 8. Used by walls and trenches. `trench_front` is the near bank alone, drawn over the soldiers. |

The `.import` files of the ground pictures turn on mipmaps, which keeps them calm when zoomed out.

Defence of Ukraine has its own ground pictures and shader in `ukraine/terrain`, and these on top:

| Layout | What it is |
|---|---|
| `scenery` | One row of variants that stand on a tile: `trees` on forest, `houses` on towns, and `blocks` on two by two town tiles. |
| `bridge` | Four tiles of a road that is five tiles wide. The game cuts it into tiles and repeats it along the bridge. |

## Made in the engine

Fire, smoke, sparks, debris, dust, muzzle light, tracers and the glow of crystals are particles, built in `Pyrotechnics.cs` and `LightLayer.cs`. The fog of war and the drifting sand are shaders in `FogView.cs` and `GroundShade.cs`. The pictures for those effects in this folder are only used where the code asks for them by name.

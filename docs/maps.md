# Multiplayer maps

A map is one JSON file in `game/data/maps`. The game lists every file in that folder, so adding a map means adding a file and its two texts. No code changes.

There are two ways to make one:

- **Recipe (recommended):** a short Python file in `tools/maps/recipes` that paints shapes. `mapkit.py` repeats each shape for every player, so the starts are equal from the beginning. Edit the recipe and build again; edits made directly in the JSON are lost on the next build.
- **By hand:** write the JSON yourself and leave out the recipe.

Both kinds go through the same fairness check. The recipe file name is the map id. To make a new map, ask Claude for one (the `create-map` skill) or copy a recipe:

```
python3 tools/maps/mapkit.py build salt-harbor
python3 tools/maps/mapkit.py preview salt-harbor preview.png
dotnet test tests/Sandbreaker.Simulation.Tests --filter MapFairness
```

## File format

| Key | Content |
|---|---|
| `formatVersion` | `1` |
| `id` | Same as the file name, in kebab-case |
| `nameKey`, `descriptionKey` | `map.<id>.name` and `map.<id>.description`, with texts in `game/locale/en.json` |
| `width`, `height` | Size in tiles. 128x128 for four players, 64x64 for two |
| `maxPlayers` | Number of start positions |
| `startPositions` | Centre tile of each player's 3x3 Fabrication Hub, in slot order |
| `mawSpawns` | Where each Maw starts. Two on four-player maps |
| `terrain` | One string per row from the top, one symbol per tile |

Coordinates start at 0 in the top left corner.

| Symbol | Terrain |
|---|---|
| `.` | Sand |
| `#` | Rock, the only ground to build on |
| `~` | Dunes, slow to cross |
| `^` | Mountain, infantry only |
| `c` | Solite crystal |
| `C` | Rich Solite crystal |
| `w` | Water, closed to all ground units |
| `=` | Bridge, as fast as rock but not for building |
| `f` | Forest, infantry only |
| `t` | Town ruins, infantry only |

The amount of Solite in a tile is balance data, not map data.

## Fairness rules

`MapFairness.cs` in the test project checks these for every map, and that its texts exist:

- Every base has equally much connected rock, on a plateau of its own.
- The first crystal field is equally far from every start, and equally large. Distance is vehicle travel, with dunes at double cost.
- Every base has at least two ways in: closing any one 9x9 square still leaves a route, three tiles wide, to another base.
- A rich field lies in the middle, equally far from every start and farther than the first field. It is at least as large as a first field and has no rock within 6 tiles.

The values must be exactly equal, which in practice means using a symmetry.

## Recipes

A recipe has one function, `build()`, that returns a `MapBuilder(size, symmetry, seed)`. The existing recipes show the usual order: dunes, mountains, rock, crystal, rich field, start, Maw spawns. Later shapes paint over earlier ones.

| Symmetry | Players | Suits |
|---|---|---|
| `rotate4` | 4 | Free for all. Every player has the same neighbours to the left and right |
| `mirror4` | 4 | Two against two. Neighbours face each other across a mirror line |
| `rotate2` | 2 | Opposite sides or corners |

Describe one player's part only; the symmetry adds the rest. The exception is `maws`, which lists every spawn. With `rotate4`, put the two Maws opposite each other and equally far from all bases: on the middle of two edges when the bases are in the corners, or on a diagonal when the bases are on the edges.

The seed changes the ragged edges and where the dunes fall.

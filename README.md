# Sandbreaker

A real-time strategy game for Windows. Up to four players build bases, harvest Solite and fight over
a desert planet where the Maw hunts under the sand.

## What to install

To **play**: nothing. Run `Sandbreaker.exe`.

To **develop**:

1. [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
2. [Godot 4.8, .NET edition](https://godotengine.org/download/windows/)
3. For exports: in Godot, Editor > Manage Export Templates > Download and Install

## Run, test and export

```sh
dotnet test Sandbreaker.sln                 # all unit tests
dotnet build game/Sandbreaker.csproj        # build the game scripts
dotnet run -c Release --project tools/Sandbreaker.Headless -- --matches 3   # computer opponents without graphics
godot --path game                           # start the game
godot --path game -- --skirmish             # straight into a match; also --map ID --ais 0-3 --faction ID --watch
godot --path game --editor                  # open the editor

mkdir -p build/windows                      # Windows build, a single .exe
godot --headless --path game --export-release Windows ../build/windows/Sandbreaker.exe
```

## Layout

| Folder | Contents |
|---|---|
| `src/Sandbreaker.Simulation` | All game rules, pure C#, no Godot. Integers only. |
| `src/Sandbreaker.Net` | Sessions (local, network, replay), lockstep, `ITransport`. Pure C#. |
| `game/` | Godot project: graphics, sound, input, menus, ENet transport. |
| `game/data/balance` | Costs, health, damage and build times. See its README. |
| `game/data/maps` | One JSON file per map. New files show up in the game by themselves. See `docs/maps.md`. |
| `game/data/campaign` | Missions. |
| `game/locale/en.json` | Every text the player sees. |
| `tests/` | xUnit tests. |
| `tools/Sandbreaker.Headless` | Plays computer opponents without graphics. Add `--verify` to compare two runs. |

## Rules for the simulation

- Every match is a deterministic lockstep: only commands travel between computers.
- No `float`, `double`, clock, threads or `System.Random` in `Sandbreaker.Simulation`.
- Never iterate a `Dictionary` or `HashSet`. Lists are kept in id order.
- A new state field must be added to the `Sync` method of its class. That one method saves, loads
  and hashes it.
- Anything derived from state must be a pure function of it, so that a loaded match behaves
  exactly like the original.
- The game changes a match only through `GameCommand`. The AI uses the same commands.

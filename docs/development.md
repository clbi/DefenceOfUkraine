# Developing Defence of Ukraine and Sandbreaker

How to build, run and change the game. For what the game is, see the [README](../README.md).

## What to install

1. [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
2. [Godot 4.8, .NET edition](https://godotengine.org/download/windows/)
3. [Go 1.27](https://go.dev/dl/), only for the relay server and its tests
4. For exports: in Godot, Editor > Manage Export Templates > Download and Install

## Run, test and export

```sh
dotnet test Sandbreaker.sln                 # all unit tests
dotnet build game/Sandbreaker.csproj        # build the game scripts
dotnet run -c Release --project tools/Sandbreaker.Headless -- --matches 3   # computer opponents without graphics
godot --path game                           # start the game
godot --path game -- --skirmish             # straight into a match; also --map ID --ais 0-3 --faction ID --watch
godot --path game --editor                  # open the editor

mkdir -p build/windows                      # Windows build, a single .exe
godot --headless --path game --export-release Windows ../build/windows/DefenceOfUkraine.exe
```

## Layout

| Folder | Contents |
|---|---|
| `src/Sandbreaker.Simulation` | All game rules, pure C#, no Godot. Integers only. |
| `src/Sandbreaker.Net` | Sessions (local, network, replay), lockstep, `ITransport`. Pure C#. |
| `game/` | Godot project: graphics, sound, input, menus, ENet transport. |
| `game/data/balance` | Costs, health, damage and build times. See its README. |
| `game/data/maps` | One JSON file per map. New files show up in the game by themselves. See [maps.md](maps.md). |
| `game/data/campaign` | Missions. |
| `game/locale/en.json` | Every text the player sees. |
| `server/` | The relay for room codes, in Go. See its [README](../server/README.md). |
| `tests/` | xUnit tests. |
| `tools/Sandbreaker.Headless` | Plays computer opponents without graphics. Add `--verify` to compare two runs. |

## Two games in one program

Defence of Ukraine is the main game, and Sandbreaker is a side game. They share all code, and `GameEdition.cs` lists them. Sandbreaker was made first, so its files lie at the top of each folder, and the solution, the projects and the folder for settings and saves carry its name. Defence of Ukraine keeps its own files in a folder named `ukraine`:

| Folder | Contents |
|---|---|
| `game/data/ukraine/balance`, `game/data/ukraine/maps`, `game/data/ukraine/campaign` | Same formats as for Sandbreaker. |
| `game/locale/ukraine/en.json` | Only the texts that differ from `game/locale/en.json`. |
| `game/assets/art/ukraine` | A complete `art_manifest.json`, whose paths start in `game/assets/art`. Pictures in `ui/` and `terrain/` replace the shared ones with the same name. |

The player chooses between them on the first screen, `GameSelectScreen.cs`. Its pictures are `game/assets/art/ui/games/<game id>.png`, 4:3. `--game sandbreaker` or `--game ukraine` skips the choice.

Balance data decides the differences in the rules:

- `standsFor` on a unit, building or weapon is the Sandbreaker id whose part it plays. The computer opponent and the sounds go by it, and so do the pictures until the item has its own.
- `factions` on a unit or building limits it to those factions.
- `teams.byFaction` in `rules.json` makes each faction a side. The first half of a map's start positions belongs to the first faction. `teams.maxSize` limits a side.
- `sandBeast` in `rules.json` is `null` in a game without the Maw.
- `trenches` in `rules.json` lets engineers dig trenches that shelter infantry. `fullDamageFrom` lists the kinds of weapons they do not help against. `null` in a game without trenches.
- `reinforcements` on a faction sends every player of it free units at intervals. `null` sends none.

The skirmish command above plays Defence of Ukraine unless you add `--game sandbreaker`. The headless command plays Sandbreaker unless you add `--game ukraine`.

`application/config/name` in `project.godot` has to stay "Sandbreaker". Godot names the folder for settings, replays and campaign progress after it, so players would lose theirs if it changed. The window title follows the chosen game instead.

## How network play works

- The host gives every command a step and sends each step to everyone (`HostSession`). All computers
  run the same steps, so a match is only commands plus one checksum per second.
- Clients keep a few steps waiting, more on an uneven connection (`ClientSession`).
- A lost player has 60 seconds to return. The game reconnects by itself, or with the ticket from
  `ClientLobby` after a crash. Then a computer opponent takes over.
- If two computers disagree, the match stops and each saves a log in `logs/`. Compare two logs with
  any diff tool: the first differing line under "State after the step" is the field that went wrong.
- Ports: UDP 47624 for the match and 47625 for finding games on the local network. The host has to
  let both through the firewall.
- Over the internet, the host gets a room code from the relay server and everyone connects outwards to
  it (`RelayHost`, `RelayGuest`). `CombinedHost` lets players from both ways into the same lobby.
  Joining by address also works over the internet if the host forwards 47624.

## Releases and updates

- `windows-build.yml` publishes a release every night, if `game/` or `src/` has changed since the last
  one. To publish at once, run it by hand on main: Actions > Windows build > Run workflow.
- Before that, and after every merge, it runs all tests and tries the game and the update to it on Windows.
- Friends can only play together with the same version, so avoid publishing in the evening.
- The version is `0.1.<number of the build>`. Change the first two numbers in `project.godot`, where the
  last one stays 0. A game with a version that ends with 0 was not made for a release and never updates.
- A release has two files. `latest.json` has the version, and the name, size and SHA-256 of the zip.
  The zip has the program and nothing else, because the updater replaces a single file.
- `Updater` does the work and `GameUpdates` decides when. The program reads its own file all the time it
  is running, so the file is replaced on exit, and only when no other window of the game is open.
- What protects the players is HTTPS to GitHub and who may publish in this repository. The checksum finds
  damaged downloads. It does not help against someone who can publish here, and the program is not signed.
- To try an update without a release, put the two files where GitHub would have them, in
  `latest/download/latest.json` and `download/v<version>/`, start any web server there and run the game
  with `-- --update-from http://localhost:8000/`. The Windows build does the same.
- To take back a bad release, publish a newer one. Players never go back to a lower version.

## Rules for the simulation

- Every match is a deterministic lockstep: only commands travel between computers.
- No `float`, `double`, clock, threads or `System.Random` in `Sandbreaker.Simulation`.
- Never iterate a `Dictionary` or `HashSet`. Lists are kept in id order.
- A new state field must be added to the `Sync` method of its class. That one method saves, loads
  and hashes it.
- Anything derived from state must be a pure function of it, so that a loaded match behaves
  exactly like the original.
- The game changes a match only through `GameCommand`. The AI uses the same commands.

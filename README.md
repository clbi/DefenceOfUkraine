<div align="center">

![Sandbreaker title screen: a caped soldier watches tanks roll towards a base at sunset while the Maw rises behind the dunes](docs/images/title.jpg)

# Sandbreaker

**Three factions. One planet. And something under the sand that eats tanks.**

A classic base-building real-time strategy game for Windows, for one to four players.

[Get the game](#get-the-game) · [Factions](#choose-your-side) · [Ways to play](#ways-to-play) · [Defence of Ukraine](#a-second-game-in-the-box) · [Build it yourself](docs/development.md)

</div>

---

Ossara has one thing worth taking: **Solite**, the crystal that pays for everything. It grows only in open sand. So does your problem.

Build a base on the rock, send your harvesters out into the dunes, and turn what comes back into an army. Your rivals want the same field, and the **Maw** can feel every engine that crosses the sand.

![Red and white tanks and infantry attack a blue base while its turrets burn](docs/images/battle.jpg)

## Why you will want one more match

<table>
<tr>
<td width="50%"><img src="docs/images/base.jpg" alt="A blue base of power plants, refineries and factories on a rock plateau, with red tanks at the edge"></td>
<td width="50%"><img src="docs/images/harvest.jpg" alt="Harvesters working a field of turquoise crystals between two cliffs"></td>
</tr>
<tr>
<td><b>Build a base that lasts.</b> 16 buildings, from the first power plant to the palace. Lay foundations, keep the lights on, and guard the edge of the plateau.</td>
<td><b>Fight for the rich fields.</b> The safe Solite is close to home. The richest field lies in the middle of the map, where everyone else is heading too.</td>
</tr>
<tr>
<td><img src="docs/images/maw.jpg" alt="The sand collapses into a crater next to a harvester and a crystal field"></td>
<td><img src="docs/images/campaign.jpg" alt="The campaign map of Ossara, with regions held by three factions"></td>
</tr>
<tr>
<td><b>Watch the sand.</b> When it starts to sink, you have three seconds to move. The Maw takes harvesters and tanks alike, and it does not care whose they are.</td>
<td><b>Conquer a planet.</b> 27 campaign missions, nine for each faction. You choose which region to attack next, and the ones you leave for later dig in.</td>
</tr>
</table>

## Choose your side

| | Style | Special unit | Palace power |
|---|---|---|---|
| **Halcyon Order** | Noble and balanced | **Resonance Tank**: a sound wave that goes through everything in its line of fire | Calls in the **Oathguard**, elite infantry |
| **Sirocco Consortium** | Fast, cheap and sneaky | **Turncoat Gas Truck**: its gas makes enemies change sides for a while | Sends a **Shade**, an invisible saboteur |
| **Korrath Dominion** | Slow, costly and very hard to stop | **Colossus Tank**: the heaviest tank on the planet | Launches the **Hammerfall** missile |

## Ways to play

![The skirmish screen with four players, their emblems and factions, and a map preview](docs/images/skirmish.jpg)

- **Campaign.** Three stories about who really owns Ossara, each with its own advisor.
- **Skirmish.** Up to three computer opponents on easy, normal or hard. Free for all or in teams, on five maps.
- **Multiplayer.** Up to four players on the local network, or over the internet if the host forwards a port. If someone loses the connection, the match waits up to 60 seconds for them, and then a computer opponent takes over.
- **Replays.** Watch any skirmish or multiplayer match again, at up to 16 times the speed.

## A second game in the box

![Defence of Ukraine title screen: Ukrainian soldiers and a tank between fields of sunflowers and wheat](docs/images/ukraine.jpg)

**Defence of Ukraine** puts the same kind of battle in the present day, with real weapon systems under their real names: Javelin teams, FPV drones, the Bayraktar TB2 and the 2S22 Bohdana against the T-90M, the Lancet and the TOS-1A. Play Ukraine or Russia, up to two players on each side, on five maps from Kherson to Sudzha. Now and then the EU and NATO send Ukraine reinforcements, such as Leopard 2A6 tanks and HIMARS.

You choose between the two games when you start the program.

> [!NOTE]
> Defence of Ukraine is still being made. It is playable, but its units and buildings borrow their pictures from Sandbreaker until their own are finished.

## Get the game

There is no published release yet. Until there is, every change to the game is built automatically:

1. Sign in to GitHub and open the latest successful [Windows build](https://github.com/clbi/Sandbreaker/actions/workflows/windows-build.yml?query=branch%3Amain+is%3Asuccess).
2. Download **Sandbreaker-windows** under *Artifacts* and unzip it.
3. Run `Sandbreaker.exe`. There is nothing to install.

The game is at version 0.1.0 and under active development, so expect rough edges. Found one? [Tell us about it](https://github.com/clbi/Sandbreaker/issues).

## Build it yourself

Sandbreaker is written in C# with [Godot](https://godotengine.org). To run it from source or change it, start here:

- [Development guide](docs/development.md): tools, commands, project layout and how network play works
- [Making maps](docs/maps.md): a map is a single file, and the game finds it by itself
- [Campaign design](docs/campaign/README.md): the story and all 27 missions (spoilers)

<div align="center">

![Two games side by side: a caped soldier facing the Maw at sunset in Sandbreaker, and Ukrainian soldiers with a tank by a wheat field in Defence of Ukraine](docs/images/two-games.jpg)

# Sandbreaker + Defence of Ukraine

**Two strategy games in one. Pick your war when you start.**

Classic base building and real-time battles for Windows, for one to four players.

[Get the game](#get-the-game) · [Sandbreaker](#sandbreaker) · [Defence of Ukraine](#defence-of-ukraine) · [Ways to play](#ways-to-play) · [Build it yourself](docs/development.md)

</div>

<table>
<tr>
<td width="50%"><a href="#sandbreaker"><img src="docs/images/battle.jpg" alt="Sandbreaker: red and white tanks and infantry attack a blue desert base while its turrets burn"></a></td>
<td width="50%"><a href="#defence-of-ukraine"><img src="docs/images/ukraine-battle.jpg" alt="Defence of Ukraine: armored vehicles and infantry clash at the edge of a wheat field"></a></td>
</tr>
<tr>
<td><b><a href="#sandbreaker">Sandbreaker</a>.</b> Three factions fight over a desert planet, and something under the sand eats tanks. With a campaign of 27 missions.</td>
<td><b><a href="#defence-of-ukraine">Defence of Ukraine</a>.</b> Ukraine against Russia in the present day, with real weapon systems and reinforcements from the EU and NATO.</td>
</tr>
</table>

---

## Sandbreaker

**Three factions. One planet. And something under the sand that eats tanks.**

Ossara has one thing worth taking: **Solite**, the crystal that pays for everything. It grows only in open sand. So does your problem.

Build a base on the rock, send your harvesters out into the dunes, and turn what comes back into an army. Your rivals want the same field, and the **Maw** can feel every engine that crosses the sand.

### Why you will want one more match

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

### Choose your side

| | Style | Special unit | Palace power |
|---|---|---|---|
| **Halcyon Order** | Noble and balanced | **Resonance Tank**: a sound wave that goes through everything in its line of fire | Calls in the **Oathguard**, elite infantry |
| **Sirocco Consortium** | Fast, cheap and sneaky | **Turncoat Gas Truck**: its gas makes enemies change sides for a while | Sends a **Shade**, an invisible saboteur |
| **Korrath Dominion** | Slow, costly and very hard to stop | **Colossus Tank**: the heaviest tank on the planet | Launches the **Hammerfall** missile |

## Defence of Ukraine

**The same kind of battle, in the present day.**

Harvest grain instead of crystals, and hold the line with real weapon systems under their real names: Javelin teams, FPV drones, the Bayraktar TB2 and the 2S22 Bohdana against the T-90M, the Lancet and the TOS-1A.

![Infantry and vehicles fight over a bridge across a river, next to a wheat field](docs/images/ukraine-bridge.jpg)

- **Pick a side.** Play Ukraine or Russia, with up to two players on each.
- **Help is on the way.** Now and then the EU and NATO send Ukraine reinforcements, such as Leopard 2A6 tanks and HIMARS.
- **Real places.** Five maps: Kherson, Bakhmut, Sudzha, Izium and Robotyne.

## Ways to play

Both games share the same skirmish, multiplayer and replays.

![The skirmish screen with four players, their emblems and factions, and a map preview](docs/images/skirmish.jpg)

- **Campaign** (Sandbreaker). Three stories about who really owns Ossara, each with its own advisor.
- **Skirmish.** Up to three computer opponents on easy, normal or hard. Sandbreaker is free for all or in teams. In Defence of Ukraine it is Ukraine against Russia. Each game has five maps.
- **Multiplayer.** Up to four players, on the same network or each at home. The host gets a room code, the others type it, and nobody has to touch a router. If someone loses the connection, the match waits up to 60 seconds for them, and then a computer opponent takes over. To help improve the games, the server counts matches played with a room code: the map, the sides, the units, the result and the countries of the players, never names or addresses.
- **Replays.** Watch any skirmish or multiplayer match again, at up to 16 times the speed.

## Get the game

1. Download [DefenceOfUkraine-windows.zip](https://github.com/clbi/DefenceOfUkraine/releases/latest/download/DefenceOfUkraine-windows.zip) and unzip it. Both games are in it.
2. Run `DefenceOfUkraine.exe`. There is nothing to install. If Windows warns about an unknown publisher, choose *More info* and then *Run anyway*.

After that, the game keeps itself up to date. It downloads new versions while you are in the menus, never during a match, and puts them in place when you quit. In a hurry before a match with friends? Press **Restart now** in the corner. Everyone in a match needs the same version.

The game is under active development, so expect rough edges. Found one? [Tell us about it](https://github.com/clbi/DefenceOfUkraine/issues). What is new is on the [releases page](https://github.com/clbi/DefenceOfUkraine/releases).

## Build it yourself

Sandbreaker is written in C# with [Godot](https://godotengine.org). To run it from source or change it, start here:

- [Development guide](docs/development.md): tools, commands, project layout and how network play works
- [Making maps](docs/maps.md): a map is a single file, and the game finds it by itself
- [Campaign design](docs/campaign/README.md): the story and all 27 missions (spoilers)

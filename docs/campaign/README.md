# Campaign design

This is the design of the campaigns of Sandbreaker, and the rules that all campaigns share. Defence of Ukraine has [a campaign of its own](ukraine.md).

Nine single-player missions for each of the three factions, 27 in all. This folder is the written design. The game itself reads these files, and they win where a number here differs:

| File | Contents |
|---|---|
| `game/data/campaign/campaign.json` | Mission groups, starting bases and technology order |
| `game/data/campaign/<faction>.json` | The nine missions of a faction. Every key is explained in `src/Sandbreaker.Simulation/Scenario/Mission.cs` |
| `game/data/campaign/regions.json`, `game/data/maps/campaign/` | Regions and battlefields. Built by `python3 tools/campaign/regions.py`, never edited by hand |
| `game/locale/en.json` | All texts, under the keys listed below |

`CampaignDataTests` starts every mission at every step it can be played and checks texts, power, Solite, routes and technology.

- [Halcyon Order](halcyon.md)
- [Sirocco Consortium](sirocco.md)
- [Korrath Dominion](korrath.md)

Harvest targets assume that one Harvester brings in roughly 700 credits a minute from a nearby field.

## Premise

The planet is **Ossara**. The company that first settled it failed long ago and left its debts behind. The Halcyon Order, the Sirocco Consortium and the Korrath Dominion each hold a deed to the whole planet, and all three deeds look genuine. The distant Claims Court has grown tired of the case and made a simple ruling: whoever holds the ground on Settlement Day owns it. Until then, the Court is not watching.

Everyone wants Solite, which grows only in open sand, where the Maw hunts.

**Opening text** (`campaign.intro`), shown when a new campaign starts:

> Ossara has one thing worth taking and three owners willing to prove it. The Claims Court has read every deed, heard every witness and lost its patience. Its ruling is one line long: on Settlement Day, the planet belongs to whoever is standing on it. You have until then.

| Faction | Advisor | Voice | What the campaign is about |
|---|---|---|---|
| `halcyon` | Ilse Varrant, Keeper of Records | Formal, precise, honest to a fault | An order that lives by its oath learns that the oath was broken by its own founders |
| `sirocco` | Teodric Quill, Senior Broker | Dry, amused, always counting | A trading house that is broke bets everything on owning the paperwork |
| `korrath` | Brannoch Dray, Shift Overseer | Blunt, short sentences, talks in quotas | An industrial power needs fuel for its freezing home cities and stops caring about deeds |

## Choosing the next region

A campaign has nine steps, and each step is one mission. Missions are grouped. Inside a group the player picks the order on the planet map, and every mission in the group must be won before the next group opens. All nine missions are therefore always played.

| Group | Steps | Missions | Regions offered |
|---|---|---|---|
| A | 1 | 1 | 1 |
| B | 2–3 | 2, 3 | 2, then 1 |
| C | 4–6 | 4, 5, 6 | 3, then 2, then 1 |
| D | 7–8 | 7, 8 | 2, then 1 |
| E | 9 | 9 | 1 |

The order matters in two ways:

- **Technology follows the step, not the mission.** The second mission of a group is played with more technology than the first. Every mission can be won with the technology of the first step in its group.
- **A region left for later digs in.** Each grouped mission has an *If left* line. Its effect applies once for each other mission in the group that has already been won.

Briefings never mention other missions in the same group, because the player may not have played them. The story moves forward in the step notes, which always come in the same order.

## Planet map

The map is a grid of 18 regions. Regions touch if they are neighbours, including at corners. Every region on offer touches one the player already holds.

| | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| **A** | High Vigil | Saltmere Reach | Lantern Shelf | Glasswind | Pale Shallows | Quiet Harbor |
| **B** | Cairn Steps | Broken Causeway | The Meridian | Singing Basin | Thornback Ridge | Veil Market |
| **C** | Tallow Fields | Rustwater | Anvil Gate | Slagfall | Long Furrow | Dry Anchorage |

The seats of power, held from the start, are High Vigil (Halcyon), Quiet Harbor (Sirocco) and Anvil Gate (Korrath). When the player wins a region it takes the faction's color on the map. Halcyon is always blue, Korrath red and Sirocco lime.

A region has one battlefield, reused by every campaign that fights there with different starting positions and objectives. The 27 missions need 17 maps. Quiet Harbor is never fought over.

| Region | id | Cell | Map size | Battlefield | Missions |
|---|---|---|---|---|---|
| High Vigil | `high_vigil` | A1 | 128 | Terraced rock around a walled plateau, with two ramps up | `korrath_09` |
| Saltmere Reach | `saltmere_reach` | A2 | 64 | Wide salt flats with small rock islands | `halcyon_02` |
| Lantern Shelf | `lantern_shelf` | A3 | 96 | Long rock shelf above a crystal-lined basin | `halcyon_04`, `sirocco_08` |
| Glasswind | `glasswind` | A4 | 96 | Two plateaus divided by a belt of dunes | `halcyon_07`, `sirocco_05` |
| Pale Shallows | `pale_shallows` | A5 | 64 | Almost all open sand, with one rock outcrop at each end | `sirocco_02` |
| Quiet Harbor | `quiet_harbor` | A6 | none | Never fought over | none |
| Cairn Steps | `cairn_steps` | B1 | 96 | Broad rock steps rising to the north | `halcyon_01`, `korrath_07` |
| Broken Causeway | `broken_causeway` | B2 | 96 | A narrow east-west line of rock with gaps, sand on both sides | `halcyon_03`, `korrath_04` |
| The Meridian | `meridian` | B3 | 128 | A central rock disc holding the Record House, with six approaches | `halcyon_06`, `sirocco_09`, `korrath_08` |
| Singing Basin | `singing_basin` | B4 | 96 | A round sand basin with a rich field in the middle and a rock rim | `sirocco_07`, `korrath_03` |
| Thornback Ridge | `thornback_ridge` | B5 | 96 | A mountain spine only infantry can cross, with a long way round | `sirocco_04` |
| Veil Market | `veil_market` | B6 | 64 | Sheltered rock floor with two small fields close by | `sirocco_01` |
| Tallow Fields | `tallow_fields` | C1 | 96 | Large open crystal fields between two rock shores | `halcyon_05`, `korrath_06` |
| Rustwater | `rustwater` | C2 | 96 | Broken rock plates and old pump works | `halcyon_08`, `korrath_02` |
| Anvil Gate | `anvil_gate` | C3 | 128 | Heavily built industrial plateau behind a mountain gate | `halcyon_09` |
| Slagfall | `slagfall` | C4 | 64 | Rock basin with one field inside and one outside | `korrath_01` |
| Long Furrow | `long_furrow` | C5 | 96 | One very long crystal field running the length of the map | `sirocco_06`, `korrath_05` |
| Dry Anchorage | `dry_anchorage` | C6 | 64 | Dunes strewn with wrecked freighters | `sirocco_03` |

Map sizes are square, in tiles. The Record House is a neutral, capturable campaign building that exists only at the Meridian.

## Technology order

Each faction gets the same technology in a different order. Items stay unlocked. The normal tech tree in the balance data still applies on top of this table. Mission 1 always includes `fabrication_hub`, `foundation_slab`, `power_plant`, `refinery`, `silo`, `barracks`, `trooper` and `harvester`.

| Step | `halcyon` adds | `sirocco` adds | `korrath` adds |
|---|---|---|---|
| 1 | nothing more | `light_factory`, `scout` | nothing more |
| 2 | `light_factory`, `scout`, `wall` | `armored_car`, `wall` | `light_factory`, `armored_car`, `wall` |
| 3 | `radar`, `cannon_turret`, `armored_car`, `rocket_trooper` | `radar`, `cannon_turret`, `rocket_trooper`, `engineer` | `radar`, `cannon_turret`, `scout`, `rocket_trooper` |
| 4 | `heavy_factory`, `battle_tank`, `engineer` | `heavy_factory`, `rocket_turret`, `skylift` | `heavy_factory`, `battle_tank`, `repair_pad` |
| 5 | `repair_pad`, `rocket_turret`, `base_crawler` | `battle_tank`, `repair_pad`, `base_crawler` | `engineer`, `rocket_turret`, `base_crawler` |
| 6 | `rocket_truck`, `skylift` | `rocket_truck` | `rocket_truck`, `skylift` |
| 7 | `research_center`, `siege_vehicle` | `research_center`, `spaceport` | `research_center`, `siege_vehicle` |
| 8 | `spaceport`, `resonance_tank` | `siege_vehicle`, `turncoat_truck` | `spaceport`, `colossus_tank` |
| 9 | `palace` | `palace` | `palace` |

Enemies use the technology of the player's current step in their own faction's column, plus anything the mission gives them. Buildings that are part of a mission's starting setup may be ahead of that.

## How to read a mission

Mission ids are `<faction>_<two digits>`. Each mission has a setup table and these text fields. The language keys follow from the id:

| Field | Key |
|---|---|
| Title | `campaign.<mission id>.title` |
| Region card, on the planet map | `campaign.<mission id>.card` |
| Briefing, read by the advisor | `campaign.<mission id>.briefing` |
| Objective, numbered from 1 in the order listed, optional ones included | `campaign.<mission id>.objective.<n>` |
| Event message, numbered from 1 | `campaign.<mission id>.event.<n>` |
| Victory text | `campaign.<mission id>.victory` |
| Step note, shown before the planet map | `campaign.<faction>.step.<n>` |
| Defeat text | `campaign.<faction>.defeat.<n>` |
| Ending | `campaign.<faction>.ending` |
| Region name | `campaign.region.<region id>` |

**Start** is one of:

- `base`: a Fabrication Hub, a Power Plant, a Refinery with its Harvester, and the listed units
- `advanced` base: the same with two Refineries, all factories, a Radar Station and two Cannon Turrets
- `crawler`: a Base Crawler and the listed units
- `squad`: only the listed units, with no base and no way to build one

**Enemies** use the normal computer opponent at `easy`, `normal` or `hard`. A `garrison` never builds or harvests. It guards what it has and answers attacks.

**Objective types:**

| Type | Done when |
|---|---|
| `bank(credits)` | The player has this many credits in store at one moment |
| `deliver(credits)` | The player's Harvesters have unloaded this much in total |
| `destroy_all(faction)` | That faction has no buildings and no Base Crawlers left |
| `destroy(target, count)` | This many of the target are gone, whoever destroyed them |
| `capture(target)` | An Engineer has taken the target |
| `reach(zone, count)` | This many of the player's units, or the listed ones, are inside the zone |
| `hold(zone, minutes)` | The player has had units in the zone, and no enemy has, for this long in total |
| `survive(minutes)` | This much time has passed |

In the mission files the types are written in camelCase, and `IfLeft` values hold the *If left* effects.

**Failure conditions** are `lose(target)`, `time(minutes)` and `rival(faction, credits)`, where the rival delivers that much first. A `base` or `crawler` mission is always lost when the player has no buildings and no Base Crawler left, and a `squad` mission when no units are left. One minute is 1,200 simulation ticks.

A mission is won when all its primary objectives are done. Optional objectives give the listed starting credits in the next mission.

## Rules of the campaign

- **Enough Solite.** The fields hold at least twice the harvest target of the mission.
- **No mission wins itself.** The Harvester works without orders until the storage is full, so a credit goal is higher than that. A test plays every mission without commands.
- **No dead ends without a Harvester.** Until `heavy_factory` is unlocked, a player with a Refinery and no Harvester gets a free one after 60 seconds.
- **A computer opponent that arrives late** cannot be defeated before it has arrived.
- **Optional objectives** never decide a mission.
- **Progress** is saved per faction as the won missions in order and the bonus credits for the next mission. Step, technology, map colors and *If left* effects all follow from those.
- **A running mission** is saved every two minutes and with F5. The planet map offers to resume it.
- **Retry** restarts the mission with the same step, technology and bonus.

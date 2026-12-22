# Defence of Ukraine campaign

Nine missions as Ukraine. It follows the same rules as the campaigns of Sandbreaker, so read [the campaign design](README.md) for groups, steps, objective types and failure conditions. The texts are only in `game/locale/ukraine/en.json`, under the same keys.

| File | Contents |
|---|---|
| `game/data/ukraine/campaign/campaign.json` | Mission groups, starting bases and technology order |
| `game/data/ukraine/campaign/ukraine.json` | The nine missions |
| `game/data/ukraine/campaign/regions.json`, `game/data/ukraine/maps/campaign/` | Places and battlefields. Built by `python3 tools/campaign/ukraine.py`, never edited by hand |
| `game/assets/art/ukraine/ui/campaign_map.png` | The map of the country, with the borders that Ukraine and the UN recognize. Drawn by `tools/campaign/country.py` from Natural Earth data |

## Story

The Storks are a brigade put together in one night. They stop the armored columns on the highways to Kyiv, keep an airfield outside the city from becoming a bridgehead, hold a river, go on the attack, break through a fortified line and reach the Sea of Azov. The advisor is **Major Daryna Halych**, chief of staff, who planned bus routes before the war. She is dry, warm and practical, and she notices the people around the front: farmers, foresters, railway workers.

The war is real and still going on, so every new text and mission keeps to this:

- The places and the weapons are real. The brigade, its people and its battles are invented, and the opening text says so.
- No real living people, and no real units.
- No missions built on real atrocities, and no civilian victims as a game objective.
- The other side is an opponent, not a joke. No slurs and no gloating over the dead.

## Missions

| Mission | Group | Place | Size | Battlefield | Objectives |
|---|---|---|---|---|---|
| `ukraine_01` The Road to Kyiv | A | Kyiv | 96 | Two highways through mud and woods, the edge of the city in the southwest | `destroy(north_column, 4)`; `destroy(east_column, 5)`; `destroy(last_column, 8)`; `no_losses(combine_harvester)`, optional |
| `ukraine_02` The Airfield | B | Hostomel | 96 | A runway from edge to edge, landing places in the fields north of it | `survive(14)`; `hold(airfield, 2)`; `destroy(planes, 2)`, optional. Lost with the Radar Station (`tower`) |
| `ukraine_03` The Bridge | C | Voznesensk | 96 | A river with two bridges, the town on the north bank | `survive(15)`; `destroy(forward_base, 1)`, optional |
| `ukraine_04` Open Fields | D | Balakliia | 96 | Fields and treelines, and a small river with three crossings | `destroy_all(seat 1)`; `destroy(gun_line, 3)`, optional |
| `ukraine_05` The Harvest | D | Zelenodolsk | 96 | Wheat almost everywhere, with a sunflower field in the middle | `deliver(18000)`; `destroy(raid_depot, 2)`, optional |
| `ukraine_06` The Junction | D | Snihurivka | 96 | A railway town in the middle, a base in two opposite corners | `capture(terminal)`; `hold(terminal, 6)` |
| `ukraine_07` Long Reach | E | Serebrianka Forest | 96 | Pine forest with three clearings joined by roads | `destroy(gun_radar, 3)`; `destroy_all(seat 1)` |
| `ukraine_08` The Line | E | Orikhiv | 128 | A fortified line from edge to edge, with two gaps | `reach(beyond, 8)`; `destroy_all(seat 1)`; `destroy(line_guns, 8)`, optional |
| `ukraine_09` The Sea | F | Melitopol | 128 | Hills in the north, the city in the middle, the Sea of Azov in the south | `destroy_all(seat 1)`; `destroy_all(seat 2)`; `reach(shore, 1)` |

Mission 1 is the first thing a new player meets, so it has no enemy base. Javelin teams already stand at a roadblock on the northern highway, and the columns come one at a time, with a long break after each, until the last attack uses both highways.

Mission 2 is about landings. Helicopters set soldiers down beside the runway from minute 2, and Il-76 transports land on it from minute 6 with soldiers and BMP-2s. An aircraft on the ground can be hit by any weapon. In reality the helicopters did land at Hostomel, but the transport planes never did.

The player always sees the highways and the airfield (`watch`), because an attack that stays in the dark until it is five tiles away is neither fair nor worth looking at.

Help from the EU and NATO arrives as mission events here, not by the clock as in a skirmish: Bradleys in mission 4, a Gepard in 5, HIMARS in 7, Leopards and CV90s in 8, and a mixed package in 9.

In mission 8 a second Ukrainian battle group, run by the computer, attacks beside the player. An ally of the player's own side is lime on the map, so that the two can be told apart.

The places are not neighbours on a grid, so the rule that a new region must touch one already held does not apply here.

### Campaigns begun before missions 1 and 2 were replaced

The first two missions used to be others, with mission 2 beside mission 3 in one group. `formerGroups` in `campaign.json` keeps the old order, so that a saved campaign can still be read. It keeps its wins, and a mission it has already won can be played again from the map.

## Technology order

| Step | `ukraine` adds | `russia` adds |
|---|---|---|
| 1 | `command_post`, `foundation`, `generator_station`, `grain_elevator`, `grain_silo`, `barracks`, `ua_rifleman`, `nlaw_team`, `javelin_team`, `combine_harvester` | `command_post`, `foundation`, `generator_station`, `grain_elevator`, `grain_silo`, `barracks`, `ru_rifleman`, `combine_harvester` |
| 2 | `motor_pool`, `kozak_2m`, `btr4`, `concrete_barrier` | `motor_pool`, `tigr_m`, `bmp2`, `concrete_barrier` |
| 3 | `radar_station`, `mt12_rapira`, `combat_engineer` | `radar_station`, `mt12_rapira`, `kornet_team` |
| 4 | `tank_plant`, `t64bv` | `tank_plant`, `t72b3`, `combat_engineer` |
| 5 | `repair_workshop`, `skynex`, `fpv_drone`, `command_vehicle` | `repair_workshop`, `pantsir_s1`, `lancet`, `command_vehicle` |
| 6 | `bm21_grad`, `mi8` | `bm21_grad`, `mi8` |
| 7 | `design_bureau`, `bohdana` | `design_bureau`, `msta_s` |
| 8 | `rail_terminal`, `bayraktar_tb2` | `rail_terminal`, `t90m`, `tos1a` |
| 9 | `general_staff` | `general_staff` |

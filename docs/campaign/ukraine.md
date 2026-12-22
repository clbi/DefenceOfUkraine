# Defence of Ukraine campaign

Nine missions as Ukraine. It follows the same rules as the campaigns of Sandbreaker, so read [the campaign design](README.md) for groups, steps, objective types and failure conditions. The texts are only in `game/locale/ukraine/en.json`, under the same keys.

| File | Contents |
|---|---|
| `game/data/ukraine/campaign/campaign.json` | Mission groups, starting bases and technology order |
| `game/data/ukraine/campaign/ukraine.json` | The nine missions |
| `game/data/ukraine/campaign/regions.json`, `game/data/ukraine/maps/campaign/` | Places and battlefields. Built by `python3 tools/campaign/ukraine.py`, never edited by hand |
| `game/assets/art/ukraine/ui/campaign_map.png` | The map of the country, with the borders that Ukraine and the UN recognize. Drawn by `tools/campaign/country.py` from Natural Earth data |

## Story

The Storks are a brigade put together in one night. They stop a column on the highway to Kyiv, hold a river, go on the attack, break through a fortified line and reach the Sea of Azov. The advisor is **Major Daryna Halych**, chief of staff, who planned bus routes before the war. She is dry, warm and practical, and she notices the people around the front: farmers, foresters, railway workers.

The war is real and still going on, so every new text and mission keeps to this:

- The places and the weapons are real. The brigade, its people and its battles are invented, and the opening text says so.
- No real living people, and no real units.
- No missions built on real atrocities, and no civilian victims as a game objective.
- The other side is an opponent, not a joke. No slurs and no gloating over the dead.

## Missions

| Mission | Group | Place | Size | Battlefield | Objectives |
|---|---|---|---|---|---|
| `ukraine_01` The Highway | A | Kozelets | 96 | Highway between two woods, a village in the middle | `bank(5000)`; `destroy(spearhead, 3)`; `destroy(field_post, 1)`, optional |
| `ukraine_02` The Long Column | B | Konotop | 96 | One sandy road through a deep forest that only infantry can cross | `destroy(column, 12)`; `destroy(fuel_dump, 2)`, optional |
| `ukraine_03` The Bridge | B | Voznesensk | 96 | A river with two bridges, the town on the north bank | `survive(15)`; `destroy(forward_base, 1)`, optional |
| `ukraine_04` Open Fields | C | Balakliia | 96 | Fields and treelines, and a small river with three crossings | `destroy_all(seat 1)`; `destroy(gun_line, 3)`, optional |
| `ukraine_05` The Harvest | C | Zelenodolsk | 96 | Wheat almost everywhere, with a sunflower field in the middle | `deliver(18000)`; `destroy(raid_depot, 2)`, optional |
| `ukraine_06` The Junction | C | Snihurivka | 96 | A railway town in the middle, a base in two opposite corners | `capture(terminal)`; `hold(terminal, 6)` |
| `ukraine_07` Long Reach | D | Serebrianka Forest | 96 | Pine forest with three clearings joined by roads | `destroy(gun_radar, 3)`; `destroy_all(seat 1)` |
| `ukraine_08` The Line | D | Orikhiv | 128 | A fortified line from edge to edge, with two gaps | `reach(beyond, 8)`; `destroy_all(seat 1)`; `destroy(line_guns, 8)`, optional |
| `ukraine_09` The Sea | E | Melitopol | 128 | Hills in the north, the city in the middle, the Sea of Azov in the south | `destroy_all(seat 1)`; `destroy_all(seat 2)`; `reach(shore, 1)` |

Help from the EU and NATO arrives as mission events here, not by the clock as in a skirmish: Bradleys in mission 4, a Gepard in 5, HIMARS in 7, Leopards and CV90s in 8, and a mixed package in 9.

In mission 8 a second Ukrainian battle group, run by the computer, attacks beside the player. An ally of the player's own side is lime on the map, so that the two can be told apart.

The places are not neighbours on a grid, so the rule that a new region must touch one already held does not apply here.

## Technology order

| Step | `ukraine` adds | `russia` adds |
|---|---|---|
| 1 | `command_post`, `foundation`, `generator_station`, `grain_elevator`, `grain_silo`, `barracks`, `ua_rifleman`, `nlaw_team`, `combine_harvester` | `command_post`, `foundation`, `generator_station`, `grain_elevator`, `grain_silo`, `barracks`, `ru_rifleman`, `combine_harvester` |
| 2 | `motor_pool`, `kozak_2m`, `btr4`, `concrete_barrier` | `motor_pool`, `tigr_m`, `bmp2`, `concrete_barrier` |
| 3 | `radar_station`, `mt12_rapira`, `combat_engineer` | `radar_station`, `mt12_rapira`, `kornet_team` |
| 4 | `tank_plant`, `t64bv`, `javelin_team` | `tank_plant`, `t72b3`, `combat_engineer` |
| 5 | `repair_workshop`, `skynex`, `fpv_drone`, `command_vehicle` | `repair_workshop`, `pantsir_s1`, `lancet`, `command_vehicle` |
| 6 | `bm21_grad`, `mi8` | `bm21_grad`, `mi8` |
| 7 | `design_bureau`, `bohdana` | `design_bureau`, `msta_s` |
| 8 | `rail_terminal`, `bayraktar_tb2` | `rail_terminal`, `t90m`, `tos1a` |
| 9 | `general_staff` | `general_staff` |

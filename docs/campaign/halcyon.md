# Halcyon Order campaign

Advisor: **Ilse Varrant**, Keeper of Records. See [the campaign design](README.md) for how to read this file.

## Step notes

1. > Commander, I am Ilse Varrant, Keeper of Records. The Order swore to guard Ossara before any of its rivals had a flag. I have the oath in writing. I am told that you are here in case writing is not enough.
2. > The Cairn Steps are ours. A Light Factory is now approved for your use, and with it the Dustrunner. It is fast, and it is made of very little. You may also raise Walls. Please see more than you fight.
3. > The Radar Station is ready for service, along with the Cannon Turret, the Jackal Armored Car and the Rocket Trooper. Keep your power supply healthy. A turret without power is a monument.
4. > The Order has opened its armory. You may build a Heavy Factory and field the Bastion Tank, and Engineers will march with you. I have also asked the archive for the founders' own papers. If we must prove our claim, I want to prove it properly.
5. > Repair Pads, Rocket Turrets and the Base Crawler are yours. The archive has answered me. The founders' papers exist, but the index has been cut out with a knife. I do not like that at all.
6. > You now have the Hailstorm Launcher, and the Skylift to carry your Harvesters over bad ground. I have found a reference to a sale. It does not say what was sold, or by whom. I will keep reading.
7. > I will tell you plainly, because you have earned it. Our founders sold Ossara. They sold it three times, to three buyers, and swore the oath afterward. Every deed is genuine. Ours is only the oldest lie. You may build the Research Center and the Breaker Siege Gun. I will understand if you need a moment first.
8. > The Grand Council wants my findings burned. I have declined. They have sent you the Resonance Tank and a permit for a Spaceport, I think as an apology for asking. The tank breaks armor with sound. Keep your own troops out of its path.
9. > Palace construction is approved, and the Oathguard will answer its call. They know what I found. They are coming anyway. An oath can still be kept by people who did not make it.

## halcyon_01: First Light

| | |
|---|---|
| Group | A |
| Region | `cairn_steps` |
| Start | `base` in the north, 1500 credits, 6 `trooper` |
| Enemies | `korrath` `garrison`: 5 `trooper` in the far south, around a survey post |
| Maw | off |
| Fails on | nothing extra |

**Card:** The first ground beyond our own walls. Quiet, for now.

**Briefing:** The Cairn Steps lie just below High Vigil, and they are the first ground the Court will ask about. Establish a working base there. Your Harvester will gather Solite and bring it to the Refinery without being told. The Refinery can only hold so much, so build a Storage Silo before you run out of room. Lay Foundation Slabs under whatever you build. The rock here crumbles, and buildings crumble with it.

**Objectives:**

1. `bank(4000)`: Store 4,000 credits
2. `destroy(korrath_survey_post, 1)`, optional, 500 credits: Remove the Korrath survey post in the south

**Events:**

1. After 1 minute: Lay Foundation Slabs first, then build on them. It is slower once and cheaper forever.
2. Storage full for the first time: Our stores are full, Commander. The Harvester cannot unload until you build a Storage Silo.
3. After 7 minutes, 5 Korrath `trooper` attack from the south: Korrath infantry on the lower steps. They seem surprised to find us home.

**Victory:** The Steps are secure and the books balance. I have entered the date in the record. It is a good first line.

## halcyon_02: The Salt Road

| | |
|---|---|
| Group | B |
| Region | `saltmere_reach` |
| Start | `base` in the west, 2000 credits, 3 `scout` |
| Enemies | `sirocco` `garrison`: 4 `scout` and 8 `trooper` split over the rock islands |
| Maw | on |
| Fails on | nothing extra |
| If left | 2 more `scout` on each island |

**Card:** Old survey beacons stand on the flats. Something moves underneath.

**Briefing:** Three survey beacons still stand on the Saltmere flats. They are older than any deed, and their readings will show the Court who mapped this land. Reach each one. You will be crossing open sand, and there is a creature in it. The crews call it the Maw. It feels vehicles moving and comes up beneath them. Watch for a ripple, and when you see one, get to rock. It cannot follow you there.

**Objectives:**

1. `reach(beacon_north, 1)`: Reach the northern beacon
2. `reach(beacon_east, 1)`: Reach the eastern beacon
3. `reach(beacon_south, 1)`: Reach the southern beacon
4. `deliver(4000)`: Harvest 4,000 credits of Solite

**Events:**

1. First sight of the Maw: There, the ripple. Move to rock, Commander. Now, please.
2. First beacon reached: The beacon still answers. Eighty years in the salt, and it still answers.
3. First Sirocco unit seen: Sirocco scouts. They will want those readings too, if only to sell them back to us.

**Victory:** All three readings are safely in the archive. The surveyors also left a note about the Maw. It says only, "Do not."

## halcyon_03: Hold the Causeway

| | |
|---|---|
| Group | B |
| Region | `broken_causeway` |
| Start | `base` in the west, 2500 credits, 2 `scout`, with 12 `trooper` and 2 `armored_car` at the relay station |
| Enemies | `korrath` waves from the east, first after 3 minutes, then every 2 minutes, growing from 4 to 10 units; a small garrison holds the forward barracks |
| Maw | on |
| Fails on | `lose(relay_station)` |
| If left | 2 more units in every wave |

**Card:** The only dry road east. Korrath wants to march down it.

**Briefing:** The Broken Causeway is the only line of rock between Korrath's columns and our farms. A relay station at its center guides our supply convoys, and the next one needs fifteen minutes to pass. Hold until it has. The causeway is narrow, which is the best thing I can say for it. Block it with Walls, put your infantry behind them, and do not let the enemy choose where to fight.

**Objectives:**

1. `survive(15)`: Hold out for 15 minutes
2. `destroy(korrath_forward_barracks, 1)`, optional, 750 credits: Destroy the Korrath forward barracks

**Events:**

1. After 3 minutes: First column approaching from the east. They are not hurrying. They never do.
2. After 8 minutes: The convoy is halfway across. Seven minutes more.
3. Relay station below half health: The relay station is badly damaged. If it falls, the convoy drives blind into the sand.
4. After 14 minutes: I can see the last wagons. One minute, Commander.

**Victory:** The convoy is through, every wagon of it. Four hundred people will eat this winter and never learn your name. I have written it down for them.

## halcyon_04: Lanterns Out

| | |
|---|---|
| Group | C |
| Region | `lantern_shelf` |
| Start | `base` in the southwest, 3000 credits, 6 `trooper`, 3 `armored_car` |
| Enemies | `sirocco` `easy`, base in the northeast |
| Maw | on |
| Fails on | nothing extra |
| If left | Sirocco starts with 1500 more credits |

**Card:** Sirocco signal lamps burn along the shelf every night.

**Briefing:** Every night, lamps burn along Lantern Shelf. They guide Sirocco smugglers across the basin, and they sit on land that was never Sirocco's by any reading of any deed. Remove the base that tends them. This will be your first assault on a working enemy base, so take your time. Find out what they have, protect your Harvester, and attack with tanks and infantry together. Either one alone will disappoint you.

**Objectives:**

1. `destroy_all(sirocco)`: Destroy the Sirocco base
2. `destroy(signal_lamp, 4)`, optional, 1000 credits: Put out the four signal lamps

**Events:**

1. After 4 minutes: Their Dustrunners are counting our buildings. We should give them something to count.
2. Player Harvester first attacked: They are after your Harvester. It is the cheapest way to beat us, so of course they have thought of it.
3. Sirocco Refinery lost: Their Refinery is gone. A trading house without income is only a house.

**Victory:** The shelf is dark for the first time in years. The astronomers at High Vigil have asked me to thank you. They can see the stars again.

## halcyon_05: The Long Harvest

| | |
|---|---|
| Group | C |
| Region | `tallow_fields` |
| Start | `base` on the west shore, 3000 credits, 8 `trooper`, 2 `armored_car` |
| Enemies | `korrath` `easy`, base on the east shore with 3 Harvesters |
| Maw | on |
| Fails on | `rival(korrath, 20000)` |
| If left | Korrath's running total starts at 2500 credits |

**Card:** The richest open field in the west, with Korrath on the far shore.

**Briefing:** The Tallow Fields hold more Solite than any other ground in the west, and the Court counts yield as proof of use. Korrath has reached the far shore already. Whichever of us brings in 20,000 credits first will be written down as the rightful tenant. Build more Harvesters early and guard them well. I should add that nothing in the rules prevents you from inconveniencing theirs.

**Objectives:**

1. `deliver(20000)`: Harvest 20,000 credits of Solite before Korrath does
2. `destroy(korrath_harvester, 3)`, optional, 1000 credits: Destroy three Korrath Harvesters

**Events:**

1. After 2 minutes: A second Harvester pays for itself quickly. A third pays for everything else.
2. Korrath reaches 10000 credits: Korrath is halfway to its total. I would like us to be further.
3. Player reaches 15000 credits: Fifteen thousand. Korrath can count as well, Commander. Expect them to object.

**Victory:** Twenty thousand, weighed and sealed. The Korrath overseer has filed a complaint about the scales. I checked them twice. They favored him.

## halcyon_06: The Record House

| | |
|---|---|
| Group | C |
| Region | `meridian` |
| Start | `base` in the northwest, 3500 credits, 6 `trooper`, 2 `battle_tank`, 2 `engineer` |
| Enemies | `sirocco` `garrison`: 12 `trooper`, 4 `armored_car` and 4 `cannon_turret` at the Record House; `korrath` `easy`, base in the southeast |
| Maw | on |
| Fails on | `lose(record_house)` |
| If left | 2 more `cannon_turret` at the Record House |

**Card:** Every deed on Ossara was once filed under this roof.

**Briefing:** At the center of the Meridian stands the Record House, where every deed on Ossara was once filed. Sirocco guards are inside, reading our mail. Clear them out and send in an Engineer to take the building. Then hold it for six minutes while my clerks copy what is left. Please aim carefully. If the Record House falls, eighty years of truth go with it, and I will be very difficult to work with.

**Objectives:**

1. `capture(record_house)`: Capture the Record House with an Engineer
2. `hold(record_house, 6)`: Hold the Record House for 6 minutes

**Events:**

1. First Sirocco turret seen: Turrets on the approach. There are six roads to this place. Surely they cannot have covered them all.
2. Record House captured, and Korrath attacks with 10 units: My clerks are inside. Korrath has noticed. Six minutes, Commander.
3. Record House below half health: The roof is coming down on my clerks. Get the enemy away from that building.

**Victory:** We have the ledgers. Some pages are missing, and they were missing before Sirocco came. I mean to find out who took them.

## halcyon_07: Glass and Thunder

| | |
|---|---|
| Group | D |
| Region | `glasswind` |
| Start | `advanced` base on the west plateau, 4000 credits, 4 `battle_tank`, 8 `trooper` |
| Enemies | `sirocco` `normal`, base on the east plateau with a `spaceport` |
| Maw | on |
| Fails on | nothing extra |
| If left | Sirocco starts with 4 `rocket_turret` more |

**Card:** Sirocco's supply ships land here. They could stop.

**Briefing:** Everything Sirocco cannot build, it buys, and everything it buys lands at Glasswind. Destroy the base on the eastern plateau. The dunes between you will slow your vehicles to a crawl, and their rockets will use the time well. Go around where you can. Your Breaker Siege Guns can reach their turrets from beyond their range, but they are helpless against anything fast, so do not send them alone.

**Objectives:**

1. `destroy_all(sirocco)`: Destroy the Sirocco base
2. `capture(sirocco_spaceport)`, optional, 2000 credits: Capture the Spaceport instead of destroying it

**Events:**

1. After 5 minutes, 6 new Sirocco vehicles land: A ship has landed. I count six vehicles, all with the price tags still on.
2. Spaceport captured: The port is ours, and so is the invoice. I shall mislay it.
3. Spaceport destroyed: The Spaceport is gone. From now on they fight with what they have.

**Victory:** Glasswind is silent. We found crates in the port addressed to all three sides. Sirocco has been arming everyone, which is at least consistent.

## halcyon_08: Rust and Ruin

| | |
|---|---|
| Group | D |
| Region | `rustwater` |
| Start | `crawler` in the north, 8000 credits, 4 `battle_tank`, 2 `rocket_truck`, 6 `trooper` |
| Enemies | `korrath` `normal`, main base in the south, walled weapons works in the east |
| Maw | on |
| Fails on | `time(35)` until objective 1 is done |
| If left | The time limit is 5 minutes shorter |

**Card:** Korrath is building something large at the old pump works.

**Briefing:** Korrath has turned the old pump works at Rustwater into a weapons laboratory. The weapon is called Hammerfall. It is a missile that can cross half a continent and miss by only a village or two. You have thirty-five minutes before the first test. Deploy your Base Crawler on the northern plates, destroy the Research Center, and then clear out the rest. I have moved the archive to the cellar, as a precaution.

**Objectives:**

1. `destroy(korrath_research_center, 1)`: Destroy the Research Center within 35 minutes
2. `destroy_all(korrath)`: Destroy the Korrath base

**Events:**

1. Fabrication Hub deployed: Good. The rock is sound here, under the rust.
2. 10 minutes left: Ten minutes to the test. Their engineers have started to leave the area, which I find instructive.
3. Research Center destroyed: The laboratory is burning. There will be other copies of the plans, but not here, and not today.

**Victory:** Rustwater is ours and the test is canceled. We recovered the target list. High Vigil was first. The hospital was marked as a landmark.

## halcyon_09: Anvil Gate

| | |
|---|---|
| Group | E |
| Region | `anvil_gate` |
| Start | `advanced` base in the northwest, 8000 credits, 6 `battle_tank`, 2 `resonance_tank`, 2 `siege_vehicle`, 10 `trooper` |
| Enemies | `korrath` `normal` with a `hard` base behind the gate and a `palace`; `sirocco` `easy` with a `normal` base in the northeast, allied with Korrath |
| Maw | on |
| Fails on | nothing extra |

**Card:** Korrath's seat, with Sirocco camped beside it. Settlement Day is tomorrow.

**Briefing:** Settlement Day is tomorrow. Korrath and Sirocco have learned what our founders did, and it has made friends of them. They wait for us together at Anvil Gate, with a Palace and a finished Hammerfall missile. Break both bases. Sirocco is the weaker, but it will not sit still while you deal with Korrath. I have sent the Court the full truth about the sale. We no longer have a claim, Commander. We only have a promise. Let us see what that is worth.

**Objectives:**

1. `destroy_all(korrath)`: Destroy the Korrath stronghold
2. `destroy_all(sirocco)`: Destroy the Sirocco base

**Events:**

1. After 2 minutes: Two camps, one gate. They do not trust each other. Whichever you strike first, the other will hesitate.
2. After 15 minutes, the Korrath palace power becomes active: Hammerfall is ready to launch. It is not accurate. Spread out your buildings, and be lucky.
3. One enemy destroyed: One of them is finished. The alliance lasted almost a week.
4. Korrath Palace destroyed: Their Palace is down. No more missiles.

**Victory:** The gate is open. There is no one left behind it to fight.

## Ending

> The Court's clerk arrived at dawn on Settlement Day and asked who held Ossara. I handed over the ledgers, all of them, with the founders' signatures on top. The clerk read for an hour, then asked again who held it. "We do," I said. "But we would like to do it honestly this time." The Order has torn up its deed and sworn the oath again. The wording is the same. I checked.

## Defeat texts

1. > We have lost the field, Commander. The record will say that you withdrew in good order. It is my record.
2. > That is a defeat, and I have written it down as one. The next page is still blank.
3. > The Order has lost battles before. It has kept every one of them on file. Study this one, and go back.

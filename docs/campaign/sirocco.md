# Sirocco Consortium campaign

Advisor: **Teodric Quill**, Senior Broker. See [the campaign design](README.md) for how to read this file.

## Step notes

1. > Teodric Quill, Senior Broker. A pleasure. I should mention that the Consortium is bankrupt. Nobody knows this except you, me and eleven lenders. We are going to win a planet before any of them compare notes. You already have the Light Factory and the Dustrunner. We could only afford to give you the fast things.
2. > A profit! I had forgotten what they look like. I have spent it on the Jackal Armored Car, which is excellent at ruining somebody's afternoon, and on Walls, which are cheap. Do not get into an argument with a tank.
3. > The lenders are impressed, so naturally I borrowed more. You now have the Radar Station, Cannon Turrets, Rocket Troopers and Engineers. The Engineer walks into a building and it becomes ours. I have wanted one of those since I was a child.
4. > The Heavy Factory is open and the Skylift is flying. It carries Harvesters over the sand, and the Maw has yet to learn to jump. I have added Rocket Turrets. Also, I have had our deed examined. It is genuine. Do not celebrate. So are the other two.
5. > Bastion Tanks, Repair Pads and the Base Crawler. All secondhand, all lovingly described. I have been thinking about those three deeds. If everyone's paper is good, then nobody's is. The only paper worth having is the register they are all written in.
6. > You have the Hailstorm Launcher. It is superb at a distance and useless up close, like most of my family. One of the lenders has asked to visit. I have told them the planet is closed for cleaning.
7. > A Research Center and a Spaceport, and I am very proud of the second one. Prices there change by the hour. Buy when they are low. If they are high, wait and look poor. We have had practice at that.
8. > The laboratory has delivered. The Turncoat Gas Truck persuades enemy crews to work for us for a little while. There is no contract and no pension. You also get the Breaker Siege Gun, for people who cannot be persuaded.
9. > The Palace is yours, and the Shade comes with it. Nobody sees one arrive. They only notice that a building has left. The lenders land tomorrow, all eleven of them. By then we own Ossara, or I am a very good cook with a new name.

## sirocco_01: Opening Balance

| | |
|---|---|
| Group | A |
| Region | `veil_market` |
| Start | `base` in the center, 1500 credits, 2 `scout`, 4 `trooper` |
| Enemies | `korrath` `garrison`: 6 `trooper` at the eastern field |
| Maw | off |
| Fails on | nothing extra |

**Card:** Our own market. It would be nice if it made money.

**Briefing:** Veil Market is ours, which is to say that we owe money on it. Harvest 5,000 credits of Solite and the first lender goes away happy. Your Harvester knows its job, so let it work. There are two fields. The near one is small. The far one is better, and a few Korrath soldiers have sat down in it. Ask them to leave. Use bullets, they respond to those.

**Objectives:**

1. `deliver(5000)`: Harvest 5,000 credits of Solite
2. `destroy(korrath_trooper, 6)`, optional, 500 credits: Clear the Korrath squad from the eastern field

**Events:**

1. After 1 minute: Build on Foundation Slabs. Bare rock eats buildings, and we are still paying for these.
2. After 3 minutes: Send a Dustrunner to look around. Information is the only thing I have ever bought at a fair price.
3. Near field half empty: The near field is running low. The other one is looking very attractive.

**Victory:** Paid in full, one lender down and ten to go. I have framed the receipt.

## sirocco_02: Soft Ground

| | |
|---|---|
| Group | B |
| Region | `pale_shallows` |
| Start | `base` on the west outcrop, 2000 credits, 2 `armored_car`, 1 extra `harvester` |
| Enemies | `halcyon` `garrison`: 6 `armored_car` patrolling the middle in pairs |
| Maw | on |
| Fails on | nothing extra |
| If left | One more patrol of 2 `armored_car` |

**Card:** Wonderful Solite. Terrible neighbor.

**Briefing:** The Pale Shallows are full of Solite and nobody is harvesting it. When a bargain looks that good, ask why. The answer is the Maw. It lives under the sand, it hunts by feeling movement, and it is especially fond of Harvesters. When you see a ripple, pull back to rock and let it lose interest. The Order also patrols the middle, to protect the wildlife, I assume. Bring me 8,000 credits.

**Objectives:**

1. `deliver(8000)`: Harvest 8,000 credits of Solite
2. `deliver(8000)` without losing a Harvester, optional, 750 credits: Finish without losing a Harvester

**Events:**

1. First sight of the Maw: That ripple is not the wind. Get everything with wheels onto rock.
2. First Harvester lost to the Maw: That was a Harvester. I am going to describe it to the insurers as a parking incident.
3. First Halcyon unit seen: An Order patrol, polished to a shine. You can see them coming for miles, which is considerate.

**Victory:** Eight thousand, and most of it still dry. I have named the Maw as a shareholder. It has certainly taken a cut.

## sirocco_03: Unclaimed Freight

| | |
|---|---|
| Group | B |
| Region | `dry_anchorage` |
| Start | `squad` in the southwest, 6 `scout`, 4 `armored_car`, 8 `trooper` |
| Enemies | `korrath` `garrison`: 14 `trooper`, 4 `armored_car` and 3 `cannon_turret` around the wrecks |
| Maw | on |
| Fails on | nothing extra |
| If left | 1 more `cannon_turret` at each wreck |

**Card:** Three wrecked freighters, one careless guard detail.

**Briefing:** Three freighters came down at Dry Anchorage years ago with their cargo still aboard. The law says that wreckage belongs to whoever finds it. Korrath found it first, so we shall have to be more persuasive than the law. There is no base this time, only what you bring. Reach all three wrecks, then get four units out by the eastern road. Go around the turrets. Nobody ever got rich by being brave.

**Objectives:**

1. `reach(wreck_west, 1)`: Search the western wreck
2. `reach(wreck_north, 1)`: Search the northern wreck
3. `reach(wreck_center, 1)`: Search the central wreck
4. `reach(east_road, 4)`: Bring at least four units out by the eastern road

**Events:**

1. Western wreck reached, player gains 3 `armored_car`: Three Jackals, still in their wrapping. Finders keepers.
2. Northern wreck reached, player gains 6 `trooper`: There are people in this one. They have been guarding it for Korrath and would like a better offer. I made one.
3. Central wreck reached, and every Korrath unit attacks: That was the alarm. Leave now, and do not stop to read the labels.

**Victory:** Everything we wanted and nothing we paid for. In the central wreck there was a Court mailbag, too. Old letters about old deeds. I shall read them in the bath.

## sirocco_04: The Price of Stone

| | |
|---|---|
| Group | C |
| Region | `thornback_ridge` |
| Start | `base` in the east, 3000 credits, 10 `trooper`, 2 `engineer`, 2 `armored_car` |
| Enemies | `korrath` `easy`, base west of the ridge with a `radar` |
| Maw | off |
| Fails on | `lose(korrath_radar)` before objective 1 is done |
| If left | 3 more `rocket_trooper` guard the Radar Station |

**Card:** Korrath hears everything from up there. So could we.

**Briefing:** Korrath has a Radar Station behind Thornback Ridge, and it listens to all our calls. I do not want it destroyed. I want it to work for us. Vehicles have to take the long way round, straight past the turrets, but people on foot can climb over the mountain. Send Engineers across with a good escort while something loud happens on the road. Once we have the station, remove the rest of the base before they change the codes.

**Objectives:**

1. `capture(korrath_radar)`: Capture the Radar Station with an Engineer
2. `destroy_all(korrath)`: Destroy the rest of the Korrath base

**Events:**

1. First infantry on the ridge: They are across the first peak. Korrath has not put a guard up there. Who would walk?
2. Radar Station captured, and the Korrath base is revealed: Oh, that is lovely. I can see all of them, and they are shouting at a dead receiver.
3. An Engineer lost: That was an Engineer. They are easy to replace and hard to apologize to.

**Victory:** We now hear every order Korrath gives in the east. Mostly it is "faster." I have learned a great deal about their digestion as well.

## sirocco_05: Crosswinds

| | |
|---|---|
| Group | C |
| Region | `glasswind` |
| Start | `base` on the east plateau, 3500 credits, a neutral-built `spaceport` under player control that cannot buy yet, 6 `trooper`, 4 `rocket_trooper`, 2 `armored_car` |
| Enemies | `halcyon` waves from the west, first after 4 minutes, then every 3 minutes, growing from 5 to 14 units, by both the north and south roads |
| Maw | on |
| Fails on | `lose(player_spaceport)` |
| If left | 2 more units in every wave |

**Card:** Our new port is almost finished. The Order has noticed.

**Briefing:** This is our port at Glasswind. It is unfinished, uninsured and the most valuable thing we own. The first ship lands in eighteen minutes with enough cargo to keep us solvent for a month. The Order would like to stop it, on principle. They have so many of those. There are two roads up to the plateau and they will use both. Build turrets, keep the power on, and do not let anybody scratch the landing pad.

**Objectives:**

1. `survive(18)`: Protect the Spaceport for 18 minutes
2. `deliver(10000)`, optional, 1000 credits: Harvest 10,000 credits of Solite during the siege

**Events:**

1. After 4 minutes: Here they come, on the northern road, in formation. It really is quite pretty.
2. After 7 minutes: Now the southern road as well. Somebody over there has bought a map.
3. Low power for the first time: The lights are out, and so are the turrets. Another Power Plant, quickly, and put it on my tab.
4. After 17 minutes: I can see the ship. One more minute, and please look prosperous.

**Victory:** The ship is down and the cargo is ours. The captain asked whether the area is safe. I said it has never been safer, and that was true.

## sirocco_06: Someone Else's Furrow

| | |
|---|---|
| Group | C |
| Region | `long_furrow` |
| Start | `base` in the northeast, 3000 credits, 6 `armored_car`, 4 `scout` |
| Enemies | `korrath` `easy`, base in the southwest with 4 Harvesters that are replaced when lost |
| Maw | on |
| Fails on | nothing extra |
| If left | 2 `battle_tank` escort the Korrath Harvesters |

**Card:** Korrath harvests here all day long. It must be exhausting.

**Briefing:** Korrath has laid claim to the Long Furrow, the longest Solite field on the planet. Their tanks are better than ours, so we are not going to fight their tanks. We are going to fight their Harvesters. They are slow, unarmed and terribly expensive. Strike anywhere along the field, then be somewhere else. Eight should be enough to make their accountants cry, and I speak as someone who knows the sound.

**Objectives:**

1. `destroy(korrath_harvester, 8)`: Destroy 8 Korrath Harvesters
2. `deliver(8000)`, optional, 1000 credits: Harvest 8,000 credits of Solite for ourselves

**Events:**

1. First Korrath Harvester destroyed: One. They have already ordered another. Wonderful, let us have that one too.
2. Fourth Korrath Harvester destroyed, and Korrath attacks with 6 units: Four. They have stopped being puzzled and started being angry. Mind your base.
3. The Maw takes a Korrath Harvester: The Maw got one! I am counting it. We are all on the same side here.

**Victory:** Eight. Korrath has pulled out and is calling the Furrow "unprofitable." I have bought it from them for almost nothing. They thanked me.

## sirocco_07: A Quiet Word

| | |
|---|---|
| Group | D |
| Region | `singing_basin` |
| Start | `crawler` in the east, 7000 credits, 4 `battle_tank`, 6 `armored_car`, 6 `trooper` |
| Enemies | `halcyon` `normal`, base in the northwest; `korrath` `normal`, base in the southwest; the two are at war with each other |
| Maw | on |
| Fails on | nothing extra |
| If left | Both enemies start with 1500 more credits |

**Card:** Our two rivals are fighting. It would be rude to interrupt.

**Briefing:** The Order and Korrath are at each other's throats over the Singing Basin, and neither has noticed the third chair at the table. Set up on the eastern rim, quietly. Every tank they lose to each other is one we do not have to buy ammunition for. When one side starts to win, help the other a little. When both are tired, finish it. The Basin will be ours, and each of them will blame the other.

**Objectives:**

1. `destroy_all(halcyon)`: Destroy the Halcyon base
2. `destroy_all(korrath)`: Destroy the Korrath base

**Events:**

1. After 3 minutes: Listen to that. Two armies, very busy, and nobody looking east.
2. Player first attacks either enemy: Well, now they know that we are here. It was nice while it lasted.
3. One enemy destroyed: One gone. The other is going to have a quiet moment to think now. Do not let them.

**Victory:** The Basin sings for us now. I have sent flowers to both headquarters, each with the other one's card.

## sirocco_08: Hostile Takeover

| | |
|---|---|
| Group | D |
| Region | `lantern_shelf` |
| Start | `advanced` base in the northeast, 4500 credits, 4 `battle_tank`, 2 `rocket_truck`, 4 `engineer`, 8 `trooper` |
| Enemies | `halcyon` `normal`, base in the southwest with a `research_center` |
| Maw | on |
| Fails on | `lose(halcyon_research_center)` before objective 1 is done |
| If left | 3 more `cannon_turret` around the Halcyon base |

**Card:** The Order has built something very fine here. We would like it.

**Briefing:** The Order has a splendid base on Lantern Shelf, with a Research Center full of splendid ideas. Building one of those costs a fortune. Walking into one costs an Engineer. Take the Research Center in one piece and bring me the archive index that is locked inside. Then clear the shelf. Soften up the defenses first, and remember that a damaged building is still a building, but a crater is just real estate.

**Objectives:**

1. `capture(halcyon_research_center)`: Capture the Research Center with an Engineer
2. `destroy_all(halcyon)`: Destroy the rest of the Halcyon base
3. `capture(halcyon_heavy_factory)`, optional, 2000 credits: Capture the Heavy Factory as well

**Events:**

1. Research Center below half health: Gently! I want to own it, not inherit it.
2. Research Center captured: We are in. The index is here, cut out with a knife and hidden in a teapot. Honestly, amateurs.
3. Heavy Factory captured: A Heavy Factory too? Today is my birthday. It is not, but I am moving it.

**Victory:** So the Order's own founders sold Ossara three times over. I have never admired anyone more. The original register is still at the Meridian. Whoever holds that book decides what it says.

## sirocco_09: Settlement Day

| | |
|---|---|
| Group | E |
| Region | `meridian` |
| Start | `advanced` base in the east, 6000 credits, 6 `battle_tank`, 2 `turncoat_truck`, 4 `rocket_truck`, 3 `engineer`, 8 `trooper` |
| Enemies | `halcyon` `hard`, base in the northwest with a `palace`; `korrath` `normal`, base in the southwest; both hostile to each other |
| Maw | on |
| Fails on | `lose(record_house)` |

**Card:** The Record House, the register, and everybody who wants it.

**Briefing:** This is the one that counts. The register is in the Record House, in the middle of the Meridian, with an army on either side. Capture the building and never let it burn, because without that book we are merely eleven debts in a nice coat. Then remove both of our rivals. They hate each other almost as much as they hate us, so use that. Your Turncoats will help. The lenders land at sunset. I have booked us a table.

**Objectives:**

1. `capture(record_house)`: Capture the Record House with an Engineer
2. `destroy_all(halcyon)`: Destroy the Halcyon base
3. `destroy_all(korrath)`: Destroy the Korrath base

**Events:**

1. Record House captured, and both enemies attack it with 8 units each: The register is ours. Everybody else has just realized what we were here for.
2. Record House below half health: That building is the entire business plan. Please stop them from shooting it.
3. After 15 minutes, the Halcyon palace power becomes active: The Oathguard are here. They cannot be bought. I tried, and they sent back the check with corrections.
4. One enemy destroyed: One rival left. This is what we call a favorable market.

**Victory:** It is over. I would like to sit down now. In fact, I own the chair.

## Ending

> The Court's clerk opened the register on Settlement Day and found one entry, beautifully written, with the ink almost dry. Ossara belongs to the Sirocco Consortium. The Order rents its own towers from us now, and Korrath pays by the ton. The eleven lenders were delighted to hear that they are our partners. They will be less delighted when they read page nine. You did this, my friend. I have put it in writing, and you know what that is worth.

## Defeat texts

1. > That was expensive. I have listed it under "training." Shall we try again before somebody audits me?
2. > We have lost the ground, the vehicles and my good umbrella. The ground is the only one we can win back.
3. > Everybody has a bad quarter. The trick is to have the next one very quickly.

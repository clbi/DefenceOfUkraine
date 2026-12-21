# Korrath Dominion campaign

Advisor: **Brannoch Dray**, Shift Overseer. See [the campaign design](README.md) for how to read this file.

## Step notes

1. > Dray. Shift Overseer. Back home the furnaces are down to one in three, and it is winter. Solite lights them again. That is the whole job. You dig, I count, they stay warm. Start digging.
2. > Quota met. The Dominion sends you a Light Factory, the Jackal Armored Car and Walls. The Jackal is thin. Ours is less thin. Use it on infantry and leave tanks alone until you have your own.
3. > You have a Radar Station now. You have Cannon Turrets, Rocket Troopers and the Dustrunner. I do not like the Dustrunner. It rattles. But it sees things, and I am tired of being surprised.
4. > Heavy Factory. Bastion Tanks. Repair Pads. This is what we are good at. A tank you repair costs less than a tank you build. Write that on the wall. I did.
5. > Engineers, Rocket Turrets and the Base Crawler. First shipment reached home. Two furnaces in three are lit. The Directorate sent a medal. I asked for gloves.
6. > Hailstorm Launchers and the Skylift. There is talk about the deeds now. The Order's is real. Sirocco's is real. Ours is real. I asked the Directorate what that means. They said dig faster.
7. > Research Center. Breaker Siege Guns. The Directorate has raised the quota again. It is more than the cities need. I did the sum twice. Somebody at home is selling our heat. Keep winning. I will keep counting.
8. > This is the Colossus Tank. It is slow. It costs too much. Nothing stops it. You also get a Spaceport. I found the name of the man who sells our heat. He signed my medal.
9. > You can build a Palace. It launches the Hammerfall missile. It hits hard. It does not always hit what you point at, so point it away from us. One more fight. Then I have a letter to write.

## korrath_01: First Quota

| | |
|---|---|
| Group | A |
| Region | `slagfall` |
| Start | `base` in the center, 1500 credits, 8 `trooper` |
| Enemies | `sirocco` `garrison`: 6 `trooper` at the outer field |
| Maw | off |
| Fails on | `time(18)` |

**Card:** Good rock. Good Solite. Cold morning.

**Briefing:** This is Slagfall. The transport leaves in eighteen minutes. It needs 6,000 credits of Solite on board. Your Harvester does the work, so keep it moving and keep it alive. Build on Foundation Slabs or your buildings crack. Keep more power than you use or everything slows down. One field is inside the basin. The other one is outside, and Sirocco has men there. Remove them.

**Objectives:**

1. `deliver(6000)`: Harvest 6,000 credits of Solite within 18 minutes
2. `destroy(sirocco_trooper, 6)`, optional, 500 credits: Clear the Sirocco squad from the outer field

**Events:**

1. After 1 minute: Slabs first. Then build. I will not say it again. I will, but I will be louder.
2. Low power for the first time: Low power. Everything runs slow. Build another Power Plant.
3. 10 minutes left: Ten minutes to loading. Check the Harvester. Then check it again.

**Victory:** Loaded and gone, on time. One city block gets heat tonight. That is a real place with real people. Next.

## korrath_02: Pipes and Posts

| | |
|---|---|
| Group | B |
| Region | `rustwater` |
| Start | `base` in the south, 2500 credits, 10 `trooper`, 2 `armored_car` |
| Enemies | `halcyon` `garrison`: 3 outposts, each with a `barracks`, 6 `trooper` and 1 `armored_car` |
| Maw | off |
| Fails on | nothing extra |
| If left | 3 more `trooper` at each outpost |

**Card:** We built these pumps. The Order put flags on them.

**Briefing:** Our grandparents built the Rustwater pumps. Then the Order came and put up three outposts to protect the place from us. Take them down, all three. They do not move and they do not talk to each other much, so hit them one at a time with everything you have. Jackals go in front, because rifles hardly scratch them. Troopers go behind. Do not split up. Splitting up is how you lose twice.

**Objectives:**

1. `destroy(halcyon_outpost_west, 1)`: Destroy the western outpost
2. `destroy(halcyon_outpost_center, 1)`: Destroy the central outpost
3. `destroy(halcyon_outpost_east, 1)`: Destroy the eastern outpost

**Events:**

1. First outpost destroyed: One down. They will be awake at the other two now.
2. Second outpost destroyed, and the last one attacks: Two. The last one is coming out to meet you. Saves us the walk.
3. First Halcyon unit seen: White armor in a rust field. They must polish it every day. Imagine having the time.

**Victory:** The pumps are ours again. One of them still has my grandmother's initials on the valve. It still turns.

## korrath_03: The Stranded Column

| | |
|---|---|
| Group | B |
| Region | `singing_basin` |
| Start | `base` on the south rim, 2500 credits, 8 `trooper`, 2 `armored_car`; 5 stranded `armored_car` on a rock in the middle |
| Enemies | `sirocco` `garrison`: 6 `scout` and 2 `armored_car` circling the basin |
| Maw | on |
| Fails on | fewer than 3 stranded `armored_car` left |
| If left | 2 more `armored_car` circle the basin |

**Card:** Five crews on a rock. Something is waiting for them.

**Briefing:** Five Jackal crews are stuck on a rock in the middle of the Singing Basin. There were nine. The thing in the sand got the rest. It is called the Maw. It feels engines. It comes up under you and you are gone, crew and all. It cannot get onto rock. So go from rock to rock, and do not stop on the sand. Bring at least three crews home. Then bring in 4,000 credits, because the quota does not care about any of this. I do.

**Objectives:**

1. `reach(stranded_rock, 1)`: Reach the stranded crews
2. `reach(south_rim, 3 stranded armored_car)`: Bring at least three stranded Jackals back to the south rim
3. `deliver(4000)`: Harvest 4,000 credits of Solite

**Events:**

1. Stranded rock reached: They are alive. They have water for one more day. Get them moving.
2. First sight of the Maw: Ripple in the sand. That is it. Get on rock. Move.
3. A stranded Jackal lost: We lost a crew. I have their names. Get the others out.
4. All five stranded Jackals home: All five. I did not expect five. Good work.

**Victory:** The crews are eating. They have not said much. The Solite is loaded too. I wrote that down second.

## korrath_04: Toll Road

| | |
|---|---|
| Group | C |
| Region | `broken_causeway` |
| Start | `base` in the east, 3000 credits, 3 `battle_tank`, 6 `trooper` |
| Enemies | `halcyon` `easy`, base in the west, with `wall` and 3 `cannon_turret` across the causeway |
| Maw | on |
| Fails on | nothing extra |
| If left | 2 more `cannon_turret` on the causeway |

**Card:** One road west. The Order has built a wall across it.

**Briefing:** There is one road west, and the Order has put a wall across it. There is a base behind the wall. Break both. The causeway is narrow, so they will aim everything at one spot. Tanks go first and take the hits. Pull the damaged ones back to a Repair Pad and send them in again. You can also go around on the sand. It is faster, and something lives there. Your choice. I would use the road.

**Objectives:**

1. `destroy_all(halcyon)`: Destroy the Halcyon base
2. `destroy(causeway_turret, 3)`, optional, 1000 credits: Destroy the three turrets on the causeway

**Events:**

1. First Cannon Turret seen: Turrets behind the wall. They have good crews. Do not come at them one tank at a time.
2. Causeway wall broken: Wall is open. Go through before they fill it.
3. Halcyon Power Plant destroyed: That was a Power Plant. No power, no turrets. Do that again.

**Victory:** The road is open. Ore trucks were rolling within the hour. We left their chapel standing. It was not in the way.

## korrath_05: Deep Furrow

| | |
|---|---|
| Group | C |
| Region | `long_furrow` |
| Start | `base` in the southwest with a `barracks` and a second `power_plant`, 4000 credits, a second `refinery` with a `harvester` at the north end, 4 `battle_tank`, 6 `trooper` |
| Enemies | `sirocco` `easy`, base in the northeast, with a raid every 4 minutes from the third |
| Maw | on |
| Fails on | `lose(player_refinery, both)` |
| If left | Sirocco raids have 2 more units |

**Card:** The longest field on Ossara. Thieves at the far end.

**Briefing:** This is the Long Furrow. One field, end to end, and we have a Refinery at each end of it. The Directorate wants 25,000 credits out of here. Sirocco will not fight you. They will wait for a Harvester to be alone, and then it will be gone. So never leave one alone. Put tanks in the field with them. Build more Harvesters than you think you need. If you find where the thieves sleep, wake them up.

**Objectives:**

1. `deliver(25000)`: Harvest 25,000 credits of Solite
2. `destroy_all(sirocco)`, optional, 1500 credits: Destroy the Sirocco base

**Events:**

1. After 3 minutes: Fast movers in the east. They are looking for a Harvester with nobody next to it.
2. First player Harvester lost: Harvester gone. That is a week of heat for a street. Guard the next one.
3. Player reaches 12500 credits: Halfway. Do not slow down. Halfway is where people slow down.

**Victory:** Twenty-five thousand. I counted it by hand. The scale is new and I do not trust it yet.

## korrath_06: Scorched Ledger

| | |
|---|---|
| Group | C |
| Region | `tallow_fields` |
| Start | `base` on the east shore, 3500 credits, 4 `battle_tank`, 2 `armored_car`, 8 `trooper` |
| Enemies | `sirocco` `easy`, base on the west shore, with 6 `silo` in three guarded groups |
| Maw | on |
| Fails on | `time(30)` |
| If left | The time limit is 3 minutes shorter |

**Card:** Six silos of stolen Solite, waiting for a ship.

**Briefing:** Sirocco has six Storage Silos in the Tallow Fields. What is in them came out of our Harvesters. A ship picks it up in thirty minutes, and we cannot carry it back. So nobody gets it. Burn all six. They stand in three groups with guards at each. You do not need to flatten the whole base. If you have time left over, I will not stop you. Start with the closest pair and do not wait too long to build up.

**Objectives:**

1. `destroy(sirocco_silo, 6)`: Destroy all six Storage Silos within 30 minutes
2. `destroy_all(sirocco)`, optional, 1500 credits: Destroy the rest of the Sirocco base

**Events:**

1. First two silos destroyed: Two silos. That burns blue. I had forgotten.
2. 10 minutes left: Ten minutes until the ship. How many are still standing? Then go.
3. Fifth silo destroyed: One left. They will put everything they have around it.

**Victory:** All six. There was a ledger in the last one, half burned. It lists what Sirocco stole. It also lists what somebody on our side sold them. I am keeping that.

## korrath_07: The Long Climb

| | |
|---|---|
| Group | D |
| Region | `cairn_steps` |
| Start | `advanced` base in the south, 4500 credits, 6 `battle_tank`, 2 `siege_vehicle`, 8 `trooper` |
| Enemies | `halcyon` `normal`, base at the top of the steps, with 6 `cannon_turret` and 2 `rocket_turret` in three lines |
| Maw | off |
| Fails on | nothing extra |
| If left | 2 more `rocket_turret` in the last line |

**Card:** Three lines of turrets, all uphill.

**Briefing:** The Order holds the Cairn Steps. There are three lines of turrets, and all of them shoot downhill. You are at the bottom. So we do this properly. Breaker Siege Guns outrange the turrets. Set them up, break one line, move up, and do it again. The Order will send fast vehicles at the guns, because the guns cannot fight back. Keep tanks beside them. Do not rush. We are not good at rushing.

**Objectives:**

1. `destroy_all(halcyon)`: Destroy the Halcyon base at the top of the Steps
2. `destroy(halcyon_turret, 8)`, optional, 1500 credits: Destroy all eight original turrets

**Events:**

1. First turret line destroyed: First line is gone. Move the guns up. Keep the tanks close.
2. Second turret line destroyed, and Halcyon attacks with 8 vehicles: Second line. They are coming down at us. Let them. It is a long way back up.
3. A Breaker Siege Gun lost: Lost a siege gun. I told you to keep tanks next to it. Now I have told you again.

**Victory:** That is the top. You can see High Vigil from here. It has a lot of windows. All of them are lit, and it is not even dark.

## korrath_08: Due Process

| | |
|---|---|
| Group | D |
| Region | `meridian` |
| Start | `advanced` base in the south, 5000 credits, 6 `battle_tank`, 2 `rocket_truck`, 10 `trooper` |
| Enemies | `halcyon` `normal`, base in the northwest; `sirocco` `normal`, base in the northeast; both hostile to each other |
| Maw | on |
| Fails on | nothing extra |
| If left | Both enemies start with 1500 more credits |

**Card:** The middle of the planet. Stand on it and stay there.

**Briefing:** The Court has sent an observer to the Meridian. The observer will write down who holds the middle. That is all the law there is out here. Take the rock in the center and keep everybody else off it for ten minutes in total. The clock stops when an enemy steps on it, but it does not go back. There are six ways in and you cannot block them all, so block most of them and keep tanks for the rest.

**Objectives:**

1. `hold(meridian_center, 10)`: Hold the center for 10 minutes in total
2. `destroy_all(sirocco)`, optional, 2000 credits: Destroy the Sirocco base

**Events:**

1. Center first held: We are on it. Clock is running. Dig in.
2. 5 minutes held, and both enemies attack the center: Halfway, and both of them know it. Here they come.
3. Center contested for the first time: Enemy on the rock. The clock has stopped. Get them off.
4. 9 minutes held: One minute. Nobody leaves their post.

**Victory:** The observer wrote it down. "Korrath, center, held." Then she asked if we had anything warm to drink. We gave her soup.

## korrath_09: High Vigil

| | |
|---|---|
| Group | E |
| Region | `high_vigil` |
| Start | `advanced` base in the southeast, 6000 credits, 6 `battle_tank`, 2 `colossus_tank`, 2 `siege_vehicle`, 10 `trooper` |
| Enemies | `halcyon` `hard`, base on the plateau with a `palace`; `sirocco` `normal`, lands in the northeast with a `base_crawler` after 12 minutes, hostile to everyone |
| Maw | on |
| Fails on | nothing extra |

**Card:** The Order's seat. The last shift.

**Briefing:** High Vigil. The Order has been up there since before our first furnace. There are two ramps, walls all round, and the Oathguard inside. Tomorrow is Settlement Day. When it comes, we stand up there or the furnaces go out. Bring the Colossus Tanks to the front and follow them in. Build a Palace of your own when you can afford it, and let Hammerfall knock. Sirocco will turn up as well. They always come when somebody else has done the work. Finish them both.

**Objectives:**

1. `destroy_all(halcyon)`: Destroy the Halcyon stronghold
2. `destroy_all(sirocco)`: Destroy the Sirocco forces when they arrive

**Events:**

1. After 12 minutes, Sirocco lands: Sirocco is landing in the northeast. Right on time to rob the winner. Do not let them unpack.
2. After 15 minutes, the Halcyon palace power becomes active: Oathguard on the field. They do not run. Use the heavy guns.
3. Halcyon Palace destroyed: Their Palace is down. No more Oathguard.
4. Halcyon destroyed: High Vigil has fallen. Finish off Sirocco and we can all go inside.

**Victory:** That is it. Engines off. Listen. You can hear the wind.

## Ending

> The Court's clerk asked for our deed. I said it was in a furnace, keeping somebody warm. He looked at who was standing on the ground and wrote it down. Ossara is Korrath's. My letter went home on the first transport, with the ledger and a name. There is a new man at the Directorate now, and the quota is what the cities need and not one ton more. Every furnace is lit. I went and counted. Go home, Commander. Shift is over.

## Defeat texts

1. > We lost. The furnaces do not know that yet. Get up and fix it.
2. > Bad shift. I have had worse. Not many. Go again.
3. > Everything we built there is scrap now. Good. We know how to use scrap.

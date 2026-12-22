---
name: create-map
description: Create a multiplayer map for Sandbreaker or Defence of Ukraine, or change the layout of an existing one, with a recipe that gives every player a fair start.
---

Read `docs/maps.md` first. It holds the file format, the fairness rules and how recipes work.

1. **Settle the idea.** From the request, decide which of the two games, player count, symmetry, theme and the one thing that makes this map play differently from those in `tools/maps/recipes`. Choose what the person left open yourself. Done when you can state that difference in one sentence.

2. **Write the recipe** as `<id>.py` in the recipe folder of the game, starting from the existing recipe with the same symmetry. Names are English. Sandbreaker's are original; maps for Defence of Ukraine carry the name of a real place in Ukraine or Russia. To change an existing map, edit its recipe; if it has none, it was drawn by hand, so edit its JSON and skip the build in step 3.

3. **Build, look, adjust.**
   ```
   python3 tools/maps/mapkit.py build <id>
   python3 tools/maps/mapkit.py preview <id> <scratch folder>/<id>.png
   ```
   Open the picture. The check in step 4 cannot see these, so confirm each one here:
   - the map shows the difference from step 1
   - each base has room to build outwards, and an expansion plateau with crystal near it
   - mountains, or forest and water, form passes worth defending, with no gap that is open by accident
   - Maw spawns, if the game has them, are in open sand, equally far from the bases

4. **Check fairness.**
   ```
   dotnet test tests/Sandbreaker.Simulation.Tests --filter "MapFairness|UkraineMap"
   ```
   Each failure names the rule and the value for each start. Fix the recipe and repeat step 3; the rules stay as they are unless the person asks to change them. Done when every map passes.

5. **Add the texts** `map.<id>.name` and `map.<id>.description` to the text file of the game, listed in `docs/maps.md`. The description is one sentence that tells players what to expect.

6. **Show the person** the preview picture with the name and the difference from step 1. Commit the recipe, the JSON and the texts together.

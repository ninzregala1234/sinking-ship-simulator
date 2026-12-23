# Story mode: plan (approved 2026-12-23, PC only; the iPad link needs a new yes)

**Goal:** three missions with the player as captain, as in `pictures/story`, played on the Voyage sea.

**How:** Story is Voyage with a script. `Story.cs` holds everything that is only words and numbers (captain's name, missions, texts, places on the way, points). `VoyageStory.cs` plays it (partial class Voyage). No new parts in the scene, so no rebuild of Sea.unity is needed.

## Rules
- The captain's name is only in `Story.Captain`.
- Sandbox, War and Voyage must stay the same. Voyage never uses Story's places: `Isles.Scatter` puts the sizes back.
- No new pictures, sounds or models from others.
- Text at most two short lines. Tap to go on.

## Pieces
1. `Isles`: `Put(zone, x, y, size)`, `Through` (red line may cross mines), `Way(from, to, via)`.
2. `Story`: `Begin(mission, chart)`, `Again()`, `Leave()`, `Layout(m)`, `Road(m)`, saved: `story done` (0 to 3), `story best 0..2`.
3. Chart: title Story, three mission names, later ones faded, distance, Set sail.
4. Beats at places on the way: talk, checkpoint, fog, SOS, warships, Bulllen.
5. SOS: come within 260 m and stop, four boats row over, 35 people each. Sailing on is allowed.
6. Points: cargo 1,000, kept safe 500 (100 less for each hole, 200 less for each new try), 5 for each person saved.
7. Sunk: Try again starts at the last checkpoint. Arrived: card with points, then the next mission. After mission 3: War.

## Can go wrong, so tested
- Sail far off the red line: the story goes on, and she can still dock.
- Dock at another island: nothing happens there.
- Sink before the first checkpoint, and after one.
- Badly holed but still floating and slow: Try again is offered.
- Leave to the menu in the middle, then play Voyage and Sandbox: no fog, no warships, zones at normal size.
- iPad size: words do not cover each other.

Test: `StoryWalk.Run("0 1 2")` in Play mode from the main menu, result Temp/sw.txt. Then VoyageWalk, WarWalk, MenuTest, ShipTest.


Built and tested on the PC, 23 December 2026. Next: the user's feedback, then a yes for the iPad link.

# Voyage: plan (approved 2026-12-23, PC only; the iPad link needs a new yes)

What the player does: main menu > Voyage > pick a ship > tap one of 8 islands on the chart > Set sail > steer there. Reach the port and she docks, mended. Sink and you try again from the last port.

How it is made
- One real world. The chart is 1180 x 820, one step on it is 14 m. `Isles.cs` has the 8 islands, the 4 danger zones and one sum for the land (`V`). The chart picture, the hills, the shallows and running aground all use that same sum. The same sum is also in `pictures/voyage/source/art.html` (run `art.ps1`), which draws the chart picture. Change both or neither.
- `Port.cs` was fixed at 0,0. It now has a frame (place and direction), so pier, people, ropes and crashes work at any island. Sandbox and War use the old frame, nothing changes there. `PortIsles.cs` makes the island hills and puts a town at each one.
- `Voyage.cs`: the trip, ice, mines, storm, submarines, aground, fast forward, docking. `VoyageScreen.cs`: chart, round map, words.
- Fast forward 10x is the real sum run faster, and she follows the red line. 100x walks along the red line. Both switch off near danger, shallow water or a port.

Checks: ShipTest, MenuTest, WarWalk still fine; VoyageWalk presses the real buttons through a whole trip; pictures at PC and iPad size.

Built and tested on the PC 2026-12-23. The user added two things: a submarine zone, and every zone in a random place each trip. Isles.Scatter picks the places: never near a port, never under the words on the chart, and all ports can still be reached without crossing a zone. Voyage.New throws four times and keeps the throw with the most dangers on the ways from this port.
- Submarines send one slow torpedo at a time to where she will be if she sails straight. Turning saves her.
- Storm: lightning hits only the sea, the wind turns her. Shallow water: she sticks, no holes, going back frees her.
- Tests in Play mode: VoyageWalk.Run(ship, trips) result Temp/vw.txt, start it on the main menu. VoyageDanger.Run(ship, "graze head mines storm subs turn away shore") result Temp/vd.txt. Pictures voy-*.png in pictures/check; pictures/voyage/source/sheet.ps1 puts them on one sheet.
- On the iPad link since v=9, 2026-12-23. Touch test: webtest plan `voyage`. Not done: speed on a real iPad.

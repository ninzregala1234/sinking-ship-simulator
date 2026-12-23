# Handover, 23 December 2026

Read this first in a new session. Then the project's DESIGN-NOTES.md (library, folder handover-2026-12-22).

## State

Done: Titanic and 16 more ships, ship choice screen, Shipyard, port of Halden, steering, eight attacks (torpedo, bomb, mine, iceberg, storm, ram, boiler, split), rooms inside every ship, walking in 1st person view (a button, off by default), a seabed with a Dive button, damage, flooding, sinking, falling funnels, people, lifeboats, SOS, rescue ship, sound, fast forward, Restart, collisions, realistic people and port.

The user approved the look of the people and the port from sample pictures. They have not yet reviewed them inside the game or on the real iPad. Everything, with split, rooms, seabed and 1st person view, is in the web version on the Wi-Fi iPad link since 23 December, afternoon; with the main menu since v=7 and War since v=8. Voyage since v=9 (see VOYAGE-PLAN.md), Story since v=10. Nothing is online on the internet.

## Folders (`unity game`)

| Folder | What |
|---|---|
| `SinkingShip` | Unity project, Unity 6000.7.1f1, URP. Scene `Assets/Scenes/Sea.unity` |
| `web-build` | Web version on the iPad link |
| `web-new` | Newest web build. Test here, then copy to `web-build` |
| `copies` | Safety copies. `2026-12-23-first-person` is the newest. `web-stage-5` is the web version just before 1st person view, `web-stage-6-before-menu` the one just before the main menu, `web-stage-8-before-voyage` the one just before Voyage, `web-stage-9-before-story` the one just before Story |
| `tools` | Blender 5.2.6 (with MPFB), Python, asset kits. `tools\makers` holds the scripts that made the people and port, the edit helper and the touch test |
| `git-upload` | Older clean copy for the `unity` branch. Does NOT hold stage 3, stage 4, people or port |
| `pictures` | Real game pictures. `new-look` has the newest |

## Build and test

1. Leave Play mode. After code changes: refresh Unity, check the console for errors.
2. `GameBuilder.Build()` makes the scene again. Hand edits in the scene are lost.
3. Press Play, then run `Application.runInBackground = true;`, or the game stops when Unity is not in front.
4. Tests in Play mode, results in `SessionState`: `ShipTest.Run("titanic fletcher")` (ids with spaces, key `st`), `GhostTest.Run(1)` or `(-1)` (things going through each other, key `gt`). Both finish with `END`. In ShipTest, "torpedo False" only means it was still reloading.
   `FleetTest.Run("titanic merrow mine")` (key `ft`, picture `fleet.jpg`): walks through all rooms, splits her, waits for the wreck. `WalkTest.Run()` (returns text; takes 50 s on Orlando II): which rooms can be reached. `Film.Run(ship, attack number, times, eye, speed)` (key `film`): one sheet of pictures over time; set `Film.dive` to go under water. `Gap.Run(8.5f)`: close pictures of the break. `Sheet.Inside(x,y,z, x,y,z, ...)`: pictures from inside the rooms, eye and target in ship space.
5. Pictures: `Snap.Take(name, from[], to[], view)` saves true screen pictures to `pictures\check`. Best for people and port.
6. Web: empty `PlayerPrefs "mine"`, menu `Sinking Ship/5 Make web version`, about 3 minutes, result in key `web`. Then switch the build target back to Windows.
7. Serve: `tools\uv-data\python\cpython-3.13.18-windows-x86_64-none\python.exe -I -m http.server 8123 --bind YOUR-PC-ADDRESS --directory "...\web-build"`. That is the Wi-Fi address, `http://YOUR-PC-ADDRESS:8123`. It works only while the PC is on and the server runs.
8. When copying to `web-build`, raise the `?v=` number in its `index.html`, or the iPad may keep old files. Now 10.
9. Touch test: `tools\makers\webtest\play.py <plan>`, headless Chrome at iPad size. `URL`, `SLOW` (processor slowed), `CDP` (port), `UA` are environment variables. It keeps its Chrome profile in the folder above it.

## How things are set up

- **Ships:** `Fleet.cs` and the ship plan and maker files in `Assets/Ship`. The Titanic is a model; the others are built by code. `ShipMap` holds the shape of the ship in play. Ship space: bow +Z, waterline y 0, x + is her right.
- **People:** `Crowd.cs` decides and draws, `People.shader` moves the bodies. Data in `Assets/Game/People`, made by `tools\makers\folk.py`, read by `Editor/FolkModels.cs`. Three kinds, three detail levels, 15 movements stored in one picture. Number of people drawn at once is limited by `Rows` and `Copies`.
- **Port:** `Port.cs` builds it, `Port.shader` draws it. Data in `Assets/Game/Port`, made by `tools\makers\port_game.py`. Far walls are flat photos; real wall sections show only near the camera. Pier size numbers at the top of `Port.cs` are also the collision shape.
- **Attacks:** `Attack.cs` plus one file each. The player picks the attack, then taps where it hits.
- **Collisions:** `Bulk.cs` holds the big things (ships, iceberg, pier). `Sinking.Collide` decides scrape or hole by speed.
- **Split:** `Flood.cs` holds one or two pieces (`parts`, front half first), each with its own water, tilt and landing. `Halves.cs` (part of Sinking) cuts the model at `Vessel.Cut`, places both halves, and handles the crack, the tear, the lamps and the seabed hits. The back half hangs under the object `Aft`. For a place on the ship always use `ship.World(p)` and `ship.Body(z)`, never `ship.transform`: she may be in two. `Split.cs` is the attack. The torn edge itself is drawn in `Damage.hlsl` (`Torn`).
- **Rooms:** `Interior.cs` is the plan (decks, passages, doors, stairs, exits, what is solid), `RoomMaker.cs` turns the same plan into meshes, `Room.shader` draws the patterns without pictures, `Inside.cs` loads only the pieces that can be seen. Made for walking: `Interior.Step(ref spot, move)` moves a walker with walls, furniture and stairs, `Interior.exits` are the ways to the open deck, and `ship.inner.eye = place` (ship space) loads the rooms round somebody and hides the parts of the ship model that would stick into them (`_Indoors`, `InRoom` in `Damage.hlsl`). Set it back to null when they go outside.
- **1st person view:** `Walker.cs` does it all: button, stick, look, doors, ladders, water. Inside it uses `Interior.Step`; outside it walks on the deck map of the crowd (`Crowd.Plan`). `Walker.On` tells others to keep out (wheel, camera). `Level(z)` is the water height inside. When the water gets to the walker, she returns to the normal view (user's choice, no swimming). `why` says what ended it. Every way out in `Interior.exits` gets a small porch with a door on deck. Push against a rail or edge to climb it (3.4 m, 16 m on cargo ships and tankers).
  Tests: `PersonTest.Run("titanic merrow")` (key `pt`), `PersonSheet.Run(name, level or 99 for deck, x, z, yaw, tip, ...)` and `PersonSheet.Film(name, seconds)` (key `ps`, pictures in `pictures\check`). Web plans: `person`, `person2`.
- **Seabed:** `Seabed.cs` makes it under the wreck. `OrbitCamera.Dive` glides down, `Storm.hlsl` holds the colour of the water (`Sunk`). A ship that sinks whole breaks on the bottom when her second end slams down.
- **Buttons and screens:** `GameBuilder.cs` (play screen), `Harbour.cs` (ship choice, Shipyard).
- **Main menu (design A, Fog, chosen by the user):** `MainMenu.cs`: words, credits (`Thanks.txt`), camera, light. The game starts in it. `MainMenu.Open` says menu or play; every change between them loads the scene again, so no fog can stay. In the menu the ship sails far out (`Sinking.AtSea`). New mode: one line in `Words()`, only when it works. Fog and window lights: `_Mist`, `InMist`, `MistLamps` in `Storm.hlsl`; 0 in play. `OrbitCamera.Still` stops fingers from turning the view.
  Tests: `MenuTest.Run("titanic fletcher mine")` (key `mt`, pictures `check\menu-*.png`). Web plan `menu`. Older tests and web plans that expect to start in play must leave the menu first: `Fleet.Sail(Ships.Now)`, or tap Sandbox and Sail her.
- **War mode (approved by the user 23 December):** `War.cs` is the whole fight: all numbers to tune are at the top (`Reload`, `Range`, `Damage`, `Hard`, `Plan` with the waves, `Levels`). `Foe.cs` is one enemy or ally: how it looks per level, sails and goes down; its hit points, speed and range are in the lists at the top. `WarScreen.cs` is the screen. `War.On` says War is running; `War.Begin(plan, allies)` starts, `War.Leave()` stops. It borrows a ship (`Ships.Borrow`), so the Sandbox choice stays. `ShipMaker(plan, true)` makes the guns as loose parts that turn (`placed`); submarine, bomber and laser cannon are in `ShipMakerWar.cs`. Dive is `ship.dip` and `ship.nose`; `War.Under` keeps funnels, people and boats still meanwhile. In War the `Game`, `Walker` and `Rescue` parts are off. Icons: `Editor/WarPictures.cs`. Sounds: `tools\makers\war_sounds.py`.
  Tests: `WarTest.Run("orlandowar", allies, speed, wave)` plays by itself with one weapon at a time and forgets half of the dives (result in `SinkingShip\Temp\wt.txt`). `WarWalk.Run("press")` or a ship id presses every button, with pictures `check\walk-*.png` (`Temp\ww.txt`). Web plan `war`. Afterwards delete the PlayerPrefs `allies` and `warship`.

## Last test results

- GhostTest with new people: nobody through anyone standing, swimming or in boats. While running, at most 2 people touch for a moment. All saved.
- ShipTest in the new port: Titanic, Olympic, Fletcher sank, all saved, 0 errors, over 420 fps on the PC.
- Web, iPad size, processor slowed 4 times: 58 to 61 fps, one short 148 ms hitch when the rescue ship comes. Starts in 2 to 3 seconds on this PC.
- Not tested with the new people and port: the other 14 ships, the storm and boiler attacks in the web version, and a real iPad. The slowed processor does not copy an iPad's graphics chip or memory.

- Split, rooms, seabed (23 December, PC only): all 17 ships and two made-up Shipyard ships split and come to rest, 0 errors, 260 to 460 fps. WalkTest: every room and every door reached on all 17. All attacks start without errors. Everybody saved after a split and after a bomb plus ram on the Titanic; not measured on the others. 
- 1st person view (23 December): all 17 ships switch on and off, all doors that were placed go in and out, all 30 Titanic stairs up and down, 0 errors. After that one stair to the deck was taken out (it cut through the deck above; rule in `Interior.Doors`), and only Titanic, Lusitania and Orlando II were tested again. Flood, split, bomb, Restart and changing ship while on board work. Web at iPad size with touch: 60 fps, also with the processor slowed 4 times. Not tested: a real iPad.

- Main menu (23 December): Titanic, Lusitania, Fletcher, Seawise, Orlando II and a Shipyard ship: menu, Sandbox, sail, Restart, back, 0 errors. ShipTest after it: Titanic and Fletcher sank, all saved. Web at iPad size, processor slowed 4 times: 60 fps in menu and port. On the Wi-Fi iPad link since 23 December, 13:55 (v=7). Not tested: a real iPad.

- War (23 December): all 6 waves play through; after the last tuning (`Hard` 1.1, `Repair` .5) the test player wins with all dives, and narrowly when it forgets half. Buttons pressed with Orlando War II, Fletcher, Bismarck, Yamato, Iowa, 0 errors. MenuTest and ShipTest (Titanic, Fletcher) still pass. Web at iPad size with touch, 8 allies, processor slowed 4 times: 60 fps in all waves tried (1 to 6). On the Wi-Fi iPad link since 23 December, about 15:15 (v=8); the version before it is `copies\web-stage-7-before-war`. Web plans `war` and `boss` (`War.Jump` goes to a wave). Not tested: a real iPad, sounds by ear, Shipyard ships in War.

## Known bugs

- Cargo ships and tankers have rooms only in the deckhouse and below in the hold.

- 1st person view: about 460 m2 of the Titanic's open deck (part of the bow, the stern strip) and about 1,000 m2 on Merrow cannot be walked to. Four of Merrow's six ways out, two of Seawise's eight and one of Orlando II's thirty have no door on deck. You cannot walk on the pier.
- Short hitch when the rescue ship appears.
- Running people can touch for a moment on narrow decks.
- Fixed here, but good to know: building the scene after playing a small ship used to save a wrong Titanic map. `ShipMap.Titanic()` now resets the size first. The map file must be 164,590 bytes.

## Story mode (23 December, on the iPad link since v=10)

- "Story" on the main menu. Three missions on the Voyage map. Words, places, dangers and points are all in `Assets/Game/Story.cs`; the captain has the player's own name: asked when Story starts the first time, changed on the Story map, kept on the device (PlayerPrefs `captain`), just "Captain" when empty. In the words write `Captain *`. The box is in `VoyageName.cs`, for the web in `Plugins/NameBox.jslib`. No real people's names in the project. What happens at sea (fog, SOS, warships, Bulllen, talk strip, card) is in `VoyageStory.cs`.
- Test: `StoryWalk.Run("0 1 2")`, also `sink pass away`. Start in Play mode on the main menu, result in `SinkingShip/Temp/sw.txt`, ends with `END`, about 1.5 to 2.5 minutes for each word. Pictures `check\tale-*.png`. Afterwards delete the PlayerPrefs `story done`, `story best 0` to `2`, `voyage ship`, `captain`.
- Tested: all three missions, sinking and Try again, sailing past the SOS, leaving in the middle, 0 errors. Main menu, War, Voyage and ShipTest still fine. Web at iPad size: Story, War and Voyage about 60 fps, Story also with the processor slowed 4 times, typing a name works. Web plans `story`, `after`. Open the test page with `?t=` and a new number, or Chrome keeps the old index.html. The keys of the name box are kept from Unity by a script in `WebGLTemplates/Ship/index.html`. Not tested: a real iPad and its keyboard.
## Credits

`CREDITS.md` (copy in `SinkingShip/Assets`). CC BY makers are also named on the web loading screen. The bowler hat's exact CC BY version was not noted: check it before going online. Do not use `jujube_newsboy_cap` (AGPL).

## Left to do

1. User looks at the new people and port on the iPad.
2. User tries 1st person view, split, rooms and seabed on the iPad. After everything is in, the user wants a round of optimising (no lag).
3. Stages 5 and 6, "Bulllen" boss ship, laser firing, captain voice (old British sea captain).
4. New clean copy for git branch `unity`, never main. Needs the user's yes. Leave out the Unity-MCP package and settings, and the PC user name.

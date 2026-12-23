# Handover, 23 December 2026

Read this first in a new session. Then the project's DESIGN-NOTES.md (library, folder handover-2026-12-22).

## State

Done: Titanic and 16 more ships, ship choice screen, Shipyard, port of Halden, steering, eight attacks (torpedo, bomb, mine, iceberg, storm, ram, boiler, split), rooms inside every ship, walking in 1st person view (a button, off by default), a seabed with a Dive button, damage, flooding, sinking, falling funnels, people, lifeboats, SOS, rescue ship, sound, fast forward, Restart, collisions, realistic people and port.

The user approved the look of the people and the port from sample pictures. They have not yet reviewed them inside the game or on the real iPad. Everything, with split, rooms, seabed and 1st person view, is in the web version on the Wi-Fi iPad link since 23 December, afternoon; with the main menu since v=7 and War since v=8. Voyage since v=9 (see VOYAGE-PLAN.md), Story since v=10, weather and endless War since v=11, salvage and the Android sideways screen since v=12, the two-player battle since v=13. Nothing is online on the internet.

## Folders (`YOUR-FOLDER\unity game`)

| Folder | What |
|---|---|
| `SinkingShip` | Unity project, Unity 6000.7.1f1, URP. Scene `Assets/Scenes/Sea.unity` |
| `web-build` | Web version on the iPad link |
| `web-new` | Older web build (weather). `web-battle` is the newest |
| `copies` | Safety copies. `2026-12-24-before-battle` is the newest. `web-stage-5` is the web version just before 1st person view, `web-stage-6-before-menu` the one just before the main menu, `web-stage-8-before-voyage` the one just before Voyage, `web-stage-9-before-story` the one just before Story, `web-stage-10-before-weather-endless` the one just before weather and endless War, `web-stage-11-before-salvage` the one just before salvage, `web-stage-12-before-battle` the one just before the two-player battle |
| `tools` | Blender 5.2.6 (with MPFB), Python, asset kits. `tools\makers` holds the scripts that made the people and port, the edit helper and the touch test |
| `git-upload` | Clean copies for the `unity` branch. Newest: `unity-version-5` (24 December, everything up to and with the Android code) |
| `web-check` | Web build made only to check that the Android changes did not break the web. Not on the link |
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
8. When copying to `web-build`, raise the `?v=` number in its `index.html`, or the iPad may keep old files. Now 14, with the files of `web-fast` (13 is kept in `copies/web-stage-13-before-speed`).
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
  Tests: `WarTest.Run("orlandowar", allies, speed, wave)` plays by itself with one weapon at a time and forgets half of the dives (see also "Endless waves in War"; result in `SinkingShip\Temp\wt.txt`). `WarWalk.Run("press")` or a ship id presses every button, with pictures `check\walk-*.png` (`Temp\ww.txt`). Web plan `war`. Afterwards delete the PlayerPrefs `allies` and `warship`.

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
## Big weather (23 December, on the iPad link since v=11)

- Attack list: "Storm" became "Weather", which opens Storm, Typhoon, Rogue wave, Tsunami. Icons `List_Weather`, `List_Typhoon`, `List_Rogue`, `List_Tsunami` are our own.
- **Sea:** `Waves.swell` (0 to 1) is the typhoon sea, `Waves.giant` one giant wave on top. Both are in `Waves.cs` (ship, boats, people) and in the shaders (`Sea/Roll.hlsl`, `Ocean.shader`): change both together. The calm eye is `_Eye` in `Sky.shader`.
- **Ship:** big waves count at real size, small ones stay boosted (`ShipFloat`). Things on board ask `Sinking.Above` if they are under water, so a passing wave does not drop funnels.
- **Game:** `BigSea.cs` (shared), `Typhoon.cs` (first side, eye, second side, 150 s), `Rogue.cs` (bow on she lives, side on she floods and can lose funnels), `Tsunami.cs` (in port: sea drains, mud, wave, pier; near a coast a breaking wave; far out a gentle lift). `Notice.cs` is the small text at the top in Sandbox.
- **Voyage, never Story:** `Voyage.Fate()` holds the chances per trip: the storm is a typhoon 45 %, then a rogue wave in it 50 %, tsunami near a port 12 %. The typhoon is half as hard there. `Voyage.Tempt(typhoon, rogue, tsunami)` sets them for a test.
- Tests: `WeatherTest.Run("titanic", "rogue-side rogue-bow rogue-port typhoon-side typhoon-bow typhoon-port tsunami tsunami-sea", 4, true)` (key `wt`, pictures in the Temp folder), `VoyageDanger.Run("titanic", "tsunami rogue typhoon storm")` (`Temp/vd.txt`). They change the PlayerPrefs `ship` and `voyage ship` and `Sinking.AtSea`.
- Safety copy from before: `copies/2026-12-23-before-weather`.
- **Sound:** `Sounds.Even` turns everything down together when many loud sounds play at once (`Sounds.Most`). `SoundTest.Run(seconds)` (key `snd`) adds up the real sound files, also when muted. **The user wants no sound from tests:** in Unity `EditorUtility.audioMasterMute = true` (it is on now; the "Mute Audio" button of the Game window), and `play.py` starts Chrome muted. The game itself keeps its sound.
- Tested (23 December, PC): Titanic and Fletcher in the weathers, breaking in half in a typhoon, Restart, the buttons, all three in Voyage; MenuTest, ShipTest, WarWalk, StoryWalk 0 1 2 and VoyageWalk still pass, 0 errors. Web at iPad size, processor slowed 4 times: see the last line. Web plans `weather` (tsunami), `weather2` (typhoon, rogue wave). Not tested: other ships, Shipyard ships, a real iPad, sounds by ear.
- Web speed, processor slowed 4 times: tsunami 59 to 60 fps, typhoon with a rogue wave 58 to 59 fps, slowest single frame 104 ms. On the iPad link since v=11.

## Endless waves in War (23 December, on the iPad link since v=11)

- War has no last wave any more. `Raid.cs` holds who comes in each wave, level, strength (`Even`, `Growth`: from wave 11 on each wave has 6 % more hit points and damage) and the best wave (PlayerPrefs `best wave`, saved when a wave starts). Never more than 7 enemies at once, for the iPad.
- Mini Bulllens alone in 5, 15, 25...; Bulllen in 10, 20, 30..., from 20 on with Mini Bulllens. Old "You won the war" screen is gone; after Bulllen it says "Bulllen is beaten" and goes on.
- Lost allies come back and the others are mended after every 5th wave (`War.Muster`). "Try again" starts the same wave again with full hit points. "More rockets", "Faster loading" and "Repair crew" can be taken 6, 6 and 8 times (`Full`).
- Best wave shows on the ship choice, at the top in the fight, and when the ship is lost.
- Tests: `RaidTest.Run()` checks the list of waves, no Play mode needed, returns "ok". `WarTest.Run(ship, allies, speed, wave, pictures, until)` now ends when the ship is lost or at wave `until`. The test player gets to wave 14 or 15 with Orlando War II and Fletcher. Afterwards also delete the PlayerPrefs `best wave`.
- `WebBuilder.To("folder")` makes a web version in another folder. `web-endless` holds this version; `web-new` holds only the weather.
- Safety copy from before: `copies/2026-12-23-before-endless`.
- Tested (23 December, PC): RaidTest, WarTest with Orlando War II and Fletcher, WarWalk, MenuTest, 0 errors. Web at iPad size, processor slowed 4 times, 8 allies: 52 to 60 fps in waves 5, 14, 20, 24, 25; now and then one short hitch (190 to 510 ms seen three times, cause not found). Web plans `endless`, `endless2`. Not tested: a real iPad, other ships, StoryWalk and ShipTest after this change.

## Credits

`CREDITS.md` (copy in `SinkingShip/Assets`). CC BY makers are also named on the web loading screen. The makers give no CC BY version for the bowler hat and two hair styles; the credits say so. All sounds come from our own scripts (`tools/ship/sounds.py`, `tools/makers/war_sounds.py`). The licence of the Federo letters lies next to the web version's `index.html`. Do not use `jujube_newsboy_cap` (AGPL).

## Left to do

1. User looks at the new people and port on the iPad.
2. User tries 1st person view, split, rooms and seabed on the iPad. After everything is in, the user wants a round of optimising (no lag).
3. Stages 5 and 6, "Bulllen" boss ship, laser firing, captain voice (old British sea captain).
4. Clean copy for git branch `unity`, never main: `python -I tools/makers/pack.py scan`, then `pack.py make 6` (next number). It leaves out the Unity-MCP package and settings and cleans names and addresses, also in the FBX files. Pushing needs the user's yes.
5. When the user says the iPad test is over: stop the servers, and mention the firewall rule "python.exe Allow Public".

## Salvage and sideways screen (24 December)

- **Salvage** (`Game/Salvage.cs` the film, `Game/SalvageKit.cs` the shapes, `Ship/Age.hlsl` rust, moss and barnacles, `Game/DockWater.shader`). Sandbox only. Button "Call salvage ship" when both halves lie on the seabed. Parts: arrive, divers, years, bow, stern, dock, launch; about 100 seconds, Skip goes to the next part. While it runs Sinking, ShipFloat, Crowd, Rescue and OrbitCamera are off and the buttons are hidden; `Finish()` puts it all back and she sails on before Halden with full ahead. If a part hangs for 6 seconds the film stops itself (that path was never seen happening and is not tested).
- Shader globals: `_Age` 0..1, `_Old` (how far the new steel is), `_AgeNoise` (3D picture, made at the first salvage), `_DryDock` (no sea inside the dock). All must be 0 in normal play.
- **Titanic's last funnel:** in the model its shell was part of the stern, so it stayed up when the funnel fell. `Editor/OneFunnel.cs` makes `Ship/Hull_Stern.asset`, `Funnel_4.asset` and `Funnel_4_Wires.asset` with the shell on the right piece; `GameBuilder.Build()` puts them on the ship. After changing `Titanic.fbx`, delete those three files and build the scene again.
- Tests: `SalvageTest.Run("titanic fletcher:skip")` in Play mode, key `sv`, pictures `check\sv_*`. After the colon: `skip`, `twice`, `none` (no funnels), `whole` (not torn first), `storm`. Web plan `salvage`. `Salvage.TestTear` breaks her at once, for the web test. Careful with SendMessage names: it also calls private methods with the same name on other parts of "Game".
- **Sideways screen** for Android, in the web template: upright shows "Turn your device sideways", a tap asks for full screen and landscape. Web plans `sideways`, `side2`. Not tested on a real Android device.
- `SinkingShip/Assets/Editor/Preview` holds the old preview code, not used by the game. Safety copy from before: `copies/2026-12-24-before-salvage`.
- On the iPad link since 24 December, 01:15 (v=12, files of `web-salvage`). Tested on the PC: Titanic, Fletcher, Orlando II, Olympic, a Shipyard ship, a ship without funnels, a storm, twice in a row, Skip in every part, Restart; ShipTest, MenuTest, WarWalk, VoyageWalk and StoryWalk 0 1 2, 0 errors. Web at iPad size, processor slowed 4 times: 60 fps in every part. Not tested: a real iPad, a real Android device.

## Two players (24 December, on the Wi-Fi link since v=13)

- "Two players" on the main menu: two devices on the home Wi-Fi, one battle. Each picks one of five warships or the submarine and taps Ready; it starts when both are ready. Afterwards "Fight again" (both must tap it) or Menu.
- **The message passer must run on the PC**, next to the web server, or the game says "No answer". Start it from the folder `unity game`:
  `tools\uv-data\python\cpython-3.13.18-windows-x86_64-none\python.exe -I -u tools\battle\battle_server.py 127.0.0.1 YOUR-PC-ADDRESS`
  Port 8125, home network only, one battle at a time. It passes on only short rows of numbers, so names never leave a device. It lets in only pages served by this PC, and drops a player who is silent for 15 s. If the PC gets another Wi-Fi address, change the addresses. Nothing in the firewall or router was changed.
- **Code:** `Game/WarDuel.cs` (part of `War`: the whole battle, numbers to tune at the top: `Life` hit points per ship, `Apart` distance at the start, `Pace` and `Bends` sailing and turning, `TorpFast`, `AirFor` seconds under water, `Silence`), `Game/HarbourDuel.cs` (ship choice and waiting), `Game/Wire.cs` and `Plugins/Wire.jslib` (the line). Each device sails its own ship and sends it 12 times a second. The first player in counts hits and hit points for both. Small hooks in `War`, `WarScreen`, `Foe` (`Kind.Rival`), `Sinking.Nimble`, `Harbour`, `MainMenu`.
- **Choices that are easy to change:** menu line "Two players"; no Shipyard ships; minigun left out; submarine has torpedo, guns and rockets, only torpedoes under water, 45 s of air; torpedoes go straight and can be dodged.
- **Menu moved up:** five lines now, each 84 px higher than before at iPad size: Story 398, Sandbox 482, War 566, Voyage 650, Two players 733. Older web plans tap one line too low. `modes.plan` has the new places.
- **Tests:** `tools\battle\test_server.py` (nobody may be in a battle). `tools\makers\webtest\two.py <ship A> <ship B> [again|leave|hands|alone]`: two muted Chrome windows (`URL`, `SLOW`; ships 0 Orlando War II, 1 Bismarck, 5 submarine; an earlier choice in the Chrome profile can move the row, so look at the picture `1-ship`). In Unity: `tools\battle\bot.py <ship> <seconds>` with `DuelTest.Run(ship, seconds)` in Play mode (`Temp/du.txt`). Afterwards delete the PlayerPrefs `duel ship`.
- Tested (24 December, PC): two windows at iPad size, whole fights: Bismarck against submarine (twice, with Fight again), Orlando War II against Bismarck (twice, processor slowed 4 times), Orlando War II against submarine through the real Wi-Fi address: about 60 fps, 0 errors, both devices agreed on the hit points every time. Also leaving in the middle, no message passer, the real buttons (torpedo, weapons, dive, speed). Old modes after it: MenuTest, RaidTest, WarTest to wave 5, WarWalk, VoyageWalk, StoryWalk 0 1 2, ShipTest, 0 errors. Start Play mode again between StoryWalk and ShipTest: Story stays open and disturbs it.
- Not tested: a real iPad, two real devices, weak Wi-Fi, sounds by ear, whole fights with Yamato, Iowa and Fletcher.

## Speed (24 December, on the Wi-Fi link since v=14)
All numbers: this PC, Chrome in iPad size, processor slowed 4 times. **Not tested on a real iPad.**

| | v=13 | v=14 |
|---|---|---|
| Download | 61 MB | 47 MB |
| First start / later starts | 2.4 s / 2.4 s | about 7.5 s / 2.8 s (this PC, full speed) |
| First second in the menu, longest stop | 0.32 to 0.38 s | 0.02 s |
| Torpedo, longest stop | 0.71 s | 0.17 s |
| Boiler | 0.81 s | 0.10 s |
| Endless War, longest stop in 75 s | 0.40 s | 0.05 s |
| Typhoon / tsunami | 0.13 / 0.18 s | 0.07 / 0.03 s |
| Set sail in Voyage | 0.20 s | 0.10 s |
| Loading a ship | 0.31 to 3.8 s | 0.30 to 0.87 s |
| Salvage film with Orlando 2 | 3.6 s | 0.11 s |
| Frames | 51 to 60 | 58 to 60 |

What was done:
- **Shaders ready before the start.** The stops were the browser making shaders on first use. `Game/Warm.shadervariants` lists them and is a preloaded shader (set by `WebBuilder`). After a new shader or keyword, add it to that list by hand (pass ScriptableRenderPipeline; ShadowCaster for shadows). `Warmer.Run()` in Play mode plays everything and shows what was used, but it overwrites the list, also with Unity's own shaders: do not keep those. This makes the first start longer; the browser keeps the result for later starts.
- **One set of shadow shaders.** When nothing in view had a shadow, Unity made a second set of all shaders in the middle of the game (1 to 3 s stop, in the salvage film, and probably the old rare stop in War). Our shaders now always use `_MAIN_LIGHT_SHADOWS_CASCADE`.
- **Lighter noise.** `Lump()` in `Ship/Damage.hlsl` reads a small 3D picture from `Ship/Grain.cs` instead of long sums. The woods on the hills lie in other places than before.
- **Smaller pictures.** Buttons are in one atlas (`Game/Buttons.spriteatlasv2`, new button pictures must be added there), the Voyage chart is 2048x2048, the sky is ASTC on the web.
- **`Game/Smooth.cs`**, web only: under about 48 frames for 5 seconds the 3D picture gets a little less sharp; when that does not help it goes back and stays.
- **Colour step.** The web version never had bloom and tone mapping: they were stripped out by accident. After the changes they came back and the sea turned dark. `WebLook` in `WebBuilder.cs` now switches them off for the web, so it looks like v=13. In the Unity editor they are still on, so the editor looks darker than the web.

Measure again: `tools/makers/webtest/speed.py <web folder> <part> [slow]` (start ships1 ships2 attacks weather war voyage salvage). It drives `Game/Probe.cs`, which has no button. Shader stops only show with `--disable-gpu-shader-disk-cache` (in `play.py`).

Seen, not changed: in ShipTest one person on Orlando 2 was still sitting in a boat after 10 minutes of game time; the sinking itself was fine.

## Android test file (24 December): code ready, NO install file yet

- **Blocked on one thing only the user can do:** Unity has no Android part on this PC, and Unity Hub asks to accept Google's Android SDK licence for it. Unity Hub, Installs, 6000.7.1f1, Manage, Add modules, tick Android Build Support with both parts under it (OpenJDK, Android SDK & NDK Tools), read and accept, Install. About 3 GB, free. Close Unity first. Windows may ask for permission too.
- **After that:** menu `Sinking Ship/6 Make Android test file` (`Editor/AndroidBuilder.cs`), result in SessionState `apk`, file `android\SinkingShip.apk`. The first time takes long. Then switch the target back to Windows. Empty `PlayerPrefs "mine"` is not needed for the APK: PlayerPrefs stay on this PC.
- Set already: name Sinking Ship, `com.sinkingshipgame.app`, sideways only, 64-bit, ASTC, web look (`WebLook`), `Smooth` (picture gets softer when the device is slow), 60 fps, screen stays on. Icon `Editor/Icon.png` is a picture from the game; it is put on only while the APK is made, else the web version grows by 0.5 MB.
- **Signing:** the test key that the Android tools make themselves in the user's own folder, `.android\debug.keystore`. It does not exist yet, and it is outside the project and the packs. Google Play needs an own key later.
- **Two players on Android:** the app does not know where the PC is, so `Wire.Find` calls "SHIP?" over the home Wi-Fi (UDP 8125) and `battle_server.py` answers "SHIP!". No PC: after about 3 seconds "No answer. This works on the home Wi-Fi while the PC is on".
- Tested in Unity on the PC only: PC found, PC not found. The Android build itself has never been made, so nothing here is tested on Android. To look at on a real device: colours, speed, typing the captain's name, the back button (does nothing now), two players over Wi-Fi.
- Web build after these changes: starts, menu and sailing 60 fps at 4x slowed processor, 0 errors. The link still has v=14.
- Safety copy from before: `copies/2026-12-24-before-android-assets` and `-settings`.

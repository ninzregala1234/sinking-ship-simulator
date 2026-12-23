# Main menu and Sandbox: plan

User chose design **A, Fog** on 23 December 2026. Picture: `pictures\menu\A-fog.jpg`. Match it.
Wait with the Unity Editor and `SinkingShip` until 1st person view is finished. Re-read the files named here first: that work may have changed them.

## What the player sees

- Game starts on the menu: open sea in pale grey fog, the last picked ship with lit windows, slow swell, title and words in Federo, dark ink `#1b2a30`.
- Left: Sandbox, and later War, Story, Voyage. Hide each until it works. Words only, no boxes. Touch area at least 84 high and 300 wide.
- Top right: Shipyard, Sound on / Sound off, Credits.
- Sandbox: opens the ship choice (`Harbour.Show`). Sail starts play at Halden in fine weather, as now. Close goes back to the menu.
- Shipyard: opens `Harbour.Build(null)`. Close goes back to the menu.
- Credits: same fog, one scrolling text from `CREDITS.md`, Back at the top. CC BY makers first.
- In play: one Menu button in the top row. Restart stays in play and must not show the menu.

## How to build

1. **Fog.** New global `_Mist` (0 to 1) in `Storm.hlsl`, next to `_Storm`, with `Mist(colour, world)`: fog by distance, thicker near the sea and to the left of the view, slow drift from two cheap noise samples. Call it last in Sky, Ocean, Ship, ShipPaint, Blaze and Port shaders, like `Sunk`. Skip the work when `_Mist` is 0, so play costs nothing extra. No full-screen effect: too heavy for the iPad.
2. **Light.** Softer, greyer sun and ambient while `_Mist` is up, same way as `Storm.Look()`. Storm also sets these: only one may write at a time. `Storm.Clear()` puts fine weather back.
3. **Lit windows.** `ShipPaint.shader` already knows its windows (`in_`) and portholes (`hole`): add warm light there times `_Mist`, about one in five dark. The Titanic is a model with pictures, so check how its windows are drawn; if there is no mask, one small mesh of lamp points along her sides, following `ShipMap`.
4. **Place.** Ship on open sea away from Halden, camera fixed so she sits right of the middle at both 4:3 and wide screens. No steering, attacks, people panic or play sounds. Quiet sea sound only.
5. **Screen.** New `MainMenu.cs`, made by `GameBuilder.cs`. Reuse the small parts and `Curtain` of `Harbour.cs`. A static flag tells a reload whether to show the menu or play (`Fleet.Sail` reloads the scene).
6. **Font.** Federo, SIL Open Font License, from Google Fonts. User said yes on 23 December 2026. Downloaded to `tools\federo`, licence checked: SIL OFL 1.1, Copyright 2011 Cyreal (www.cyreal.org), reserved name "Federo". Copy the font and `OFL.txt` into `Assets/Game/Font`, do not change or rename the font, and add it to both `CREDITS.md` files.

## Check before saying done

- Real picture next to `A-fog.jpg`, at 1180 x 820 and a wide screen.
- Titanic, one built liner, one warship, one saved Shipyard ship as menu ship.
- Start with saved Shipyard ships in storage, and with none.
- Menu, Sandbox, sail, sink, Restart, Menu, another ship. No fog left in play. Storm attack still looks the same after the menu.
- `ShipTest` on two ships, 0 console errors.
- Web build at iPad size with slowed processor: speed no worse than 58 fps. A real iPad test is the user's.
- Nothing online or to git without a yes.

# Salvage: plan (24 December 2026). Built and tested, see the last section of HANDOVER.md.

Pictures (the approved look): `pictures/salvage` 1 to 4. Safety copy: `copies/2026-12-24-before-salvage`.

**Goal:** in Sandbox, raise a wreck and restore her, as a film of about a minute with a Skip button.

**How:** `Assets/Game/Salvage.cs` runs the film. While it runs the normal parts (Sinking, ShipFloat, Crowd, Rescue, OrbitCamera) are switched off and the normal buttons are hidden; at the end, or when anything goes wrong, `Finish()` puts all of it back. `Assets/Game/SalvageKit.cs` makes the shapes (cranes, divers, dock) when they are needed, and they are destroyed after.

**Rules:** Sandbox only (not War, Voyage, Story, main menu, first person view). Every ship, also Shipyard ships and ships without funnels. No cost when it does not run. No new downloads.

Steps
1. Ageing: `Ship/Age.hlsl`, used by `Ship.shader`, `ShipPaint.shader` and `Wound.shader`. One small 3D noise picture (made in the game) instead of sums, so it is light enough for the iPad.
2. Button "Call salvage ship" once both halves lie on the seabed. The ship arrives (site: 0, 0, 1700, far out before Halden), divers go down to the wreck.
3. Black screen "10 years later", the old wreck.
4. Two cranes lift the front part, then the back part.
5. Dry dock beside the pier: new steel and paint run from bow to stern, the gantry crane sets the funnels that are missing.
6. The dock fills, the gate sinks, she sails out. Then normal play with the whole ship.

Skip goes to the next part of the film.

What could go wrong, and is tested: Skip pressed at every stage; ship sunk at the pier; ship sunk in a storm; fast forward on; ship with no funnel, one funnel, five funnels; the smallest and the largest ship; a Shipyard ship; Restart after the film; sinking her again and a second salvage.

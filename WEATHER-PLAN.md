# Big weather: plan (approved 2026-12-23, "go ahead")

Pictures: `pictures/weather/`. Safety copy: `copies/2026-12-23-before-weather/`. Nothing goes on the iPad link without a yes.

1. **Sea** - `Waves.cs`, `Sea/Roll.hlsl`, `Ocean.shader`, `Storm.hlsl`, `Sky.shader`. `Waves.swell` 0..1 = typhoon waves. `Waves.Giant` = one giant wave on top. The ship (`ShipFloat`) rides big waves at their real size, small waves stay boosted. Funnels, people and hanging boats ask the flooding, not a passing wave, if they are under water (`Sinking.Above`).
2. **Rogue wave** (`Game/Rogue.cs`) - one wave, about 39 s to turn. Beam-on: heavy roll, holes, funnels, people overboard. Bow-on: spray and a little water.
3. **Typhoon** (`Game/Typhoon.cs`) - first side, calm eye, second side, about 145 s. Drives Storm. Breaks windows, lets in water slowly (`Flood.Wash`).
4. **Tsunami** (`Game/Tsunami.cs`) - in port: sea drains, she lies on the mud, wave, she ends on the pier. Near a coast: a breaking wave. Far out: a gentle lift.
5. **Sandbox** - Storm becomes Weather, opens Storm, Typhoon, Rogue wave, Tsunami.
6. **Voyage** (not Story) - storm area can be a typhoon, sometimes a rogue wave inside; tsunami is rare, near ports, never on the pier.
7. **Tests** - big and small ship, old modes, Restart clears all, speed at iPad size.

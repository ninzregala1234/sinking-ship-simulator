using UnityEngine;

/// She breaks in two: steel groans, a crack runs down from the top deck, then the keel snaps and each half sinks by itself.
public class Split : Attack
{
    const float Long = 3.4f; float t = -1, spark; bool groaned;

    public override bool Launch(Vector3 at, bool onShip, float side)
    {
        if (t >= 0 || ship.Broken || ship.flood.y < -Vessel.Height * .55f) return false; t = spark = 0; groaned = false; Sounds.Play("Groan_1", ship.World(0, 5, Vessel.Cut), 1.2f, .8f); return true;
    }

    void Update()
    {
        if (t < 0) return; float dt = Time.deltaTime, z = Vessel.Cut; t += dt; float k = Mathf.Clamp01(t / Long), run = Smooth((k - .12f) / .88f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .15f + .5f * k); if (!groaned && k > .45f) { groaned = true; Sounds.Play("Groan_3", ship.World(0, 5, z), 1.3f, .75f); }
        ship.Crack(run); float top = ShipMap.Deck(0, z), foot = Mathf.Lerp(top, -2, run);
        for (int s = -1; s <= 1; s += 2) effects.Grind(ship.World(s * ShipMap.Half(foot, z), foot, z), ship.transform.right * s, ship.Velocity, dt * .5f);          // sparks where the steel gives way
        for (spark += dt * 26; spark > 1; spark--) { float x = Random.Range(-1f, 1f) * ShipMap.Half(top - 1, z), y = ShipMap.Deck(x, z); effects.Smoke(ship.World(x, y, z), Vector3.up * Random.Range(2f, 7f) + ship.Velocity, Random.Range(2f, 5f), Random.Range(1.5f, 3.5f)); }
        if (k < 1) return;

        t = -1; Vector3 deck = ship.World(0, top, z), up = ship.transform.up, drift = ship.Velocity; effects.Crash(deck, up, drift, 1.7f); Sounds.Play("Blast", deck, .8f, .7f); Sounds.Play("Groan_2", deck, 1.2f, .7f, .5f); OrbitCamera.shake = 1.5f;
        for (int s = -1; s <= 1; s += 2) { Vector3 w = ship.World(s * ShipMap.Half(1, z), 1, z), r = ship.transform.right * s; effects.Splash(w + r * 3, 1.5f); effects.Crash(ship.World(s * ShipMap.Half(6, z), 6, z), r, drift, .8f); }
        for (int i = 0; i < 60; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); effects.Steam(ship.World(Random.Range(-8f, 8f), Random.Range(-1f, top), z), d * Random.Range(5f, 20f) + drift, Random.Range(5f, 12f), Random.Range(3f, 7f)); }          // the boilers lose their steam
        ship.Snap(); for (int h = 0; h < 2; h++) effects.Burn(ship.Body(z - h), new Vector3((h * 2 - 1) * 5, Mathf.Lerp(Vessel.Side, top, .3f), z + (h == 0 ? 6 : -6)), 1.8f, 45, false);
    }
    public override void Clear() { t = -1; }
}
using UnityEngine;

/// The boilers blow up inside her: steam first, then the deck and both sides burst outward and the two middle funnels come down.
public class Boiler : Attack
{
    static float Z { get { return Vessel.BoilerZ; } } float left = -1, puff; float side; bool live, done;

    public override bool Launch(Vector3 at, bool onShip, float s)
    {
        if (live || done || ship.World(0, Vessel.Side + 5, Z).y < 2) return false; side = s; left = 2.6f; live = true; Sounds.Play("Steam", ship.transform.position, 1, .8f); Sounds.Play("Groan_1", ship.transform.position, 1, 1.1f); puff = 0; return true;
    }

    void Update()
    {
        if (!live) return; float dt = Time.deltaTime; left -= dt; float near = 1 - left / 2.6f; OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .2f + near * .35f);
        for (puff += dt * (14 + 60 * near); puff > 1; puff--)                                                  // steam forced out of every gap
        { float a = Random.Range(-7f, 7f); effects.Steam(ship.World(new Vector3(a, ShipMap.Deck(a, Z), Z + Random.Range(-9f, 9f))), ship.transform.up * Random.Range(9f, 24f) + ship.Velocity, Random.Range(1.5f, 3.4f), Random.Range(1.1f, 2.2f)); }
        if (left > 0) return;
        live = false; done = true; ship.Burst(Z, side); Vector3 deck = ship.World(new Vector3(0, ShipMap.Deck(0, Z), Z)), up = ship.transform.up; effects.Bomb(deck, up, ship.Velocity);
        for (int s = -1; s <= 1; s += 2) effects.Jet(ship.World(new Vector3(s * ShipMap.Half(4, Z), 4, Z)), ship.transform.right * s, ship.Velocity);
        for (int i = 0; i < 70; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); effects.Steam(deck + d * 5, d * Random.Range(8f, 30f) + ship.Velocity, Random.Range(6f, 14f), Random.Range(3f, 7f)); }
        Sounds.Play("Crash", deck, .9f, .8f, .35f); OrbitCamera.shake = 1.4f; ship.Knock(side * 3, 0);
    }
    public override void Clear() { live = done = false; }
}

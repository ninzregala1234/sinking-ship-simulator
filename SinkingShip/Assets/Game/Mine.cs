using UnityEngine;

/// An old horned sea mine. It floats where you put it, the current carries it, and she sails onto it.
public class Mine : Attack
{
    public GameObject model;
    class One { public Transform t; public Vector3 at; public float z, side, left, age; public bool live; }
    readonly One[] all = new One[3];

    void Awake() { for (int i = 0; i < 3; i++) { all[i] = new One { t = Instantiate(model, transform).transform }; all[i].t.gameObject.SetActive(false); } model.SetActive(false); }

    public override bool Launch(Vector3 at, bool onShip, float side)
    {
        One m = null; foreach (var x in all) if (!x.live) { m = x; break; } if (m == null) return false;
        float going = ship.Velocity.magnitude, time;
        if (onShip) { time = 6.5f; m.z = Mathf.Clamp(at.z, -.88f * Vessel.Half, .866f * Vessel.Half); at = new Vector3(side * (ShipMap.Half(0, m.z) + 34), 0, m.z + going * time); }
        else { float away = Mathf.Abs(at.x) - ShipMap.Half(0, at.z); time = Mathf.Clamp(Mathf.Max(away / 6, (at.z - .866f * Vessel.Half) / (going + 5)), 2.5f, 14); m.z = Mathf.Clamp(at.z - going * time, -.88f * Vessel.Half, .866f * Vessel.Half); }
        if (!AtWater(m.z)) return false;
        m.side = side; m.left = time; m.age = 0; m.live = true; m.at = ship.Flat(at.x, at.z); m.t.gameObject.SetActive(true); effects.Splash(m.at, .5f); Move(m, 0); return true;
    }

    void Move(One m, float dt)
    {
        m.age += dt; m.left -= dt; Vector3 hull = ship.Flat(m.side * (ShipMap.Half(-1, m.z) + 1.6f), m.z), goal = hull + ship.Velocity * Mathf.Max(0, m.left);
        m.at += (goal - m.at) * Mathf.Clamp01(dt / Mathf.Max(m.left + dt, .001f));
        float bob = Mathf.Sin(m.age * 1.9f) * .25f, y = Waves.Height(m.at.x, m.at.z) + .35f + bob - 5 * Mathf.Clamp01(1 - m.age / .7f);
        m.t.position = new Vector3(m.at.x, y, m.at.z); m.t.rotation = Quaternion.Euler(9 * Mathf.Sin(m.age * 1.3f), 14 * m.age, 11 * Mathf.Sin(m.age * 1.1f + 1));
        if (m.left > 0) return;
        m.live = false; m.t.gameObject.SetActive(false); float low = Mathf.Clamp(ship.flood.Depth(m.z) - Flood.Keel - .4f, -5, 2.6f); hull.y = Waves.Height(hull.x, hull.z);
        ship.Mined(new Vector3(m.side * ShipMap.Half(low, m.z), low, m.z), m.side); effects.Explosion(hull, ship.transform.right * m.side, ship.Velocity, 1.55f); OrbitCamera.shake = 1.15f;
    }

    void Update() { foreach (var m in all) if (m.live) Move(m, Time.deltaTime); }
    public override bool Mark(out Vector3 world) { foreach (var m in all) if (m.live) { world = ship.World(new Vector3(m.side * ShipMap.Half(2, m.z), 2, m.z)); return true; } world = Vector3.zero; return false; }
    public override void Clear() { foreach (var m in all) { m.live = false; m.t.gameObject.SetActive(false); } }
}

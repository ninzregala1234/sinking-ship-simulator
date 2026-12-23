using UnityEngine;

/// What typhoon, rogue wave and tsunami share: which way she lies to the waves, and the spray of big water.
public abstract class BigSea : Attack
{
    public Storm storm; float due;
    protected static bool Afloat(Sinking s) { return s.flood.y > -.8f * Vessel.Height; }
    /// 0: the waves come from ahead or behind. 1: they hit her side.
    protected float Beam(Vector2 way) { Vector3 r = ship.FlatDir(1, 0); return Mathf.Abs(r.x * way.x + r.z * way.y); }
    /// The side the waves come from: 1 right, -1 left.
    protected float From(Vector2 way) { Vector3 r = ship.FlatDir(1, 0); return r.x * way.x + r.z * way.y > 0 ? -1 : 1; }
    // the camera sinks to the water while the big waves run, and goes back up after. You can still turn it yourself
    float sunk, sink; protected void Watch(bool low, float dt)
    {
        var c = Camera.main ? Camera.main.GetComponent<OrbitCamera>() : null; if (!c || Walker.On) return; if (low && sink == 0) sink = Mathf.Max(.01f, c.tilt - 4); if (!low) sink = 0;
        float was = sunk; sunk = Mathf.MoveTowards(sunk, sink, dt * 2.2f); c.tilt -= sunk - was;
    }
    protected void Rise() { var c = Camera.main ? Camera.main.GetComponent<OrbitCamera>() : null; if (c) c.tilt += sunk; sunk = sink = 0; }
    int Many(float rate) { due += rate * Mathf.Min(Time.deltaTime, .05f); int n = (int)due; due -= n; return n; }

    /// Her bow (or stern) smashes into the sea.
    protected void BowSpray(float rate, float end, Vector3 wind)
    {
        float s = Mathf.Lerp(.45f, 1, Vessel.Half / 134); for (int i = Many(rate); i > 0; i--) { Vector3 p = ship.World(Random.Range(-.5f, .5f) * Vessel.Beam, Vessel.Side * Random.Range(.1f, .9f), end * Vessel.Half * Random.Range(.86f, 1f)), v = ship.FlatDir(Random.Range(-24f, 24f), 0) * s + Vector3.up * Random.Range(12f, 34f) * s + wind * .5f; effects.Foam(Random.value < .4f, p, v, Random.Range(2.6f, 7f) * s, Random.Range(1.2f, 2.4f)); }
    }
    /// The wind tears water off the top of the giant wave.
    protected void CrestSpray(float rate, float big, float wide)
    {
        var g = Waves.giant; if (g == null) return; Vector2 d = g.way, n = new Vector2(-d.y, d.x); Vector3 c = Camera.main.transform.position; float mid = g.wide > 0 ? 0 : c.x * n.x + c.z * n.y - g.middle;
        for (int i = Many(rate); i > 0; i--) { float t = mid + Random.Range(-wide, wide), s0 = -(Mathf.Sin(t * .011f) * 14 + Mathf.Sin(t * .029f + 1) * 6 + Mathf.Sin(t * .071f + 2) * 2.2f); Vector2 q = d * (g.at + s0) + n * (t + g.middle); Vector3 f = new Vector3(d.x, 0, d.y), p = new Vector3(q.x, Waves.Height(q.x, q.y) + 1, q.y) + f * g.curl; effects.Foam(Random.value < .6f, p, f * Random.Range(6f, 20f) + Vector3.up * Random.Range(3f, 13f), Random.Range(6f, 15f) * big, Random.Range(1.2f, 2.6f)); }
    }
    /// A wave breaks against her side.
    protected void SideSpray(float rate, float side, Vector2 way)
    {
        float s = Mathf.Lerp(.5f, 1, Vessel.Half / 134); for (int i = Many(rate); i > 0; i--) { float z = Random.Range(-.95f, .95f) * Vessel.Half; Vector3 p = ship.World(side * Flood.HalfWidth(z), Random.Range(.4f, 1.3f) * Vessel.Side, z), v = (new Vector3(way.x, 0, way.y) * Random.Range(4f, 22f) + Vector3.up * Random.Range(12f, 40f)) * s + ship.FlatDir(0, Random.Range(-8f, 8f)) + ship.Velocity; effects.Foam(Random.value < .5f, p, v, Random.Range(3.5f, 9f) * s, Random.Range(1.3f, 2.6f)); }
    }
}

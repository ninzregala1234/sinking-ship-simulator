using UnityEngine;

/// The wave of an earthquake. In port the sea drains away first and she lies on the mud, then the wave lifts her and leaves her on the pier.
/// Near a coast it breaks. Far out at sea it is only a gentle bump.
public class Tsunami : BigSea
{
    public Material mud; public Rogue rogue; public Port port; float time = -1, crest, floor, set, turned; int mode; bool gone, landed; Waves.Giant g; GameObject bed; public bool On { get { return time >= 0; } } public bool Landed { get { return landed; } }
    const float Arrive = 42, Speed = 50, High = 62;

    public override bool Launch(Vector3 at, bool onShip, float side)
    {
        if (time >= 0 || rogue.On || !Afloat(ship) || ship.Held) return false; Vector3 p = ship.transform.position;
        if (ship.Moored && !ship.flood.Hit && !Port.OnIsle) { mode = 0; Dry(); g = new Waves.Giant { way = new Vector2(0, -1), at = -1900, front = 50, back = 230, curl = 13, foam = 1.8f }; Notice.Say("The sea is running out of the harbour...", 11); Sounds.Play("Horn", p, 1.2f); }
        else if (Port.Near(p)) { rogue.Come(Port.Landward, 26, 34, true, "Tsunami! Turn the bow into it"); return true; }
        else { mode = 1; Vector3 d = ship.FlatDir(.5f, -.86f); g = new Waves.Giant { way = new Vector2(d.x, d.z).normalized, front = 170, back = 280, high = 5.5f }; Vector3 m = ship.Middle; g.at = m.x * g.way.x + m.z * g.way.y - 1150; Notice.Say("Tsunami! Far out at sea it is only a gentle bump", 24); }
        time = 0; crest = 1900; landed = gone = false; set = 0; Waves.giant = g; return true;
    }

    void Update()
    {
        if (time < 0) return; float dt = Time.deltaTime; if (dt <= 0) return; time += dt; if (g == null) return;
        if (mode == 1) { g.at += 45 * dt; Vector3 m = ship.Middle; if (m.x * g.way.x + m.z * g.way.y - g.at < -1000) End(); return; }

        // in port
        crest = (Arrive - time) * Speed; g.at = -Mathf.Min(crest, 1900); g.high = High * Smooth((1900 - crest) / 1500); g.level = -(floor + 2) * Smooth(time / 10); port.Skiffs(Mathf.Max(g.level, -8.3f), crest > -200);
        if (time < 11) Sounds.Level("Wash", .8f); else if (crest > 0 && crest < 1500) { Sounds.Level("Sea", 1 - crest / 1900); Sounds.Level("Flood", Mathf.Clamp01(1 - crest / 900)); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .5f * Mathf.Clamp01(1 - crest / 900)); }
        if (time > 11 && time - dt <= 11) Notice.Say("She lies on the mud", 7); if (time > 20 && time - dt <= 20) { Notice.Say("Here it comes!", 16); Sounds.Play("Horn", ship.transform.position, 1.4f); }
        if (crest < 1700 && crest > -500) CrestSpray(230, 1.1f, 420);
        if (time > 17 && time < 23 && !Walker.On) { var cam = Camera.main.GetComponent<OrbitCamera>(); if (time - dt <= 17) turned = Mathf.DeltaAngle(cam.yaw, 317); float by = turned * (Smooth((time - 17) / 6) - Smooth((time - dt - 17) / 6)); cam.yaw += by; }       // look out to sea
        var ride = ship.Ride; ship.Held = true;
        if (!gone)
        {
            ride.least = Vessel.Keel - floor; ride.restRoll = -5; if (crest < Vessel.Half + 60) { gone = true; ship.Loose(); if (ship.crowd) ship.crowd.Sweep(-1, .12f); Sounds.Play("Blast_Water", ship.transform.position, 1.6f, .7f); Sounds.Play("Groan_1", ship.transform.position, 1.2f, 1, .6f); }
        }
        else
        {
            if (crest > -260) BowSpray(150, 1, Vector3.zero); set = Mathf.MoveTowards(set, 1, dt / 5.5f); float k = Smooth(set); Vector3 to = new Vector3(Rest, 0, Vessel.Berth.z - 6); ship.Carry(Vector3.Lerp(Vessel.Berth, to, k), Mathf.Sin(k * Mathf.PI) * 7 + k * Turn); if (set > .45f) { ride.least = Port.Deck + Vessel.Keel - .4f; ride.restRoll = Lean; ride.restPitch = -.6f; }
            if (!landed && set >= 1 && ride.Stuck > .6f)
            {
                landed = true; Vector3 at = ship.World(-Vessel.Beam * .5f, -Vessel.Keel, 0); Sounds.Play("Crash", at, 1.5f, .6f); Sounds.Play("Groan_2", at, 1.2f, 1, .7f); OrbitCamera.shake = 1.3f; for (int i = -3; i <= 3; i++) effects.Mud(ship.World(-Vessel.Beam * .6f, -Vessel.Keel + 1, i * Vessel.Half * .25f), Mathf.Clamp(Vessel.Half / 140, .35f, .9f)); ship.Smashed(Vessel.Half * .3f, 1); ship.Smashed(-Vessel.Half * .3f, 1); if (ship.crowd) ship.crowd.Sweep(1, .02f);
            }
        }
        if (crest < -230 && bed) Wet(); if (crest < -1100) { Waves.giant = null; g = null; Notice.Say("She is stuck on the pier. Tap Restart", 30); }
    }
    /// Where she ends: her keel on the edge of the pier, leaning to the water. A small ship lies on it whole.
    static float Rest { get { return Vessel.Beam < 5.5f ? Port.Edge - Vessel.Beam - .5f : Port.Edge + Vessel.Beam * .28f; } } static float Lean { get { return Vessel.Beam < 5.5f ? 9 : -13; } } const float Turn = 2.5f;

    /// The floor of the harbour, laid dry.
    void Dry()
    {
        floor = Mathf.Max(Vessel.Keel + .9f, 9.6f); bed = new GameObject("Harbour floor"); const int W = 150, D = 110; const float S = 13; var v = new Vector3[W * D]; var t = new int[(W - 1) * (D - 1) * 6]; int o = 0;
        for (int j = 0; j < D; j++) for (int i = 0; i < W; i++)
        {
            float x = Port.Edge + (i - 72) * S, z = -330 + j * S, y = -floor - Mathf.Max(0, z - 250) * .012f - Mathf.Max(0, Mathf.Abs(x) - 550) * .012f + (Mathf.PerlinNoise(x * .012f + 50, z * .012f + 50) - .5f) * 2.4f + (Mathf.PerlinNoise(x * .05f + 9, z * .05f + 50) - .5f) * 1.1f, up = 0;
            if (x < Port.Edge + 1 && x > Port.Back - 14 && z < Port.Head + 8) up = 1; up = Mathf.Max(up, 1 - Smooth((z - Port.Quay - 40) / 60)); y = Mathf.Lerp(y, Mathf.Max(y, -8.9f), up); if (x > 412 && x < 460 && z < 178) y = -3.8f; if (Mathf.Abs(x) < 24 && z < 170 && z > -170) y = Mathf.Min(y, -floor + .4f); if (x < Port.Edge + 1 && x > Port.Edge - 1 && z < Port.Head) y = -9.2f;
            v[j * W + i] = new Vector3(x, y, z); if (i < W - 1 && j < D - 1) { int k = j * W + i; t[o++] = k; t[o++] = k + W; t[o++] = k + 1; t[o++] = k + 1; t[o++] = k + W; t[o++] = k + W + 1; }
        }
        var m = new Mesh { name = "Harbour floor", vertices = v, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); bed.AddComponent<MeshFilter>().sharedMesh = m; var r = bed.AddComponent<MeshRenderer>(); r.sharedMaterial = mud; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void Wet() { if (!bed) return; Destroy(bed.GetComponent<MeshFilter>().sharedMesh); Destroy(bed); bed = null; }
    void End() { time = -1; if (g != null && Waves.giant == g) Waves.giant = null; g = null; Wet(); }
    public override void Clear() { if (time >= 0) { Notice.Hush(); ship.Held = false; port.Skiffs(0, true); } End(); landed = gone = false; }
}

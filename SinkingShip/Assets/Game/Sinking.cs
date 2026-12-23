using UnityEngine;

/// Joins the flooding sums to the ship you see: moves it, paints the holes, drops the funnels.
public partial class Sinking : MonoBehaviour
{
    public readonly Flood flood = new Flood();
    public Effects effects; public Crowd crowd;
    ShipFloat ride; Funnel[] funnels; float bubble;
    public TextAsset shape; public Material inside;                    // the measured ship, and the stuff in the holes
    public class Hole { public Vector3 at; public float size, heat, pour, cut, side; public int kind, room; public GameObject look; public Material mat; }       // kinds: see Wound.Build, and 5 = only burnt
    readonly System.Collections.Generic.List<Hole> holes = new System.Collections.Generic.List<Hole>(); readonly Vector4[] pos = new Vector4[Most], dir = new Vector4[Most]; Transform[] boats; const int Most = 12;
    static readonly int Holes = Shader.PropertyToID("_TearPos"), Dirs = Shader.PropertyToID("_TearDir"), Place = Shader.PropertyToID("_ShipPlace"), Wash = Shader.PropertyToID("_ShipWash");
    public float cruise { get { return Vessel.Cruise; } }                    // metres a second, about 21 knots
    public static float Nimble = 1; public float rudder, order = 1;              // from the wheel (-1 left, 1 right) and the engine telegraph (1 full, 0 stop, below 0 back)
    float going, wash = 1, turn, curve, heading0;                       // speed now, strength of the wake, degrees a second, how curved the wake is
    /// What the engines still give: 1 is all of it, 0 is a dead ship.
    /// Tied up at the pier. Pull the lever and she sails. AtSea: tests start her far out.
    public bool Moored { get { return moored; } } bool moored = true; public static bool AtSea; public static readonly Vector3 FarOut = new Vector3(0, 0, 3000);
    public float Power { get { return flood.Hit ? Mathf.Clamp01(.55f - flood.Average * 2.6f) : Mathf.Clamp01(1 - flood.Average * 1.5f); } }
    public float TurnRate { get { return turn; } }
    Vector3 Ahead { get { return Quaternion.Euler(0, ride.Heading, 0) * Vector3.forward; } }
    public Vector3 Velocity { get { return Ahead * going; } }

    public float Heading { get { return ride.Heading; } }
    /// Ship space without the tipping: x to her right, z to her bow, at the level of the sea.
    public Vector3 Flat(float x, float z) { return Middle + FlatDir(x, z); }
    public Vector3 FlatDir(float x, float z) { return Quaternion.Euler(0, ride.Heading, 0) * new Vector3(x, 0, z); }
    public Vector3 ToFlat(Vector3 w) { w.y = 0; return Quaternion.Euler(0, -ride.Heading, 0) * (w - Middle); }
    /// How high a place on her is above the sea. In a typhoon or a giant wave the sea she floats in counts, not the wave that runs over her; the same as long as she is not hit.
    public float Above(Vector3 local, Vector3 w) { return Waves.Wild || !flood.Hit ? local.y - (flood.Depth(local.z) - Flood.Keel) : w.y - Waves.Height(w.x, w.z); }
    float Above(Vector3 w) { return Above(transform.InverseTransformPoint(w), w); }
    /// Tsunami: she is carried about and cannot sail or fill.
    [System.NonSerialized] public bool Held; public ShipFloat Ride { get { return ride; } }
    /// Lifted off her ropes.
    public void Loose() { moored = false; order = 0; }
    /// Windows smashed by the sea, high in her side. The water that comes in is not counted here.
    public void Smashed(float z, float side) { int n = 0; foreach (var h in holes) if (h.kind == 2 && h.size < 3) n++; if (n > 3) return; float y = Mathf.Max(2, Vessel.Side - 2.6f); Cold(Open(new Vector3(side * ShipMap.Half(y, z), y, z), Mathf.Clamp(Vessel.Side * .27f, .8f, 2.7f), 2, side)); }
    void Cold(Hole h) { if (h != null) h.heat = 0; ShowHoles(); }        // water breaks it, not fire
    /// A giant wave hit her side. hard: 0 to 1.
    public void Stove(float side, float hard, bool pipes)
    {
        for (int i = -1; i <= 1; i += 2) { float z = i * Vessel.Half * Random.Range(.26f, .42f), y = Mathf.Max(1, Vessel.Side - 4); Cold(Open(new Vector3(side * ShipMap.Half(y, z), y, z), Mathf.Clamp(Vessel.Side * .44f, 1.2f, 4.4f), 2, side)); flood.Blast(z, side * .7f, .75f * hard); Boats(new Vector3(side * Vessel.Beam, Vessel.Side + 3, z), 34 * Vessel.Size); }
        if (pipes) for (int k = 0; k < 2; k++) if (Vessel.Pair(k) >= 0 && (k == 0 || hard > .85f)) funnels[Vessel.Pair(k)].Blow(-side);
    }
    public void Knock(float roll, float dip) { ride.Kick(roll, dip); }
    /// How many holes she has. Burnt decks do not count.
    public int Wounds { get { int n = 0; foreach (var h in holes) if (h.kind != 5) n++; return n; } }
    public bool Standing(int funnel) { return !funnels[funnel].Down; }

    public bool Gone { get { return flood.y < -105 * Vessel.Large; } }

    void Awake()
    {
        ride = GetComponent<ShipFloat>(); flood.Reset(); flood.bed = BedAt; Divide(); funnels = new Funnel[Vessel.Funnels.Length];
        for (int i = 0; i < funnels.Length; i++) funnels[i] = new Funnel(Find("Funnel_" + (i + 1)), Find("Funnel_" + (i + 1) + "_Wires"), Body(Vessel.Funnels[i].z), effects) { dry = Above };
        for (int k = 0; k < 2; k++)
        {
            int i = Vessel.Pair(k); if (i < 0) continue; bool old = Ships.Now.titanic; float wide = Vessel.PipeR / 1.1f;
            var g = new GameObject("Stump"); g.transform.SetParent(Find("Funnel_" + (i + 1)).parent, false); g.transform.localPosition = Find("Funnel_" + (i + 1)).localPosition + (old ? new Vector3(0, 2.2f, -5.6f) : Vector3.up * .8f); g.AddComponent<MeshFilter>().sharedMesh = Wound.Stump(old ? 2.5f : wide, old ? 3.4f : wide * 1.28f, 0, i + 1); var m = new Material(inside); m.SetColor("_BaseColor", new Color(1, 1, 1, 0)); g.AddComponent<MeshRenderer>().sharedMaterial = m; g.SetActive(false); funnels[i].stump = g;
        }
        bulk = Bulk.Add("liner", this, Vessel.Half, AtSeaLevel); heading0 = transform.eulerAngles.y; if (!AtSea && Port.Yaw != 0) { transform.rotation = Quaternion.Euler(0, heading0 + Port.Yaw, 0); ride.Steer(Mathf.DeltaAngle(ride.Heading, heading0 + Port.Yaw)); } boats = System.Array.FindAll(GetComponentsInChildren<Transform>(true), t => t.name.StartsWith("Lifeboat")); ShowHoles(); moored = !AtSea; transform.position = AtSea ? FarOut : Port.Berth; going = moored ? 0 : cruise; wash = moored ? 0 : 1;
    }

    public Bulk.One bulk;
    /// Half her width where the sea stands against her now: hull, cabins, or nothing when that part is under or in the air.
    float AtSeaLevel(float z) { float d = flood.Depth(z); return d < .6f || flood.y < -60 * Vessel.Large ? 0 : ShipMap.Half(d - Vessel.Keel, z); }
    static readonly int Bend = Shader.PropertyToID("_ShipBend");
    /// She sails on by herself, the way the wheel and the telegraph say. Once she takes water the engines stop and she drifts to a halt.
    void Sail(float dt)
    {
        if (Broken) { going *= Mathf.Exp(-dt / 3); turn *= Mathf.Exp(-dt); wash *= Mathf.Exp(-dt / 3); where += Velocity * dt; Shader.SetGlobalFloat(Wash, wash); return; }
        if (Held) { going = turn = 0; wash *= Mathf.Exp(-dt); Shader.SetGlobalFloat(Wash, wash); return; }
        if (moored) { if (order != 0 && !flood.Hit) { moored = false; Sounds.Play("Horn", transform.position, 1.2f); effects.Whistle(transform.TransformPoint(Vessel.Whistle)); } else { going = 0; turn = 0; } }
        float want = moored ? 0 : cruise * order * Power;
        going = Mathf.Lerp(going, want, 1 - Mathf.Exp(-dt / 9)); if (Mathf.Abs(going) < .05f && Mathf.Abs(want) < .01f) going = 0;
        turn = Mathf.Lerp(turn, rudder * 2.1f * Nimble * going / cruise, 1 - Mathf.Exp(-dt / 2.4f)); ride.Steer(turn * dt); curve = Mathf.Lerp(curve, turn * Mathf.Deg2Rad / Mathf.Max(3, Mathf.Abs(going)), 1 - Mathf.Exp(-dt / 5));
        wash = Mathf.Lerp(wash, Mathf.Max(0, going) / cruise, 1 - Mathf.Exp(-dt / 4));
        transform.position += Velocity * dt; bumped -= dt; Vector3 shove = Port.Push(this); if (shove != Vector3.zero) { if (!moored) Collide(ToFlat(Port.Touched), -shove.normalized); transform.position += Vector3.ClampMagnitude(shove, dt * 18); if (Mathf.Abs(going) > .6f) Sounds.Level("Grind", transform.position, .8f); going *= Mathf.Exp(-dt * (Mathf.Abs(Vector3.Dot(shove.normalized, Ahead)) > .5f ? 3 : .5f)); } Vector3 p = transform.position, a = Ahead;
        Shader.SetGlobalVector(Place, new Vector4(p.x, p.z, a.x, a.z)); Shader.SetGlobalFloat(Bend, curve); Shader.SetGlobalFloat(Wash, wash * Mathf.Clamp01(1 + flood.y / 25));
    }
    Transform Find(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; Debug.LogError("Ship part missing: " + n); return null; }

    public int FunnelsDown { get { int n = 0; foreach (var f in funnels) if (f.Down) n++; return n; } }

    public void ResetShip()
    {
        Held = false; ride.Still(); Mend(); flood.Reset(); moored = !AtSea; transform.position = AtSea ? FarOut : Port.Berth; going = moored ? 0 : cruise; wash = moored ? 0 : 1; turn = curve = 0; ride.Steer(Mathf.DeltaAngle(ride.Heading, heading0 + (AtSea ? 0 : Port.Yaw))); foreach (var h in holes) if (h.look) { Destroy(h.look.GetComponent<MeshFilter>().sharedMesh); Destroy(h.mat); Destroy(h.look); } holes.Clear(); foreach (var b in boats) b.gameObject.SetActive(true); ShowHoles();
        Push(); ride.Place(); foreach (var f in funnels) f.Reset();     // lift the ship first, or the funnels would fall again at once
    }

    /// Salvage: she floats here from now on, whole and free of her ropes.
    public void Refloat(Vector3 at, float yaw, float speed) { moored = false; at.y = transform.position.y; transform.position = at; ride.Steer(Mathf.DeltaAngle(ride.Heading, yaw)); going = speed; wash = Mathf.Clamp01(speed / cruise); Push(); ride.Place(); }

    /// She pushes something heavy aside, and loses speed.
    public void Bump(float dt, Vector3 toward, Vector3 other) { toward.Normalize(); Vector3 l = ToFlat(other); Collide(Vector3.Dot(toward, Ahead) > .7f ? new Vector3(0, 0, Vessel.Half * .95f) : new Vector3(Mathf.Sign(l.x) * Vessel.Beam, 0, l.z), toward); if (Mathf.Abs(going) > .6f) Sounds.Level("Grind", transform.position, .8f); going *= Mathf.Exp(-dt * .8f); }

    /// Voyage: put her further along her way (100 times as fast).
    public void Carry(Vector3 at, float yaw) { at.y = transform.position.y; transform.position = at; ride.Steer(Mathf.DeltaAngle(ride.Heading, yaw)); }
    /// Her keel is on the ground. out_: where the water is deeper. She stops, and only goes back the way she came. True: she ran on it hard.
    public bool Aground(float dt, Vector3 out_, float deep) { float in_ = -Vector3.Dot(Velocity, out_); bool hard = in_ > 3.5f; if (in_ > 0) going *= Mathf.Exp(-dt * 2.4f); transform.position += out_ * Mathf.Min(deep * .5f, 1.4f) * dt; if (Mathf.Abs(going) > .5f) Sounds.Level("Grind", transform.position, .8f); return hard; }
    float bumped;
    /// She runs into something solid. Gently: only scratches. Harder: a seam opens. At speed: a big hole, and she stops.
    void Collide(Vector3 at, Vector3 toward)
    {
        float hard = Vector3.Dot(Velocity, toward); if (bumped > 0 || hard < 2.2f) return; bumped = 7; float z = Mathf.Clamp(at.z, -.88f * Vessel.Half, .9f * Vessel.Half), side = Mathf.Abs(at.x) < 1 ? (flood.Hit ? 1 : -1) : Mathf.Sign(at.x), low = Mathf.Clamp(flood.Depth(z) - Flood.Keel + 1, -4, 3); Vector3 local = new Vector3(side * ShipMap.Half(low, z), low, z), w = World(local);
        Sounds.Play("Crash", w, 1.2f, .8f); if (hard < 5.5f) { var h = Scraped(local, side); if (h != null) h.cut = .5f; Knock(-side * 1.2f, 0); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .5f); going *= .6f; return; }
        Open(local, 5 * Vessel.Big, 0, side); flood.Blast(z, side * .6f, 1.1f); Knock(-side * 2.5f, .5f); Sounds.Play("Groan_2", w, 1, 1, 1); OrbitCamera.shake = 1.15f; effects.Crash(w + Vector3.up * 3, toward, Velocity * .2f); effects.Splash(w, 1.2f); going *= .12f;
    }

    /// Hit at a place on the hull, in ship space.
    public void Hit(Vector3 local, float side)
    {
        Open(local, 5.6f * Vessel.Big, 0, side); flood.Blast(local.z, side); effects.Burn(Body(local.z), local + new Vector3(-side * 2, 3, 0), 3.2f, 40, false);
    }

    /// A bomb through the deck: hole, fire, and cracked plates that let the sea in slowly.
    public void Bombed(Vector3 local)
    {
        float side = local.x >= 0 ? 1 : -1; Open(local, 5.2f * Vessel.Big, 1, side); flood.Blast(local.z, side * Mathf.Clamp01(Mathf.Abs(local.x) / 6), .45f); effects.Burn(Body(local.z), local, 5.5f, 400, true);
        Boats(local, 10);
    }
    void Boats(Vector3 local, float near) { foreach (var b in boats) if ((b.localPosition - local).magnitude < near) b.gameObject.SetActive(false); }

    /// A mine: deeper and bigger than a torpedo.
    public void Mined(Vector3 local, float side) { Open(local, 6.6f * Vessel.Big, 0, side); flood.Blast(local.z, side, 1.3f); ride.Kick(-side * 4, 0); effects.Burn(Body(local.z), local + new Vector3(-side * 2, 5, 0), 2.6f, 25, false); }

    /// A seam that ice opens bit by bit: raise "cut" from 0 to 1. Leaks slowly, but into several rooms.
    public Hole Scraped(Vector3 local, float side) { var h = Open(local, 2, 3, side); flood.Blast(local.z, side, .42f); return h; }

    /// Another ship cut in, from the deck down.
    public void Rammed(Vector3 local, float side) { Open(local, 6.2f, 4, side); flood.Blast(local.z, side, 1.6f); Boats(local + Vector3.up * 8, 12); }

    /// Boilers blew up inside, under the two middle funnels.
    public void Burst(float z, float side)
    {
        Vector3 deck = new Vector3(0, ShipMap.Deck(0, z), z); Open(deck, 6.2f * Vessel.Big, 1, side, .96f); Open(new Vector3(side * ShipMap.Half(2.4f, z), 2.4f, z + 3), 5.4f, 2, side); Open(new Vector3(-side * ShipMap.Half(2.4f, z), 2.4f, z - 6), 4.4f, 2, -side);
        flood.Blast(z, side * .25f, 1.5f); for (int k = 0; k < 2; k++) if (Vessel.Pair(k) >= 0) funnels[Vessel.Pair(k)].Blow(k == 0 ? side : -side); effects.Burn(Body(z), deck, 6, 400, true); effects.Burn(Body(z), new Vector3(side * (ShipMap.Half(4, z) - 2), 5, z + 3), 3.4f, 70, false); Boats(deck, 17);
    }

    /// Burnt deck under a fire. No hole.
    public Hole Scorched(Vector3 local, float size) { int n = 0; foreach (var h in holes) if (h.kind == 5) n++; return n < 6 && holes.Count < Most - 2 ? Open(local, size, 5, local.x >= 0 ? 1 : -1) : null; }
    /// A big fire cooks the plates below until they leak.
    public void Weaken(float z) { flood.Blast(z, 0, .16f); }

    Hole Open(Vector3 local, float size, int kind, float side, float curl = -1)
    {
        float same = kind == 3 ? 18 : kind == 4 ? 7 : size * 1.1f; foreach (var o in holes) if (o.kind == kind && (o.at - local).magnitude < same) { o.heat = 1; return kind == 3 ? null : o; }        // hit the same place: it is open already
        if (holes.Count == Most) return null;                                                                               // damage never disappears
        var h = new Hole { at = local, size = size, kind = kind, side = side, heat = 1, room = 0 }; float seed = 1 + holes.Count * 1.7f + Mathf.Abs(local.z) % 3;
        if (kind < 5) { h.look = new GameObject("Hole"); h.look.transform.SetParent(Body(local.z), false); h.look.AddComponent<MeshFilter>().sharedMesh = Wound.Build(local, size, kind, side, seed, curl); h.mat = new Material(inside); if (local.z < Vessel.Cut) h.mat.SetFloat(Half, -1); h.look.AddComponent<MeshRenderer>().sharedMaterial = h.mat; }
        if (crowd && kind != 5) crowd.Hole(local, size); dir[holes.Count] = new Vector4(kind, seed, side, 1); holes.Add(h); ShowHoles(); return h;
    }

    public void ShowHoles()
    {
        for (int i = 0; i < Most; i++)
        {
            if (i >= holes.Count) { pos[i] = dir[i] = Vector4.zero; continue; }
            var h = holes[i]; pos[i] = new Vector4(h.at.x, h.at.y, h.at.z, h.size); dir[i].w = h.kind == 3 ? h.cut : h.kind == 4 ? 0 : h.heat; if (h.mat) h.mat.SetColor("_BaseColor", h.kind == 4 ? new Color(.95f, .93f, .9f, 0) : new Color(.6f, .58f, .57f, h.kind == 3 ? 0 : h.heat * h.heat * .8f));
        }
        Shader.SetGlobalVectorArray(Holes, pos); Shader.SetGlobalVectorArray(Dirs, dir); if (holes.Count > 0 || warm > 0 || crack > 0 || crushed > 0 || inner && inner.Indoor) Shader.EnableKeyword("SHIP_DAMAGED"); else Shader.DisableKeyword("SHIP_DAMAGED");
    }
    int warm = 5;                                                       // draw the torn look, with no holes, in the first frames: then the first hit does not stutter
    void LateUpdate() { if (warm > 0 && --warm == 0) ShowHoles(); }
    void OnDestroy() { Forget(); Shader.DisableKeyword("SHIP_DAMAGED"); }

    /// Torn steel cools down, and the sea rushes in where a hole is at the water.
    void Holes_(float dt)
    {
        if (holes.Count == 0) return;
        foreach (var h in holes)
        {
            h.heat = Mathf.Max(0, h.heat - dt / 14); if (h.kind == 1 || h.kind == 5 || flood.Fill(h.at.z) > .93f) continue;
            float level = flood.Depth(h.at.z) - Flood.Keel, off = level - h.at.y; if (h.kind == 4 ? off > 1 || off < -16 : Mathf.Abs(off) > h.size) continue;                 // where the sea stands against the hole
            float wide = h.kind == 3 ? 22 : h.kind == 4 ? h.size * Mathf.Clamp01((off + 17) / 17) : Mathf.Sqrt(h.size * h.size - off * off) * 1.2f, s = h.side;
            for (h.pour += dt * 60 / Mathf.Max(1, Time.timeScale * .5f); h.pour > 1; h.pour--)
            { float z = h.at.z + (h.kind == 3 ? 24 - Random.value * 46 * h.cut : Random.Range(-wide, wide)); Vector3 p = World(new Vector3(s * (ShipMap.Half(0, z) - Random.Range(-.6f, 2.2f)), level + .2f, z)); effects.Pour(p, Body(z).TransformDirection(new Vector3(-s, 0, Random.Range(-.3f, .3f))), Velocity); }
        }
        ShowHoles();
    }

    [System.NonSerialized] public float dip, nose;      // the dive in War mode: metres down, degrees nose down
    void Push()
    {
        ride.calm = Mathf.Clamp01(1 - flood.Average * 1.6f) * (moored ? .3f : 1);
        ride.addY = flood.y + dip; ride.addPitch = flood.pitch + nose; ride.addRoll = flood.list + turn * 1.5f;                   // she leans outward in a turn
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (float left = dt; left > 0; left -= .05f)          // small steps, so fast forward gives the same sinking
        {
            float step = Mathf.Min(left, .05f); Sail(step); if (!flood.Resting && !Held) flood.Step(step);
        }
        Wreck(dt); bulk.at = Middle; bulk.yaw = Heading; bulk.on = flood.y > -60 * Vessel.Large; Push(); Holes_(dt);
        for (float left = dt; left > 0; left -= .05f) foreach (var f in funnels) f.Step(Mathf.Min(left, .05f));
        // air and foam where the deck goes under
        if (flood.Hit && flood.y > -110 * Vessel.Large && flood.Average > .2f && (bubble -= dt) < 0)
        {
            bubble = .05f; for (int n = 0; n < 6; n++) { float z = Random.Range(-.93f, .93f) * Vessel.Half; var p = World(new Vector3(Random.Range(-1f, 1f) * Flood.HalfWidth(z), Vessel.Side + 1, z));
            float w = Waves.Height(p.x, p.z);
            if (p.y < w && p.y > w - 14) { p.y = w; effects.Bubbles(p); if (Random.value < .06f) effects.Boil(p, 22, .9f, 9); break; } }
        }
    }
}
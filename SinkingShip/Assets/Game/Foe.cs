using System.Collections.Generic;
using UnityEngine;

/// Another ship, submarine or plane in War mode. It sails, turns its guns and shoots by itself. Enemies, and your allies too.
public class Foe
{
    public enum Kind { Warship, FastBoat, Submarine, Bomber, Battleship, Mini, Bulllen, Ally, Rival }
    public static readonly string[] Names = { "Warship", "Fast boat", "Submarine", "Bomber", "Battleship", "Mini Bulllen", "Bulllen", "Ally", "Player" };       // rival: the other player (WarDuel.cs); its level is the number of its ship
    //                                       warship boat  sub   plane battle mini  boss   ally
    static readonly float[] Points = { 3800, 1300, 2600, 1100, 11000, 7500, 42000, 4000, 1 }, Fast = { 21, 40, 17, 88, 17, 27, 17, 24, 1 }, Bend = { 8, 26, 8, 24, 5, 11, 3.2f, 13, 1 }, Near = { 430, 210, 330, 0, 640, 430, 900, 330, 1 }, Load = { 5.5f, 2.6f, 15, 1, 8, 8, 15, 4.5f, 1 };

    public Kind kind; public int level; public string name; public Transform t; public float hp, most, top, bend, near, load, half, high, size = 1; public Bulk.One bulk; public List<ShipMaker.Placed> guns = new List<ShipMaker.Placed>();
    public Vector3 at; public float yaw, speed, side = 1, wait, charge, deep, up, heave, roll, spin, gone = -1, spray, seen, run; public float nose; public bool under, dropped; public Foe prey; public int burning;       // gone: seconds since it was beaten. up: height of a plane
    public bool Plane { get { return kind == Kind.Bomber; } } public bool Sub { get { return kind == Kind.Submarine || rival && level == War.Sub; } } public bool rival { get { return kind == Kind.Rival; } } public bool Friend { get { return kind == Kind.Ally; } } public bool Dead { get { return gone >= 0; } } public bool Big { get { return kind == Kind.Bulllen; } }
    public bool Hidden { get { return rival ? under : Sub && deep < -9; } }
    public Vector3 Ahead { get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; } } public Vector3 Velocity { get { return Ahead * speed; } }
    /// Where to aim: the middle of what you can see of it.
    public Vector3 Heart { get { return Plane ? t.position : new Vector3(at.x, Sub ? deep + 4 : t.position.y + high * .3f, at.z); } }
    /// Is this place on the water inside its hull.
    public bool Holds(Vector3 p, float extra) { p = Quaternion.Euler(0, -yaw, 0) * (p - at); return Mathf.Abs(p.z) < half + extra && Mathf.Abs(p.x) < bulk.wide(Mathf.Clamp(p.z, -half * .9f, half * .9f)) + extra; }

    // ---- what they look like. Each shape is built once and used again
    class Mold { public Mesh body; public List<ShipMaker.Gun> guns = new List<ShipMaker.Gun>(); public float half, high, size = 1; public System.Func<float, float> wide; public Vector3[][] glow; }
    static readonly Dictionary<int, Mold> molds = new Dictionary<int, Mold>();
    public static void Empty() { foreach (var m in molds.Values) { Object.Destroy(m.body); foreach (var g in m.guns) { Object.Destroy(g.body); if (g.tube) Object.Destroy(g.tube); } } molds.Clear(); }
    static Color32 C(int r, int g, int b) { return ShipPlan.C(r, g, b); }
    static ShipPlan Copy(string id) { return JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(Ships.Get(id))); }

    /// Darker paint, bigger guns and more of them at each level.
    static ShipPlan Plan(Kind kind, int level)
    {
        if (kind == Kind.Rival) return War.Arm(War.DuelPlan(level));
        if (kind == Kind.Mini || kind == Kind.Bulllen)
        {
            bool boss = kind == Kind.Bulllen; var b = new ShipPlan { id = "bulllen", name = "Bulllen", kind = ShipPlan.Kind.Liner, style = 1, pipe = ShipPlan.Pipe.Modern, length = boss ? 400 : 170, funnels = boss ? 2 : 1, screws = boss ? 6 : 2, boats = boss ? 30 : 6 }; Yard.Shape(b);
            b.hull = C(15, 15, 17); b.line = C(200, 20, 16); b.bottom = C(70, 10, 10); b.upper = C(34, 34, 38); b.funnel = C(16, 16, 18); b.top = C(190, 24, 18); b.deck = C(40, 38, 40); b.mast = C(26, 26, 28); b.laser = b.evil = true; b.houseFront = .40f;
            if (boss) { b.length = 700; b.beam = 80; b.draft = 17; b.side = 17; b.sheer = 5; b.rake = 30; b.tiers = 13; b.funnelHigh = 40; b.funnelWide = 9; b.houseFront = .44f; } return b;
        }
        var p = Copy(kind == Kind.Battleship ? "yamato" : kind == Kind.Warship ? "bismarck" : "fletcher"); if (kind == Kind.Ally) { p.hull = p.upper = C(240, 238, 230); p.line = p.top = p.bottom = C(25, 178, 200); p.funnel = C(236, 232, 222); p.deck = C(196, 164, 118); return p; }
        if (level == 1) p.top = C(150, 26, 20);
        if (level == 2) { p.hull = p.line = C(70, 76, 84); p.upper = p.funnel = C(92, 98, 106); p.top = C(170, 26, 20); p.gunSize *= 1.12f; p.barrels = Mathf.Min(3, p.barrels + 1); }
        if (level > 2) { p.hull = C(18, 18, 21); p.line = C(200, 22, 16); p.upper = p.funnel = C(40, 41, 46); p.top = C(200, 24, 18); p.deck = C(52, 50, 52); p.mast = C(30, 30, 32); p.gunSize *= 1.25f; p.barrels = 3; p.tower += 2; p.side_ += 2; } return p;
    }
    static Mold Make(Kind kind, int level)
    {
        if (kind == Kind.Rival && level == War.Sub) { kind = Kind.Submarine; level = 1; } int key = (int)kind * 10 + level; Mold m; if (molds.TryGetValue(key, out m) && m.body) return m; m = new Mold();
        if (kind == Kind.Submarine) { m.body = ShipMaker.Submarine(level); m.half = 46; m.high = 14; m.wide = z => 4.6f; }
        else if (kind == Kind.Bomber) { m.body = ShipMaker.Bomber(level); m.half = 30; m.high = 10; m.wide = z => 38; }
        else
        {
            var p = Plan(kind, level); bool small = kind == Kind.FastBoat || kind == Kind.Ally; var s = new ShipMaker(p, !small); m.size = kind == Kind.FastBoat ? .62f : 1; m.body = s.Whole(); m.guns = s.guns; m.half = p.Half * m.size; float up = s.top; foreach (var f in s.funnelAt) up = Mathf.Max(up, f.y + s.pipeHigh); m.high = up * m.size; float half = p.Half, k = m.size; m.wide = z => s.Wide(Mathf.Clamp(z / k / half, -1, 1), .5f) * k;
            if (p.evil) m.glow = Strips(s.hull.vertices, kind == Kind.Bulllen ? new[] { p.side + 9f, p.side + 23 } : new[] { p.side + 6f }, half * .5f); else if (level > 2 && kind != Kind.Ally && kind != Kind.Rival) m.glow = Strips(s.hull.vertices, new[] { p.side + .6f }, half * .72f); s.Toss();
        }
        molds[key] = m; return m;
    }
    /// Lines of red light along her sides, right on the outside of what is there.
    static Vector3[][] Strips(Vector3[] v, float[] ys, float to)
    {
        var all = new List<Vector3[]>(); foreach (float y in ys)
        {
            var best = new SortedDictionary<int, float>(); foreach (var q in v) if (Mathf.Abs(q.y - y) < 1.5f && q.x > 2 && Mathf.Abs(q.z) < to * 1.3f && q.z < to) { int b = Mathf.RoundToInt(q.z / 8); float o; if (!best.TryGetValue(b, out o) || q.x > o) best[b] = q.x; }
            for (int d = -1; d <= 1; d += 2) { var l = new List<Vector3>(); foreach (var e in best) l.Add(new Vector3(d * (e.Value + .7f), y, e.Key * 8)); if (l.Count > 1) all.Add(l.ToArray()); }
        }
        return all.ToArray();
    }
    /// Forget the shapes of enemies below this level. They do not come again.
    public static void Thin(int level) { foreach (int key in new List<int>(molds.Keys)) { if (key / 10 == (int)Kind.Ally || key % 10 >= level) continue; var m = molds[key]; Object.Destroy(m.body); foreach (var g in m.guns) { Object.Destroy(g.body); if (g.tube) Object.Destroy(g.tube); } molds.Remove(key); } }
    public static Mesh Shape(Kind kind, int level) { return Make(kind, level).body; }
    /// Build the shape now, so nothing stutters when it appears.
    public static void Prepare(Kind kind, int level) { Make(kind, level); }

    public Foe(Kind kind, int level, Transform home, Material paint, Material light)
    {
        this.kind = kind; this.level = level; int k = (int)kind; name = Names[k]; float hard = 1 + .35f * (level - 1); if (Big) hard = 1; hp = most = Points[k] * hard; top = Fast[k] * (1 + .06f * (level - 1)); bend = Bend[k]; near = Near[k]; load = Load[k]; var m = Make(kind, level); half = m.half; high = m.high; size = m.size;
        t = new GameObject(name).transform; t.SetParent(home, false); t.localScale = Vector3.one * size; t.gameObject.AddComponent<MeshFilter>().sharedMesh = m.body; t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
        foreach (var g in m.guns) { var turn = Child("Gun", g.body, t, g.at, paint); guns.Add(new ShipMaker.Placed { gun = g, turn = turn, tube = g.tube ? Child("Cannon", g.tube, turn, new Vector3(0, g.pivot, 0), paint) : null }); }
        if (m.glow != null) foreach (var l in m.glow) { var r = new GameObject("Light").AddComponent<LineRenderer>(); r.transform.SetParent(t, false); r.useWorldSpace = false; r.sharedMaterial = light; r.positionCount = l.Length; r.SetPositions(l); r.widthMultiplier = Big ? 1.9f : 1.1f; r.startColor = r.endColor = new Color(1, .07f, .03f, .9f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        bulk = new Bulk.One { name = name, owner = t.gameObject, half = half, wide = m.wide, on = !Plane };
    }
    static Transform Child(string n, Mesh m, Transform home, Vector3 at, Material paint) { var g = new GameObject(n).transform; g.SetParent(home, false); g.localPosition = at; g.gameObject.AddComponent<MeshFilter>().sharedMesh = m; g.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint; return g; }

    /// Turn a gun to a place in the world. True: it points there.
    public static bool Aim(ShipMaker.Placed g, Vector3 to, float dt)
    {
        Vector3 l = g.turn.parent.InverseTransformPoint(to) - g.turn.localPosition; float want = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg; if (g.gun.dir < 0) want = Mathf.DeltaAngle(180, want); g.yaw = Mathf.MoveTowards(g.yaw, Mathf.Clamp(Mathf.DeltaAngle(0, want), g.gun.laser ? -152 : -146, g.gun.laser ? 152 : 146), dt * 75); g.turn.localRotation = Quaternion.Euler(0, g.yaw, 0);
        if (g.tube) { l.y -= g.gun.pivot; float tip = Mathf.Clamp(-Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg, -42, 7); g.pitch = Mathf.MoveTowards(g.pitch, tip, dt * 45); g.tube.localRotation = Quaternion.Euler(g.pitch, 0, 0); }
        return Mathf.Abs(Mathf.DeltaAngle(g.yaw, want)) < 3;
    }
    public static Vector3 Mouth(ShipMaker.Placed g) { return (g.tube ? g.tube : g.turn).TransformPoint(g.gun.mouth); }

    /// Sail for a moment. goal: what it sails to, reach: how big that is, course: how that moves.
    public void Sail(float dt, Vector3 goal, float reach, List<Foe> others, Bulk.One liner)
    {
        Vector3 d = goal - at; d.y = 0; float far = d.magnitude, toward = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, want, go = top;
        if (Plane) { run -= dt; if (run > 0) want = yaw; else { want = toward; if (far < 60) { run = 9; dropped = false; } } }                                          // straight over the ship, then far out and back
        else
        {
            float range = near + reach; want = toward + side * Mathf.Lerp(0, 118, Mathf.InverseLerp(range * 1.55f, range * .75f, far)); if (far > range * 1.6f) go *= 1.35f;
            foreach (var o in others) { if (o == this || o.Plane || o.Dead) continue; Vector3 e = o.at - at; float room = (half + o.half) * .8f + 50; if (e.sqrMagnitude < room * room) want -= Mathf.Sign(Vector3.Dot(e, Quaternion.Euler(0, yaw, 0) * Vector3.right)) * 60 * (1 - e.magnitude / room); }
            if (Port.Near(at) && Port.Solid(at + Ahead * (half + 160))) want = Mathf.Abs(Mathf.DeltaAngle(yaw, 60)) < Mathf.Abs(Mathf.DeltaAngle(yaw, -60)) ? 60 : -60; if (hp < most * .3f && !Big) go *= .7f;
        }
        spin = Mathf.Lerp(spin, Mathf.Clamp(Mathf.DeltaAngle(yaw, want) * .5f, -bend, bend), 1 - Mathf.Exp(-dt * 1.6f)); yaw += spin * dt; speed = Mathf.Lerp(speed, go, 1 - Mathf.Exp(-dt * .5f)); at += Velocity * dt; at.y = 0;
        if (Plane) return; bulk.at = at; bulk.yaw = yaw; if (liner != null && !Hidden) { Vector3 v = Bulk.Apart(bulk, liner, 6); if (v != Vector3.zero) { at += Vector3.ClampMagnitude(v, dt * 40); speed *= Mathf.Exp(-dt); if (v.sqrMagnitude > 1) side = Vector3.Dot(Quaternion.Euler(0, yaw, 0) * Vector3.right, v) > 0 ? -side : side; } } if (Port.Near(at)) at += Vector3.ClampMagnitude(Port.Push(at, yaw, half, bulk.wide), dt * 30);
    }
    /// Put it on the waves, or in the air, or on its way down.
    public void Place(float dt)
    {
        if (Plane) { if (!Dead) { roll = Mathf.Lerp(roll, -spin * 1.6f, 1 - Mathf.Exp(-dt * 2)); t.SetPositionAndRotation(new Vector3(at.x, up, at.z), Quaternion.Euler(0, yaw, roll)); } return; }
        float a = Waves.Height(at.x + Ahead.x * half * .6f, at.z + Ahead.z * half * .6f), b = Waves.Height(at.x - Ahead.x * half * .6f, at.z - Ahead.z * half * .6f), calm = Mathf.Clamp01(90 / half), k = 1 - Mathf.Exp(-dt * 2); heave = Mathf.Lerp(heave, (a + b) * .4f * calm, k); roll = Mathf.Lerp(roll, spin * .5f + Mathf.Sin(Time.time * .8f + half) * 1.2f * calm, k); float tip = Mathf.Atan2(b - a, half * 1.2f) * Mathf.Rad2Deg * calm;
        if (rival) tip += nose; else if (Sub) { float want = under ? -26 : -1.5f; float was = deep; deep = Mathf.MoveTowards(deep, want, dt * 5); tip += Mathf.Clamp((was - deep) / Mathf.Max(.001f, dt), -5, 5) * 1.4f; }
        float down = 0, over = 0; if (Dead) { float s = gone / (Big ? 30 : half < 60 ? 9 : 17); down = s * s * (high + half * .35f + 20); tip += side * 26 * Mathf.SmoothStep(0, 1, s * 1.2f); over = side * 24 * Mathf.SmoothStep(0, 1, s * 1.5f); }
        t.SetPositionAndRotation(new Vector3(at.x, heave + (Sub || rival ? deep : 0) - down, at.z), Quaternion.Euler(tip, yaw, roll + over));
    }
    public bool Finished { get { return Dead && (Plane ? up < -10 : gone > (Big ? 32 : half < 60 ? 10 : 19)); } }
}

using System.Collections.Generic;
using UnityEngine;

/// The people on board. They stroll and chat, and when she is hit they put on lifebelts, run to the boats, row away, jump and swim.
/// Everybody can be saved: nobody drowns in this game.
[DefaultExecutionOrder(150)]     // after the ship has moved
public class Crowd : MonoBehaviour
{
    public Sinking ship; public Effects effects; public Material look, boatPaint, rope; public Mesh[] shapes; public Texture2D[] skins; public Texture2D moves; public Mesh boatHull, boatCranes; public int people = 190;      // shapes: man close, middle, far, then lady, sailor, oar
    public static readonly int[] Copies = { 6, 20, 32 }; public const int Moments = 434; const int Rows = 768;
    // the movements in the picture People_Moves: first line and number of lines
    enum Move { Idle, Talk, Fold, Walk, Run, Sit, Row, Swim, Tread, Call, Wave, Cheer, Climb, Slide, Fall } static readonly int[] From = { 0, 30, 78, 108, 140, 162, 186, 218, 250, 290, 330, 354, 378, 402, 418 }, Long = { 30, 48, 30, 32, 22, 24, 32, 32, 40, 40, 24, 24, 24, 16, 16 }; static readonly float[] Hips = { .94f, .83f, .94f };

    public enum Do { Inside, Stand, Walk, Run, Board, Sit, Slide, Jump, Swim, Climb, Safe, Hoist, Rescued, Ashore }
    public class Person { public int kind, seat, cell, goal, taste; public Do now; public Vector3 at, v, from; public float yaw, speed, phase, wait, t, size, seed, belt; public Color coat, low, hat, hair; public float skin; public bool hatOn; public Lifeboat boat; public int move = -1, was, line; public float swap; }
    public readonly List<Person> all = new List<Person>(); public readonly List<Lifeboat> boats = new List<Lifeboat>();
    public DeckPlan Plan { get { return plan; } } DeckPlan plan; Texture2D folk; Color[] data = new Color[Rows * 8]; int[] count = new int[8]; float alarm = -1, sinceLaunch, replan; int holes; readonly List<Vector2> steps = new List<Vector2>(); MaterialPropertyBlock[] blocks;
    public Rescue rescue; public float HitSide { get; private set; } public float AlarmTime { get { return alarm; } }
    /// Everybody is on the rescue ship.
    public bool AllSafe { get { foreach (var p in all) if (p.now != Do.Rescued && p.now != Do.Safe && p.now != Do.Ashore) return false; return true; } }
    public bool Alarm { get { return alarm >= 0; } }
    public int Count(Do d) { int n = 0; foreach (var p in all) if (p.now == d) n++; return n; }

    void Start()
    {
        var st = new List<Transform>(); foreach (var t in ship.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Lifeboat")) st.Add(t); var at = new List<Vector3>(); foreach (var t in st) at.Add(t.localPosition);
        plan = new DeckPlan(at); for (int i = 0; i < st.Count; i++) boats.Add(new Lifeboat(i, st[i], boatHull, boatCranes, boatPaint, rope));
        folk = new Texture2D(8, Rows, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; look.SetTexture("_Folk", folk); Shader.SetGlobalTexture("_Folk", folk); Shader.SetGlobalTexture("_Moves", moves);
        people = Vessel.People; blocks = new MaterialPropertyBlock[40]; for (int i = 0; i < blocks.Length; i++) blocks[i] = new MaterialPropertyBlock(); for (int i = 0; i < people + 44; i++) all.Add(new Person()); Clear();
    }

    static readonly Color[] Coats = { C(.045f, .045f, .05f), C(.10f, .075f, .055f), C(.055f, .065f, .095f), C(.13f, .125f, .12f), C(.19f, .14f, .09f), C(.07f, .085f, .065f), C(.25f, .20f, .14f) }, Ladies = { C(.30f, .07f, .075f), C(.09f, .13f, .23f), C(.42f, .36f, .27f), C(.13f, .20f, .15f), C(.24f, .13f, .22f), C(.55f, .52f, .46f), C(.07f, .07f, .08f), C(.38f, .24f, .16f) }, Hairs = { C(.02f, .015f, .012f), C(.07f, .04f, .02f), C(.16f, .09f, .04f), C(.33f, .22f, .10f), C(.30f, .29f, .28f) };
    static Color C(float r, float g, float b) { return new Color(r, g, b); }
    static Color Of(Color[] l) { return l[Random.Range(0, l.Length)] * Random.Range(.8f, 1.2f); }

    readonly List<Lifeboat> guests = new List<Lifeboat>();
    /// Story: a boat with people of another ship. Take it away with Away.
    public Lifeboat Guest(Transform home, int many)
    {
        var st = new GameObject("Guest boat", typeof(MeshFilter)).transform; st.SetParent(home, false); var b = new Lifeboat(guests.Count, st, boatHull, null, boatPaint, rope); guests.Add(b);
        for (int i = 0; i < many; i++) { var q = all[Random.Range(0, people)]; var p = new Person { kind = q.kind, size = q.size, coat = q.coat, low = q.low, hat = q.hat, hair = q.hair, skin = q.skin, hatOn = q.hatOn, seed = Random.value * 100, belt = 1, now = Do.Sit, boat = b }; p.seat = b.Take(p); all.Add(p); } return b;
    }
    public void Away(Lifeboat b) { if (!guests.Remove(b)) return; all.RemoveAll(p => p.boat == b); if (b.hull) Destroy(b.hull.gameObject); if (b.station) Destroy(b.station.gameObject); }
    List<Lifeboat> Rowed { get { if (guests.Count == 0) return boats; var l = new List<Lifeboat>(boats); l.AddRange(guests); return l; } }

    /// Restart: everybody back on deck.
    public void Clear()
    {
        if (plan == null) return; while (guests.Count > 0) Away(guests[0]); alarm = -1; HitSide = 0; holes = 0; sinceLaunch = 0; plan.Reset(); foreach (var b in boats) b.Reset();
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i]; float r = Random.value; p.kind = r < .5f ? 0 : r < .85f ? 1 : 2; p.seed = Random.value * 100; p.taste = Random.Range(0, 8); p.boat = null; p.belt = 0; p.move = -1; p.size = (p.kind == 1 ? 1.04f : 1.01f) * Random.Range(.94f, 1.05f) * (i % 11 == 5 ? .72f : 1); p.skin = Random.value < .8f ? Random.value * .25f : Random.Range(.4f, 1f); p.hair = Of(Hairs);
            p.coat = p.kind == 0 ? Of(Coats) : p.kind == 1 ? Of(Ladies) * .75f : C(.022f, .028f, .05f); p.low = p.kind == 0 ? Of(Coats) : p.kind == 1 ? (Random.value < .5f ? p.coat * .85f : Of(Ladies) * .75f) : C(.02f, .024f, .04f); p.hat = p.kind == 2 ? C(.025f, .03f, .05f) : Of(p.kind == 0 ? Coats : Ladies); p.hatOn = p.kind == 2 || Random.value < .75f;
            p.now = i % 4 == 3 ? Do.Inside : Do.Stand; p.cell = i % 4 == 3 ? plan.doors[Random.Range(0, plan.doors.Count)] : plan.cells[Random.Range(0, plan.cells.Count)]; Put(p); p.yaw = Random.value * 360; p.wait = p.now == Do.Inside ? Random.Range(3f, 40f) : Random.Range(0f, 9f); for (int k = 0; k < 12 && p.now == Do.Stand && Crowded(p); k++) { p.cell = plan.cells[Random.Range(0, plan.cells.Count)]; Put(p); } p.speed = 0; p.goal = p.cell;
        }
        for (int i = people; i < all.Count; i++) { var p = all[i]; p.now = Do.Ashore; p.yaw = 90 + Port.Yaw + Random.Range(-30f, 30f); p.now = Do.Safe; for (int k = 0; k < 20; k++) { p.at = Port.Out(new Vector3(Random.Range(-25.5f, -20.6f), Port.Deck, Random.Range(-112f, 118f))); if (!Taken(p.at, .8f, Do.Ashore)) break; } p.now = Do.Ashore; }       // friends on the pier wave her off
        Lead(); Draw();
    }
    /// Voyage: the friends on the pier wait at another island.
    public void Shift(int island) { int end = Mathf.Min(all.Count, people + 44); var l = new List<Vector3>(); for (int i = people; i < end; i++) l.Add(Port.In(all[i].at)); float was = Port.Yaw; Port.Stand(island); for (int i = people; i < end; i++) { all[i].at = Port.Out(l[i - people]); all[i].yaw += Port.Yaw - was; } }
    // ---- nobody walks through anybody
    const int Bins = 2048; const float Bin = 1.3f; readonly int[] head = new int[Bins]; int[] link = new int[0];
    static int Layer(Person p) { return p.now == Do.Stand || p.now == Do.Walk || p.now == Do.Run || p.now == Do.Slide ? 0 : p.now == Do.Swim ? 1 : -1; }
    static int Key(int x, int z, int layer) { return (x * 73856093 ^ z * 19349663 ^ layer * 83492791) & Bins - 1; }
    void Sort()
    {
        if (link.Length != all.Count) link = new int[all.Count]; for (int i = 0; i < Bins; i++) head[i] = -1;
        for (int i = 0; i < all.Count; i++) { int l = Layer(all[i]); if (l < 0) continue; int k = Key(Mathf.FloorToInt(all[i].at.x / Bin), Mathf.FloorToInt(all[i].at.z / Bin), l); link[i] = head[k]; head[k] = i; }
    }
    bool Step(Person p, float x, float z)
    {
        int c = DeckPlan.At(p.at.x + x, p.at.z + z); if (c != p.cell && (!plan.Free(c) || plan.area[c] != plan.area[p.cell])) return false; p.at.x += x; p.at.z += z; p.cell = c; return true;
    }
    /// Pushes people apart who stand too close, and keeps shoulders out of walls.
    void Apart(float dt)
    {
        Sort(); float soft = 1 - Mathf.Exp(-dt * 16);
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i]; int l = Layer(p); if (l < 0) continue; int bx = Mathf.FloorToInt(p.at.x / Bin), bz = Mathf.FloorToInt(p.at.z / Bin); float room = l == 0 ? .62f : 1.05f;
            for (int n = 0; n < 9; n++) for (int j = head[Key(bx + n % 3 - 1, bz + n / 3 - 1, l)]; j >= 0; j = link[j])
            {
                if (j >= i) continue; var q = all[j]; float x = p.at.x - q.at.x, z = p.at.z - q.at.z, d = x * x + z * z, r = room * (p.size + q.size) * .5f; if (d >= r * r || l == 0 && Mathf.Abs(p.at.y - q.at.y) > 1.2f) continue;
                d = Mathf.Sqrt(d); if (d < .01f) { float a = p.seed * 7; x = Mathf.Cos(a) * .01f; z = Mathf.Sin(a) * .01f; d = .01f; } float by = (r - d) * .5f * soft / d; x *= by; z *= by;
                if (l == 1) { p.at.x += x; p.at.z += z; q.at.x -= x; q.at.z -= z; continue; }
                bool a1 = p.now != Do.Slide && Step(p, x, z), b1 = q.now != Do.Slide && Step(q, -x, -z); if (!a1 && b1) Step(q, -x, -z); else if (a1 && !b1) Step(p, x, z); else if (!a1 && !b1) { if (!Step(p, z, -x)) Step(p, -z, x); }      // against a wall: the other one gives way, or slips past
            }
            if (l == 0 && p.now != Do.Slide) { float w = .3f; bool r1 = Tall(p, w, 0), r2 = Tall(p, -w, 0), f1 = Tall(p, 0, w), f2 = Tall(p, 0, -w); if (r1 != r2) Step(p, r1 ? -dt * 1.5f : dt * 1.5f, 0); if (f1 != f2) Step(p, 0, f1 ? -dt * 1.5f : dt * 1.5f); }
        }
    }
    bool Tall(Person p, float x, float z) { return plan.tall[DeckPlan.At(p.at.x + x, p.at.z + z)]; }
    /// 1st person view: people on deck make room for you.
    public void Aside(Vector3? you, float dt) { if (you == null) return; Vector3 y = you.Value; foreach (var p in all) { if (Layer(p) != 0 || p.now == Do.Slide || Mathf.Abs(p.at.y - y.y) > 1.2f) continue; float x = p.at.x - y.x, z = p.at.z - y.z, d = Mathf.Sqrt(x * x + z * z); if (d > .85f || d < .01f) continue; float by = Mathf.Min(.85f - d, dt * 3) / d; if (!Step(p, x * by, z * by) && !Step(p, z * by, -x * by)) Step(p, -z * by, x * by); } }
    /// The way to go, bent round people in front. Close behind somebody she slows down.
    Vector2 Around(Person p, Vector2 f, ref float going)
    {
        Vector2 right = new Vector2(f.y, -f.x); float turn = 0; bool behind = false; int bx = Mathf.FloorToInt(p.at.x / Bin), bz = Mathf.FloorToInt(p.at.z / Bin);
        for (int n = 0; n < 9; n++) for (int j = head[Key(bx + n % 3 - 1, bz + n / 3 - 1, 0)]; j >= 0; j = link[j])
        {
            var q = all[j]; if (q == p || Mathf.Abs(p.at.y - q.at.y) > 1.2f) continue; Vector2 r = new Vector2(q.at.x - p.at.x, q.at.z - p.at.z); float ahead = Vector2.Dot(r, f), beside = Vector2.Dot(r, right), d = r.magnitude; if (ahead < .08f || d > 1.3f || Mathf.Abs(beside) > .62f) continue;
            turn += (beside > .04f ? -1 : 1) * (1.3f - d); if (d < .75f && Mathf.Abs(beside) < .4f) behind = true;
        }
        if (behind) going *= .5f; return (f + right * Mathf.Clamp(turn, -1, 1) * 1.2f).normalized;
    }
    bool Taken(Vector3 at, float near, Do d) { foreach (var q in all) if (q.now == d && (q.at - at).sqrMagnitude < near * near) return true; return false; }
    bool Crowded(Person p) { foreach (var q in all) if (q != p && Layer(q) == 0 && (q.at - p.at).sqrMagnitude < .36f) return true; return false; }
    void Put(Person p) { Vector2 f = DeckPlan.Place(p.cell); p.at = new Vector3(f.x + Random.Range(-.2f, .2f), plan.high[p.cell], f.y + Random.Range(-.2f, .2f)); }
    void Lead() { steps.Clear(); foreach (var b in boats) { b.blocked = Port.Solid(b.World + ship.FlatDir(b.side * 7, 0)); if (b.now == Lifeboat.Do.Hanging && b.Room > 0 && !b.blocked) steps.Add(b.Step); } plan.Lead(steps); }

    /// The deck is blown open there: nobody walks in the hole, and people close by run.
    public void Hole(Vector3 at, float size) { if (HitSide == 0 && Mathf.Abs(at.x) > 3) HitSide = Mathf.Sign(at.x); plan.Shut(at, size + 1); foreach (var p in all) if (p.now < Do.Board && p.now != Do.Inside && (p.at - at).magnitude < size + 14) { Vector3 d = p.at - at; int c = DeckPlan.At(p.at.x + d.x * .6f, p.at.z + d.z); for (int i = 0; i < 40 && !(plan.Free(c) && plan.area[c] == plan.area[p.cell]); i++) c = plan.cells[Random.Range(0, plan.cells.Count)]; p.goal = c; p.now = Do.Run; p.wait = 0; if (!plan.Free(p.cell)) { p.cell = c; Put(p); } } Lead(); }

    /// She broke there: people at the edge fall into the sea, people close by run.
    public void Break(float z)
    {
        plan.Band(z, 4.5f); foreach (var p in all) { if (p.now >= Do.Board && p.now != Do.Slide || p.now == Do.Inside) continue; float d = p.at.z - z; if (Mathf.Abs(d) < 4.5f) { Overboard(p, new Vector3(Random.Range(-1f, 1f), Random.Range(1f, 4f), 0)); continue; } if (Mathf.Abs(d) > 45) continue; int c = p.cell; for (int i = 0; i < 24; i++) { c = DeckPlan.At(p.at.x + Random.Range(-3f, 3f), p.at.z + Mathf.Sign(d) * Random.Range(6f, 20f)); if (plan.Free(c) && plan.area[c] == plan.area[p.cell]) break; c = p.cell; } p.goal = c; p.now = Do.Run; p.wait = 0; }
        if (alarm < 0) alarm = 0; Lead();
    }
    /// A giant wave runs over her deck and takes people with it. away: over which side they go.
    public void Sweep(float away, float share) { foreach (var p in all) if ((p.now < Do.Board && p.now != Do.Inside || p.now == Do.Slide) && Random.value < share) Overboard(p, ship.FlatDir(away * Random.Range(7f, 16f), Random.Range(-3f, 3f)) + Vector3.up * Random.Range(2f, 6f)); if (alarm < 0) { alarm = 0; Lead(); } }
    void Overboard(Person p, Vector3 v) { p.at = ship.World(p.at); p.now = Do.Jump; p.v = v; p.yaw += ship.Heading; }

    public bool NearestSwimmer(Vector3 at, float reach, out Vector3 where)
    {
        float best = reach * reach; where = at; bool found = false; foreach (var p in all) if (p.now == Do.Swim) { float d = (p.at - at).sqrMagnitude; if (d < best) { best = d; where = p.at; found = true; } } return found;
    }

    void Update()
    {
        if (plan == null) return; if (Time.deltaTime > 0 && !War.Under) for (float left = Time.deltaTime; left > .0001f; left -= .1f) Tick(Mathf.Min(left, .1f)); Draw();
    }

    void Tick(float dt)
    {
        if (ship.flood.Hit && alarm < 0) { alarm = 0; Lead(); }
        if (alarm >= 0) { alarm += dt; sinceLaunch += dt; if ((replan -= dt) < 0) { replan = 1.5f; Lead(); } LaunchBoats(); }
        foreach (var b in boats) b.Move(dt, ship, this);
        for (int i = 0; i < boats.Count; i++) for (int j = 0; j < i; j++) if (boats[i].now == Lifeboat.Do.Afloat && boats[j].now == Lifeboat.Do.Afloat) { boats[i].Part(boats[j]); Vector3 d = boats[i].World - boats[j].World; d.y = 0; float m = d.magnitude; if (m < 9) { d = d.normalized * (9 - m) * dt * .4f; boats[i].Push(d); boats[j].Push(-d); } }
        Sort(); foreach (var p in all) Live(p, dt); Apart(dt);
    }

    /// One boat after the other, left and right in turn. First when she has lost her speed.
    void LaunchBoats()
    {
        if (alarm < 12 || sinceLaunch < 3.2f * Mathf.Min(1, 16f / Mathf.Max(1, boats.Count)) || ship.Velocity.magnitude > 5 && alarm < 32) return; Lifeboat best = null; float most = 0;
        foreach (var b in boats) { if (b.now != Lifeboat.Do.Hanging || b.blocked) continue; float full = b.Aboard, wet = ship.World(b.station.localPosition).y; if (full < 3 && wet > 9) continue; float score = full + (wet < 14 ? 30 - wet : 0) + (b.Room == 0 ? 20 : 0); if (score > most && (b.Room < 4 || alarm > 30 || wet < 12)) { most = score; best = b; } }
        if (best != null) { best.Lower(); sinceLaunch = 0; Lead(); }
    }

    void Live(Person p, float dt)
    {
        if (p.now == Do.Safe) return; if (alarm > 1 + p.seed % 7) p.belt = 1;
        if (p.now == Do.Inside) { if (alarm > 0 && (p.wait -= dt) < 0) { p.cell = plan.doors[Random.Range(0, plan.doors.Count)]; for (int i = 0; i < 20 && (plan.way[p.cell] == DeckPlan.None || !plan.Free(p.cell)); i++) p.cell = plan.doors[Random.Range(0, plan.doors.Count)]; Put(p); if (Dry(p) && Crowded(p)) { p.wait = .4f; return; } if (Dry(p)) { p.now = Do.Run; p.goal = p.cell; } else p.now = Do.Safe; } return; }
        if (p.now == Do.Sit || p.now == Do.Rescued || p.now == Do.Ashore) return;
        if (p.now == Do.Hoist) { p.t += dt * .34f; if (p.t < 1) return; int mine = all.IndexOf(p); for (int k = 0; k < 24; k++) { p.at = rescue.Spot(mine + k * 89); if (!Taken(p.at, .7f, Do.Rescued)) break; } p.now = Do.Rescued; p.yaw = rescue.Lee * 90 + Random.Range(-35f, 35f); p.speed = 0; return; }
        if (p.now == Do.Board || p.now == Do.Climb) { p.t += dt * (p.now == Do.Board ? 1 : .6f); if (p.t >= 1) p.now = Do.Sit; return; }
        if (p.now == Do.Jump) { p.v += Vector3.down * 9.8f * dt; p.at += p.v * dt; if (p.at.y < Waves.Height(p.at.x, p.at.z) - 1) { effects.Splash(p.at, .16f); p.now = Do.Swim; p.wait = Random.Range(1f, 3f); } return; }
        if (p.now == Do.Swim) { Swim(p, dt); return; }

        // on deck
        Vector3 w = ship.World(p.at); float sea = w.y - ship.Above(p.at, w);
        if (w.y < sea - .7f) { p.at = w; p.now = Do.Swim; p.yaw += ship.Heading; p.wait = 0; p.belt = 1; return; }
        float tip = ship.flood.Tip(p.at.z);
        if (Mathf.Abs(tip) > 23 && p.now != Do.Slide && Random.value < dt * (Mathf.Abs(tip) - 20) * .06f) { p.now = Do.Slide; p.speed = 0; }
        if (p.now == Do.Slide)
        {
            p.speed = Mathf.Min(15, p.speed + 9.8f * (Mathf.Sin(Mathf.Abs(tip) * Mathf.Deg2Rad) - .3f) * dt); float z = p.at.z + Mathf.Sign(tip) * Mathf.Max(0, p.speed) * dt; if (ship.Broken && (z < Vessel.Cut) != (p.at.z < Vessel.Cut)) { Overboard(p, ship.FlatDir(0, Mathf.Sign(tip) * 3)); return; } int c = DeckPlan.At(p.at.x, z); float h = plan.high[c];
            if (z > Vessel.Half - 3 || z < 3 - Vessel.Half) p.speed = 0; else if (h > p.at.y + 1.1f || h < 0 || plan.tall[c]) { p.speed = 0; p.at.x = Mathf.MoveTowards(p.at.x, p.at.x > 0 ? Vessel.Beam - 2 : 2 - Vessel.Beam, dt * 3); } else { p.at.z = z; p.at.y = Mathf.MoveTowards(p.at.y, h, dt * 9); p.cell = c; } p.yaw = tip > 0 ? 0 : 180; return;
        }
        bool scared = alarm > p.seed % 4; int here = p.cell; float going = 0;
        if (scared)
        {
            if (p.now != Do.Run) { p.now = Do.Run; p.goal = p.cell; }
            int far = plan.way[here];
            if (far < 5) { foreach (var b in boats) if (b.now == Lifeboat.Do.Hanging && !b.blocked && b.Room > 0 && (b.Step - new Vector2(p.at.x, p.at.z)).sqrMagnitude < 9) { p.seat = b.Take(p); p.boat = b; p.from = p.at; p.t = 0; p.now = Do.Board; return; } }
            if (far != DeckPlan.None) { p.goal = plan.Follow(here, 4, p.taste); going = 3.1f; }
            else
            {
                float low = w.y - sea, edge = ShipMap.Half(Mathf.Max(0, p.at.y - .6f), p.at.z) - Mathf.Abs(p.at.x);
                if (alarm > 20 && low < 8.5f && low > .5f && edge < 2.4f && Random.value < dt * .5f) { float s = p.at.x >= 0 ? 1 : -1; p.at = w; p.now = Do.Jump; p.v = ship.FlatDir(s * Random.Range(3.4f, 4.8f), Random.Range(-.6f, .6f)) + Vector3.up * 3.4f; p.yaw = ship.Heading + s * 90; return; }
                if (here == p.goal || (p.wait -= dt) < 0) { p.wait = Random.Range(3f, 7f); if (alarm < 60 && steps.Count > 0) { if (plan.door[here]) { p.now = Do.Inside; p.wait = Random.Range(2f, 6f); return; } int near = plan.NearDoor(here); if (near >= 0) { p.goal = near; p.wait = 12; p.cell = here; Go(p, 2.9f, dt, true); return; } } int best = here; float score = -999; for (int i = 0; i < 10; i++) { int c = Other(p, 24); float s = -Mathf.Clamp(tip, -8, 8) * DeckPlan.Place(c).y * .1f + Random.value * 12 + (low < 9 ? Mathf.Abs(DeckPlan.Place(c).x) : 0); if (s > score) { score = s; best = c; } } p.goal = best; }
                going = 2.8f;
            }
        }
        else if (p.now == Do.Stand) { if ((p.wait -= dt) < 0) { p.goal = Other(p, 16); p.now = Do.Walk; } }
        else { going = p.now == Do.Run ? 3 : p.kind == 1 ? 1.05f : 1.25f; if (here == p.goal || p.now == Do.Walk && (DeckPlan.Place(p.goal) - new Vector2(p.at.x, p.at.z)).sqrMagnitude < 1) { p.now = Do.Stand; p.wait = Random.Range(2f, 16f); going = 0; } }
        Go(p, going, dt, scared);
    }
    void Go(Person p, float going, float dt, bool scared)
    {
        int here = p.cell; Vector2 to = DeckPlan.Place(p.goal) - new Vector2(p.at.x, p.at.z); if (p.goal == here) going = 0;
        Vector2 line = to.normalized; if (going > 0) to = Around(p, line, ref going); p.speed = Mathf.MoveTowards(p.speed, going, dt * 5); if (p.speed < .02f) return;
        p.yaw = Mathf.MoveTowardsAngle(p.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, dt * (scared ? 620 : 300)); p.phase += dt * (1.6f + p.speed * 3.1f);
        Vector2 d2 = to.normalized * p.speed * dt; int next = DeckPlan.At(p.at.x + d2.x, p.at.z + d2.y); if (next != here && !plan.Free(next)) { d2 = line * p.speed * dt; next = DeckPlan.At(p.at.x + d2.x, p.at.z + d2.y); }
        if (next != here && (!plan.Free(next) || plan.area[next] != plan.area[here])) { p.goal = here; p.wait = 0; if (!plan.Free(here)) { p.cell = plan.cells[Random.Range(0, plan.cells.Count)]; Put(p); } else { int c = Other(p, 3); p.goal = c; } return; }
        p.at.x += d2.x; p.at.z += d2.y; p.cell = next; p.at.y = Mathf.MoveTowards(p.at.y, plan.high[next], dt * 3);
    }
    bool Dry(Person p) { Vector3 w = ship.World(p.at); return ship.Above(p.at, w) > 0; }
    int Other(Person p, float reach) { for (int i = 0; i < 12; i++) { int c = DeckPlan.At(p.at.x + Random.Range(-reach, reach) * .5f, p.at.z + Random.Range(-reach, reach)); if (plan.Free(c) && plan.area[c] == plan.area[p.cell]) return c; } return p.cell; }

    void Swim(Person p, float dt)
    {
        Vector3 f = ship.ToFlat(p.at), go = Vector3.zero; float s = f.x >= 0 ? 1 : -1; Lifeboat best = null; float d = 220 * 220;
        foreach (var b in boats) if (b.now == Lifeboat.Do.Afloat && b.Room > 0) { Vector3 to = b.World - p.at; to.y = 0; float q = to.sqrMagnitude; if (q < d) { d = q; best = b; } }
        bool close = ship.flood.y > -45 * Vessel.Large && Mathf.Abs(f.z) < Vessel.Half + 4 && Mathf.Abs(f.x) < Flood.HalfWidth(f.z) + 16; if (close) go = ship.FlatDir(s, Mathf.Sign(f.z) * .15f); if (close && Port.Solid(p.at + ship.FlatDir(s * 5, 0))) go = ship.FlatDir(-s * .1f, 1);
        if (best != null) { if (best.Out(p.at, 1.1f) != Vector3.zero) { p.seat = best.Take(p); p.boat = best; p.from = p.at; p.t = 0; p.now = Do.Climb; return; } if (!close || d < 1600) go = (best.World - p.at).normalized; }
        else if (rescue.Here && !close) { Vector3 l = rescue.Ladder(p.at, 0), to = l - p.at; to.y = 0; go = to.normalized; if (to.sqrMagnitude < 9) { Hoist(p, p.at); return; } }
        if (p.wait > 0) { p.wait -= dt; go = Vector3.zero; } go.y = 0; p.speed = Mathf.MoveTowards(p.speed, go.sqrMagnitude > .1f ? close ? 2.2f : 1.5f : 0, dt * 2);
        if (go.sqrMagnitude > .1f) p.yaw = Mathf.MoveTowardsAngle(p.yaw, Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg, dt * 140); p.at += Quaternion.Euler(0, p.yaw, 0) * Vector3.forward * p.speed * dt; p.phase += dt * (2.2f + p.speed * 1.6f);
        Bulk.One hit; Vector3 off = Bulk.Out(p.at, .45f, out hit); if (hit != null) { p.at += Vector3.ClampMagnitude(off, dt * 3.2f); Vector3 along = Quaternion.Euler(0, hit.yaw, 0) * Vector3.forward; p.at += along * (Vector3.Dot(p.at - hit.at, along) >= 0 ? 1 : -1) * dt * .9f; } foreach (var b in boats) if (b.now == Lifeboat.Do.Afloat) p.at += Vector3.ClampMagnitude(b.Out(p.at, .4f), dt * 4);
        p.at.y = Mathf.Lerp(p.at.y, Waves.Height(p.at.x, p.at.z) - 1.30f * p.size, 1 - Mathf.Exp(-dt * 7));
    }

    /// Up the ladder of the rescue ship.
    public void Hoist(Person p, Vector3 from) { p.boat = null; p.from = from; p.t = 0; p.now = Do.Hoist; }

    // ---- drawing ----
    readonly List<int>[] rows = new List<int>[9]; struct Pose { public Vector3 at; public float yaw, lean, roll, bob, time; public Move move; } Pose pose;
    static float Turn(float degrees) { return degrees * Mathf.Deg2Rad; }

    void Read(Person p)
    {
        var o = new Pose(); float now = Time.time + p.seed, hip = Hips[p.kind]; int pick = (int)(p.seed * 7) % 5;
        if (p.now == Do.Sit || p.now == Do.Board || p.now == Do.Climb)
        {
            var b = p.boat; Vector3 seat = Lifeboat.SeatAt(p.seat), place = b.World + b.Lie * seat - Vector3.up * (hip - .07f) * p.size; float face = b.Lie.eulerAngles.y + (p.seat < 12 ? 180 : 0); bool rows_ = b.now == Lifeboat.Do.Afloat && p.seat < Lifeboat.Oars; float k = p.now == Do.Sit ? 1 : Mathf.SmoothStep(0, 1, p.t);
            if (rows_ && k >= 1) { o.move = Move.Row; o.time = b.stroke / Mathf.PI; } else { o.move = k < .45f ? p.now == Do.Board ? Move.Walk : Move.Climb : Move.Sit; o.time = k < .45f ? p.t * 2 : now / 1.4f; }
            if (k < 1) { Vector3 a = p.now == Do.Board ? ship.World(p.from) : p.from; o.at = Vector3.Lerp(a, place, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * (p.now == Do.Board ? .7f : .5f); o.yaw = Turn(Mathf.LerpAngle(p.yaw + (p.now == Do.Board ? ship.Heading : 0), face, k)); } else { o.at = place; o.yaw = Turn(face); }
        }
        else if (p.now == Do.Swim)
        {
            bool go = p.speed > .4f; o.at = p.at; o.yaw = Turn(p.yaw); o.move = go ? Move.Swim : p.seed % 3 < 1 ? Move.Call : Move.Tread; o.time = go ? p.phase / (2 * Mathf.PI) : now / 2.4f; o.bob = 1.30f - hip - (go ? .13f : .58f) + .04f * Mathf.Sin(now * 1.9f);
        }
        else if (p.now == Do.Rescued) { o.at = rescue.Ship.TransformPoint(p.at); o.yaw = Turn(p.yaw + rescue.Heading); Stand(ref o, pick == 0 ? Move.Wave : pick == 1 ? Move.Cheer : pick == 2 ? Move.Fold : pick == 3 ? Move.Talk : Move.Idle, now); }
        else if (p.now == Do.Hoist) { float k = Mathf.Clamp01((p.t - .12f) / .88f); o.at = Vector3.Lerp(p.from, rescue.Ladder(p.from, k), Mathf.Clamp01(p.t / .12f)); o.yaw = Turn(rescue.Heading - rescue.Lee * 90); o.move = Move.Climb; o.time = p.t * 5.4f; }
        else if (p.now == Do.Ashore) { o.at = p.at; o.yaw = Turn(p.yaw); Stand(ref o, pick < 2 ? Move.Wave : pick == 2 ? Move.Cheer : pick == 3 ? Move.Talk : Move.Fold, now); }
        else if (p.now == Do.Jump) { o.at = p.at; o.yaw = Turn(p.yaw); o.move = Move.Fall; o.time = now * 2; }
        else
        {
            o.at = ship.World(p.at); o.yaw = Turn(p.yaw + ship.Heading); float s = p.speed, up = ship.flood.Tip(p.at.z) * Mathf.Cos(Turn(p.yaw)) * Mathf.Deg2Rad;
            if (p.now == Do.Slide) { o.move = Move.Slide; o.time = now; o.bob = .13f - hip; }
            else if (s > .05f) { o.move = s > 1.9f ? Move.Run : Move.Walk; o.time = p.phase / (2 * Mathf.PI); o.lean = -up * .6f; }
            else { o.lean = -up * .5f; Stand(ref o, alarm > 0 ? pick < 2 ? Move.Wave : pick == 2 ? Move.Cheer : Move.Talk : pick == 1 ? Move.Fold : pick == 2 || pick == 4 ? Move.Talk : Move.Idle, now); }
        }
        int m = (int)o.move, line = From[m] + Mathf.Min(Long[m] - 1, (int)(Mathf.Repeat(o.time, 1) * Long[m])); if (p.move != m) { p.was = p.move < 0 ? line : p.line; p.swap = p.move < 0 ? 0 : Time.time + .28f; p.move = m; } p.line = line; pose = o;
    }
    static void Stand(ref Pose o, Move m, float now) { o.move = m; o.time = now / (m == Move.Wave ? .95f : m == Move.Cheer ? .85f : m == Move.Talk ? 2.4f : 2.1f); }

    void Write(int row, float size, Color coat, float belt, Color low, float skin, Color hat, float style, Color hair, int line, int was, float fade)
    {
        var o = pose; int i = row * 8; data[i] = new Color(o.at.x, o.at.y, o.at.z, o.yaw); data[i + 1] = new Color(o.lean, o.roll, size, o.bob); data[i + 2] = new Color(line, was, fade, style);
        coat.a = belt; low.a = skin; data[i + 4] = coat; data[i + 5] = low; data[i + 6] = hat; data[i + 7] = hair;
    }

    static readonly int First = Shader.PropertyToID("_First"), Kind = Shader.PropertyToID("_Kind"), Hip = Shader.PropertyToID("_Hip"), Skin = Shader.PropertyToID("_Look");
    void Draw()
    {
        var cam = Camera.main; if (!cam || folk == null) return; Vector3 eye = cam.transform.position; float zoom = Mathf.Clamp(38f / cam.fieldOfView, .5f, 3), close = 24 * zoom, middle = 90 * zoom; for (int i = 0; i < 9; i++) if (rows[i] == null) rows[i] = new List<int>(); else rows[i].Clear();
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i]; if (p.now == Do.Inside || p.now == Do.Safe || p.now == Do.Ashore && (p.at - eye).sqrMagnitude > 640000) continue; Vector3 w = p.now < Do.Board || p.now == Do.Slide ? ship.World(p.at) : p.now == Do.Rescued ? rescue.Ship.TransformPoint(p.at) : p.now == Do.Hoist ? p.from : p.boat != null ? p.boat.World : p.at; if (w.y < -9) continue;
            float d = (w - eye).sqrMagnitude; int k = p.kind * 3; rows[d < close * close && rows[k].Count < Copies[0] ? k : d < middle * middle && rows[k + 1].Count < Copies[1] * 2 ? k + 1 : k + 2].Add(i);
        }
        int row = 0, used = 0;
        for (int k = 0; k < 9; k++)
        {
            var l = rows[k]; int per = Copies[k % 3];
            for (int from = 0; from < l.Count; from += per)
            {
                if (row + per > Rows) break; int first = row;
                for (int j = 0; j < per; j++, row++) { if (from + j < l.Count) { var p = all[l[from + j]]; Read(p); Write(row, p.size, p.coat, p.belt, p.low, p.skin, p.hat, p.kind == 0 && !p.hatOn ? 0 : 1 + (int)(p.seed * 13) % 2, p.hair, p.line, p.was, Mathf.Clamp01((p.swap - Time.time) / .28f)); } else Hide(row); }
                Show(shapes[k], first, used++, k / 3);
            }
        }
        int oars = row, far = Copies[2]; bool any = false;                                   // three oars on each side of every boat that is rowed
        foreach (var b in Rowed) if (b.now == Lifeboat.Do.Afloat && b.Aboard > 1) for (int i = 0; i < Lifeboat.Oars && row < Rows; i++)
        {
            float s = i % 2 == 0 ? -1 : 1, q = b.stroke * 2, dip = Mathf.Cos(q); Vector3 at = b.World + b.Lie * new Vector3(s * 1.08f, Lifeboat.Bench + .62f, 1.9f - i / 2 * .85f * 1.6f);
            pose = new Pose { at = at - Vector3.up * .93f, yaw = Turn(b.Lie.eulerAngles.y + (s < 0 ? 180 : 0) - s * 24 * Mathf.Sin(q)), roll = Mathf.Lerp(-.30f, -.10f, dip > 0 ? 0 : 1) }; Write(row++, 1, Color.white, 0, Color.white, 0, Color.white, 0, Color.white, 0, 0, 0); any = true; if ((row - oars) % far == 0) { Show(shapes[9], row - far, used++, 0); oars = row; }
        }
        if (any && row > oars) { int first = oars; while (row < first + far && row < Rows) Hide(row++); Show(shapes[9], first, used++, 0); }
        folk.SetPixelData(data, 0); folk.Apply(false);
    }
    void Hide(int row) { data[row * 8] = new Color(0, -9000, 0, 0); data[row * 8 + 1] = new Color(0, 0, 0, 0); }
    void Show(Mesh m, int first, int n, int kind)
    {
        if (n >= blocks.Length) return; blocks[n].SetFloat(First, first); blocks[n].SetFloat(Kind, kind); blocks[n].SetFloat(Hip, Hips[kind]); blocks[n].SetTexture(Skin, skins[kind]); var rp = new RenderParams(look) { matProps = blocks[n], worldBounds = new Bounds(Camera.main.transform.position, Vector3.one * 3000), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true }; Graphics.RenderMesh(rp, m, 0, Matrix4x4.identity);
    }
}

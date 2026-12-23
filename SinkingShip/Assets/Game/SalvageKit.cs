using System.Collections.Generic;
using UnityEngine;

/// The shapes for salvage: cranes, divers and the dry dock. Made when they are needed, thrown away after.
public class SalvageKit
{
    public const int Plain = 0, Stone = 1, Planks = 6, Shiny = 8, Cobble = 14; public readonly Material look;
    readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color32> col = new List<Color32>(); readonly List<int> t = new List<int>(); readonly List<Object> made = new List<Object>(); Color32 paint;
    public SalvageKit(Material look, float low) { this.look = new Material(look); this.look.SetFloat("_Low", low); made.Add(this.look); }
    public T Keep<T>(T o) where T : Object { made.Add(o); return o; }
    public void Scrap() { foreach (var o in made) if (o) Object.Destroy(o); made.Clear(); }

    // ---- small parts
    void Look(int kind, int r, int g, int b) { paint = new Color32((byte)r, (byte)g, (byte)b, (byte)Mathf.RoundToInt(kind * 255f / 32)); }
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float w, float h) { int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(Vector2.zero); uv.Add(new Vector2(w, 0)); uv.Add(new Vector2(w, h)); uv.Add(new Vector2(0, h)); for (int i = 0; i < 4; i++) col.Add(paint); t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o); t.Add(o + 3); t.Add(o + 2); }
    static Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }
    void Box(float x0, float x1, float y0, float y1, float z0, float z1, float grain = 1)
    {
        float w = (x1 - x0) * grain, h = (y1 - y0) * grain, l = (z1 - z0) * grain;
        Quad(P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), w, h); Quad(P(x1, y0, z0), P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), w, h); Quad(P(x1, y0, z1), P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), l, h);
        Quad(P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), l, h); Quad(P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0), P(x0, y1, z0), w, l); Quad(P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1), w, l);
    }
    void Beam(Vector3 a, Vector3 b, float r, int n = 4, float r2 = -1)
    {
        if (r2 < 0) r2 = r; Vector3 f = (b - a).normalized, s = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.forward : Vector3.up).normalized, u = Vector3.Cross(s, f); int o = v.Count; float len = (b - a).magnitude;
        for (int i = 0; i <= n; i++) { float q = (i + .5f) * Mathf.PI * 2 / n; Vector3 d = s * Mathf.Cos(q) + u * Mathf.Sin(q); v.Add(a + d * r); v.Add(b + d * r2); uv.Add(new Vector2(i, 0)); uv.Add(new Vector2(i, len)); col.Add(paint); col.Add(paint); }
        for (int i = 0; i < n; i++) { int k = o + i * 2; t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3); }
    }
    void Ball(Vector3 c, Vector3 r)
    {
        const int A = 14, B = 9; int o = v.Count; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float a = i * Mathf.PI * 2 / A, b = j * Mathf.PI / B; v.Add(c + Vector3.Scale(r, P(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)))); uv.Add(Vector2.zero); col.Add(paint); }
        for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int k = o + j * (A + 1) + i; t.Add(k); t.Add(k + 1); t.Add(k + A + 1); t.Add(k + 1); t.Add(k + A + 2); t.Add(k + A + 1); }
    }
    /// A crane arm of crossed bars, from a to b, w0 and w1 wide.
    void Lattice(Vector3 a, Vector3 b, float w0, float w1, Vector3 side, int n, float r)
    {
        Vector3 f = (b - a).normalized; side = (side - f * Vector3.Dot(side, f)).normalized; Vector3 up = Vector3.Cross(f, side); var c = new Vector3[n + 1, 4];
        for (int i = 0; i <= n; i++) for (int k = 0; k < 4; k++) { float q = i / (float)n, w = Mathf.Lerp(w0, w1, q) * .5f; c[i, k] = Vector3.Lerp(a, b, q) + side * (k == 0 || k == 3 ? -w : w) + up * (k < 2 ? -w : w); }
        for (int k = 0; k < 4; k++) { Beam(c[0, k], c[n, k], r, 6); for (int i = 0; i < n; i++) { int m = (k + 1) % 4; Beam(c[i, i % 2 == 0 ? k : m], c[i + 1, i % 2 == 0 ? m : k], r * .5f); Beam(c[i, k], c[i, m], r * .5f); } }
    }
    Transform Done(string n, Transform parent, Material m = null)
    {
        var q = Keep(new Mesh { name = n }); if (v.Count > 65000) q.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; q.SetVertices(v); q.SetUVs(0, uv); q.SetColors(col); q.SetTriangles(t, 0); q.RecalculateNormals(); q.RecalculateBounds(); q.UploadMeshData(true); v.Clear(); uv.Clear(); col.Clear(); t.Clear();
        var g = Keep(new GameObject(n)); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = q; g.AddComponent<MeshRenderer>().sharedMaterial = m ? m : look; return g.transform;
    }
    public Transform Empty(string n, Transform parent = null) { var g = Keep(new GameObject(n)); g.transform.SetParent(parent, false); return g.transform; }

    // ---- the salvage ship
    public class Lifter { public Transform ship, rig; public Transform[] lines; public float tip, spread; public Vector3 funnel; }
    /// The ship with two cranes, lying to the right of the place where the wreck comes up. Middle of that place is 0,0,0.
    /// z: where the cranes stand. k: how big all of it is. half: half the width of the wreck.
    public Lifter Salvor(float[] z, float k, float spread, float half, float keel, float side, Material paint, Mesh cranes, Material boatPaint, Mesh boat, Transform place, bool rigged)
    {
        var l = new Lifter { spread = spread, tip = spread + 44 * k, lines = new Transform[z.Length] }; var plan = new ShipPlan { id = "salvage", name = "Salvage ship", kind = ShipPlan.Kind.Cargo, style = 2, length = 236 * k, beam = 42 * k, draft = 9 * k, side = 8 * k, funnels = 1, sheer = 1.6f * k, rake = 1.5f * k, foredeck = .80f, poop = -.80f, raised = 2.6f * k, funnelHigh = 10 * k, funnelWide = 2.3f * k, funnelLean = 3, funnelFrom = -.87f, screws = 1, hull = ShipPlan.C(176, 62, 28), upper = ShipPlan.C(236, 233, 224), funnel = ShipPlan.C(30, 60, 96), deck = ShipPlan.C(96, 110, 104) };
        var maker = new ShipMaker(plan); Keep(maker.hull); foreach (var m in maker.funnelMeshes) Keep(m); foreach (var m in maker.wireMeshes) Keep(m); var g = Keep(maker.Build(paint, cranes, boatPaint, boat)); l.ship = g.transform; l.ship.SetParent(place, false); l.ship.localPosition = P(56 * k, 0, 0); if (maker.funnelAt.Count > 0) l.funnel = maker.funnelAt[0] + Vector3.up * maker.pipeHigh;
        l.rig = Empty("Rig", place);
        for (int c = 0; c < z.Length; c++)
        {
            float a = z[c], d = 8 * k; Vector3 foot = P(46 * k, d, a), tip = P(0, l.tip, a); Look(Plain, 232, 176, 40); Beam(foot, foot + Vector3.up * 13 * k, 6 * k, 16); Box(39 * k, 60 * k, 21 * k, 31 * k, a - 6.5f * k, a + 6.5f * k); Look(Shiny, 60, 80, 96); Box(38.6f * k, 42 * k, 25 * k, 29.5f * k, a - 7.4f * k, a - 6.4f * k); Look(Plain, 70, 72, 76); Box(60 * k, 66 * k, 21 * k, 30 * k, a - 6 * k, a + 6 * k);
            Look(Plain, 232, 176, 40); Vector3 root = P(40 * k, 29 * k, a), mast = P(60 * k, 62 * k, a); Lattice(root, tip, 8 * k, 3.4f * k, Vector3.forward, 13, .42f * k); Beam(P(57 * k, 31 * k, a - 5 * k), mast, .7f * k, 6); Beam(P(57 * k, 31 * k, a + 5 * k), mast, .7f * k, 6); Beam(P(47 * k, 31 * k, a), mast, .6f * k, 6);
            Look(Plain, 34, 34, 36); for (int s = -1; s <= 1; s += 2) Beam(mast + Vector3.forward * s * k, tip + Vector3.forward * s * k, .16f * k); var arm = Done("Crane", place); arm.SetParent(l.ship, true);
            Look(Plain, 34, 34, 36); for (int s = -1; s <= 1; s += 2) for (int i = -1; i <= 1; i++) Beam(P(i * k, 0, s * k), P(i * k, -1, s * k), .13f * k); l.lines[c] = Done("Lines", place); l.lines[c].localPosition = tip; if (!rigged) l.lines[c].SetParent(l.ship, true);
            Look(Plain, 206, 60, 34); if (!rigged) { Box(-1.8f * k, 1.8f * k, -4 * k, 0, a - 1.4f * k, a + 1.4f * k); var hook = Done("Hook", place); hook.localPosition = P(0, l.tip - 14 * k, 0); hook.SetParent(l.ship, true); continue; }
            float w = half + 1; Box(-w - .5f, w + .5f, spread, spread + 2.5f * k, a - 1.2f * k, a + 1.2f * k); Box(-1.8f * k, 1.8f * k, spread + 2.5f * k, spread + 6 * k, a - 1.4f * k, a + 1.4f * k);
            Look(Plain, 60, 58, 54); for (int s = -1; s <= 1; s += 2) for (int j = -1; j <= 1; j++) { Beam(P(s * w, spread, a), P(s * (w + .1f), side, a + j * 9 * k), .24f * k, 6); Beam(P(s * (w + .1f), side, a + j * 9 * k), P(s * (w - 1.2f), -keel * .75f, a + j * 9 * k), .24f * k, 6); }
            Done("Spreader", l.rig);
        }
        return l;
    }

    // ---- divers in copper helmets, on a stage that hangs from the salvage ship
    public Transform Divers()
    {
        var stage = Empty("Divers"); Look(Plain, 150, 122, 60); Box(-2.6f, 2.6f, -.12f, 0, -1.1f, 1.1f); Look(Plain, 96, 98, 100); for (int s = -1; s <= 1; s += 2) for (int e = -1; e <= 1; e += 2) Beam(P(s * 2.5f, 0, e), P(s * 2.5f, 3.2f, e), .06f, 6);
        for (int e = -1; e <= 1; e += 2) { Beam(P(-2.5f, 3.2f, e), P(2.5f, 3.2f, e), .06f, 6); if (e > 0) Beam(P(-2.5f, 1.1f, e), P(2.5f, 1.1f, e), .04f, 6); } for (int s = -1; s <= 1; s += 2) { Beam(P(s * 2.5f, 3.2f, -1), P(s * 2.5f, 3.2f, 1), .06f, 6); Beam(P(s * 2.5f, 3.2f, 0), P(0, 6.4f, 0), .05f, 6); } Look(Plain, 40, 40, 42); Beam(P(0, 6.4f, 0), P(0, 260, 0), .07f, 6); Done("Stage", stage);
        for (int i = 0; i < 3; i++)
        {
            var d = Empty("Diver", stage); d.localPosition = P(-1.6f + i * 1.6f, 0, i == 1 ? -.35f : .1f); d.localRotation = Quaternion.Euler(0, i * 14 - 14, 0);
            Look(Plain, 178, 160, 112); Ball(P(0, 1.18f, 0), P(.33f, .42f, .25f)); Ball(P(0, .82f, 0), P(.29f, .22f, .23f)); for (int s = -1; s <= 1; s += 2) { Beam(P(s * .15f, .82f, 0), P(s * .19f, .16f, .02f), .16f, 10, .13f); Beam(P(s * .30f, 1.42f, 0), P(s * .46f, 1.12f, .10f), .115f, 10, .1f); Beam(P(s * .46f, 1.12f, .10f), P(s * .34f, 1.0f, .42f), .1f, 10, .08f); Ball(P(s * .46f, 1.12f, .10f), Vector3.one * .1f); }
            Look(Plain, 70, 62, 52); for (int s = -1; s <= 1; s += 2) { Ball(P(s * .19f, .09f, .06f), P(.13f, .1f, .21f)); Ball(P(s * .34f, 1.0f, .46f), Vector3.one * .085f); } Look(Plain, 96, 92, 84); Box(-.17f, .17f, 1.12f, 1.38f, .23f, .32f);
            Look(Plain, 214, 134, 62); Ball(P(0, 1.47f, 0), P(.34f, .1f, .27f)); Ball(P(0, 1.74f, 0), P(.25f, .27f, .26f)); for (int s = 0; s < 3; s++) { Vector3 f = Quaternion.Euler(0, (s - 1) * 78, 0) * Vector3.forward; Look(Plain, 236, 176, 92); Beam(P(0, 1.76f, 0) + f * .2f, P(0, 1.76f, 0) + f * .295f, .125f, 14); Look(Shiny, 26, 38, 44); Beam(P(0, 1.76f, 0) + f * .2f, P(0, 1.76f, 0) + f * .30f, .09f, 14); Ball(P(0, 1.76f, 0) + f * .285f, Vector3.one * .085f); }
            Look(Plain, 36, 34, 32); Beam(P(.05f, 1.9f, -.2f), P(.25f, 3.4f, -.3f), .035f, 6); Beam(P(.25f, 3.4f, -.3f), P(-d.localPosition.x * .5f, 9, 0), .035f, 6); Done("Suit", d);
        }
        return stage;
    }

    // ---- the dry dock
    public class Dock { public Transform root, gate, gantry, hook, line, water, props; public readonly List<Transform> scaffold = new List<Transform>(); public readonly List<float> at = new List<float>(); public float x, z, x0, x1, z0, z1, floor, top; }
    public Dock DryDock(Material water)
    {
        const float D = Port.Deck; float B = Vessel.Beam, H = Vessel.Half, k = Mathf.Clamp(Mathf.Max(Vessel.Size, B / 14), .6f, 3), pipe = Mathf.Max(10, Vessel.PipeTop.y), mast = 0; foreach (var q in Vessel.Tops) mast = Mathf.Max(mast, q.y);
        var d = new Dock { x0 = Port.Edge, x = Port.Edge + B + 12, z = Vessel.Berth.z, floor = -Vessel.Keel - 2, top = Mathf.Max(Vessel.High + 22 * Mathf.Min(k, 1.6f) + pipe, mast + 14) }; d.x1 = d.x + B + 12; d.z0 = d.z - H - 18; d.z1 = d.z + H + 26; d.root = Empty("Dry dock"); float X0 = d.x0, X1 = d.x1, Z0 = d.z0, Z1 = d.z1, F = d.floor, back = Mathf.Max(Z0 - 92, Port.Quay);
        Look(Stone, 196, 190, 178); Box(X0 - .1f, X1, F - 2, F, Z0, Z1 + 3); float step = (D - F) / 4.2f; for (int i = 0; i < 4; i++) { float y = D - i * step, w = 1.3f * (i + 1); Box(X0 - .1f, X0 + w - .8f, F, y - .05f, Z0, Z1); Box(X1 - w, X1, F, y, Z0, Z1); Box(X0, X1, F, y, Z0 - 1, Z0 + w * 2); }
        Look(Stone, 186, 180, 168); Box(X1 - .02f, X1 + 65.4f, F, D - .5f, back, Z1 + 5.4f); if (Z1 + 5 > Port.Head) Box(Port.Back - .4f, X0, F, D - .5f, Port.Head + .5f, Z1 + 5.4f); Look(Cobble, 214, 208, 198); Box(X1, X1 + 65, F, D, back, Z1 + 5, .3f); if (Z0 - back > 1) Box(X0, X1, F, D, back, Z0, .3f); if (Z1 + 5 > Port.Head) Box(Port.Back, X0, F, D, Port.Head + .5f, Z1 + 5, .3f);
        Look(Plain, 40, 40, 44); foreach (float x in new[] { X0 - 4.5f, X1 + 19 }) Box(x - .5f, x + .5f, D, D + .12f, Z0, Z1); Look(Planks, 120, 96, 70); for (float z = d.z - H * .94f; z < d.z + H * .97f; z += 4) Box(d.x - 3, d.x + 3, F, -Vessel.Keel - .05f, z, z + 1.7f); Done("Walls", d.root);
        Look(Plain, 92, 40, 34); Box(X0, X1, F - 1, D + .7f, Z1, Z1 + 5); Look(Plain, 120, 58, 46); for (float x = X0 + 3; x < X1 - 1; x += 6) Box(x, x + .7f, F, D + .5f, Z1 - .6f, Z1 + 5.6f); d.gate = Done("Gate", d.root);
        Look(Planks, 150, 120, 84); for (float z = -H * .75f; z < H * .84f; z += 13) for (int s = -1; s <= 1; s += 2) { float h = ShipMap.Half(0, z); Beam(P(d.x + s * h, 0, d.z + z), P(s < 0 ? X0 + 4.5f : X1 - 5.2f, 0, d.z + z), .35f, 6); } d.props = Done("Props", d.root);
        float bay = 3.5f * Mathf.Max(1, k), storey = 2.7f * Mathf.Max(1, k * .8f), high = Vessel.Side + 10 * Mathf.Min(1, k); int bays = Mathf.Max(4, Mathf.FloorToInt(H * 1.68f / bay)), many = 0;       // scaffolding round the old part; it is taken away in pieces
        for (int i = 0; i < bays; i++)
        {
            float z = H * .84f - i * bay; for (int s = -1; s <= 1; s += 2)
            {
                float h = Mathf.Max(ShipMap.Half(Mathf.Min(6, Vessel.Side - .6f), z), ShipMap.Half(Mathf.Min(6, Vessel.Side - .6f), z - bay)), a = d.x + s * (h + 1.6f), b = d.x + s * (h + 3.6f), zz = d.z + z; Look(Plain, 168, 170, 172); Beam(P(a, D - 9, zz), P(a, high, zz), .09f); Beam(P(b, D - 9, zz), P(b, high, zz), .09f);
                for (float y = -2; y < high; y += storey) { Look(Planks, 196, 160, 110); Box(Mathf.Min(a, b), Mathf.Max(a, b), y, y + .1f, zz - bay, zz); Look(Plain, 168, 170, 172); Beam(P(b, y + 1.1f, zz), P(b, y + 1.1f, zz - bay), .06f); if (i % 2 == 0) Beam(P(b, y, zz), P(b, y + storey, zz - bay), .06f); }
            }
            if (++many == 4 || i == bays - 1) { many = 0; d.scaffold.Add(Done("Scaffolding", d.root)); d.at.Add(z - bay); }
        }
        // the gantry crane, 0 is under its beam
        d.gantry = Empty("Gantry", d.root); d.gantry.localPosition = P(0, 0, d.z + H * .6f); float l0 = X0 - 4.5f, l1 = X1 + 19, g = Mathf.Min(1.4f, k), top = d.top; Look(Plain, 222, 168, 38);
        for (int s = -1; s <= 1; s += 2) { Lattice(P(l0, D + 2, s * 13 * g), P(l0, top, s * 5 * g), 2.6f, 2.6f, Vector3.right, 16, .3f); Lattice(P(l1, D + 2, s * 13 * g), P(l1, top, s * 5 * g), 3.4f, 3.4f, Vector3.right, 16, .34f); Box(l0 - 10, l1 + 14, top, top + 6, s * 5 * g - 1.4f, s * 5 * g + 1.4f); }
        foreach (float x in new[] { l0, l1 }) { Look(Plain, 222, 168, 38); Box(x - 1.6f, x + 1.6f, D + .9f, D + 3, -16 * g, 16 * g); Box(x - 1.6f, x + 1.6f, top - 1, top + 5, -6 * g, 6 * g); Look(Plain, 48, 48, 52); for (int i = 0; i < 8; i++) Beam(P(x - .8f, D + .7f, (-15 + i * 4.3f) * g), P(x + .8f, D + .7f, (-15 + i * 4.3f) * g), .7f, 10); }
        Look(Plain, 176, 48, 36); Box(d.x - 5.5f, d.x + 5.5f, top + 6, top + 9.5f, -6.5f * g, 6.5f * g); Done("Crane", d.gantry);
        float r = Vessel.PipeR * .72f; Look(Plain, 34, 34, 36); for (int s = -1; s <= 1; s += 2) for (int j = -1; j <= 1; j += 2) Beam(P(s * r * .9f, 6, 0), P(s * r * .8f, -1.5f, j * r), .14f); Look(Plain, 206, 60, 34); Box(-r - .5f, r + .5f, 6, 7.4f, -.7f, .7f); d.hook = Done("Hook", d.gantry);
        Look(Plain, 34, 34, 36); for (int s = -1; s <= 1; s += 2) for (int j = -1; j <= 1; j += 2) Beam(P(s * .8f, 0, j * .6f), P(s * .8f, -1, j * .6f), .12f); d.line = Done("Lines", d.gantry);
        Look(Plain, 255, 255, 255); Quad(P(X0, 0, Z1 + 1), P(X1, 0, Z1 + 1), P(X1, 0, Z0), P(X0, 0, Z0), 1, 1); d.water = Done("Water", d.root, water); d.water.gameObject.SetActive(false); return d;
    }
}

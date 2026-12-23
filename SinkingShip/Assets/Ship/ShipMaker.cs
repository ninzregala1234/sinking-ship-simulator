using System.Collections.Generic;
using UnityEngine;

/// Builds a whole ship from a ShipPlan with sums: pointed bow, flared sides, counter stern, decks, houses, bridge, funnels, masts,
/// cranes, vents, rails, screws. Works in the editor and in the game, so the Shipyard can use it too.
/// Ship space is the same as the Titanic's: bow +Z, right +X, sea at y 0.
public partial class ShipMaker
{
    // kinds of surface, the same numbers as in ShipPaint.shader
    public const int Plain = 0, Plate = 1, Ports = 2, Wall = 3, Wood = 4, Cabins = 5, Big = 6, Bridge = 7, Rail = 8, Open = 9, Pipe = 10, Shiny = 11;
    public const float Tier = 2.7f;
    public readonly ShipPlan p; readonly float H, W; public readonly List<float> funnelZ = new List<float>(); public float top;       // top: height of the boat deck
    public readonly List<Vector3> mastTop = new List<Vector3>(); public float pipeHigh, pipeWide, pipeLean, bridgeZ, bridgeY; public readonly List<Vector3> boatAt = new List<Vector3>(); public readonly List<Mesh> funnelMeshes = new List<Mesh>(), wireMeshes = new List<Mesh>(); public readonly List<Vector3> funnelAt = new List<Vector3>(); public Mesh hull;

    // ---- collecting points
    List<Vector3> v; List<Vector2> uv; List<Color32> col; List<int> t; Color32 paint; int kind;
    void New() { v = new List<Vector3>(); uv = new List<Vector2>(); col = new List<Color32>(); t = new List<int>(); }
    void Look(int k, Color32 c) { kind = k; paint = c; paint.a = (byte)Mathf.RoundToInt(k * 255f / 32); }
    static readonly Color32 Dark = ShipPlan.C(34, 36, 40), Grey = ShipPlan.C(128, 130, 130), Bronze = ShipPlan.C(168, 120, 56), White = ShipPlan.C(238, 236, 228);

    void Grid(int a, int b, System.Func<int, int, Vector3> f, System.Func<int, int, Vector2> w = null)
    {
        int o = v.Count; for (int i = 0; i <= a; i++) for (int j = 0; j <= b; j++) { v.Add(f(i, j)); uv.Add(w == null ? new Vector2(i, j) : w(i, j)); col.Add(paint); }
        for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { int k = o + i * (b + 1) + j; t.Add(k); t.Add(k + 1); t.Add(k + b + 1); t.Add(k + 1); t.Add(k + b + 2); t.Add(k + b + 1); }
    }
    static readonly Vector3[] Faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
    void Box(Vector3 mid, Vector3 size, bool bottom = false, float turn = 0)
    {
        Quaternion q = Quaternion.Euler(0, turn, 0);
        for (int f = 0; f < 6; f++)
        {
            if (f == 3 && !bottom) continue; Vector3 n = Faces[f], a = f < 2 ? Vector3.forward * n.x : f < 4 ? Vector3.right : Vector3.left * n.z, b = f < 2 || f > 3 ? Vector3.up : Vector3.forward * n.y; int o = v.Count; float wa = Mathf.Abs(Vector3.Dot(size, a)), wb = Mathf.Abs(Vector3.Dot(size, b));
            for (int k = 0; k < 4; k++) { int i = k % 2, j = k / 2; v.Add(mid + q * (Vector3.Scale(n + a * (i * 2 - 1) + b * (j * 2 - 1), size) * .5f)); uv.Add(new Vector2(i * wa, j * wb)); col.Add(paint); }
            t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o + 1); t.Add(o + 2); t.Add(o + 3);
        }
    }
    void Tube(Vector3 a, Vector3 b, float ra, float rb, int n = 8, bool cap = true, float flat = 1)
    {
        Vector3 f = (b - a).normalized, r = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.forward : Vector3.up).normalized, u = Vector3.Cross(r, f); if (Mathf.Abs(f.y) > .9f) { r = Vector3.right; u = Vector3.Cross(r, f).normalized; } float len = (b - a).magnitude;
        System.Func<int, Vector3> d = i => r * Mathf.Cos(i * Mathf.PI * 2 / n) + u * Mathf.Sin(i * Mathf.PI * 2 / n) * flat;
        Grid(n, 1, (i, j) => (j == 0 ? a : b) + d(i) * (j == 0 ? ra : rb), (i, j) => new Vector2(i * 6.283f * ra / n, j * len)); if (cap) Grid(n, 1, (i, j) => b + d(i) * (j == 0 ? rb : .001f));
    }
    void Wire(Vector3 a, Vector3 b, float r = .05f) { Tube(a, b, r, r, 3, false); }

    Mesh Done(string name)
    {
        var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    // ---- the shape of the hull
    static float Sm(float a, float b, float x) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x)); }
    float Lift(float u) { float b = Mathf.Clamp01((u - .15f) / .85f), s = Mathf.Clamp01((-u - .35f) / .65f); return p.sheer * (b * b + s * s * .6f); }
    /// Height of the main deck; the ends are a deck higher.
    public float DeckY(float u) { return p.side + Lift(u) + (u > p.foredeck || u < p.poop ? p.raised : 0); }
    float Stem(float y) { float a = Mathf.Clamp01((y + p.draft) / (p.draft + p.side + p.sheer)); return H - p.rake * (1 - a) - 3 * Mathf.Pow(1 - Mathf.Clamp01((y + p.draft) / 4), 2); }
    float Tail(float y) { float over = p.kind == ShipPlan.Kind.Warship ? .015f : .048f; return -H + p.length * over * (1 - Sm(-p.draft * .15f, p.side * .75f, y)); }
    public float Z(float u, float y) { return u >= 0 ? u * Stem(y) : -u * Tail(y); }
    /// Half her width.
    public float Wide(float u, float y)
    {
        float up = Mathf.Clamp01((y + 1) / (p.side + p.sheer + p.raised)), low = Mathf.Clamp01((y + p.draft) / (p.draft * .55f)), round = Mathf.Pow(1 - Mathf.Pow(1 - low, 2.6f), 1 / 2.6f);
        bool war = p.kind == ShipPlan.Kind.Warship, fat = p.kind == ShipPlan.Kind.Tanker || p.kind == ShipPlan.Kind.Cargo; float entry = Mathf.Lerp(war ? 1.0f : fat ? .42f : .74f, war ? .72f : fat ? .24f : .46f, up), run = Mathf.Lerp(fat ? .55f : .80f, fat ? .16f : .26f, Sm(-.3f, .75f, up + (y > 0 ? .12f : -.3f)));
        float eb = Mathf.Clamp01((1 - u) / entry), es = Mathf.Clamp01((1 + u) / run), bow = 1 - Mathf.Pow(1 - eb, fat ? 2.6f : 1.95f), high = Sm(-.05f, .5f, y / p.side), stern = Mathf.Lerp(1 - Mathf.Pow(1 - es, 1.8f), Mathf.Sqrt(Mathf.Max(0, 1 - (1 - es) * (1 - es))), high);
        float ends = Mathf.Min(bow, stern); return Mathf.Max(Mathf.Abs(u) > .9999f ? 0 : .05f, W * ends * Mathf.Lerp(round * ends, 1, round));
    }
    Vector3 Skin(float u, float y, float s) { return new Vector3(Wide(u, y) * s, y, Z(u, y)); }

    List<float> Stations()
    {
        var l = new List<float>(); int n = Mathf.Clamp(Mathf.RoundToInt(p.length / 3.6f), 56, 130); for (int i = 0; i <= n; i++) { float k = i / (float)n * 2 - 1; l.Add(Mathf.Sign(k) * (1 - Mathf.Pow(1 - Mathf.Abs(k), 1.35f))); }
        foreach (float s in new[] { p.foredeck, p.poop }) if (Mathf.Abs(s) < 1) { l.RemoveAll(q => Mathf.Abs(q - s) < .004f); l.Add(s - .0004f); l.Add(s + .0004f); } l.Sort(); return l;
    }

    /// A band of the side between two heights.
    void Band(List<float> us, int k, Color32 c, int rows, System.Func<float, float> lo, System.Func<float, float> hi, float outward = 0)
    {
        Look(k, c); int n = us.Count - 1;
        for (int side = -1; side <= 1; side += 2) { int s = side; Grid(n, rows, (i, j) => { float u = us[s < 0 ? i : n - i]; Vector3 q = Skin(u, Mathf.Lerp(lo(u), hi(u), j / (float)rows), s); q.x += s * outward; return q; }, (i, j) => { float u = us[s < 0 ? i : n - i]; float y = Mathf.Lerp(lo(u), hi(u), j / (float)rows); return new Vector2(u * H, y - Lift(u) - .55f); }); }
    }

    /// A rail along the edge of a deck.
    void RailAlong(System.Func<float, Vector3> at, float from, float to, int n, float high = 1.1f)
    {
        Look(Rail, trim); float run = 0; Vector3 last = at(from); var l = new float[n + 1]; for (int i = 0; i <= n; i++) { Vector3 q = at(Mathf.Lerp(from, to, i / (float)n)); run += (q - last).magnitude; l[i] = run; last = q; }
        Grid(n, 1, (i, j) => at(Mathf.Lerp(from, to, i / (float)n)) + Vector3.up * j * high, (i, j) => new Vector2(l[i], j));
    }

    void Hull()
    {
        var us = Stations(); int n = us.Count - 1; bool liner = p.kind == ShipPlan.Kind.Liner; float water = .55f;
        Band(us, Plate, p.bottom, 9, u => -p.draft, u => water);
        Band(us, liner ? Ports : Plate, p.hull, 7, u => water, u => DeckY(u) - .95f); Band(us, Plain, p.line, 1, u => DeckY(u) - .95f, u => DeckY(u) - .68f, .015f);
        Band(us, Plate, liner && p.tiers > 0 ? p.upper : p.hull, 1, u => DeckY(u) - .68f, u => DeckY(u) + (u > .80f || u < -.9f ? .95f : .06f));
        Look(Plate, p.bottom); Grid(n, 1, (i, j) => Skin(us[i], -p.draft, j * 2 - 1));
        Look(liner || p.kind == ShipPlan.Kind.Warship ? Wood : Plate, p.deck);
        Grid(n, 6, (i, j) => { float y = DeckY(us[i]); Vector3 q = Skin(us[i], y, 1); return new Vector3(Mathf.Lerp(-1, 1, j / 6f) * Mathf.Max(0, q.x - .02f), y + .10f * (1 - Mathf.Pow(j / 3f - 1, 2)), q.z); }, (i, j) => new Vector2(Mathf.Lerp(-1, 1, j / 6f) * Wide(us[i], DeckY(us[i])), us[i] * H));
        foreach (float s in new[] { p.foredeck, p.poop })                                                    // walls where the deck steps up, with doors
        {
            if (Mathf.Abs(s) >= 1 || p.raised < .5f) continue; float side = s > 0 ? -1 : 1, lo = p.side + Lift(s), hi = lo + p.raised, w = Wide(s, lo); Look(liner ? Cabins : Wall, liner ? p.upper : p.hull);
            Grid(1, 1, (i, j) => new Vector3((i * 2 - 1) * w * -side, j == 0 ? lo : hi, Z(s, lo) + side * .02f), (i, j) => new Vector2(i * w * 2, j * Tier)); Look(Wood, ShipPlan.C(120, 76, 42)); for (int d = -1; d <= 1; d += 2) Box(new Vector3(d * w * .5f, lo + 1, Z(s, lo) + side * .06f), new Vector3(.95f, 2, .1f));
            Look(Plain, White); for (int d = -1; d <= 1; d += 2) for (int k = 0; k < 9; k++) Box(new Vector3(d * w * .78f, lo + (k + .5f) * p.raised / 9, Z(s, lo) + side * (.25f + (9 - k) * .24f)), new Vector3(1.1f, .07f, .26f), true);
            float edge = s; RailAlong(q => new Vector3(q, hi, Z(edge, hi) - side * .15f), -w * .98f, w * .98f, 1);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            int k = s; System.Func<float, Vector3> edge = u => { Vector3 q = Skin(u, DeckY(u), k); q.x -= k * .12f; q.y -= .02f; return q; };
            RailAlong(edge, -.9f, p.poop - .001f, 10); RailAlong(edge, p.poop + .001f, liner ? p.houseBack : p.foredeck - .001f, 14); if (liner) RailAlong(edge, p.houseFront, p.foredeck - .001f, 10); RailAlong(edge, p.foredeck + .001f, .80f, 5);
            // anchor
            Look(Plain, Dark); float ua = .925f, ya = DeckY(ua) - 3.4f; Vector3 an = Skin(ua, ya, k); Box(an + new Vector3(k * .1f, 0, 0), new Vector3(.5f, 2.6f, .5f)); Box(an + new Vector3(k * .12f, -1.2f, 0), new Vector3(.5f, .5f, 2.1f), true); Tube(an + new Vector3(-k * .1f, 1.7f, 0), an + new Vector3(k * .35f, 1.5f, 0), .55f, .5f, 10);
            Look(Plain, p.kind == ShipPlan.Kind.Warship ? Grey : p.bottom); float keel = -p.draft * .62f; Grid(16, 1, (i, j) => { Vector3 q = Skin(Mathf.Lerp(-.28f, .28f, i / 16f), keel, k); return q + new Vector3(k * j * .7f, -j * .45f, 0); });       // bilge keel
        }
        Deckgear(liner);
    }

    /// Bollards, winches, hatches and cargo booms on the open decks.
    void Deckgear(bool liner)
    {
        float s = Mathf.Clamp(p.length / 220, .8f, 1.7f);
        for (int d = -1; d <= 1; d += 2)
        {
            foreach (float u in new[] { .90f, .82f, -.86f, -.92f }) { float y = DeckY(u); Vector3 at = new Vector3(d * (Wide(u, y) - 1.1f), y, Z(u, y)); if (Mathf.Abs(at.x) < .8f) continue; Look(Plain, Dark); for (int i = -1; i <= 1; i += 2) Tube(at + new Vector3(0, 0, i * .55f), at + new Vector3(0, .7f, i * .55f), .24f, .3f, 8); Box(at + Vector3.up * .06f, new Vector3(.8f, .12f, 1.9f)); }
            float ua = .86f, yd = DeckY(ua); Look(Plain, Grey); Tube(new Vector3(d * 1.3f * s, yd, Z(ua, yd)), new Vector3(d * 1.3f * s, yd + 1.1f * s, Z(ua, yd)), .75f * s, .62f * s, 12); Look(Plain, Dark); Wire(new Vector3(d * 1.3f * s, yd + .5f, Z(ua, yd) + .7f), new Vector3(d * 1.1f, yd + .35f, Z(.93f, yd)), .14f);       // anchor winch and chain
        }
        if (p.kind == ShipPlan.Kind.Warship) return;
        float f0 = liner ? p.houseFront + .035f : p.foredeck - .1f, f1 = p.foredeck - .02f; if (liner) { Hatch((f0 + f1) * .5f, s); if (p.poop < p.houseBack - .06f) Hatch((p.poop + p.houseBack) * .5f - .005f, s); Hatch(p.foredeck + .045f, s * .8f); }
    }
    void Hatch(float u, float s)
    {
        float y = DeckY(u), z = Z(u, y), w = Wide(u, y); Look(Plate, p.upper); Box(new Vector3(0, y + .5f, z), new Vector3(Mathf.Min(6.2f * s, w * 1.1f), 1, 5.4f * s)); Look(Plain, ShipPlan.C(120, 112, 92)); Box(new Vector3(0, y + 1.06f, z), new Vector3(Mathf.Min(6.4f * s, w * 1.14f), .14f, 5.6f * s));
        for (int d = -1; d <= 1; d += 2)                                                                       // a deck crane on each side
        {
            Vector3 a = new Vector3(d * Mathf.Min(w - 1.6f, 5.6f * s), y, z + 3.4f * s); Look(Plain, p.upper); Tube(a, a + Vector3.up * 2.2f * s, .55f * s, .45f * s, 10); Vector3 b = a + new Vector3(-d * 1.2f, 6.4f * s, -6.5f * s); Tube(a + Vector3.up * 1.8f * s, b, .2f * s, .12f * s, 6); Look(Plain, Dark); Wire(a + Vector3.up * 2.2f * s, b, .035f); Wire(b, b + Vector3.down * 2.6f * s, .035f); Look(Plain, Grey); Box(a + new Vector3(0, .5f, -1.6f), new Vector3(1.1f, .8f, .9f));
        }
    }

    // ---- houses
    /// One deck house. The outline goes from back to front; walls all round, a wooden roof that sticks out, and a rail.
    void House(List<Vector2> o, float y0, float y1, int look, Color32 c, bool wood = true, float eave = .12f, bool rail = true)
    {
        int n = o.Count - 1; var run = new float[n + 1]; for (int i = 1; i <= n; i++) run[i] = run[i - 1] + (o[i] - o[i - 1]).magnitude; float up = y1 - y0; int rows = Mathf.Max(1, Mathf.RoundToInt(up / Tier));
        for (int side = -1; side <= 1; side += 2) { int s = side; Look(look, c); Grid(n, 1, (i, j) => { var q = o[s < 0 ? i : n - i]; return new Vector3(q.y * s, j == 0 ? y0 : y1, q.x); }, (i, j) => new Vector2(run[s < 0 ? i : n - i], j * rows * Tier)); Look(Plain, trim); Grid(n, 1, (i, j) => { var q = o[s < 0 ? i : n - i]; return new Vector3((q.y + (q.y > .1f ? eave : 0)) * s, y1 + (j == 0 ? -.16f : .06f), q.x); });
            if (rail) { Look(Rail, trim); Grid(n, 1, (i, j) => { var q = o[s < 0 ? i : n - i]; return new Vector3(Mathf.Max(0, q.y - .1f) * s, y1 + j * 1.1f, q.x); }, (i, j) => new Vector2(run[s < 0 ? i : n - i], j)); } }
        if (wood) Look(Wood, p.deck); else Look(Plain, p.kind == ShipPlan.Kind.Warship ? Grey : ShipPlan.C(206, 203, 194)); Grid(n, 2, (i, j) => new Vector3((o[i].y + (o[i].y > .1f ? eave : 0)) * (j - 1), y1 + .07f, o[i].x), (i, j) => new Vector2((j - 1) * o[i].y, o[i].x));
    }
    /// Outline with the same width as the hull there, or less; the front is curved.
    List<Vector2> Outline(float z0, float z1, float inset, float most, float curve)
    {
        var l = new List<Vector2>(); l.Add(new Vector2(z0, .01f)); int n = Mathf.Clamp(Mathf.RoundToInt((z1 - z0) / 6), 1, 60); float w = 0;
        for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(z0, z1 - curve, i / (float)n), u = z / H; w = Mathf.Max(.5f, Mathf.Min(most, Wide(u, p.side + 1) - inset)); l.Add(new Vector2(z, w)); }
        if (curve > 0) for (int i = 1; i <= 7; i++) { float a = i / 7f * Mathf.PI * .5f; l.Add(new Vector2(z1 - curve + Mathf.Sin(a) * curve, Mathf.Max(.01f, w * Mathf.Pow(Mathf.Max(0, Mathf.Cos(a)), .55f)))); } else l.Add(new Vector2(z1, .01f)); return l;
    }

    void Liner()
    {
        float z0 = p.houseBack * H, z1 = p.houseFront * H, y = p.side + .06f, curve = W * .42f; int flush = Mathf.Max(1, p.tiers);
        for (int i = 0; i < flush; i++)
        {
            float back = z0 + (flush > 4 ? i * p.length * .012f : i * i * p.length * .006f + (i > 1 ? p.length * .02f : 0)), front = z1 - i * p.length * .012f; int look = i == 0 ? Ports : i == flush - 1 ? Open : i == flush - 2 ? Big : Cabins; if (flush == 1 || p.style == 1 && i > 0 && i < flush - 1) look = Big;
            House(Outline(back, front, i == 0 ? -.01f : .02f, 99, curve), y - (i == 0 ? 1.2f : 0), y + Tier, look, p.upper, true, .1f); y += Tier; z0 = z0; zb = back; zf = front - curve * .55f;
        }
        top = y; Boatdeck(zb, zf);
        // steps down at the back
        for (int d = -1; d <= 1; d += 2) for (int k = 0; k < 10; k++) { Look(Plain, White); Box(new Vector3(d * W * .45f, p.side + Lift(z0 / H) + (k + .5f) * Tier / 10, z0 - .3f - (10 - k) * .25f), new Vector3(1.1f, .07f, .27f), true); }
    }
    float zb, zf, base_; Color32 trim { get { return p.kind == ShipPlan.Kind.Warship ? p.upper : White; } }

    /// Officers' house, bridge with wings, houses round the funnels, vents, skylights and lifeboats.
    void Boatdeck(float back, float front)
    {
        float s = Mathf.Clamp(p.beam / 24, .75f, 2.3f), w = W * .56f, y = top + .07f; Places(back, front);
        if (p.length > 400)                                                                                  // giants carry two more decks of cabins in the middle, with the boats beside them
        {
            float cf = front - W * .16f, cb = back + p.length * .03f, cw = W * .70f; for (int i = 0; i < 2; i++) { House(Outline(cb + i * 9, cf - i * 5, 0, cw - i * 1.5f, cw * .5f), y, y + Tier, i == 0 ? Big : Cabins, p.upper); y += Tier; } front = cf - 6;
            for (int i = 0; i < 2; i++) { float u = i == 0 ? p.houseBack - .05f : p.poop - .06f, yp = DeckY(u), zp = u * H; if (i == 0) House(Outline(zp - 24, zp + 14, 0, W * .5f, 0), yp, yp + Tier, Big, p.upper); float yq = yp + (i == 0 ? Tier : 0); Look(Plain, White); Box(new Vector3(0, yq + .3f, zp), new Vector3(W * .5f, .6f, 26)); Look(Shiny, ShipPlan.C(40, 150, 176)); Box(new Vector3(0, yq + .36f, zp), new Vector3(W * .5f - 1.6f, .56f, 24.4f)); }       // swimming pools
        }
        base_ = y + Tier * .95f;
        float bridge = front - W * .25f, bl = Mathf.Clamp(p.length * .05f, 8, 26); bridgeZ = bridge - 2; bridgeY = y + Tier * 1.5f; House(Outline(bridge - bl, bridge, 0, w, w * .45f), y, y + Tier, Cabins, p.upper); House(Outline(bridge - bl * .55f, bridge - 1, 0, w * .82f, w * .36f), y + Tier, y + Tier * 2, Bridge, p.upper, false);
        if (p.length > 330) { House(Outline(bridge - bl * .5f, bridge - 2, 0, w * .74f, w * .3f), y + Tier * 2, y + Tier * 3, Bridge, p.upper, false); }
        float wingZ = bridge - W * .30f; Look(Plain, White); for (int d = -1; d <= 1; d += 2)                 // wings to the ship's side, with a cab at each end
        {
            Look(Wood, p.deck); Box(new Vector3(d * (W + w * .5f) * .5f, y + Tier, wingZ), new Vector3(W - w * .4f, .16f, 2.6f), true); Look(Wall, p.upper); Box(new Vector3(d * (W + w * .5f) * .5f, y + Tier + .6f, wingZ + 1.3f), new Vector3(W - w * .4f, 1.1f, .1f), true); Box(new Vector3(d * (W - .9f), y + Tier * 1.5f + .1f, wingZ), new Vector3(1.8f, Tier * .92f, 2.4f), true); Look(Plain, White); Box(new Vector3(d * (W - .9f), y + Tier * 2, wingZ), new Vector3(2.1f, .12f, 2.7f), true);
            for (int i = 0; i < 2; i++) Tube(new Vector3(d * (W - .5f - i * (W - w) * .55f), y, wingZ), new Vector3(d * (W - .5f - i * (W - w) * .55f), y + Tier, wingZ), .09f, .09f, 6, false);
            Look(Shiny, d > 0 ? ShipPlan.C(40, 190, 90) : ShipPlan.C(210, 40, 34)); Tube(new Vector3(d * (W + .1f), y + Tier * 1.5f, wingZ + .5f), new Vector3(d * (W + .1f), y + Tier * 1.5f + .5f, wingZ + .5f), .2f, .2f, 8);
        }
        // houses along the middle, one round each funnel
        for (int i = 0; i < funnelZ.Count; i++)
        {
            float gap = funnelZ.Count > 1 ? Mathf.Abs(funnelZ[0] - funnelZ[1]) : p.length * .2f, len = Mathf.Min(gap * .72f, 34 * s), a = Mathf.Max(back + 2, funnelZ[i] - len * .5f), b = Mathf.Min(bridge - bl - 1.5f, funnelZ[i] + len * .5f); if (b - a < 6) continue;
            House(Outline(a, b, 0, w * .82f, 0), y, y + Tier * .95f, i % 2 == 0 ? Cabins : Big, p.upper); Vents(funnelZ[i], w * .82f, y + Tier * .95f + .07f, s); Skylight(new Vector3(0, y + Tier * .95f, a + (funnelZ[i] - a) * .35f), w * .8f, Mathf.Min(6, len * .2f)); if (gap - len > 7) Skylight(new Vector3(0, y, a - (gap - len) * .5f), w * .9f, Mathf.Min(7, (gap - len) * .45f));
        }
        float last = funnelZ.Count > 0 ? funnelZ[funnelZ.Count - 1] - 20 * s : bridge - bl - 4; if (last - back > 16 * s) { House(Outline(back + 6 * s, last - 2, 0, w * .8f, 0), y, y + Tier, Big, p.upper); Skylight(new Vector3(0, y + Tier, (back + last) * .5f), w * .9f, 5 * s); }
    }
    void Vents(float z, float w, float y, float s)
    {
        for (int d = -1; d <= 1; d += 2) for (int i = -1; i <= 1; i += 2)                                    // cowl vents that look ahead
        {
            Vector3 a = new Vector3(d * w * .8f, y, z + i * (p.funnelWide * 1.5f + 1.6f)), b = a + Vector3.up * (1.9f + (i > 0 ? .7f : 0)) * s, c = b + new Vector3(0, .75f * s, .55f * s); float r = .42f * s; Look(Plain, p.upper); Tube(a, b, r, r, 10, false); Tube(b, c, r, r * 1.15f, 10, false); Tube(c, c + new Vector3(0, .05f, .75f * s), r * 1.15f, r * 1.7f, 12, false); Look(Plain, ShipPlan.C(150, 44, 30)); Vector3 m = c + new Vector3(0, .05f, .72f * s); Tube(m - Vector3.forward * .3f, m, .01f, r * 1.62f, 12, false);
        }
        Look(Wall, p.upper); for (int d = -1; d <= 1; d += 2) Box(new Vector3(d * w * .34f, y + .8f, z - p.funnelWide * 1.6f - 2.2f), new Vector3(1.6f, 1.6f, 1.4f) * s);
    }
    void Skylight(Vector3 at, float wide, float len) { Look(Wall, p.upper); Box(at + Vector3.up * .5f, new Vector3(wide, 1, len)); Look(Shiny, ShipPlan.C(58, 74, 84)); Grid(1, 2, (i, j) => at + new Vector3((j - 1) * wide * .5f, j == 1 ? 1.75f : 1, (i - .5f) * len)); Look(Wall, p.upper); for (int d = -1; d <= 1; d += 2) { int k = d; Grid(1, 1, (i, j) => at + new Vector3(j == 0 ? (i - .5f) * wide * -k : 0, j == 0 ? 1 : 1.75f, k * len * .5f)); } }

    void Places(float back, float front)
    {
        if (p.boats <= 0) return; int row = Mathf.Max(1, p.boats / 2); float room = front - back - 26, gap = Mathf.Max(10, room / Mathf.Max(1, row)); int fit = Mathf.Min(row, Mathf.FloorToInt(room / 10)); bool split = fit * 10 < room * .72f && fit > 3;
        for (int i = 0; i < fit; i++) { float z = split ? (i < (fit + 1) / 2 ? front - 24 - i * 10 : back + 10 + (fit - 1 - i) * 10) : front - 24 - i * Mathf.Min(gap, room / fit); for (int d = 1; d >= -1; d -= 2) boatAt.Add(new Vector3(d * (Wide(z / H, p.side + 1) - 1.55f), top + 2.75f, z)); }
    }

    // ---- masts, screws, rudder
    void Masts()
    {
        if (p.masts <= 0) return; float high = Mathf.Clamp(p.length * .19f, 24, 74); var ends = mastTop;
        for (int i = 0; i < p.masts; i++)
        {
            float u = p.masts == 1 ? p.foredeck : p.masts == 2 ? (i == 0 ? (p.foredeck + p.houseFront) * .5f + .03f : (p.poop + p.houseBack) * .5f) : Mathf.Lerp(p.foredeck - .02f, p.poop + .02f, i / (p.masts - 1f)); foreach (float f in funnelZ) if (Mathf.Abs(u * H - f) < p.funnelWide + 5) u = (f + p.funnelWide + 7) / H;
            float y = u < p.houseFront && u > p.houseBack ? top : DeckY(u), z = u * H, lean = high * .035f, r = high * .0095f; Vector3 a = new Vector3(0, y, z), b = new Vector3(0, p.side + high, z - lean); Look(Plain, p.mast); Tube(a, Vector3.Lerp(a, b, .62f), r * 1.25f, r, 10, false); Tube(Vector3.Lerp(a, b, .6f), b, r * .78f, r * .3f, 8); ends.Add(b);
            Look(Plain, Dark); float w = Wide(u, y) - .3f; for (int d = -1; d <= 1; d += 2) { for (int k = 0; k < 4; k++) Wire(Vector3.Lerp(a, b, .60f), new Vector3(d * w, y + .1f, z - 1 - k * 1.5f), .045f); for (int k = 1; k < 13; k++) { float q = k / 14f; Vector3 m = Vector3.Lerp(new Vector3(d * w, y, z - 1), Vector3.Lerp(a, b, .6f), q), m2 = Vector3.Lerp(new Vector3(d * w, y, z - 5.5f), Vector3.Lerp(a, b, .6f), q); Wire(m, m2, .03f); } }
            if (i == 0) { Look(Plain, White); Vector3 c = Vector3.Lerp(a, b, .47f); Tube(c + Vector3.forward * .4f, c + new Vector3(0, 1.2f, .4f), .75f, .85f, 12, false); Look(Shiny, White); Tube(Vector3.Lerp(a, b, .7f) + Vector3.forward * .3f, Vector3.Lerp(a, b, .7f) + new Vector3(0, .5f, .4f), .2f, .2f, 8); }
            else if (p.masts > 2 || p.kind != ShipPlan.Kind.Liner) { Look(Plain, p.mast); for (int d = -1; d <= 1; d += 2) Tube(Vector3.Lerp(a, b, .08f), a + new Vector3(d * 2.4f, high * .34f, high * .22f), r * .5f, r * .35f, 6); }
        }
        Look(Plain, Dark); for (int i = 0; i + 1 < ends.Count; i++) { Wire(ends[i], ends[i + 1], .04f); Wire(ends[i] + new Vector3(.9f, -.7f, 0), ends[i + 1] + new Vector3(.9f, -.7f, 0), .03f); Wire(ends[i] + new Vector3(-.9f, -.7f, 0), ends[i + 1] + new Vector3(-.9f, -.7f, 0), .03f); }
        Wire(ends[0], new Vector3(0, DeckY(.97f) + 1, Z(.97f, p.side)), .05f); if (ends.Count > 1) Wire(ends[ends.Count - 1], new Vector3(0, DeckY(-.95f) + 1, -.95f * H), .05f);
        float yf = DeckY(-.985f); Look(Plain, p.mast); Vector3 fp = new Vector3(0, yf, -.985f * H); Tube(fp, fp + new Vector3(0, 5.5f, -1.6f), .1f, .06f, 6);
    }
    void Screws()
    {
        float r = Mathf.Min(p.draft * .33f, 4.4f), y = -p.draft + r * 1.25f; int n = Mathf.Max(1, p.screws);
        for (int i = 0; i < n; i++)
        {
            bool mid = n % 2 == 1 && i == n - 1; int pair = i / 2; float d = mid ? 0 : i % 2 == 0 ? 1 : -1, u = mid ? -.955f : -.90f + pair * .05f, x = mid ? 0 : d * (W * .34f + pair * r * 1.6f); Vector3 c = new Vector3(x, y + (mid ? 0 : .4f), Z(u, y)); Look(Plain, p.bottom); if (!mid) Tube(c, c + new Vector3(-d * r * .5f, .3f, p.length * .06f), .42f, .8f, 10, false);
            Look(Shiny, Bronze); Tube(c + Vector3.forward * .5f, c - Vector3.forward * 1.1f, .55f, .12f, 10);
            for (int b = 0; b < (mid ? 4 : 3); b++) { Quaternion q = Quaternion.Euler(0, 0, b * (mid ? 90 : 120) + 20); int hand = d < 0 ? -1 : 1; Grid(5, 4, (a, e) => { float h = a / 5f, ww = Mathf.Sin(Mathf.Clamp01(h * .86f + .14f) * Mathf.PI) * .42f * r * (e / 4f - .5f) * 2, tw = Mathf.Lerp(62, 24, h) * Mathf.Deg2Rad; return c + q * new Vector3(ww * Mathf.Cos(tw) * hand, r * (.12f + .88f * h), ww * Mathf.Sin(tw)); }); }
        }
        Look(Plate, p.bottom); float zr = Tail(-p.draft * .5f) - .3f; Grid(6, 6, (i, j) => { float q = j / 6f, k = i / 3f - 1; float y2 = Mathf.Lerp(-p.draft + .3f, .6f, q), len = p.length * .021f * Mathf.Sqrt(Mathf.Max(.05f, 1 - Mathf.Pow(q * 1.6f - .7f, 2))); return new Vector3(Mathf.Sin(i / 6f * Mathf.PI * 2) * .28f, y2, zr + 1.2f - (1 - Mathf.Abs(k)) * -1 * 0 - len * (1 - Mathf.Cos(i / 6f * Mathf.PI * 2)) * .5f - .2f); });
    }

    // ---- funnels
    void Funnels()
    {
        float from = p.funnelFrom; if (p.kind == ShipPlan.Kind.Liner) from = Mathf.Min(from, (p.houseFront * H - Mathf.Max(0, p.tiers - 1) * p.length * .012f - W * .55f - Mathf.Clamp(p.length * .05f, 8, 26) - p.funnelWide * 1.5f - 2) / H);      // never in the bridge
        for (int i = 0; i < p.funnels; i++) funnelZ.Add((p.funnels == 1 ? from : Mathf.Lerp(from, p.funnelTo, i / (p.funnels - 1f))) * H);
    }
    void FunnelMesh(int n)
    {
        New(); float h = p.funnelHigh, r = p.funnelWide, lean = Mathf.Tan(p.funnelLean * Mathf.Deg2Rad), oval = 1.35f, black = .74f; var type = p.pipe; if (type == ShipPlan.Pipe.Classic) oval = 1.28f; else if (type == ShipPlan.Pipe.Oval) oval = 1.75f; else if (type == ShipPlan.Pipe.Tall) { h *= 1.28f; r *= .82f; oval = 1.1f; } else if (type == ShipPlan.Pipe.Motor) { h *= .58f; r *= 1.25f; oval = 1.7f; black = .8f; } else if (type == ShipPlan.Pipe.Modern) { h *= .82f; r *= .95f; oval = 1.9f; lean += .22f; } else { r *= .62f; oval = 1.2f; }
        float foot = -2.4f; int sides = 28; pipeHigh = h; pipeWide = r; pipeLean = lean;
        for (int tw = type == ShipPlan.Pipe.Twin ? -1 : 0; tw <= (type == ShipPlan.Pipe.Twin ? 1 : 0); tw += 2)
        {
            float x0 = tw * r * 1.45f; System.Func<int, float, float, Vector3> ring = (i, y, k) => { float a = i * Mathf.PI * 2 / sides, slim = type == ShipPlan.Pipe.Modern ? 1 - .22f * Mathf.Clamp01(y / h) : 1; float rake = type == ShipPlan.Pipe.Modern ? Mathf.Sin(a) * y / h * r * .5f : 0; return new Vector3(x0 + Mathf.Cos(a) * r * k * slim, y + rake * (y > h * .9f ? 1 : 0), Mathf.Sin(a) * r * oval * k * slim - y * lean); };
            System.Action<float, float, float, float> part = (a, b, ka, kb) => Grid(sides, 4, (i, j) => ring(i, Mathf.Lerp(a, b, j / 4f), Mathf.Lerp(ka, kb, j / 4f)), (i, j) => new Vector2(i * 6.283f * r / sides, Mathf.Lerp(a, b, j / 4f)));
            Look(Pipe, p.funnel); part(foot, h * black, 1, 1); Look(Pipe, p.top); part(h * black, h, 1, 1); part(h, h - .3f, 1.02f, .93f); part(h - .3f, h * .8f, .93f, .9f); Look(Plain, ShipPlan.C(8, 8, 9)); Grid(sides, 1, (i, j) => ring(i, h * .82f, j == 0 ? .93f : .001f));
            Look(Pipe, p.top); part(h - .55f, h - .15f, 1.045f, 1.045f); Look(Pipe, p.funnel); part(h * .3f, h * .3f + .18f, 1.02f, 1.02f); part(h * .55f, h * .55f + .18f, 1.02f, 1.02f); Look(Plain, trim); part(foot, foot + 3.3f, 1.1f, 1.1f); part(foot + 3.3f, foot + 3.45f, 1.1f, 1);
            if (type != ShipPlan.Pipe.Motor) { Look(Plain, p.kind == ShipPlan.Kind.Liner ? Bronze : p.funnel); for (int d = -1; d <= 1; d += 2) { float x = x0 + d * r * .34f; System.Func<float, Vector3> up = y => new Vector3(x, y, r * oval * 1.0f + .28f - y * lean); Tube(up(foot), up(h * .97f), .16f, .16f, 6); Tube(up(h * .62f) + Vector3.forward * .1f, up(h * .62f) + new Vector3(0, .7f, .5f), .14f, .32f, 8); } }       // steam pipes and whistle
            Look(Plain, Dark); for (int k = 0; k < 14; k++) { float y = 1 + k * (h * .86f) / 14; Box(new Vector3(x0 + r + .12f, y, -y * lean), new Vector3(.12f, .05f, .5f), true); }
        }
        if (type == ShipPlan.Pipe.Modern) { Look(Pipe, p.funnel); for (int d = -1; d <= 1; d += 2) { int k = d; Grid(4, 1, (i, j) => { float q = i / 4f; return new Vector3(k * r * (.7f + j * .9f), h * (.52f + .1f * q) + j * .4f, (1 - q * 2) * r * oval * .8f - h * .55f * lean - j * 1.2f); }); } }
        funnelMeshes.Add(Done("Funnel " + (n + 1))); float z = funnelZ[n], y0 = base_; Vector3 at = new Vector3(0, y0, z); funnelAt.Add(at);
        New(); Look(Plain, Dark); float hw = p.funnelHigh * (type == ShipPlan.Pipe.Tall ? 1.28f : type == ShipPlan.Pipe.Motor ? .58f : 1), edge = W - 1.4f; if (p.kind == ShipPlan.Kind.Liner) for (int d = -1; d <= 1; d += 2) for (int k = 0; k < 4; k++) for (int q = 0; q < 2; q++) { float hy = hw * (q == 0 ? .86f : .55f); Wire(at + new Vector3(d * r, hy, -hy * lean), new Vector3(d * edge, top + .1f, z + (k - 1.5f) * p.funnelWide * 2.1f), .035f); }
        wireMeshes.Add(Done("Funnel wires " + (n + 1)));
    }

    public ShipMaker(ShipPlan plan, bool loose = false)      // loose: the guns are parts that can turn (War)
    {
        this.loose = loose; p = plan; H = p.Half; W = p.beam * .5f; New(); Funnels(); Hull(); if (p.kind == ShipPlan.Kind.Liner) { Liner(); Masts(); if (p.fore + p.aft > 0 || p.laser) Armed(); } else if (p.kind == ShipPlan.Kind.Cargo) Cargo(); else if (p.kind == ShipPlan.Kind.Tanker) Tanker(); else { Warship(); if (p.laser) Cannon(new Vector3(0, DeckY(.80f) - .1f, .80f * H), p.beam / 60); } Screws(); hull = Done(p.name + " hull"); for (int i = 0; i < p.funnels; i++) FunnelMesh(i);
    }

    /// The turning guns of the ship that was built last.
    public class Placed { public Gun gun; public Transform turn, tube; public float yaw, pitch; } public readonly List<Placed> placed = new List<Placed>();
    /// The ship as objects, with the same part names as the Titanic. cranes: the lifeboat stations, may be null.
    public GameObject Build(Material paint, Mesh cranes = null, Material cranePaint = null, Mesh boat = null)
    {
        var g = new GameObject(p.name); System.Func<string, Mesh, Material, Vector3, Transform> add = (n, m, mat, at) => { var o = new GameObject(n); o.transform.SetParent(g.transform, false); o.transform.localPosition = at; o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = mat; return o.transform; };
        add("Hull", hull, paint, Vector3.zero); for (int i = 0; i < funnelMeshes.Count; i++) { add("Funnel_" + (i + 1), funnelMeshes[i], paint, funnelAt[i]); add("Funnel_" + (i + 1) + "_Wires", wireMeshes[i], paint, Vector3.zero); }
        placed.Clear(); foreach (var q in guns) { var turn = add("Gun", q.body, paint, q.at); Transform tube = null; if (q.tube) { tube = add("Cannon", q.tube, paint, Vector3.zero); tube.SetParent(turn, false); tube.localPosition = new Vector3(0, q.pivot, 0); } placed.Add(new Placed { gun = q, turn = turn, tube = tube }); }
        for (int i = 0; i < boatAt.Count && cranes; i++) { var b = add("Lifeboat_" + (i + 1).ToString("00"), cranes, cranePaint, boatAt[i]); if (boat) { var o = new GameObject("Boat"); o.transform.SetParent(b, false); o.AddComponent<MeshFilter>().sharedMesh = boat; o.AddComponent<MeshRenderer>().sharedMaterial = cranePaint; } }
        return g;
    }
}

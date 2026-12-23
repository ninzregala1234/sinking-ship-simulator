using System.Collections.Generic;
using UnityEngine;

/// The port of Halden: a pier with a passenger hall, cranes, a quay, a town on a hill, woods, a lighthouse. She starts tied up here.
/// World space: the liner lies at 0,0 with her bow to +Z (the open sea); the pier is on her left, the town behind her.
public partial class Port : MonoBehaviour
{
    public Material look, rope; public Sinking ship; public Rescue rescue;
    public const float Edge = -19, Back = -57, Head = 165, Deck = 5.2f, Quay = -242;       // pier: edge next to the ship, other edge, far end; height; front of the quay
    static Port me; Renderer[] parts; Transform gang; LineRenderer[] ropes; float pulled; bool told; readonly Vector3[] tie = new Vector3[6], cleat = new Vector3[6];

    // ---- the lie of the land
    static float Shore(float x) { float a = Mathf.Max(0, Mathf.Abs(x) - 430), t = Mathf.SmoothStep(0, 1, a / 1000); return Quay - 8 + t * (x > 0 ? 620 : 760) + Mathf.Min(a, 160) / 160 * (Mathf.PerlinNoise(x * .006f + 40, 3) - .5f) * 170; }
    public static float Hill(float x, float z)
    {
        float inland = Shore(x) - z; if (inland < 0) return Mathf.Max(-9, inland * .8f); float town = 1 - Mathf.SmoothStep(0, 1, (Mathf.Abs(x) - 430) / 220), n = Mathf.PerlinNoise(x * .0016f + 9, z * .0016f + 30) * .62f + Mathf.PerlinNoise(x * .0051f + 3, z * .0051f + 60) * .27f + Mathf.PerlinNoise(x * .017f, z * .017f + 90) * .11f;
        float wild = 1.5f + 7 * Mathf.Clamp01(inland / 22) + n * 330 * Mathf.SmoothStep(0, 1, inland / 1100) + (n - .3f) * 60 * Mathf.Clamp01(inland / 160), street = Deck + Mathf.Max(0, inland - 78) * .115f + n * 300 * Mathf.SmoothStep(0, 1, (inland - 380) / 1000); return Mathf.Lerp(Mathf.Max(1, wild), street, town);
    }
    /// Height of land, quay, pier and hall: the camera stays above it.
    public static float Ground(float x, float z) { return !me ? -9 : isle ? GroundIsle(x, z) : Built(x, z, z < Shore(x) + 9 ? Hill(x, z) : -9); }
    static float Built(float x, float z, float h) { if (x < Edge && x > Back && z < Head) h = Mathf.Max(h, x < -28 && x > -52 && z < 108 && z > -122 ? 19 : Deck); if (z < Quay && z > Quay - 400 && Mathf.Abs(x) < 440) h += 14; return h; }
    static bool OnPier(Vector3 p) { return p.x < Edge + 1 && p.x > Back - 1 && p.z < Head + 1 && p.z > Quay - 20; }
    /// No boat can be here: pier or land.
    public static bool Solid(Vector3 p) { return me && (isle ? SolidIsle(p) : OnPier(p) || p.z < Shore(p.x) + 8 || p.x > 424 && p.x < 450 && p.z < 170); }
    public static bool Near(Vector3 p) { if (!me) return false; if (!isle) return p.z < 700 && Mathf.Abs(p.x) < 1500; Vector3 l = In(p); return Mathf.Abs(l.x) < 900 && l.z < 700 && l.z > -700 || Isles.Height(p.x, p.z) > -45; }
    /// How far she must be pushed so that no part of her is in the pier or on land.
    public static Vector3 Push(Sinking s)
    {
        return Push(s.transform.position, s.Heading, Vessel.Half, z => Mathf.Max(ShipMap.Half(0, z), ShipMap.Half(Mathf.Min(6, Vessel.Side - .6f), z)));
    }
    public static Vector3 Touched;       // where the last push came from
    public static Vector3 Push(Vector3 at, float yaw, float half, System.Func<float, float> wide)
    {
        if (!me || !Near(at)) return Vector3.zero; Vector3 best = Vector3.zero; Quaternion face = Quaternion.Euler(0, yaw, 0);
        for (int i = -10; i <= 10; i++) for (int d = -1; d <= 1; d += 2)
        {
            float z = i * half * .0985f; Vector3 w = at + face * new Vector3(d * wide(Mathf.Clamp(z, 3 - half, half - 3)), 0, z), p = In(w), by = Vector3.zero;
            if (p.x < Edge + 1.5f && p.x > Back - 1.5f && p.z < Head + 1 && (!isle || p.z > Quay - 20)) { float right = Edge + 1.5f - p.x, left = p.x - Back + 1.5f, out_ = Head + 1 - p.z; by = out_ < right && out_ < left ? new Vector3(0, 0, out_) : right < left ? new Vector3(right, 0, 0) : new Vector3(-left, 0, 0); if (isle) by = turn * by; }
            else if (isle) by = LandIsle(w, p);
            else { float deep = Shore(p.x) + (p.x > 105 && p.x < 205 || p.x > -345 && p.x < -225 ? 26 : 9) - p.z; if (deep > 0) by = new Vector3(0, 0, Mathf.Min(deep, 4)); else if (p.x > 422 && p.x < 452 && p.z < 172) by = new Vector3(p.x < 437 ? 422 - p.x : 452 - p.x, 0, 0); }
            if (by.sqrMagnitude > best.sqrMagnitude) { best = by; Touched = w; }
        }
        return best;
    }

    // ---- collecting points
    readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color32> col = new List<Color32>(); readonly List<int> t = new List<int>(); Color32 paint; System.Random dice = new System.Random(21);
    const int Plain = 0, Stone = 1, Brick = 2, Boards = 3, Roof = 4, Land = 5, Planks = 6, Leaf = 7, Shiny = 8;
    float R(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }
    void Look(int kind, int r, int g, int b) { paint = new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), (byte)Mathf.RoundToInt(kind * 255f / 32)); }
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float w, float h, float u0 = 0) { int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(new Vector2(u0, 0)); uv.Add(new Vector2(u0 + w, 0)); uv.Add(new Vector2(u0 + w, h)); uv.Add(new Vector2(u0, h)); for (int i = 0; i < 4; i++) col.Add(paint); t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o); t.Add(o + 3); t.Add(o + 2); }
    void Box(float x0, float x1, float y0, float y1, float z0, float z1, bool under = false)
    {
        float w = x1 - x0, h = y1 - y0, l = z1 - z0; Quad(new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), w, h); Quad(new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), w, h);
        Quad(new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), l, h); Quad(new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), l, h); Quad(new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), w, l); if (under) Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), w, l);
    }
    void Beam(Vector3 a, Vector3 b, float r, int n = 4, float r2 = -1)
    {
        if (r2 < 0) r2 = r; Vector3 f = (b - a).normalized, s = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.forward : Vector3.up).normalized, u = Vector3.Cross(s, f); int o = v.Count; float len = (b - a).magnitude;
        for (int i = 0; i <= n; i++) { float q = (i + .5f) * Mathf.PI * 2 / n; Vector3 d = s * Mathf.Cos(q) + u * Mathf.Sin(q); v.Add(a + d * r); v.Add(b + d * r2); uv.Add(new Vector2(i * 6.28f * r / n, 0)); uv.Add(new Vector2(i * 6.28f * r / n, len)); col.Add(paint); col.Add(paint); }
        for (int i = 0; i < n; i++) { int k = o + i * 2; t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3); }
    }
    /// A house: walls, pointed roof along x (or z), chimney.
    void House(float x, float z, float y, float w, float l, float h, float rise, bool alongX, int kind, Color32 wall, Color32 roof, bool chimney = true)
    {
        paint = wall; Kind(kind); float x0 = x - w / 2, x1 = x + w / 2, z0 = z - l / 2, z1 = z + l / 2, y1 = y + h, top = y1 + rise, e = .55f; Box(x0, x1, y - 6, y1, z0, z1); int first = v.Count - 20, shift = dice.Next(4); for (int i = 0; i < 20; i++) { Vector2 q = uv[first + i]; q.y -= 6; if (kind > 8) { float side = i < 8 ? w : l, tall = kind < 11 ? 9.82f : 10.25f, low = kind > 10 && h < 7 ? 3.5f : 0; q = new Vector2(q.x / side * Mathf.Max(1, Mathf.Round(side / 3)) * .25f + shift * .25f, (low + q.y / h * (tall - low)) / 12); } uv[first + i] = q; } if (kind > 10) Kind(Plain); else if (kind > 8) Kind(Bricks);
        if (alongX) for (int s = 0; s < 2; s++) { float q = s == 0 ? x0 : x1; int o = v.Count; v.Add(new Vector3(q, y1, z0)); v.Add(new Vector3(q, y1, z1)); v.Add(new Vector3(q, top, z)); uv.Add(new Vector2(.1f, .1f)); uv.Add(new Vector2(.1f, .1f)); uv.Add(new Vector2(.1f, .1f)); for (int i = 0; i < 3; i++) { col.Add(paint); t.Add(o + (s == 0 ? i : 2 - i)); } }
        else for (int s = 0; s < 2; s++) { float q = s == 0 ? z0 : z1; int o = v.Count; v.Add(new Vector3(x0, y1, q)); v.Add(new Vector3(x1, y1, q)); v.Add(new Vector3(x, top, q)); uv.Add(new Vector2(.1f, .1f)); uv.Add(new Vector2(.1f, .1f)); uv.Add(new Vector2(.1f, .1f)); for (int i = 0; i < 3; i++) { col.Add(paint); t.Add(o + (s == 1 ? i : 2 - i)); } }
        if (kind == 9 || kind == 10) for (int i = v.Count - 6; i < v.Count; i++) uv[i] = new Vector2(v[i].x + v[i].z, v[i].y) / 3;
        paint = roof; paint.a = (byte)Mathf.RoundToInt(Roof * 255f / 32); float half = (alongX ? l : w) / 2, drop = rise / half * e, slant = Mathf.Sqrt(half * half + rise * rise) + e;
        if (alongX) { Quad(new Vector3(x0 - e, y1 - drop, z1 + e), new Vector3(x1 + e, y1 - drop, z1 + e), new Vector3(x1 + e, top + .1f, z), new Vector3(x0 - e, top + .1f, z), w, slant); Quad(new Vector3(x1 + e, y1 - drop, z0 - e), new Vector3(x0 - e, y1 - drop, z0 - e), new Vector3(x0 - e, top + .1f, z), new Vector3(x1 + e, top + .1f, z), w, slant); }
        else { Quad(new Vector3(x1 + e, y1 - drop, z1 + e), new Vector3(x1 + e, y1 - drop, z0 - e), new Vector3(x, top + .1f, z0 - e), new Vector3(x, top + .1f, z1 + e), l, slant); Quad(new Vector3(x0 - e, y1 - drop, z0 - e), new Vector3(x0 - e, y1 - drop, z1 + e), new Vector3(x, top + .1f, z1 + e), new Vector3(x, top + .1f, z0 - e), l, slant); }
        if (chimney) { Look(Plain, 118, 66, 50); float cx = alongX ? x + w * .28f : x, cz = alongX ? z : z + l * .25f; Box(cx - .45f, cx + .45f, y1, top + 1.3f, cz - .45f, cz + .45f); }
    }
    void Letters(string s, Vector3 at, Vector3 right, float size)
    {
        float w = size * .62f, r = size * .085f; at -= right * (s.Length * size * .84f - size * .22f) * .5f;
        foreach (char c in s)
        {
            Vector3 a = at, b = at + right * w, u = Vector3.up * size; System.Action<Vector3, Vector3> bar = (p, q) => Beam(p, q, r); at += right * size * .84f;
            if (c == 'H') { bar(a, a + u); bar(b, b + u); bar(a + u * .5f, b + u * .5f); } else if (c == 'A') { bar(a, (a + b) / 2 + u); bar(b, (a + b) / 2 + u); bar(Vector3.Lerp(a, (a + b) / 2 + u, .35f), Vector3.Lerp(b, (a + b) / 2 + u, .35f)); } else if (c == 'L') { bar(a, a + u); bar(a + Vector3.up * r, b + Vector3.up * r); }
            else if (c == 'D') { bar(a, a + u); bar(a + u, a + right * w * .55f + u); bar(a, a + right * w * .55f); bar(a + right * w * .55f + u, b + u * .7f); bar(b + u * .7f, b + u * .3f); bar(b + u * .3f, a + right * w * .55f); } else if (c == 'E') { bar(a, a + u); bar(a + u, b + u); bar(a + u * .5f, a + right * w * .8f + u * .5f); bar(a, b); } else if (c == 'N') { bar(a, a + u); bar(b, b + u); bar(a + u, b); } else Stroke(c, a, right * w, u, r);
        }
    }
    Renderer Done(string n)
    {
        var m = new Mesh { name = n }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0); if (nrm.Count == m.vertexCount) m.SetNormals(nrm); else m.RecalculateNormals(); nrm.Clear(); m.RecalculateBounds(); m.UploadMeshData(true); v.Clear(); uv.Clear(); col.Clear(); t.Clear();
        var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = look; return r;
    }

    // ---- building it
    void Hills()
    {
        var ds = new List<float> { -60, -14, -6, 0, 6, 14, 26, 44, 66 }; for (float d = 90; d < 2100; d *= 1.115f) ds.Add(d); int nx = 190, nd = ds.Count - 1; float At(int i) { float k = i / (float)nx * 2 - 1; return Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 1.35f) * 3600; }
        for (int i = 0; i <= nx; i++) for (int j = 0; j <= nd; j++)
        {
            float x = At(i), z = Shore(x) - ds[j], y = Hill(x, z); bool town = Mathf.Abs(x) < 460 && ds[j] < 85 && ds[j] > -1; if (town) Look(Land, 122, 120, 115); else Look(Land, 92, 95, 58); v.Add(new Vector3(x, y, z)); uv.Add(Vector2.zero); col.Add(paint);
            if (i < nx && j < nd) { int k = i * (nd + 1) + j; t.Add(k); t.Add(k + nd + 1); t.Add(k + 1); t.Add(k + 1); t.Add(k + nd + 1); t.Add(k + nd + 2); }
        }
        for (int i = 0; i < t.Count; i += 3) { int k = t[i]; t[i] = t[i + 1]; t[i + 1] = k; }
    }
    void Pier()
    {
        Look(Cobble, 236, 228, 216); Box(Back, Edge, 4, Deck, Quay - 20, Head, true); for (int i = v.Count - 24; i < v.Count; i++) uv[i] *= .3f; Look(Planks, 150, 132, 106); Box(Edge - 2.6f, Edge, Deck - .2f, Deck + .03f, Quay, Head); Look(Plain, 70, 58, 46); Box(Edge, Edge + .5f, 3.4f, Deck + .35f, Quay, Head); Box(Back - .5f, Back, 3.4f, Deck + .35f, Quay, Head); Box(Back, Edge, 3.4f, Deck + .35f, Head, Head + .5f);
        for (float z = Quay + 6; z <= Head; z += 9) { Look(Planks, 92, 76, 58); for (int k = 0; k < 5; k++) { float x = Mathf.Lerp(Back + 1, Edge - 1, k / 4f); Beam(new Vector3(x, -9, z), new Vector3(x, 4.2f, z), .55f, k == 0 || k == 4 ? 7 : 4); } Beam(new Vector3(Back + 1, 3.3f, z), new Vector3(Edge - 1, 3.3f, z), .4f); Beam(new Vector3(Edge + .75f, -3, z + 4), new Vector3(Edge + .75f, Deck + .2f, z + 4), .28f, 5); }
        for (float z = -120; z <= 150; z += 22.5f) { Look(Plain, 40, 40, 42); Beam(new Vector3(Edge - 1.2f, Deck, z), new Vector3(Edge - 1.2f, Deck + .5f, z), .27f, 10, .22f); Beam(new Vector3(Edge - 1.2f, Deck + .5f, z), new Vector3(Edge - 1.2f, Deck + .72f, z), .38f, 10, .34f); Disc(new Vector3(Edge - 1.2f, Deck + .72f, z), Vector3.right, .35f, true); Look(Plain, 34, 32, 30); Beam(new Vector3(Edge + 1.6f, -.8f, z + 8), new Vector3(Edge + 1.6f, 2.6f, z + 8), .95f, 9); }                    // bollards, fenders
        // the brick passenger hall: flat photo walls, and real walls in front of them near the camera
        float h0 = -120, h1 = 108, up = Deck + 9.82f; White(); Wall(9, -51, -29.5f, h1, h1, Deck, 9.82f, 1); Wall(9, -51, -29.5f, h0, h0, Deck, 9.82f, -1); Side(9, -51, h0, h1, Deck, 9.82f, -1); Side(10, -29.5f, h0, h1, Deck, 9.82f, 1);
        Look(Metal, 214, 226, 220); Quad(new Vector3(-51, up - .5f, h1), new Vector3(-29.5f, up - .5f, h1), new Vector3(-29.5f, up - .5f, h0), new Vector3(-51, up - .5f, h0), 7, 76); for (int s = -1; s <= 1; s += 2) { Vector3 a = new Vector3(-40.25f + s * 9.6f, up - .4f, h1 - 1), b = new Vector3(-40.25f + s * 9.6f, up - .4f, h0 + 1), c = new Vector3(-40.25f, up + 2.1f, h0 + 1), e = new Vector3(-40.25f, up + 2.1f, h1 - 1); if (s > 0) Quad(a, b, c, e, 75, 3.3f); else Quad(b, a, e, c, 75, 3.3f); Quad(new Vector3(-49.85f, up - .4f, s > 0 ? h1 - 1 : h0 + 1), new Vector3(-30.65f, up - .4f, s > 0 ? h1 - 1 : h0 + 1), c + Vector3.forward * (s > 0 ? h1 - h0 - 2 : 0), c + Vector3.forward * (s > 0 ? h1 - h0 - 2 : 0), 6, 1); }
        for (float z = h0 + 16; z < h1 - 10; z += 24) { Look(Plain, 70, 76, 74); Box(-41.6f, -38.9f, up + 1.2f, up + 2.9f, z, z + 8); Look(Shiny, 74, 88, 96); Box(-41.7f, -38.8f, up + 2.1f, up + 2.7f, z + .3f, z + 7.7f); }
        Look(Plain, 34, 52, 46); Box(-47.6f, -32.9f, Deck + 4.1f, Deck + 6.6f, h1, h1 + .2f);
        Crane(-48, 132, Deck, 35); Crane(-26, -150, Deck, 100); Look(Plain, 220, 216, 204); Beam(new Vector3(-40, Deck + 9.4f, 104), new Vector3(-40, Deck + 26, 104), .16f, 6, .08f); Look(Plain, 168, 36, 34); Quad(new Vector3(-40, Deck + 22.6f, 104), new Vector3(-45.5f, Deck + 22.2f, 103), new Vector3(-45.5f, Deck + 25, 103), new Vector3(-40, Deck + 25.6f, 104), 1, 1);
    }
    /// A quayside crane on four legs with a long lattice arm.
    void Crane(float x, float z, float y, float turn)
    {
        Color32 steel = new Color32(64, 88, 84, 0); Look(Plain, steel.r, steel.g, steel.b); float w = 3.2f; Quaternion q = Quaternion.Euler(0, turn, 0); Vector3 c = new Vector3(x, y + 11.5f, z), r = q * Vector3.right, f = q * Vector3.forward, foot = c + f * 1.4f + Vector3.up * .8f, tip = c + q * new Vector3(0, 15, 18), head = c - f * 1.2f + Vector3.up * 8;
        for (int i = 0; i < 4; i++) { float a = i % 2 * 2 - 1, b = i / 2 * 2 - 1; Beam(new Vector3(x + a * w, y, z + b * w), new Vector3(x + a * w * .6f, y + 11, z + b * w * .6f), .34f); Box(x + a * w - .5f, x + a * w + .5f, y, y + .9f, z + b * w - .5f, z + b * w + .5f); }
        for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) { float a = w * (1 - .16f * k), b = w * (.82f - .16f * k), y0 = y + 1 + k * 5, y1 = y + 5.6f + k * 5; Beam(new Vector3(x - a, y0, z + s * a), new Vector3(x + b, y1, z + s * b), .13f); Beam(new Vector3(x + a, y0, z + s * a), new Vector3(x - b, y1, z + s * b), .13f); Beam(new Vector3(x + s * a, y0, z - a), new Vector3(x + s * b, y1, z + b), .13f); Beam(new Vector3(x + s * a, y0, z + a), new Vector3(x + s * b, y1, z - b), .13f); Beam(new Vector3(x - b, y1, z + s * b), new Vector3(x + b, y1, z + s * b), .16f); Beam(new Vector3(x + s * b, y1, z - b), new Vector3(x + s * b, y1, z + b), .16f); }
        Box(x - 2.5f, x + 2.5f, y + 11, y + 11.5f, z - 2.5f, z + 2.5f, true); Lattice(foot, tip, r, 1.7f, .5f, 13); Lattice(c - f * .6f + Vector3.up * 3, head, r, 1.3f, .4f, 4); Look(Metal, 170, 200, 190); int o = v.Count; Box(-1.6f, 1.6f, 0, 3.2f, -2.8f, 1.2f, true); for (int i = o; i < v.Count; i++) { v[i] = c + q * v[i]; uv[i] *= .3f; } o = v.Count; Look(Shiny, 60, 76, 84); Box(-1.2f, 1.2f, 1.5f, 2.7f, 1.2f, 1.28f); for (int i = o; i < v.Count; i++) v[i] = c + q * v[i];
        Look(Plain, 30, 30, 32); for (int s = -1; s <= 1; s += 2) Beam(tip + r * s * .2f, head + r * s * .2f, .045f); Beam(head, c - f * 2.6f + Vector3.up * 3, .06f); Beam(tip, tip + Vector3.down * 13, .045f); Beam(tip + Vector3.down * 13, tip + Vector3.down * 14.2f, .32f, 6, .1f);
    }
    void Lattice(Vector3 a, Vector3 b, Vector3 side, float w0, float w1, int n)
    {
        Vector3 u = Vector3.Cross((b - a).normalized, side); System.Func<float, int, Vector3> p = (k, i) => Vector3.Lerp(a, b, k) + (side * (i % 4 < 2 ? 1 : -1) + u * (i % 4 == 0 || i % 4 == 3 ? 1 : -1)) * Mathf.Lerp(w0, w1, k) * .5f;
        for (int i = 0; i < 4; i++) { Beam(p(0, i), p(1, i), .11f); for (int k = 0; k < n; k++) Beam(p(k / (float)n, i), p((k + 1) / (float)n, i + 1), .055f, 3); }
    }
    // ---- photo walls: whole pictures are 12 m wide and high, the brick hall fills 9.82 m of it, the houses 10.25 m
    const int Cobble = 14, Metal = 15, Bricks = 16;
    void White(byte g = 255) { paint = new Color32(g, g, g, 0); }
    void Kind(int k) { paint.a = (byte)Mathf.RoundToInt(k * 255f / 32); }
    void Wall(int k, float x0, float x1, float z, float z1, float y, float h, int s) { Kind(k); float n = Mathf.Max(1, Mathf.Round((x1 - x0) / 3)) * .25f; Vector3 a = new Vector3(s > 0 ? x0 : x1, y, z), b = new Vector3(s > 0 ? x1 : x0, y, z); Quad(a, b, b + Vector3.up * h, a + Vector3.up * h, n, 9.82f / 12); }
    void Side(int k, float x, float z0, float z1, float y, float h, int s) { Kind(k); float n = Mathf.Max(1, Mathf.Round((z1 - z0) / 3)) * .25f; Vector3 a = new Vector3(x, y, s > 0 ? z1 : z0), b = new Vector3(x, y, s > 0 ? z0 : z1); Quad(a, b, b + Vector3.up * h, a + Vector3.up * h, s > 0 ? -n : n, 9.82f / 12); }
    // ---- real things made in Blender: Wall, Crate, Chest, Barrel, Truck, Lamp, Ring
    public TextAsset[] bits; class Bit { public Vector3[] p, n; public Vector2[] uv; public byte[] k; public int[] t; } readonly Bit[] things = new Bit[7]; readonly List<Vector3> nrm = new List<Vector3>(); Renderer props; Renderer[] near;
    Bit Thing(int i)
    {
        if (things[i] != null) return things[i]; var b = new Bit(); using (var r = new System.IO.BinaryReader(new System.IO.MemoryStream(bits[i].bytes)))
        { int c = r.ReadInt32(), m = r.ReadInt32(); b.p = new Vector3[c]; b.n = new Vector3[c]; b.uv = new Vector2[c]; b.k = new byte[c]; b.t = new int[m]; for (int j = 0; j < c; j++) b.p[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int j = 0; j < c; j++) b.n[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int j = 0; j < c; j++) b.uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int j = 0; j < c; j++) b.k[j] = (byte)Mathf.RoundToInt(r.ReadInt32() * 255f / 32); for (int j = 0; j < m; j++) b.t[j] = r.ReadInt32(); }
        return things[i] = b;
    }
    void Put(int i, Vector3 at, float turn, float size, int light = 255)
    {
        var b = Thing(i); int o = v.Count; Quaternion q = Quaternion.Euler(0, turn, 0); for (int j = 0; j < b.p.Length; j++) { v.Add(at + q * b.p[j] * size); nrm.Add(q * b.n[j]); uv.Add(b.uv[j]); int k = b.k[j]; col.Add(k == 0 ? new Color32(54, 70, 62, 0) : k == 64 ? new Color32(240, 226, 180, 64) : new Color32((byte)light, (byte)light, (byte)light, (byte)k)); } for (int j = 0; j < b.t.Length; j += 3) { t.Add(o + b.t[j]); t.Add(o + b.t[j + 2]); t.Add(o + b.t[j + 1]); }
    }
    void Pile(float x, float z, int n) { for (int i = 0; i < n; i++) { float s = R(1.5f, 2.2f), a = x + R(-.35f, .35f), b = z + i * 1.35f, turn = R(-14, 14) + 90; int k = dice.Next(3), l = 190 + dice.Next(60); if (k == 0) { for (int j = 0; j < 3; j++) Put(3, new Vector3(a + (j == 1 ? .45f : -.25f), Deck, b + j * .5f - .4f), R(0, 360), 1.15f, l); } else { Put(k, new Vector3(a, Deck, b), turn, s, l); if (R(0, 1) < .55f) Put(k, new Vector3(a + R(-.1f, .1f), Deck + (k == 1 ? .335f : .445f) * s, b), turn + R(-12, 12), s * .96f, l); } } }
    void Things()
    {
        for (float z = -112; z <= 155; z += 24) { Put(5, new Vector3(Edge - 3.6f, Deck, z), 90, 1.35f); Put(6, new Vector3(Edge - 3.6f, Deck + 1.7f, z - .14f), 0, .8f); }
        for (int i = 0; i < 19; i++) if (i % 4 != 2) Pile(-28, -120 + i * 12 + 6.9f, 1 + dice.Next(3)); for (int i = 0; i < 14; i++) Pile(R(-54, -26), R(113, 155), 2 + dice.Next(3)); for (int i = 0; i < 5; i++) Put(4, new Vector3(-27.4f, Deck, -108 + i * 48), R(0, 360), 1);
    }
    static readonly int[,] Walls = { { 158, 84, 70 }, { 226, 220, 204 }, { 206, 180, 124 }, { 158, 164, 164 }, { 190, 144, 110 }, { 128, 142, 136 }, { 232, 226, 214 }, { 164, 98, 82 } }, Roofs = { { 112, 72, 60 }, { 86, 82, 80 }, { 120, 82, 68 }, { 72, 74, 80 } };
    void Town()
    {
        Look(Stone, 150, 146, 136); Box(-440, 440, -8, Deck + .05f, Quay - 16, Quay); Look(Stone, 176, 170, 158); Box(-440, 440, Deck, Deck + .5f, Quay - .9f, Quay + .15f); for (float x = -420; x < 430; x += 18) if (x < Back - 4 || x > Edge + 4) { Look(Plain, 40, 40, 42); Beam(new Vector3(x, Deck, Quay - 2), new Vector3(x, Deck + .9f, Quay - 2), .3f, 7, .42f); }
        // warehouses along the quay
        for (int i = 0; i < 13; i++) { float x = -415 + i * 25 + (i > 12 ? 40 : 0); if (i > 7) x = 178 + (i - 8) * 44; bool big = i > 7; int k = i % 3 * 14; House(x, Quay - 36, Deck, big ? 36 : 21, 34, i % 2 == 0 ? 9.8f : 12.5f, big ? 5 : 6, false, 9 + i % 2, new Color32((byte)(222 + k), (byte)(214 + k), (byte)(208 + k), 0), new Color32(84, 78, 76, 0), false); }
        // the harbour hall with its clock tower
        House(60, Quay - 38, Deck, 96, 24, 14.5f, 6, true, 11, new Color32(206, 188, 152, 0), new Color32(84, 98, 96, 0)); House(60, Quay - 34, Deck, 22, 26, 17.5f, 6.5f, false, 13, new Color32(214, 198, 164, 0), new Color32(84, 98, 96, 0), false); Look(Brick, 210, 194, 158); Box(56, 64, Deck, Deck + 38, Quay - 44, Quay - 36); Look(Plain, 230, 222, 202); Box(55.4f, 64.6f, Deck + 29, Deck + 29.7f, Quay - 44.6f, Quay - 35.4f, true); Box(55.4f, 64.6f, Deck + 38, Deck + 38.8f, Quay - 44.6f, Quay - 35.4f, true);
        Look(Plain, 92, 134, 120); Spike(60, Quay - 40, Deck + 38.8f, 4.3f, 11, 4); for (int s = 0; s < 2; s++) { Look(Plain, 40, 40, 42); Vector3 m = s == 0 ? new Vector3(60, Deck + 33.8f, Quay - 35.9f) : new Vector3(64.1f, Deck + 33.8f, Quay - 40), n = s == 0 ? Vector3.forward : Vector3.right, r = s == 0 ? Vector3.right : Vector3.back; Disc(m, r, 3.1f); Look(Plain, 244, 240, 226); Disc(m + n * .08f, r, 2.8f); Look(Plain, 24, 24, 26); for (int h = 0; h < 12; h++) { float a = h * Mathf.PI / 6; Vector3 d = r * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); Beam(m + n * .14f + d * 2.2f, m + n * .14f + d * 2.6f, .09f); } Beam(m + n * .16f, m + n * .16f + (r * .7f + Vector3.up).normalized * 1.5f, .13f); Beam(m + n * .16f, m + n * .16f + (r * -.3f + Vector3.up).normalized * 2.3f, .09f); }
        if (!isle) Signs("HALDEN");
        // houses in rows up the hill
        for (int row = 0; row < 11; row++) for (float x = -425 + R(0, 9); x < 430; )
        {
            float w = R(8.5f, 13), inland = 92 + row * 31 + R(-3, 3); if (Mathf.Abs(x + w / 2) > 440 - row * 16 || R(0, 1) < .07f + row * .035f || Mathf.Abs(x + 150) < 24 && (row == 4 || row == 5)) { x += w + 5; continue; } float z = Shore(x) - inland, y = Hill(x + w / 2, z - 4) + .3f; int c = dice.Next(8), q = dice.Next(4), j = dice.Next(22) - 11; bool stone = row < 2 || R(0, 1) < .15f;
            House(x + w / 2, z, y, w, R(8, 10.5f), stone ? 8.7f : R(0, 1) < .5f ? 5.8f : 8.7f, R(3, 4.4f), R(0, 1) < .62f, 11 + (c + q) % 3, new Color32((byte)Mathf.Clamp(Walls[c, 0] + j, 0, 255), (byte)Mathf.Clamp(Walls[c, 1] + j, 0, 255), (byte)Mathf.Clamp(Walls[c, 2] + j, 0, 255), 0), new Color32((byte)(Roofs[q, 0] + j), (byte)(Roofs[q, 1] + j), (byte)(Roofs[q, 2] + j), 0)); x += w + (row < 3 ? R(.4f, 3) : R(3, 11));
        }
        // the church
        float cz2 = Shore(-150) - 232, cy = Hill(-150, cz2) + .5f; House(-150, cz2, cy, 13, 30, 11, 8, false, Boards, new Color32(238, 234, 222, 0), new Color32(76, 80, 86, 0), false); Look(Boards, 240, 236, 226); Box(-153.5f, -146.5f, cy - 5, cy + 22, cz2 + 14, cz2 + 21); Look(Roof, 72, 104, 96); Spike(-150, cz2 + 17.5f, cy + 22, 4, 23, 4);
        // breakwater with the lighthouse
        for (float z = Quay - 10; z < 160; z += 5.5f) for (int k = 0; k < 3; k++) { int g = 88 + dice.Next(40); Look(Stone, g + 6, g + 2, g - 6); float x = 429 + k * 5.5f + R(-1, 1), h = k == 1 ? R(3.4f, 4.4f) : R(.8f, 2.6f), s = R(3.2f, 4.4f); Rock(new Vector3(x, h - s, z + R(-1, 1)), s); }
        Look(Stone, 172, 166, 152); Box(430, 442, -4, 4.6f, Quay - 10, 158); Look(Stone, 186, 180, 166); Beam(new Vector3(436, -4, 150), new Vector3(436, 6, 150), 9, 14, 8); for (int k = 0; k < 5; k++) { if (k % 2 == 0) Look(Plain, 238, 234, 224); else Look(Plain, 188, 44, 36); Beam(new Vector3(436, 6 + k * 4.4f, 150), new Vector3(436, 6 + (k + 1) * 4.4f, 150), 3.3f - k * .22f, 18, 3.3f - (k + 1) * .22f); }
        Look(Plain, 40, 44, 46); Beam(new Vector3(436, 28, 150), new Vector3(436, 28.6f, 150), 3.1f, 16); Disc(new Vector3(436, 28.6f, 150), Vector3.right, 3.1f, true); Look(Shiny, 250, 238, 190); Beam(new Vector3(436, 28.6f, 150), new Vector3(436, 31.4f, 150), 1.6f, 10); Look(Plain, 188, 44, 36); Spike(436, 150, 31.4f, 2.1f, 2.4f, 12);
        Crane(110, Quay - 7, Deck, 20); Crane(240, Quay - 7, Deck, -30); Crane(330, Quay - 7, Deck, 10); Crane(-200, Quay - 7, Deck, 25);
        if (isle) Boats();
    }
    /// The small boats at the quay sink and rise with the sea in a tsunami.
    public void Skiffs(float y, bool there) { if (!skiffs) return; skiffs.transform.localPosition = Vector3.up * y; skiffs.gameObject.SetActive(there); } Renderer skiffs;
    void Boats()
    {
        for (int i = 0; i < 9; i++) { float x = i < 5 ? 120 + i * 17 : -330 + i * 22, z = Quay + 9 + i % 2 * 5; int c = i % 5; Skiff(new Vector3(x, 0, z), R(-14, 14) + 90, R(9, 14), c); }
    }
    void Skiff(Vector3 at, float turn, float len, int c)
    {
        Quaternion q = Quaternion.Euler(0, turn, 0); float w = len * .16f; Look(Boards, 0, 0, 0); if (c == 0) Look(Plain, 34, 74, 112); else if (c == 1) Look(Plain, 170, 52, 40); else if (c == 2) Look(Plain, 232, 228, 216); else if (c == 3) Look(Plain, 46, 92, 70); else Look(Plain, 40, 42, 46);
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 8; i++) { float a = i / 8f, b = (i + 1) / 8f; System.Func<float, float, Vector3> p = (k, up) => at + q * new Vector3(s * w * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(k * 2 - 1.05f), 2.6f))) * (.72f + .28f * up), Mathf.Lerp(-.7f, 1.3f + .9f * k * k, up), (k - .5f) * len); Quad(p(a, 0), p(b, 0), p(b, 1), p(a, 1), 1, 1); }
        Color32 keep = paint; Look(Planks, 170, 134, 92); for (int i = 0; i < 8; i++) { float a = i / 8f, b = (i + 1) / 8f; System.Func<float, int, Vector3> p = (k, s) => at + q * new Vector3(s * w * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(k * 2 - 1.05f), 2.6f))), 1.0f + .8f * k * k, (k - .5f) * len); Quad(p(a, -1), p(a, 1), p(b, 1), p(b, -1), 1, 1); }
        Look(Boards, 226, 220, 206); Vector3 m = at + q * new Vector3(0, 0, -len * .12f); Box(m.x - .9f, m.x + .9f, 1, 3, m.z - .9f, m.z + .9f); Look(Plain, 150, 108, 66); Beam(at + q * new Vector3(0, 1, len * .12f), at + q * new Vector3(0, len * .75f, len * .1f), .1f, 5, .05f);
    }
    void Spike(float x, float z, float y, float r, float h, int n) { for (int i = 0; i < n; i++) { float a = (i + .5f) * Mathf.PI * 2 / n, b = (i + 1.5f) * Mathf.PI * 2 / n, k = n == 4 ? 1.414f : 1; Vector3 p = new Vector3(x + Mathf.Cos(a) * r * k, y, z + Mathf.Sin(a) * r * k), q = new Vector3(x + Mathf.Cos(b) * r * k, y, z + Mathf.Sin(b) * r * k), top = new Vector3(x, y + h, z); Quad(q, p, top, top, (p - q).magnitude, h); } }
    void Disc(Vector3 m, Vector3 r, float s, bool flat = false) { Vector3 u = flat ? Vector3.forward : Vector3.up; for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Quad(m, m + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * s, m + (r * Mathf.Cos(b) + u * Mathf.Sin(b)) * s, m, .1f, .1f); } }
    void Rock(Vector3 c, float s) { for (int j = 0; j < 2; j++) for (int i = 0; i < 6; i++) { System.Func<int, int, Vector3> p = (a, b) => { float q = a % 6 * Mathf.PI / 3 + b * .4f, r = b == 2 ? .12f : b == 1 ? .92f : 1; r *= .8f + .35f * Mathf.PerlinNoise(c.x + a % 6 * 3.1f, c.z + b * 2.3f); return c + new Vector3(Mathf.Cos(q) * r, b == 0 ? 0 : b == 1 ? .7f : 1.05f, Mathf.Sin(q) * r) * s; }; Quad(p(i + 1, j), p(i, j), p(i, j + 1), p(i + 1, j + 1), 2, 1); } }
    void Trees()
    {
        for (int i = 0; i < 1500; i++)
        {
            float x = R(-900, 900), inland = i % 3 == 0 ? R(80, 440) : R(20, 800), z = Shore(x) - inland; bool town = Mathf.Abs(x) < 440 && inland < 440; if (town && (i % 3 != 0 || inland < 88)) continue; if (!town && Mathf.PerlinNoise(x * .011f + 5, z * .011f + 8) < .42f) continue;
            float y = Hill(x, z) - .5f, s = R(.7f, 1.35f); if (y < 2) continue; if (R(0, 1) < .55f) { int g = dice.Next(26); Look(Leaf, 52 + g, 74 + g, 50 + g / 2); Spike(x, z, y + 1.4f * s, 3.4f * s, 8 * s, 7); Spike(x, z, y + 5 * s, 2.5f * s, 7.5f * s, 7); }
            else { int g = dice.Next(34); Look(Leaf, 78 + g, 98 + g, 44 + g / 2); Ball(new Vector3(x, y + 5.4f * s, z), 4.1f * s); Look(Plain, 70, 54, 40); Beam(new Vector3(x, y - 1, z), new Vector3(x, y + 4 * s, z), .4f * s, 4); }
        }
    }
    void Ball(Vector3 c, float r)
    {
        int o = v.Count; for (int j = 0; j <= 4; j++) for (int i = 0; i <= 7; i++) { float a = i % 7 * Mathf.PI * 2 / 7 + j * .3f, b = j / 4f * Mathf.PI, k = r * (.85f + .3f * Mathf.PerlinNoise(c.x + i % 7 * 1.7f, c.z + j * 1.9f)); v.Add(c + new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b) * .9f, Mathf.Sin(b) * Mathf.Sin(a)) * k); uv.Add(Vector2.zero); col.Add(paint); }
        for (int j = 0; j < 4; j++) for (int i = 0; i < 7; i++) { int k = o + j * 8 + i; t.Add(k); t.Add(k + 1); t.Add(k + 8); t.Add(k + 1); t.Add(k + 9); t.Add(k + 8); }
    }
    void Gangways()
    {
        foreach (float z0 in new[] { 14f, -46f })
        {
            float z = z0 * Mathf.Min(1, Vessel.Size); Vector3 a = new Vector3(-29.5f, Deck + 5, z), b = new Vector3(Vessel.Berth.x - ShipMap.Half(Mathf.Min(8, Vessel.Side - .6f), z - Vessel.Berth.z) + .6f, Vessel.Side + .6f, z); Look(Planks, 150, 124, 92); for (int s = -1; s <= 1; s += 2) { Look(Plain, 232, 226, 212); Beam(a + new Vector3(0, 0, s * 1.2f), b + new Vector3(0, 0, s * 1.2f), .16f); Beam(a + new Vector3(0, 1.1f, s * 1.2f), b + new Vector3(0, 1.1f, s * 1.2f), .06f); for (int k = 0; k <= 9; k++) { Vector3 m = Vector3.Lerp(a, b, k / 9f) + Vector3.forward * s * 1.2f; Beam(m, m + Vector3.up * 1.1f, .04f); } Look(Plain, 62, 84, 96); Beam(new Vector3(-22, Deck, z + s * 1.6f), new Vector3(-22, 10, z + s * 1.2f), .16f); }
            Look(Planks, 158, 130, 96); Quad(a + Vector3.back * 1.2f, b + Vector3.back * 1.2f, b + Vector3.forward * 1.2f, a + Vector3.forward * 1.2f, 16, 2.4f);
        }
    }

    void Awake() { me = this; pier = Bulk.Add("pier", this, (Head - Quay) * .5f, z => (Edge - Back) * .5f); pier.on = true; pier.loose = false; Settle(); }
    void OnDestroy() { if (me == this) me = null; }
    void Start()
    {
        var l = new List<Renderer>(); if (!isle) { Hills(); l.Add(Done("Hills")); } Pier(); l.Add(pierHere = Done("Pier")); Things(); props = Done("Things"); Put(0, Vector3.zero, 0, 1); near = new Renderer[19]; near[0] = Done("Near wall"); for (int i = 0; i < 19; i++) { if (i > 0) near[i] = Instantiate(near[0], transform); near[i].transform.localPosition = new Vector3(-28.9f, Deck, -120 + i * 12); near[i].transform.localRotation = Quaternion.Euler(0, -90, 0); } Town(); l.Add(townHere = Done("Town")); if (!isle) { Boats(); l.Add(skiffs = Done("Skiffs")); } if (isle) { Raise(Island); l.Clear(); pierHere.enabled = townHere.enabled = false; StartCoroutine(Others()); } else { Trees(); l.Add(Done("Trees")); } Gangways(); var g = Done("Gangways"); l.Add(g); gang = g.transform; parts = l.ToArray();
        float[] zs = { 124, 112, 60, -62, -112, -126 }, to = { 157, 82, 105, -97.5f, -75, -142.5f }; if (!Ships.Now.titanic) for (int i = 0; i < 6; i++) { float k = Vessel.Size, b = Vessel.Berth.z; to[i] = Mathf.Clamp(to[i] * k + b, -225, 157); if (i == 1) to[i] = Mathf.Min(to[i], 120); if (i == 4) to[i] = Mathf.Max(to[i], -190); zs[i] = Mathf.Clamp(zs[i] * k, to[i] - b - 60, to[i] - b + 60); } ropes = new LineRenderer[6]; for (int i = 0; i < 6; i++) { float half = ShipMap.Half(Mathf.Min(8, Vessel.Side - .6f), zs[i]); tie[i] = new Vector3(-half + .15f, Vessel.Side + .4f + Mathf.Max(0, Mathf.Abs(zs[i]) - 80) * .03f, zs[i]); cleat[i] = new Vector3(Edge - 1.2f, Deck + .6f, to[i]); ropes[i] = new GameObject("Mooring rope").AddComponent<LineRenderer>(); ropes[i].transform.SetParent(transform, false); ropes[i].sharedMaterial = rope; ropes[i].positionCount = 9; ropes[i].startWidth = ropes[i].endWidth = .17f; }
    }
    void LateUpdate()
    {
        Vector3 p = ship.transform.position; bool show = !(MainMenu.Open && OrbitCamera.Still) && (p - origin).sqrMagnitude < 6000f * 6000f && !OrbitCamera.Under && !OrbitCamera.Ashore, tied = ship.Moored && ship.flood.y > -7; foreach (var r in parts) if (r.enabled != show) r.enabled = show; var cam = Camera.main; if (isle) ShowIsles(!OrbitCamera.Under && !OrbitCamera.Ashore); if (cam) { Vector3 e = In(cam.transform.position); float zoom = Mathf.Clamp(38f / cam.fieldOfView, .5f, 2); props.enabled = show && Mathf.Abs(e.x + 30) < 230 * zoom && e.z < 160 + 230 * zoom; for (int i = 0; i < 19; i++) near[i].enabled = show && e.x > -29.5f && (e - new Vector3(-29, Deck + 5, -114 + i * 12)).sqrMagnitude < 5600 * zoom * zoom; }
        pulled = ship.Moored ? 0 : Mathf.Min(1, pulled + Time.deltaTime / 4); if (gang) gang.localPosition = new Vector3(-14 * Mathf.SmoothStep(0, 1, pulled), 0, 0); if (!show) return;
        foreach (var r in ropes) r.enabled = tied; if (tied) for (int i = 0; i < 6; i++) { Vector3 a = ship.World(tie[i]); for (int k = 0; k < 9; k++) { float q = k / 8f; ropes[i].SetPosition(k, Vector3.Lerp(a, Out(cleat[i]), q) + Vector3.down * (1 - Mathf.Pow(q * 2 - 1, 2)) * 1.1f); } }
        if (!isle && ship.Moored && !told && Time.timeSinceLevelLoad > 1.5f) { told = true; rescue.Say(3, 9); } if (!ship.Moored) told = false;
    }
}

using System.Collections.Generic;
using UnityEngine;
using Zone = Interior.Zone;

/// Builds one bay of one deck: what you see (mesh) and what stops you (solid). Both come from the same lines, so they always match.
public class RoomMaker
{
    public const int Paint = 0, Panel = 1, Carpet = 2, Tile = 3, Plank = 4, Steel = 5, Lamp = 6, Port = 7, Cloth = 8, Metal = 9;        // surfaces, the same numbers as in Room.shader
    static readonly Color Oak = new Color(.36f, .20f, .10f), Walnut = new Color(.21f, .115f, .06f), White = new Color(.80f, .78f, .71f), Red = new Color(.34f, .05f, .05f), Green = new Color(.07f, .20f, .13f), Navy = new Color(.08f, .12f, .25f), Sheet = new Color(.80f, .78f, .72f), Brass = new Color(.72f, .50f, .18f), Iron = new Color(.10f, .10f, .10f), Rust = new Color(.24f, .11f, .06f), Grey = new Color(.42f, .45f, .45f), Dark = new Color(.05f, .045f, .04f), Warm = new Color(1, .84f, .58f);
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>(); float foot, tall = 2.6f;

    public Mesh Done(string name)
    {
        var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.UploadMeshData(true); return m;
    }
    void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, int kind)
    {
        int o = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); Vector3 u = Vector3.Cross(b - a, e - a); if (u.sqrMagnitude < 1e-9f) u = Vector3.Cross(b - a, d - a); u = u.normalized; for (int i = 0; i < 4; i++) { n.Add(u); c.Add(col); uv.Add(new Vector2(kind, (v[o + i].y - foot) / tall)); } t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
    }
    void Box(float x0, float x1, float y0, float y1, float z0, float z1, Color col, int kind, bool under = false)
    {
        Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y0, z0), d = new Vector3(x1, y0, z1), e = new Vector3(x0, y0, z1), h = Vector3.up * (y1 - y0);
        Quad(a, a + h, b + h, b, col, kind); Quad(b, b + h, d + h, d, col, kind); Quad(d, d + h, e + h, e, col, kind); Quad(e, e + h, a + h, a, col, kind); Quad(a + h, e + h, d + h, b + h, col, kind); if (under) Quad(a, b, d, e, col, kind);
    }
    void Drum(Vector3 a, float r, float len, Color col, int kind, bool upright = false, int N = 14)
    {
        for (int i = 0; i < N; i++) { float p = i * 6.2832f / N, q = (i + 1) * 6.2832f / N; Vector3 u = upright ? new Vector3(Mathf.Cos(p), 0, Mathf.Sin(p)) * r : new Vector3(Mathf.Cos(p), Mathf.Sin(p), 0) * r, w = upright ? new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)) * r : new Vector3(Mathf.Cos(q), Mathf.Sin(q), 0) * r, l = (upright ? Vector3.up : Vector3.forward) * len; Quad(a + u, a + u + l, a + w + l, a + w, col, kind); Quad(a, a + u, a + w, a, col * 1.2f, kind); Quad(a + l, a + w + l, a + u + l, a + l, col * 1.2f, kind); }
    }
    static void Stop(List<Interior.Block> s, float x0, float x1, float z0, float z1) { s.Add(new Interior.Block { x0 = Mathf.Min(x0, x1), x1 = Mathf.Max(x0, x1), z0 = Mathf.Min(z0, z1), z1 = Mathf.Max(z0, z1) }); }

    /// A wall along the ship at x, or across her at z when across is set. A door leaves a gap; swing: which way the open door stands.
    static void Wall(RoomMaker m, List<Interior.Block> s, bool across, float at, float from, float to, float y, float tall, float door, float swing, Color col, Color low, int kind)
    {
        const float T = .05f; float D = Interior.DoorWide * .5f; bool gap = !float.IsNaN(door); for (int k = 0; k < 2; k++)
        {
            float a = k == 0 ? from : door + D, b = k == 0 ? gap ? door - D : to : to; if (k == 1 && !gap || b - a < .02f) continue; if (across) Stop(s, a, b, at - T, at + T); else Stop(s, at - T, at + T, a, b); if (m == null) continue;
            m.Slab(across, at, a, b, y, y + 1.0f, T, low, kind); m.Slab(across, at, a, b, y + 1.0f, y + tall, T, col, Paint); m.Slab(across, at, a, b, y + .97f, y + 1.04f, T + .025f, low * .8f, Paint); m.Slab(across, at, a, b, y, y + .12f, T + .02f, low * .6f, Paint);
        }
        if (!gap || m == null) return; float H = Interior.DoorHigh; m.Slab(across, at, door - D, door + D, y + H, y + tall, T, col, Paint); m.Slab(across, at, door - D - .09f, door - D + .008f, y, y + H + .09f, T + .03f, low * .75f, Paint); m.Slab(across, at, door + D - .008f, door + D + .09f, y, y + H + .09f, T + .03f, low * .75f, Paint); m.Slab(across, at, door - D, door + D, y + H - .008f, y + H + .09f, T + .03f, low * .75f, Paint);
        if (swing == 0) return; float e = at + Mathf.Sign(swing) * (T + .84f); if (across) { m.Box(door - D - .02f, door - D + .025f, y + .01f, y + H - .02f, Mathf.Min(at, e), Mathf.Max(at, e), low, Panel); m.Box(door - D - .06f, door - D + .07f, y + 1, y + 1.05f, e - swing * .12f, e - swing * .07f, Brass, Metal); } else { m.Box(Mathf.Min(at, e), Mathf.Max(at, e), y + .01f, y + H - .02f, door - D - .02f, door - D + .025f, low, Panel); m.Box(e - .1f, e - .04f, y + 1, y + 1.05f, door - D - .06f, door - D + .07f, Brass, Metal); }
    }
    void Slab(bool across, float at, float a, float b, float y0, float y1, float T, Color col, int kind) { if (across) Box(a, b, y0, y1, at - T, at + T, col, kind, true); else Box(at - T, at + T, y0, y1, a, b, col, kind, true); }

    /// A floor or ceiling between x0 and x1 for one bay, with holes for stairs.
    void Sheet_(float x0, float x1, float z0, float z1, float y, Color col, int kind, List<Interior.Flight> holes)
    {
        foreach (var f in holes) { if (f.x1 <= x0 || f.x0 >= x1 || f.z1 <= z0 || f.z0 >= z1) continue; Sheet_(x0, f.x0, z0, z1, y, col, kind, holes); Sheet_(f.x1, x1, z0, z1, y, col, kind, holes); Sheet_(Mathf.Max(x0, f.x0), Mathf.Min(x1, f.x1), z0, f.z0, y, col, kind, holes); Sheet_(Mathf.Max(x0, f.x0), Mathf.Min(x1, f.x1), f.z1, z1, y, col, kind, holes); return; }
        if (x1 - x0 < .01f || z1 - z0 < .01f) return; Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), col, kind);
    }
    void Beam(float x, float top, float z0, float z1, Color col, List<Interior.Flight> holes)      // not across a stairway
    {
        foreach (var f in holes) if (f.x0 - .08f < x + .16f && f.x1 + .08f > x && f.z0 < z1 && f.z1 > z0) { if (f.z0 > z0 + .1f) Beam(x, top, z0, f.z0 - .08f, col, none); if (f.z1 < z1 - .1f) Beam(x, top, f.z1 + .08f, z1, col, none); return; }
        Box(x, x + .16f, top - .14f, top, z0, z1, col, Paint, true);
    }
    static readonly List<Interior.Flight> none = new List<Interior.Flight>();

    /// The meshes of a few bays together.
    public static Mesh Make(Interior.Level l, int from, int count, int cap = 0) { var m = new RoomMaker(); var s = new List<Interior.Block>(); for (int i = from; i < from + count; i++) if (l.Has(i)) Fill(m, l, i, s); int e = cap > 0 ? from + count - 1 : from; if (cap != 0 && l.Has(e) && l.Has(e + cap)) Wall(m, s, true, cap > 0 ? Interior.Z(e + 1) - .07f : Interior.Z(e) + .07f, -l.Wide(e), l.Wide(e), l.y, l.tall, float.NaN, 0, l.hall ? Grey * .5f : White * .8f, l.hall ? Grey * .3f : Oak, l.hall ? Steel : Panel);      // nothing is loaded behind it
        return m.v.Count > 0 ? m.Done("Rooms " + l.k + " " + from) : null; }

    public static void Fill(RoomMaker m, Interior.Level l, int i, List<Interior.Block> s)
    {
        var zone = Interior.At(l, i); float z0 = Interior.Z(i), z1 = z0 + Interior.Bay, w = l.Wide(i), y = l.y; var ways = l.ways; var dice = new System.Random(i * 7919 + l.k * 104729); bool war = Interior.Kind == ShipPlan.Kind.Warship, fine = Interior.Kind == ShipPlan.Kind.Liner && l.k >= 0; if (m != null) { m.foot = y; m.tall = l.tall; }
        if (l.hall) { Hall(m, l, i, s, zone, z0, z1, w, y, dice); Flights(m, l, i, s); return; }
        Color wall = war ? Grey : White, low = war ? Grey * .7f : fine ? Oak : White * .82f; int kind = war ? Paint : fine ? Panel : Plank; bool open = zone != Zone.Cabins; float way = Interior.Way, far = ways[ways.Length - 1], near = ways.Length > 1 ? Mathf.Abs(Nearest(ways)) : 0;
        if (m != null)
        {
            m.Sheet_(-w, w, z0, z1, y, zone == Zone.Saloon ? Red : war ? Grey * .6f : fine ? (l.k % 2 == 0 ? Green : Navy) : Oak * 1.2f, war ? Steel : fine || zone == Zone.Saloon ? Carpet : Plank, l.down); m.Sheet_(-w, w, z0, z1, y + l.tall, war ? Grey : White, Paint, l.up);
            if (zone != Zone.Saloon) foreach (var x in ways) m.Sheet_(x - way, x + way, z0, z1, y + .012f, war ? Grey * .8f : new Color(.55f, .52f, .45f), war ? Steel : Tile, l.down); for (float x = -w; x < w - .1f; x += 3) m.Beam(x, y + l.tall, z0, z1, wall * .9f, l.up);
            for (int q = -1; q <= 1; q += 2) { m.Quad(new Vector3(q * w, y, z0), new Vector3(q * w, y + 1, z0), new Vector3(q * w, y + 1, z1), new Vector3(q * w, y, z1), low, kind); m.Quad(new Vector3(q * w, y + 1, z0), new Vector3(q * w, y + l.tall, z0), new Vector3(q * w, y + l.tall, z1), new Vector3(q * w, y + 1, z1), wall, Paint); if (y > -1) m.Window(q * w, -q, y + 1.6f, (z0 + z1) * .5f); }
            if (l.Has(i - 1) && Mathf.Abs(l.Wide(i - 1) - w) > .03f) for (int q = -1; q <= 1; q += 2) { float a = q * w, b = q * l.Wide(i - 1); m.Quad(new Vector3(a, y, z0), new Vector3(a, y + 1, z0), new Vector3(b, y + 1, z0), new Vector3(b, y, z0), low, kind); m.Quad(new Vector3(a, y + 1, z0), new Vector3(a, y + l.tall, z0), new Vector3(b, y + l.tall, z0), new Vector3(b, y + 1, z0), wall, Paint); }        // where the side steps in
            foreach (var x in ways) { m.Light(x, y + l.tall, (z0 + z1) * .5f, .13f); }
        }
        // cabins at the sides, also beside a stairway when there is more than one passage
        bool sides = zone == Zone.Cabins || zone == Zone.Stairs && ways.Length > 1; float door = z0 + 1.15f; var before = Interior.At(l, i - 1); bool first = before != Zone.Cabins && !(before == Zone.Stairs && ways.Length > 1);
        if (sides) for (int q = -1; q <= 1; q += 2)
        {
            float a = far + way, b = w; bool room = b - a > 1.9f; Wall(m, s, false, q * a, z0, z1, y, l.tall, room ? door : float.NaN, q, wall, low, kind); Wall(m, s, true, z1, Mathf.Min(q * a, q * b), Mathf.Max(q * a, q * b), y, l.tall, float.NaN, 0, wall, low, kind); if (first) Wall(m, s, true, z0, Mathf.Min(q * a, q * b), Mathf.Max(q * a, q * b), y, l.tall, float.NaN, 0, wall, low, kind);
            if (room) Cabin(m, s, q * a, q * b, z0, z1, y, l.tall, fine, war, dice);
        }
        if (zone == Zone.Cabins || zone == Zone.Stairs) for (int k = 0; k + 1 < ways.Length; k++)
        {
            float a = ways[k] + way, b = ways[k + 1] - way; if (zone == Zone.Stairs && a < 2.4f && b > -2.4f) continue; float mid = (a + b) * .5f; bool two = b - a > 7.6f; var last = Interior.At(l, i - 1); bool front = last != Zone.Cabins && !(last == Zone.Stairs && zone == Zone.Stairs);
            Wall(m, s, false, b, z0, z1, y, l.tall, door, -1, wall, low, kind); Wall(m, s, false, a, z0, z1, y, l.tall, two ? door : float.NaN, 1, wall, low, kind); Wall(m, s, true, z1, a, b, y, l.tall, float.NaN, 0, wall, low, kind); if (front) Wall(m, s, true, z0, a, b, y, l.tall, float.NaN, 0, wall, low, kind);
            if (two) { Wall(m, s, false, mid, z0, z1, y, l.tall, float.NaN, 0, wall, low, kind); Cabin(m, s, a, mid - .05f, z0, z1, y, l.tall, fine, war, dice); Cabin(m, s, b, mid + .05f, z0, z1, y, l.tall, fine, war, dice); } else Cabin(m, s, b, a, z0, z1, y, l.tall, fine, war, dice);
        }
        if (zone == Zone.Saloon) Saloon(m, s, z0, z1, w, y, l.tall, i, l.k);
        for (int d = -1; d <= 1; d += 2) if (!l.Has(i + d)) { float at = d > 0 ? z1 - .06f : z0 + .06f, x = float.NaN; foreach (var e in Interior.exits) if (e.from == l && Mathf.Abs(e.inside.z - at) < 1 && e.inside.y < y + .1f) x = e.inside.x; Wall(m, s, true, at, -w, w, y, l.tall, x, 0, wall, low, kind); }
        Flights(m, l, i, s); if (m != null && zone == Zone.Stairs) { m.Light(0, y + l.tall, z0 + 1.7f, .22f); }
    }
    static float Nearest(float[] a) { float b = a[0]; foreach (var x in a) if (Mathf.Abs(x) < Mathf.Abs(b)) b = x; return b; }

    void Window(float x, float into, float y, float z)
    {
        const int N = 14; for (int i = 0; i < N; i++) { float a = i * 6.2832f / N, b = (i + 1) * 6.2832f / N; System.Func<float, float, float, Vector3> f = (q, r, o) => new Vector3(x + into * o, y + Mathf.Sin(q) * r, z + Mathf.Cos(q) * r); Quad(f(a, .2f, .05f), f(a, .27f, .05f), f(b, .27f, .05f), f(b, .2f, .05f), Brass, Metal); Quad(f(a, .27f, .05f), f(a, .29f, 0), f(b, .29f, 0), f(b, .27f, .05f), Brass * .7f, Metal); Quad(f(a, 0, .02f), f(a, .2f, .02f), f(b, .2f, .02f), f(b, 0, .02f), new Color(.45f, .62f, .75f), Port); }
    }
    void Light(float x, float top, float z, float r) { Box(x - r * .5f, x + r * .5f, top - .05f, top, z - r * .5f, z + r * .5f, Brass, Metal, true); Box(x - r, x + r, top - .05f - r * .9f, top - .05f, z - r, z + r, Warm, Lamp, true); }

    /// One cabin between the passage wall (at the door) and the far wall: beds, wardrobe, washstand, table, rug and lamp.
    static void Cabin(RoomMaker m, List<Interior.Block> s, float near, float far, float z0, float z1, float y, float tall, bool fine, bool war, System.Random dice)
    {
        float d = Mathf.Sign(far - near), deep = Mathf.Abs(far - near); int look = dice.Next(4); bool bunks = !fine, second = deep > 4.4f; float e = far - d * .12f;
        for (int k = 0; k < (second ? 2 : 1); k++)
        {
            float za = k == 0 ? z1 - .08f - .92f : z0 + .08f, zb = za + .92f, a = e, b = e - d * 1.95f; Stop(s, a, b, za, zb); if (m == null) continue; float xa = Mathf.Min(a, b), xb = Mathf.Max(a, b); Color cloth = look == 0 ? Red : look == 1 ? Navy : look == 2 ? Green : Sheet * .9f;
            for (int up = 0; up < (bunks ? 2 : 1); up++)
            {
                float h = y + up * 1.15f; m.Box(xa, xb, h + .22f, h + .42f, za, zb, war ? Iron : fine ? Walnut : Oak, fine ? Panel : Paint, true); m.Box(xa + .04f, xb - .04f, h + .42f, h + .56f, za + .04f, zb - .04f, Sheet, Cloth); m.Box(Mathf.Min(b + d * .02f, b + d * 1.3f), Mathf.Max(b + d * .02f, b + d * 1.3f), h + .50f, h + .60f, za + .02f, zb - .02f, cloth, Cloth); m.Box(Mathf.Min(a - d * .08f, a - d * .45f), Mathf.Max(a - d * .08f, a - d * .45f), h + .56f, h + .67f, za + .14f, zb - .14f, Sheet, Cloth);
            }
            float high = bunks ? 1.85f : 1.0f; for (int q = 0; q < 2; q++) { float x = q == 0 ? xa : xb - .06f; m.Box(x, x + .06f, y, y + (q == 0 == (d < 0) || bunks ? high : .7f), za, za + .06f, war ? Iron : Walnut, Paint); m.Box(x, x + .06f, y, y + (q == 0 == (d < 0) || bunks ? high : .7f), zb - .06f, zb, war ? Iron : Walnut, Paint); if (!bunks) m.Box(x, x + .05f, y + .3f, y + (q == 0 == (d < 0) ? .95f : .65f), za, zb, Walnut, Panel); }
        }
        if (deep > 3.4f) { float a = near + d * .45f, b = a + d * .95f; Stop(s, a, b, z1 - .6f, z1 - .06f); if (m != null) { float xa = Mathf.Min(a, b), xb = Mathf.Max(a, b); Color wood = war ? Grey * .6f : fine ? Walnut : Oak; m.Box(xa, xb, y, y + 1.95f, z1 - .6f, z1 - .06f, wood, war ? Paint : Panel); m.Box(xa - .04f, xb + .04f, y + 1.95f, y + 2.02f, z1 - .64f, z1 - .05f, wood * .8f, Paint); m.Box((xa + xb) * .5f - .01f, (xa + xb) * .5f + .01f, y + .1f, y + 1.9f, z1 - .612f, z1 - .6f, Dark, Paint); m.Box((xa + xb) * .5f + .05f, (xa + xb) * .5f + .08f, y + .95f, y + 1.1f, z1 - .63f, z1 - .6f, Brass, Metal); } }
        if (m == null) return; float zm = (z0 + z1) * .5f, cx = far - d * .36f; m.Light((near + far) * .5f, y + tall, zm, .11f);
        m.Box(cx - .26f, cx + .26f, y + .72f, y + .80f, zm - .3f, zm + .3f, new Color(.75f, .73f, .68f), Metal, true); m.Box(cx - .2f, cx + .2f, y, y + .72f, zm - .24f, zm + .24f, fine ? Walnut : Oak, Panel); if (fine && !war) { float r0 = near + d * .9f, r1 = far - d * .9f; m.Box(Mathf.Min(r0, r1), Mathf.Max(r0, r1), y, y + .02f, zm - .45f, zm + .45f, look == 1 ? Red : Navy, Carpet); }
    }

    /// Dining room and lounge: columns, laid tables, chairs, big lamps.
    static void Saloon(RoomMaker m, List<Interior.Block> s, float z0, float z1, float w, float y, float tall, int i, int k)
    {
        float zm = (z0 + z1) * .5f; int n = Mathf.Max(1, Mathf.FloorToInt((w - 1.4f) / 3.6f)); for (int q = -1; q <= 1; q += 2) for (int j = 0; j < n; j++)
        {
            float x = q * (2.4f + j * 3.6f); if (Mathf.Abs(x) > w - 1.2f) continue; Stop(s, x - .55f, x + .55f, zm - .55f, zm + .55f); if (m != null)
            {
                m.Box(x - .55f, x + .55f, y + .70f, y + .76f, zm - .55f, zm + .55f, Sheet, Cloth, true); for (int e = 0; e < 4; e++) { float a = e * 1.5708f, cx = Mathf.Cos(a), cz = Mathf.Sin(a); m.Quad(new Vector3(x + cx * .56f - cz * .56f, y + .76f, zm + cz * .56f + cx * .56f), new Vector3(x + cx * .56f + cz * .56f, y + .76f, zm + cz * .56f - cx * .56f), new Vector3(x + cx * .58f + cz * .58f, y + .42f, zm + cz * .58f - cx * .58f), new Vector3(x + cx * .58f - cz * .58f, y + .42f, zm + cz * .58f + cx * .58f), Sheet * .95f, Cloth); }
                m.Box(x - .08f, x + .08f, y, y + .7f, zm - .08f, zm + .08f, Walnut, Paint); m.Drum(new Vector3(x, y + .76f, zm), .05f, .22f, Brass, Metal, true, 8); m.Box(x - .09f, x + .09f, y + .98f, y + 1.14f, zm - .09f, zm + .09f, Warm, Lamp); for (int e = 0; e < 4; e++) { float a = e * 1.5708f; m.Drum(new Vector3(x + Mathf.Cos(a) * .36f, y + .762f, zm + Mathf.Sin(a) * .36f), .11f, .012f, White * 1.15f, Metal, true, 10); }
            }
            for (int e = 0; e < 2; e++) { float cz = zm + (e == 0 ? -.92f : .92f); Stop(s, x - .22f, x + .22f, cz - .2f, cz + .2f); if (m == null) continue; m.Box(x - .22f, x + .22f, y + .40f, y + .48f, cz - .21f, cz + .21f, k > 0 ? Green : Red, Cloth, true); float back = cz + (e == 0 ? -.2f : .2f); m.Box(x - .22f, x + .22f, y + .48f, y + 1.0f, back - .03f, back + .03f, Walnut, Panel, true); for (int g = 0; g < 4; g++) { float lx = x + (g % 2 == 0 ? -.2f : .17f), lz = cz + (g < 2 ? -.2f : .17f); m.Box(lx, lx + .03f, y, y + .4f, lz, lz + .03f, Walnut, Paint); } }
        }
        if (i % 2 == 0) for (int q = -1; q <= 1; q += 2) for (float x = 4.2f; x < w - .5f; x += 3.6f) { float cx = q * x; Stop(s, cx - .17f, cx + .17f, z0 + .05f, z0 + .39f); if (m == null) continue; m.Box(cx - .14f, cx + .14f, y, y + tall, z0 + .08f, z0 + .36f, White, Paint); m.Box(cx - .19f, cx + .19f, y, y + .3f, z0 + .03f, z0 + .41f, Walnut, Panel); m.Box(cx - .2f, cx + .2f, y + tall - .22f, y + tall - .1f, z0 + .02f, z0 + .42f, Brass, Metal, true); }
        if (m != null) for (float x = -w + 2.4f; x < w - 1; x += 3.6f) m.Light(x, y + tall, zm, .24f);
    }

    /// Everything on the ship's stairs in this bay: the flight going up from here, and the rails round the hole of the one coming from below.
    static void Flights(RoomMaker m, Interior.Level l, int i, List<Interior.Block> s)
    {
        bool war = l.hall || Interior.Kind == ShipPlan.Kind.Warship; Color wood = war ? Iron : Walnut; int look = war ? Paint : Panel;
        foreach (var f in l.up)
        {
            if (Interior.BayAt(f.z0) != i) continue; if (f.outside && m != null) m.Hatch(f, l.y + l.tall, war);
            Stop(s, f.x0 - .06f, f.x0, f.z0, f.z1); Stop(s, f.x1, f.x1 + .06f, f.z0, f.z1); Stop(s, f.x0, f.x1, f.z1, f.z1 + .06f); if (m == null) continue; float rise = f.top - l.y; int n = Mathf.RoundToInt(rise / .18f); float run = (f.z1 - f.z0) / n, up = rise / n;
            for (int k = 0; k < n; k++) { float z = f.z0 + k * run, h = l.y + (k + 1) * up; m.Box(f.x0, f.x1, h - .05f, h, z - .03f, z + run, war ? Iron * 2 : Oak, war ? Steel : Plank, true); if (!war) { m.Quad(new Vector3(f.x0, h - up, z), new Vector3(f.x0, h, z), new Vector3(f.x1, h, z), new Vector3(f.x1, h - up, z), White * .9f, Paint); m.Box(f.x0 + .25f, f.x1 - .25f, h, h + .012f, z - .035f, z + run, Red, Carpet); } }
            for (int q = 0; q < 2; q++) { float x = q == 0 ? f.x0 - .05f : f.x1; m.Slope(x, x + .05f, f.z0, l.y - .02f, f.z1, f.top - .02f, .3f, wood, look); m.Slope(x - .01f, x + .06f, f.z0, l.y + .95f, f.z1, f.top + .95f, .07f, war ? Grey : Oak, Paint); for (int k = 0; k < n; k += war ? 4 : 1) { float z = f.z0 + (k + .5f) * run, h = l.y + (k + 1) * up; m.Box(x + .01f, x + .04f, h, h + .88f, z - .015f, z + .015f, war ? Grey : Brass, Metal); } m.Box(x - .03f, x + .08f, l.y, l.y + 1.15f, f.z0 - .1f, f.z0 + .01f, wood, look); }
        }
        foreach (var f in l.down)
        {
            if (Interior.BayAt(f.z0) != i) continue; Stop(s, f.x0 - .08f, f.x0 - .01f, f.z0 - .06f, f.z1); Stop(s, f.x1 + .01f, f.x1 + .08f, f.z0 - .06f, f.z1); Stop(s, f.x0, f.x1, f.z0 - .08f, f.z0); if (m == null) continue;
            m.Box(f.x0 - .08f, f.x0 - .02f, l.y + .92f, l.y + 1, f.z0 - .08f, f.z1, war ? Grey : Oak, Paint, true); m.Box(f.x1 + .02f, f.x1 + .08f, l.y + .92f, l.y + 1, f.z0 - .08f, f.z1, war ? Grey : Oak, Paint, true); m.Box(f.x0 - .08f, f.x1 + .08f, l.y + .92f, l.y + 1, f.z0 - .08f, f.z0 - .02f, war ? Grey : Oak, Paint, true);
            for (float z = f.z0 - .05f; z < f.z1; z += war ? .8f : .16f) for (int q = 0; q < 2; q++) { float x = q == 0 ? f.x0 - .065f : f.x1 + .035f; m.Box(x, x + .03f, l.y, l.y + .92f, z - .015f, z + .015f, war ? Grey : Brass, Metal); } for (float x = f.x0; x < f.x1; x += .16f) m.Box(x, x + .03f, l.y, l.y + .92f, f.z0 - .065f, f.z0 - .035f, war ? Grey : Brass, Metal);
            float hang = Interior.Storey - Interior.Tall; foreach (var x in new[] { f.x0, f.x1 }) m.Quad(new Vector3(x, l.y - hang, f.z0), new Vector3(x, l.y, f.z0), new Vector3(x, l.y, f.z1), new Vector3(x, l.y - hang, f.z1), wood, look); foreach (var z in new[] { f.z0, f.z1 }) m.Quad(new Vector3(f.x0, l.y - hang, z), new Vector3(f.x0, l.y, z), new Vector3(f.x1, l.y, z), new Vector3(f.x1, l.y - hang, z), wood, look);
        }
    }
    /// Walls and a roof round the last flight, with a gap for the door to the open deck.
    void Hatch(Interior.Flight f, float from, bool war)
    {
        Color low = war ? Grey * .7f : Oak, wall = war ? Grey : White; int kind = war ? Paint : Panel; float top = f.top + 2.25f, x0 = f.x0 - .07f, x1 = f.x1 + .07f, zb = f.z1 + .05f, mid = (f.x0 + f.x1) * .5f; foot = from; tall = top - from;
        for (int q = 0; q < 2; q++) { float x = q == 0 ? x0 : x1; Quad(new Vector3(x, from, f.z0), new Vector3(x, f.top + 1, f.z0), new Vector3(x, f.top + 1, zb), new Vector3(x, from, zb), low, kind); Quad(new Vector3(x, f.top + 1, f.z0), new Vector3(x, top, f.z0), new Vector3(x, top, zb), new Vector3(x, f.top + 1, zb), wall, Paint); }
        Quad(new Vector3(x0, from, f.z0), new Vector3(x1, from, f.z0), new Vector3(x1, top, f.z0), new Vector3(x0, top, f.z0), wall, Paint); Quad(new Vector3(x0, top, f.z0), new Vector3(x1, top, f.z0), new Vector3(x1, top, zb), new Vector3(x0, top, zb), wall, Paint); Quad(new Vector3(x0, from, zb), new Vector3(x1, from, zb), new Vector3(x1, f.top, zb), new Vector3(x0, f.top, zb), low, kind);
        Box(x0, mid - .45f, f.top, top, zb - .04f, zb, wall, Paint); Box(mid + .45f, x1, f.top, top, zb - .04f, zb, wall, Paint); Box(mid - .45f, mid + .45f, f.top + 2.02f, top, zb - .04f, zb, wall, Paint, true); Light(mid, top, f.z1 - 1.2f, .13f);
        foot = f.low.y; tall = f.low.tall;
    }
    void Slope(float x0, float x1, float z0, float y0, float z1, float y1, float thick, Color col, int kind)
    {
        Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y0, z0), d = new Vector3(x1, y1, z1), e = new Vector3(x0, y1, z1), h = Vector3.up * thick; Quad(a, a + h, b + h, b, col, kind); Quad(b, b + h, d + h, d, col, kind); Quad(d, d + h, e + h, e, col, kind); Quad(e, e + h, a + h, a, col, kind); Quad(a + h, e + h, d + h, b + h, col, kind); Quad(a, b, d, e, col, kind);
    }

    /// The deep rooms: boilers with a walkway between them, engines, or a hold full of cargo.
    static void Hall(RoomMaker m, Interior.Level l, int i, List<Interior.Block> s, Zone zone, float z0, float z1, float w, float y, System.Random dice)
    {
        float tall = l.tall, zm = (z0 + z1) * .5f; int g = ((i % 6) + 6) % 6; if (m != null)
        {
            float wf = Mathf.Max(w, Interior.Wide(y + 1.3f, zm)); m.Sheet_(-wf, wf, z0, z1, y, zone == Zone.Hold ? Oak * .7f : Iron * 1.6f, zone == Zone.Hold ? Plank : Steel, none); float wt = Mathf.Max(w, Interior.Wide(y + tall, zm)); m.Sheet_(-wt, wt, z0, z1, y + tall, Grey * .55f, Steel, l.up); const int N = 6;
            for (int q = -1; q <= 1; q += 2) for (int j = 0; j < N; j++) { float a = y + tall * j / N, b = y + tall * (j + 1) / N, wa = Mathf.Max(w, Interior.Wide(a, zm)), wb = Mathf.Max(w, Interior.Wide(b, zm)); m.Quad(new Vector3(q * wa, a, z0), new Vector3(q * wb, b, z0), new Vector3(q * wb, b, z1), new Vector3(q * wa, a, z1), Color.Lerp(Rust, Grey, .3f), Steel); Vector3 r0 = new Vector3(q * wa, a, z0), r1 = new Vector3(q * wb, b, z0), up = Vector3.forward * .1f, in_ = Vector3.right * -q * .3f; m.Quad(r0 + in_, r1 + in_, r1 + in_ + up, r0 + in_ + up, Rust, Paint); m.Quad(r0, r1, r1 + in_, r0 + in_, Rust * .8f, Paint); m.Quad(r0 + up, r1 + up, r1 + in_ + up, r0 + in_ + up, Rust * .8f, Paint); }
            m.Light(0, y + tall, zm, .2f); for (int q = -1; q <= 1; q += 2) for (int k = 0; k < 2; k++) m.Box(q * (1.5f + k * .5f) - .11f, q * (1.5f + k * .5f) + .11f, y + tall - .6f - k * .3f, y + tall - .38f - k * .3f, z0, z1, k == 0 ? White * .8f : Brass * .8f, Metal, true);
        }
        bool wall = !l.Has(i + 1) || Interior.At(l, i + 1) != zone && zone != Zone.Stairs && Interior.At(l, i + 1) != Zone.Stairs || zone != Zone.Stairs && ((i + 1) % 12 == 0); if (wall) Wall(m, s, true, z1 - .06f, -l.Wide(i) - 3, l.Wide(i) + 3, y, tall, l.Has(i + 1) ? 0 : float.NaN, 0, Color.Lerp(Rust, Grey, .5f), Grey * .5f, Steel); if (!l.Has(i - 1)) Wall(m, s, true, z0 + .06f, -w - 3, w + 3, y, tall, float.NaN, 0, Grey * .6f, Grey * .5f, Steel);
        if (zone == Zone.Boilers)
        {
            float r = Mathf.Min(tall * .34f, 2.45f); if (g >= 4 && w > 3) { if (m != null) for (int k = 0; k < 26; k++) { float q = .15f + .4f * (float)dice.NextDouble(), x = (dice.Next(2) * 2 - 1) * Mathf.Lerp(1.3f, w - .6f, (float)dice.NextDouble()), z = Mathf.Lerp(z0 + .3f, z1 - .5f, (float)dice.NextDouble()); m.Box(x, x + q, y, y + q * .7f, z, z + q, Dark, Paint); } return; }       // stoking space with coal
            for (int q = -1; q <= 1; q += 2) for (float x = 1.0f + r; x + r < Interior.Wide(y + r, zm) + .4f; x += r * 2.12f)
            {
                float cx = q * x; Stop(s, cx - r * .97f, cx + r * .97f, z0, z1); if (m == null) continue; var a = new Vector3(cx, y + r + .35f, z0); m.Drum(a, r, 3.4f, new Color(.13f, .125f, .12f), Steel, false, 20); m.Box(cx - r * .6f, cx + r * .6f, y, y + .6f, z0, z1, Rust * .7f, Paint); if (g != 0 && g != 3) continue; float face = g == 0 ? z0 - .02f : z1 + .02f, into = g == 0 ? -1 : 1;
                for (int k = -1; k <= 1; k++) { float fx = cx + k * r * .56f, fy = y + (k == 0 ? .75f : 1.1f); m.Box(fx - .32f, fx + .32f, fy, fy + .62f, Mathf.Min(face, face + into * .12f), Mathf.Max(face, face + into * .12f), Iron, Metal); m.Box(fx - .2f, fx + .2f, fy + .12f, fy + .3f, Mathf.Min(face, face + into * .13f), Mathf.Max(face, face + into * .13f), new Color(1, .22f, .03f), Lamp); } m.Drum(new Vector3(cx, y + r * 1.75f, face), .16f, into * .08f, White, Metal, false, 10); if (g == 0) m.Drum(new Vector3(cx, y + r * 2 + .2f, zm), .45f, Mathf.Max(.3f, tall - r * 2 - .3f), Iron * 1.4f, Steel, true);
            }
        }
        else if (zone == Zone.Engine)
        {
            for (int q = -1; q <= 1; q += 2) { float x = q * Mathf.Min(3.6f, w * .55f); if (w < 3.4f) continue; Stop(s, x - 1.25f, x + 1.25f, z0 + .2f, z1 - .2f); if (m == null) continue; float top = Mathf.Min(tall - .8f, 6.4f); for (int k = 0; k < 4; k++) { float fx = x + (k % 2 == 0 ? -1.15f : .85f), fz = k < 2 ? z0 + .3f : z1 - .6f; m.Box(fx, fx + .3f, y, y + top * .6f, fz, fz + .3f, Green * .8f, Metal); } m.Box(x - 1.25f, x + 1.25f, y, y + .5f, z0 + .2f, z1 - .2f, Iron, Steel); m.Drum(new Vector3(x, y + top * .6f, zm), 1.15f, top * .4f, Green * .7f, Metal, true, 20); m.Drum(new Vector3(x, y + top, zm), .8f, .2f, Brass, Metal, true, 16); m.Drum(new Vector3(x, y + .5f, zm), .14f, top * .6f, Grey * 1.5f, Metal, true); m.Drum(new Vector3(x, y + 1.1f, z0 + .1f), .22f, 3.2f, Grey * 1.4f, Metal); m.Box(x - .5f, x + .5f, y + .7f, y + 1.7f, zm - .2f, zm + .2f, Grey, Metal); }
        }
        else if (zone == Zone.Hold)
        {
            for (int q = -1; q <= 1; q += 2) for (float x = 1.2f; x < w - 1.3f; x += 2.35f) { if (dice.Next(9) == 0) continue; float size = 1.7f + .45f * (float)dice.NextDouble(), cx = q * (x + 1.05f); Stop(s, cx - size * .5f, cx + size * .5f, zm - size * .5f, zm + size * .5f); if (m == null) continue; int high = 1 + dice.Next(Mathf.Clamp((int)(tall / 2), 1, 4)); for (int k = 0; k < high && (k + 1) * 2 < tall; k++) { float e = size * .5f - .06f * k; Color col = Color.Lerp(dice.Next(4) == 0 ? Navy * 1.6f : dice.Next(3) == 0 ? Rust * 1.4f : Oak, Oak * 1.6f, (float)dice.NextDouble() * .7f); m.Box(cx - e, cx + e, y + k * 1.95f, y + k * 1.95f + 1.9f, zm - e, zm + e, col, Plank); } }
        }
    }
}

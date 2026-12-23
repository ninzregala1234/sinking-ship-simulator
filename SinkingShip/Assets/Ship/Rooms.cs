using System.Collections.Generic;
using UnityEngine;

/// The inside of the ship where she is open: decks, cabins, saloons, boiler rooms and holds.
/// Section: everything you look into when she breaks in two. SideRooms: the same rooms, seen through a hole in her side.
public partial class Wound
{
    static readonly Color Sheet = new Color(.74f, .72f, .66f), Carpet = new Color(.30f, .055f, .05f), Oak = new Color(.33f, .185f, .09f), Brass = new Color(.60f, .42f, .16f), Coal = new Color(.055f, .052f, .05f), Boil = new Color(.115f, .11f, .105f), Navy = new Color(.10f, .14f, .24f), Pale = new Color(.70f, .68f, .60f);
    const float Deep = 10.15f, Storey = 2.8f;                         // how far you can look in, metres
    float z0, h;                                                  // the break, and which way is into this half

    Vector3 Q3(float x, float y, float d) { return new Vector3(x, y, z0 + h * d); }
    float W(float y, float d) { return Mathf.Max(ShipMap.Half(y, z0 + h * d) - .32f, .15f); }
    float Rag(float x, float s) { return Mathf.Max(.25f, 1.5f + 1.0f * Tri(x * .61f + s) + .7f * Tri(x * 1.9f + s * 2.1f) + .3f * Tri(x * 5.3f + s)); }
    float Sag(float x, float d, float s) { return 1.5f * Mathf.Exp(-Mathf.Max(0, d - .3f) / 1.7f) * Mathf.Clamp01(.45f + .55f * Tri(x * .43f + s * 1.7f)); }
    void Crate(Vector3 foot, float wx, float hy, float wz, Color c) { Vector3 a = foot + new Vector3(0, hy * .5f, -wz * .5f), b = foot + new Vector3(0, hy * .5f, wz * .5f); Bar(a, b, wx, hy, Vector3.up, c, c); Bar(b, a, wx, hy, Vector3.up, c, c); }

    void Wall(System.Func<float, float, Vector3> f, int a, int b, Color c, Color low)
    { var p = new Vector3[a + 1, b + 1]; for (int i = 0; i <= a; i++) for (int j = 0; j <= b; j++) p[i, j] = f(i / (float)a, j / (float)b); Grid(p, (i, j) => (j <= b / 3 ? low : c) * (.86f + .14f * Mathf.Abs(Mathf.Sin(i * 1.9f + j))), null); }

    /// The beams under a torn deck stick out and hang down.
    void Beams(float y, float s)
    {
        float w = Interior.Wide(y, z0 + h * 2); for (float x = -w + .5f; x < w; x += 1.35f) { float e = Rag(x, s) - Rnd(0, 1.5f), g = Sag(x, 0, s) + Rnd(0, .7f); Vector3 a = Q3(x, y - .2f, 9), m = Q3(x, y - .2f, 3.2f), b = Q3(x + Rnd(-.5f, .5f), y - .2f - g, Mathf.Max(e, -.6f)); Bar(a, m, .13f, .2f, Vector3.up, Steel, Steel); Bar(m, b, .13f, .2f, Vector3.up, Steel, Color.Lerp(Rust, Bright, .4f)); }
    }

    /// What is torn at a break: hull ribs, beams, pipes, wires, strips of plate. half: 1 the front part, -1 the back part. Ship space. The rooms themselves come from RoomMaker.
    public static Mesh Section(float cut, int half, ShipPlan.Kind kind)
    {
        Interior.Plan(); var w = new Wound(new Vector3(0, 0, cut), 1, 1, 1, half > 0 ? 2.3f : 5.1f) { z0 = cut, h = half }; w.depth = 1000; w.Inside(); w.Dim(); return w.Done();
    }
    void Inside()
    {
        float lo = 1.25f - Vessel.Keel; int bay = h > 0 ? 0 : -1; var floors = new List<float>(); float roof = lo; foreach (var l in Interior.levels) if (l.Has(bay)) { if (!l.hall) { floors.Add(l.y); Beams(l.y, l.k * 2.7f + seed); } roof = Mathf.Max(roof, l.y + l.tall); } if (roof <= lo) roof = Vessel.Side - .3f; Beams(roof + .2f, 9);
        var fl = new Vector3[25, 5]; for (int i = 0; i <= 24; i++) for (int j = 0; j < 5; j++) { float q = i / 12f - 1, d = Mathf.Lerp(Rag(q * 9, 3), Deep, j / 4f); fl[i, j] = Q3(q * Interior.Wide(lo, z0 + h * d), lo - .9f, d); } Grid(fl, (i, j) => Steel, null);         // double bottom
        for (int q = -1; q <= 1; q += 2)                                                                        // the inside of the hull, with its ribs
        {
            int k = q; float top = Mathf.Min(roof, Vessel.Side); Wall((i, j) => { float y = Mathf.Lerp(lo - .8f, top, j), d = Mathf.Lerp(1.9f + 1.1f * Tri(j * 23 + k), Deep, i); return Q3(k * (W(y, d) + .12f), y, d); }, 10, 22, Color.Lerp(Cream, Rust, .25f) * .7f, Red);
            for (float d = 1.2f; d < 9; d += 1.5f) { float end = d < 3 ? top - Rnd(0, 6) : top; Vector3 last = Q3(k * (W(lo, d) + .02f), lo, d); for (int n = 1; n <= 8; n++) { float y = Mathf.Lerp(lo, end, n / 8f); Vector3 p = Q3(k * (W(y, d) + .02f), y, d); Bar(last, p, .13f, .2f, new Vector3(1, 0, 0), Rust * .8f, Rust * .8f); last = p; } }
        }
        for (int k = 0; k < 40; k++)                                                                           // torn pipes, wires and strips of plate hanging out
        {
            float y = floors.Count == 0 ? Rnd(lo + 2, roof) : floors[dice.Next(floors.Count)] - .3f, wx = Interior.Wide(y, z0 + h) * .92f, x = Rnd(-wx, wx), q = Rnd(.04f, .14f), drop = Rnd(.4f, 1.9f); if (y < lo + 2) continue; Color c = dice.Next(3) == 0 ? Brass * .8f : dice.Next(2) == 0 ? Rust : Steel; Vector3 a = Q3(x, y, 4), b = Q3(x + Rnd(-.3f, .3f), y - .1f, Rnd(.5f, 1.6f)), e = b + new Vector3(Rnd(-.5f, .5f), -drop, -h * Rnd(-.2f, .7f)); Bar(a, b, q, q, Vector3.up, c, c); Bar(b, e, q, q, new Vector3(1, 0, 0), c, Char);
            if (k % 3 == 0) { var p = new Vector3[5, 3]; for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) p[i, j] = Q3(x + (j - 1) * Rnd(.3f, .7f), y - .2f * i * i * drop * .4f, 1.7f - i * .4f + .06f * i * i); Grid(p, (i, j) => i == 4 ? Bright : Color.Lerp(Steel, Rust, .5f), null); }
        }
    }
    /// Darker further in, with warm lamp light until the sea puts it out.
    void Dim()
    {
        for (int i = 0; i < v.Count; i++) { float d = Mathf.Clamp01((v[i].z - z0) * h / Deep); uv[i] = new Vector2(Mathf.Lerp(1, .2f, Mathf.Pow(d, .7f)), 2); var q = c[i]; q.a = (byte)(v[i].y > 1.25f - Vessel.Keel + 7 ? 26 : 12); c[i] = q; }
        if (false) foreach (var l in new List<Vector2Int>()) for (int i = l.x; i < l.y; i++) { var q = c[i]; q.a = 255; c[i] = q; }
    }

    /// Cabin walls, beds and cupboards on the decks behind a hole in the side.
    void SideRooms(float lo, float hi, float wide)
    {
        for (float y = -8.4f; y < 9; y += Storey)
        {
            if (y <= lo || y + 1 > hi) continue; float dy = y - at.y; bool cabin = y > -1; Color wall = cabin ? Color.Lerp(Pale, Char, .15f) : Color.Lerp(Red, Rust, .5f);
            for (float u = -wide + 1.2f; u < wide; u += 3.3f)
            {
                float near = Mathf.Exp(-1.3f * (u * u / (stretch * stretch) + dy * dy) / (R0 * R0)), e = .6f + near * 3.6f, up = Mathf.Min(Storey - .25f, hi - y), k = u; if (e > depth - 1) continue;
                Wall((i, j) => P(k + near * .5f * Tri(j * 4 + k), dy + j * up, Mathf.Lerp(e + .7f * Tri(j * 6 + k) * near, depth, i)), 4, 4, wall, cabin ? Oak * .8f : wall);
                if (cabin) for (int b = 0; b < 2; b++) { float w1 = e + 1.1f, w2 = Mathf.Min(depth - .3f, w1 + 2), v0 = dy + .4f + b * 1.1f; if (w2 - w1 < 1) break; Color cloth = dice.Next(2) == 0 ? Sheet : Navy; Bar(P(k + .75f, v0 - .15f, w1), P(k + .75f, v0 - .15f, w2), .95f, .3f, Vector3.up, Oak, Oak); Bar(P(k + .75f, v0 + .08f, w1), P(k + .75f, v0 + .08f, w2), .86f, .16f, Vector3.up, Color.Lerp(cloth, Char, near * .5f), cloth); }
                else { float w = e + 1.6f; if (w < depth - .8f) { Bar(P(k + 1.5f, dy + .7f, w), P(k + 1.5f, dy + .7f, depth - .3f), 1.3f, 1.3f, Vector3.up, Color.Lerp(Oak, Char, near * .6f), Oak); } }
            }
        }
    }
    float R0 { get { return R; } }
}
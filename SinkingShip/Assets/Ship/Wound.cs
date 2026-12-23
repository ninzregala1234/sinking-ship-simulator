using System.Collections.Generic;
using UnityEngine;

/// Builds what you see in and around a hole: plates bent by the blast, broken decks, beams, pipes, splintered planks.
/// All in ship space. The outline sums are the same as Edge() in Damage.hlsl.
public partial class Wound
{
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
    readonly System.Random dice; readonly Vector3 at; readonly float R, side, seed, stretch; readonly bool deck; readonly int kind; float depth;
    const float SeamHalf = 24, GashTall = 17;                     // the same as in Damage.hlsl
    static readonly Color Steel = new Color(.17f, .155f, .145f), Rust = new Color(.25f, .125f, .07f), Cream = new Color(.62f, .58f, .48f), Wood = new Color(.42f, .27f, .15f), Char = new Color(.035f, .03f, .028f), Red = new Color(.26f, .09f, .06f), Bright = new Color(.42f, .39f, .36f);

    Wound(Vector3 place, float size, int what, float shipSide, float s) { at = place; R = size; kind = what; deck = what == 1; side = shipSide; seed = s; stretch = deck ? 1.12f : 1.3f; dice = new System.Random((int)(s * 1000)); }

    static float Tri(float x) { return Mathf.Asin(Mathf.Clamp(Mathf.Sin(x), -1, 1)) * .6366f; }
    float Edge(float a) { return 1 + .13f * Mathf.Sin(3 * a + seed) + .10f * Mathf.Sin(5 * a + seed * 2.3f) + .11f * Tri(8 * a + seed * 3.1f) + .08f * Tri(13 * a + seed * 5.7f); }
    float Rnd(float a, float b) { return a + (b - a) * (float)dice.NextDouble(); }

    /// u along the ship, v up the side (or across the deck), w into the ship. Never sticks out through the hull.
    Vector3 P(float u, float vv, float w)
    {
        if (!deck) { float y = at.y + vv, z = at.z + u; return new Vector3(side * Mathf.Max(ShipMap.Half(Mathf.Min(y, Mathf.Min(8, Vessel.Side - .5f)), z) - w, .2f), y, z); }
        float h = at.y - w, x = at.x + vv, zz = at.z + u; if (w > .3f) { float most = Mathf.Max(ShipMap.Half(h, zz) - .4f, .3f); x = Mathf.Clamp(x, -most, most); } return new Vector3(x, h, zz);
    }
    float Open(Vector3 p) { float d = deck ? at.y - p.y : ShipMap.Half(Mathf.Min(p.y, Mathf.Min(8, Vessel.Side - .5f)), p.z) - Mathf.Abs(p.x); return Mathf.Lerp(1, .16f, Mathf.Clamp01(d / (depth * .9f))); }

    void Point(Vector3 p, Vector3 normal, Color col, float glow) { v.Add(p); n.Add(normal); col.a = glow; c.Add(col); uv.Add(new Vector2(Open(p), 1)); }
    void Grid(Vector3[,] p, System.Func<int, int, Color> col, System.Func<int, int, float> glow)
    {
        int a = p.GetLength(0), b = p.GetLength(1), first = v.Count;
        for (int i = 0; i < a; i++) for (int j = 0; j < b; j++)
        { Vector3 d1 = p[Mathf.Min(i + 1, a - 1), j] - p[Mathf.Max(i - 1, 0), j], d2 = p[i, Mathf.Min(j + 1, b - 1)] - p[i, Mathf.Max(j - 1, 0)]; Point(p[i, j], Vector3.Cross(d1, d2).normalized, col(i, j), glow == null ? 0 : glow(i, j)); }
        for (int i = 0; i + 1 < a; i++) for (int j = 0; j + 1 < b; j++) { int k = first + i * b + j; t.Add(k); t.Add(k + b); t.Add(k + 1); t.Add(k + 1); t.Add(k + b); t.Add(k + b + 1); }
    }
    void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col)
    { Vector3 m = Vector3.Cross(b - a, d - a).normalized; int k = v.Count; Point(a, m, col, 0); Point(b, m, col, 0); Point(d, m, col, 0); Point(e, m, col, 0); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }

    /// A bar from a to b. The far end may be burnt.
    void Bar(Vector3 a, Vector3 b, float wide, float thick, Vector3 up, Color near, Color far)
    {
        Vector3 f = (b - a).normalized, r = Vector3.Cross(up, f).normalized * wide / 2, h = Vector3.Cross(f, r).normalized * thick / 2;
        var o = new[] { r + h, r - h, -r - h, -r + h };
        for (int i = 0; i < 4; i++) { Vector3 x = o[i], y = o[(i + 1) % 4], m = (x + y).normalized; int k = v.Count; Point(a + x, m, near, 0); Point(b + x, m, far, 0); Point(b + y, m, far, 0); Point(a + y, m, near, 0); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        Quad(b + o[0], b + o[1], b + o[2], b + o[3], far);
    }

    /// Torn plates all round the edge, curled into the ship (or up, for some on deck).
    void Rim(float curlOut)
    {
        const int N = 72; int i = 0;
        while (i < N)
        {
            int w = Mathf.Min(dice.Next(2, 6), N - i); float len = R * Rnd(.16f, .5f), bend = Rnd(.8f, 2.1f), skew = Rnd(-.5f, .5f), tip = Rnd(.08f, .55f); bool outward = Rnd(0, 1) < curlOut; if (outward) { len *= curlOut > .9f ? 1.35f : .7f; bend = Rnd(.5f, curlOut > .9f ? 1.9f : 1.3f); }
            const int Rows = 6; var p = new Vector3[Rows + 1, w + 1]; float wob = Rnd(0, 6);
            for (int r = 0; r <= Rows; r++) for (int k = 0; k <= w; k++)
            {
                float s = Mathf.Max(0, (r - 1f) / (Rows - 1)), mid = w * .5f + skew * w * s, ka = Mathf.Lerp(k, mid, s * (1 - tip)), a = (i + ka) / N * Mathf.PI * 2, rad = R * Edge(a);
                float bow = s * bend, inn = len * Mathf.Sin(bow) / bend, down = len * (1 - Mathf.Cos(bow)) / bend + .09f * s * Mathf.Sin(ka * 2.3f + wob);
                if (r == 0) { rad *= 1.05f; inn = 0; down = -.05f; } else down += outward ? 0 : .06f;
                rad -= inn; p[r, k] = P(Mathf.Cos(a) * rad * stretch, Mathf.Sin(a) * rad, outward && r > 0 ? -down - .05f : down);
            }
            Color bodyCol = Color.Lerp(Steel, Rust, Rnd(.1f, .8f)) * Rnd(.6f, 1.1f);
            Grid(p, (r, k) => r == 0 ? Char * 1.6f : r >= Rows - 1 ? Color.Lerp(bodyCol, Bright, .55f) : bodyCol, (r, k) => Mathf.Clamp01((r - 2f) / Rows));
            i += w;
        }
    }

    /// One broken deck inside a hole in the side.
    void SideDeck(float y, float wide)
    {
        int nu = 26; float dy = y - at.y; Color top = y > 3 ? Color.Lerp(Wood, Char, .45f) : Rust * .8f, under = y > 3 ? Cream * .5f : Steel; float a1 = Rnd(0, 6), a2 = Rnd(0, 6);
        var up = new Vector3[nu + 1, 7]; var low = new Vector3[nu + 1, 7]; var lip = new Vector3[nu + 1, 2];
        for (int i = 0; i <= nu; i++)
        {
            float u = Mathf.Lerp(-wide, wide, i / (float)nu), hit = Mathf.Exp(-1.3f * (u * u / (stretch * stretch) + dy * dy) / (R * R)), jag = Tri(u * 2.7f + a1) * .5f + Tri(u * 6.1f + a2) * .35f + Rnd(-.15f, .15f);
            float e = Mathf.Max(.35f, .35f + hit * 3.4f + jag * (.3f + hit));
            for (int j = 0; j < 7; j++) { float s = j / 6f, w = Mathf.Lerp(e, depth, s * s * .6f + s * .4f), sag = -hit * 1.5f * Mathf.Pow(1 - s, 3) * (1 + jag * .6f); up[i, j] = P(u, dy + sag, w); low[i, j] = P(u, dy + sag - .24f, w); }
            lip[i, 0] = up[i, 0]; lip[i, 1] = low[i, 0];
        }
        Grid(up, (i, j) => j == 0 ? Char : top, null); Grid(low, (i, j) => j == 0 ? Char : under, null); Grid(lip, (i, j) => Color.Lerp(Bright, Rust, .5f), null);
        for (float u = -wide + .6f; u < wide; u += 1.55f)                                                       // beams under it, some longer than the deck
        {
            float hit = Mathf.Exp(-1.3f * (u * u / (stretch * stretch) + dy * dy) / (R * R)), e = .35f + hit * Rnd(.8f, 3.4f), sag = hit * Rnd(0, 1.6f); Vector3 a = P(u, dy - .5f, depth), m = P(u, dy - .5f - sag * .15f, e + 1.4f), b = P(u + Rnd(-.7f, .7f) * hit, dy - .5f - sag, e);
            Bar(a, m, .16f, .42f, Vector3.up, Steel, Steel); Bar(m, b, .16f, .42f, Vector3.up, Steel, Color.Lerp(Rust, Char, hit));
        }
    }

    void SideInside()
    {
        depth = Mathf.Clamp(ShipMap.Half(0, at.z) - .8f, 2.5f, 9.5f); float wide = R * 1.95f, lo = Mathf.Max(at.y - R * 1.5f - 2, .8f - Vessel.Keel), hi = Mathf.Min(at.y + R * 1.5f + 1.5f, Vessel.Side + .2f);
        for (float y = -8.4f; y < 9; y += 2.8f) if (y > lo && y < hi) SideDeck(y, wide);
        for (int k = 0; k < 3; k++)                                                                            // far wall and the two end walls
        {
            var p = new Vector3[9, 9];
            for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++) { float a = i / 8f, y = Mathf.Lerp(lo, hi, j / 8f) - at.y; p[i, j] = k == 0 ? P(Mathf.Lerp(-wide, wide, a), y, depth) : P(k == 1 ? -wide : wide, y, Mathf.Lerp(.3f, depth, a)); }
            Grid(p, (i, j) => Color.Lerp(p[i, j].y > 3 ? Cream * .55f : Red, Char, .25f + .3f * Mathf.Abs(Mathf.Sin(i * 2.1f + j))), null);
        }
        SideRooms(lo, hi, wide);
        for (float u = -wide + .8f; u < wide; u += 1.5f)                                                        // ribs of the hull, bent in where the blast was
        {
            float cut = Mathf.Abs(u / stretch) < R ? Mathf.Sqrt(R * R - u * u / (stretch * stretch)) : 0;
            for (int s = -1; s <= 1; s += 2)
            {
                float far = s > 0 ? hi - at.y : lo - at.y, end = s * cut * Rnd(.55f, 1.05f); if (s > 0 ? end > far : end < far) continue; float ib = cut > 0 ? Rnd(.6f, 2.4f) : .25f; Vector3 last = P(u, far, .25f);
                for (int q = 1; q <= 5; q++) { float f = q / 5f; Vector3 p = P(u + Rnd(-.1f, .1f), Mathf.Lerp(far, end, f), .25f + ib * f * f * f); Bar(last, p, .14f, .36f, new Vector3(side, 0, 0), Rust * .8f, q == 5 ? Bright * .6f : Rust * .8f); last = p; }
            }
        }
        for (int k = 0; k < 7; k++)                                                                            // pipes, snapped in the middle
        {
            float y = Mathf.Floor(Rnd(lo + 2, hi - 1) / 2.8f) * 2.8f + 2.8f - .75f - at.y + Rnd(-.2f, .2f), w = Rnd(1.6f, depth - .5f), thick = Rnd(.16f, .34f), gap = Mathf.Max(0, R - w * .5f); Color col = Rnd(0, 1) < .5f ? Cream * .55f : Rust;
            if (y + at.y > hi) continue;
            for (int s = -1; s <= 1; s += 2) { float stop = s * gap * Rnd(.4f, 1f); Vector3 b = P(stop, y, w); Bar(P(s * wide, y, w), b, thick, thick, Vector3.up, col, col); Bar(b, P(stop - s * Rnd(.5f, 1.6f), y - Rnd(.2f, 1.5f), w - Rnd(.1f, 1.2f)), thick, thick, Vector3.up, col, Char); }
        }
        for (int k = 0; k < 60; k++)                                                                           // wreckage lying on the decks
        {
            float y = -8.4f + 2.8f * dice.Next(0, 6); if (y < lo || y > hi) continue; Vector3 a = P(Rnd(-wide, wide) * .8f, y - at.y + .2f, Rnd(3.2f, Mathf.Max(3.4f, depth - .4f))), d = new Vector3(Rnd(-1, 1), Rnd(-.05f, .7f), Rnd(-1, 1)).normalized * Rnd(.5f, 2f);
            Color col = Color.Lerp(Rnd(0, 1) < .4f ? Cream : Rnd(0, 1) < .5f ? Wood : Steel, Char, Rnd(.1f, .8f)); Bar(a, a + d, Rnd(.15f, .9f), Rnd(.05f, .35f), Vector3.up, col, col * .7f);
        }
    }

    /// A lower floor seen through a hole in the deck, with a smaller hole of its own.
    void Floor(float w, float hole, float wide, Color top)
    {
        const int N = 56, Rings = 6; var up = new Vector3[N + 1, Rings]; var low = new Vector3[N + 1, Rings]; var lip = new Vector3[N + 1, 2]; float shift = Rnd(0, 6);
        for (int i = 0; i <= N; i++)
        {
            float a = i % N / (float)N * Mathf.PI * 2, r0 = hole * Edge(a + shift);
            for (int j = 0; j < Rings; j++) { float s = j / (Rings - 1f), r = Mathf.Lerp(r0, wide * 1.3f, s), sag = hole > 0 ? 1.1f * Mathf.Pow(1 - s, 4) * (1 + .5f * Mathf.Sin(a * 4 + shift)) : 0; up[i, j] = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, w + sag); low[i, j] = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, w + sag + .22f); }
            lip[i, 0] = up[i, 0]; lip[i, 1] = low[i, 0];
        }
        Grid(up, (i, j) => Color.Lerp(top, Char, j == 0 ? .95f : .65f - j * .08f), null); if (hole <= 0) return; Grid(low, (i, j) => Steel, null); Grid(lip, (i, j) => Color.Lerp(Bright, Rust, .6f), null);
        for (int k = 0; k < 9; k++) { float a = Rnd(0, 6.28f), r = hole * Rnd(.2f, .8f), sag = Rnd(.2f, 2.2f); Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); Bar(P(d.z * wide, d.x * wide, w + .45f), P(d.z * hole, d.x * hole, w + .5f), .18f, .42f, Vector3.up, Steel, Steel); Bar(P(d.z * hole, d.x * hole, w + .5f), P(d.z * r, d.x * r, w + .5f + sag), .18f, .42f, Vector3.up, Steel, Color.Lerp(Rust, Char, .5f)); }
    }

    void DeckInside()
    {
        depth = 8.4f; float wide = R * 1.55f; Floor(2.7f, R * .8f, wide, Wood); Floor(5.5f, R * .5f, wide, Red); Floor(8.3f, 0, wide, Rust * .8f);
        for (int k = 0; k < 4; k++)                                                                            // outer walls
        {
            var p = new Vector3[9, 7]; for (int i = 0; i < 9; i++) for (int j = 0; j < 7; j++) { float a = Mathf.Lerp(-wide, wide, i / 8f), w = Mathf.Lerp(.35f, 8.4f, j / 6f); p[i, j] = k < 2 ? P(a, k == 0 ? -wide : wide, w) : P(k == 2 ? -wide : wide, a, w); }
            Grid(p, (i, j) => Color.Lerp(Cream * .6f, Char, .25f + .5f * Mathf.Abs(Mathf.Sin(i * 1.7f + j * 2.3f))), null);
        }
        for (int k = 0; k < 9; k++)                                                                            // cabin walls, torn off at the hole
        {
            float w = k % 2 == 0 ? 2.7f : 5.5f, h = 2.6f, off = Rnd(-.9f, .9f) * wide, r0 = R * Rnd(.45f, .9f); bool along = Rnd(0, 1) < .5f; float s = Rnd(0, 1) < .5f ? -1 : 1; var p = new Vector3[7, 5];
            for (int i = 0; i < 7; i++) for (int j = 0; j < 5; j++) { float a = s * Mathf.Lerp(r0 + Tri(j * 2.2f + k) * .7f, wide, i / 6f), y = w + h * (j / 4f); p[i, j] = along ? P(a, off, y) : P(off, a, y); }
            Grid(p, (i, j) => Color.Lerp(Cream * .8f, Char, i == 0 ? .95f : .6f - i * .07f), null);
        }
        for (int k = 0; k < 90; k++)
        {
            float w = k < 30 ? 5.4f : 8.2f, a = Rnd(0, 6.28f), r = Rnd(k < 30 ? R * .65f : 0, wide); Vector3 p = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, w), d = new Vector3(Rnd(-1, 1), Rnd(0, .8f), Rnd(-1, 1)).normalized * Rnd(.6f, 2.6f);
            Color col = Color.Lerp(Rnd(0, 1) < .3f ? Cream : Rnd(0, 1) < .6f ? Wood : Steel, Char, Rnd(.2f, .9f)); Bar(p, p + d, Rnd(.15f, .9f), Rnd(.05f, .35f), Vector3.up, col, col * .6f);
        }
        for (int k = 0; k < 110; k++)                                                                          // splintered planks round the edge
        {
            float a = Rnd(0, 6.28f), r = R * Edge(a), z = Mathf.Cos(a) * stretch * r, x = Mathf.Sin(a) * r, s = -Mathf.Sign(z), len = Rnd(.5f, 2.6f) * Mathf.Abs(Mathf.Cos(a)) + .3f; Vector3 p = P(z - s * .5f, x, -.05f), q = p + new Vector3(Rnd(-.3f, .3f), Rnd(-.5f, .55f) * len, s * len); Bar(p, q, Rnd(.12f, .26f), .08f, Vector3.up, Color.Lerp(Wood, Char, Rnd(.3f, .8f)), Char);
        }
        for (int k = 0; k < 46; k++)                                                                           // loose pieces thrown on the deck
        {
            float a = Rnd(0, 6.28f), r = R * Rnd(1.2f, 2.3f), z = at.z + Mathf.Cos(a) * r, x = at.x + Mathf.Sin(a) * r, y = ShipMap.Deck(x, z); if (Mathf.Abs(y - at.y) > 1.5f || Mathf.Abs(x) > ShipMap.Half(y - 1, z) - .5f) continue;
            float b = Rnd(0, 6.28f); Vector3 p = new Vector3(x, y + .12f, z); Bar(p, p + new Vector3(Mathf.Cos(b), Rnd(0, .25f), Mathf.Sin(b)) * Rnd(.5f, 2.4f), Rnd(.14f, .7f), .09f, Vector3.up, Color.Lerp(Rnd(0, 1) < .6f ? Wood : Steel, Char, Rnd(.2f, .9f)), Char);
        }
    }

    Vector2 Seam(float u)
    {
        float s = u / SeamHalf, ends = Mathf.Clamp01((1 - s * s) * 3);
        return new Vector2(.55f * Mathf.Sin(u * .21f + seed) + .25f * Tri(u * .53f + seed * 2), R * Mathf.Max(.05f, ends * (.50f + .40f * Mathf.Sin(u * .31f + seed * 1.7f) + .2f * Tri(u * 1.9f + seed) + .1f * Tri(u * 4.3f))));
    }

    /// Popped seam: plates pressed in along a long thin tear, dark hold behind it.
    void SeamInside()
    {
        depth = 3; const int N = 190; float h = R * 1.4f + 1;
        for (int s = -1; s <= 1; s += 2)
        {
            var lip = new Vector3[N + 1, 5]; var room = new Vector3[41, 4]; float push = 0, want = .5f;
            for (int i = 0; i <= N; i++)
            {
                float u = Mathf.Lerp(-SeamHalf, SeamHalf, i / (float)N); Vector2 m = Seam(u); if (i % 9 == 0) want = Rnd(.15f, 1.5f); push = Mathf.Lerp(push, want, .35f);
                for (int j = 0; j < 5; j++) { float f = j / 4f; lip[i, j] = P(u, m.x + s * (m.y + .12f - f * Mathf.Min(m.y * .5f, .1f + push * .3f)) + s * f * f * push * .5f, .03f + f * push); }
            }
            Grid(lip, (i, j) => j == 0 ? Rust : Color.Lerp(Steel, Bright, j / 4f * (.4f + .6f * Mathf.Abs(Mathf.Sin(i * .9f)))), null);
            for (int i = 0; i <= 40; i++) for (int j = 0; j < 4; j++) { float u = Mathf.Lerp(-SeamHalf - .5f, SeamHalf + .5f, i / 40f); room[i, j] = j < 2 ? P(u, s * h, j == 0 ? .1f : 2.6f) : P(u, j == 2 ? s * h * .99f : 0, 2.65f); }
            Grid(room, (i, j) => Color.Lerp(Red, Char, .45f + .3f * Mathf.Abs(Mathf.Sin(i * 1.7f + j))), null);
        }
        for (float u = -SeamHalf; u < SeamHalf; u += 1.5f) { float b = Rnd(.1f, .9f); Bar(P(u, -h, .35f), P(u + Rnd(-.2f, .2f), 0, .35f + b), .14f, .34f, new Vector3(side, 0, 0), Rust, Rust); Bar(P(u, h, .35f), P(u, 0, .35f + b), .14f, .34f, new Vector3(side, 0, 0), Rust, Rust); }
    }

    float Gash(float fy, float into) { return R * (.05f + .95f * Mathf.Pow(Mathf.Abs(fy), .8f)) * (1 - Mathf.Max(into, 0) / (7.5f * (.35f + .65f * fy))); }

    /// Cut of a ship's bow: a deep V through all decks, broken floors on both sides, hull plates folded in.
    void GashInside()
    {
        depth = 9; const int Rows = 34, Q = 16;
        System.Func<float, float, Vector3, Vector3> bent = (q, y, k) =>                                        // round the V: q from one lip (-1) over the point (0) to the other lip (1)
        {
            float fy = Mathf.Clamp01((y + GashTall) / GashTall), d = 7.5f * (.35f + .65f * fy), a = Mathf.Abs(q), into = (d + k.x) * (1 - a), u = Mathf.Sign(q) * (Mathf.Max(0, Gash(fy, Mathf.Min(into, d))) + k.y * Mathf.Min(1, a * 4)); return P(u, y + k.z, Mathf.Max(into, .06f));
        };
        var wall = new Vector3[Rows + 1, Q + 1];
        for (int i = 0; i <= Rows; i++) for (int j = 0; j <= Q; j++) { float y = Mathf.Lerp(-GashTall, 2.2f, i / (float)Rows); wall[i, j] = bent(j / (Q / 2f) - 1, y, new Vector3(1.6f, 1.7f + .35f * Tri(i * 1.3f + j * 2.1f), 0)); }
        Grid(wall, (i, j) => Color.Lerp(wall[i, j].y > 1 ? Cream * .75f : Red, Char, .22f + .38f * Mathf.Abs(Mathf.Sin(i * 2.3f + j * 1.7f))), null);
        for (float yy = -8.4f; yy < 14; yy += 2.8f)
        {
            float y = yy - at.y; if (y < -GashTall + 1 || y > 1.9f) continue; Color top = yy > 3 ? Color.Lerp(Wood, Char, .15f) : Rust, under = yy > 3 ? Cream * .5f : Steel; const int M = 44; var up = new Vector3[M + 1, 4]; var low = new Vector3[M + 1, 4]; var lip = new Vector3[M + 1, 2]; float a1 = Rnd(0, 6);
            for (int i = 0; i <= M; i++)
            {
                float q = i / (M / 2f) - 1, jag = .45f * Tri(i * 1.1f + a1) + Rnd(-.3f, .3f), droop = Rnd(-.35f, .1f);
                for (int j = 0; j < 4; j++) { float f = j / 3f; Vector3 k = new Vector3(Mathf.Lerp(-.2f + jag, 1.7f, f), Mathf.Lerp(.15f + jag * .7f, 1.9f, f), droop * (1 - f)); up[i, j] = bent(q, y, k); k.z -= .26f; low[i, j] = bent(q, y, k); }
                lip[i, 0] = up[i, 0]; lip[i, 1] = low[i, 0];
            }
            Grid(up, (i, j) => j == 0 ? Bright * .7f : top, null); Grid(low, (i, j) => under, null); Grid(lip, (i, j) => Color.Lerp(Bright, Rust, .3f + .3f * Mathf.Sin(i)), null);
            for (int k = 0; k < 9; k++) { float q = Rnd(-.9f, .9f), z = -.55f; Bar(bent(q, y, new Vector3(1.7f, 1.8f, z)), bent(q * .92f, y, new Vector3(-Rnd(.2f, 1.4f), -Rnd(0, 1.2f), z - Rnd(0, .9f))), .17f, .4f, Vector3.up, Steel, Rust); }
        }
        for (int s = -1; s <= 1; s += 2) for (float y = -GashTall + .5f; y < 1.4f;)                              // hull plates folded in along both lips
        {
            float tall = Rnd(1.1f, 3.4f), len = Rnd(1f, 3.6f), turn = Rnd(-.4f, .5f), y1 = Mathf.Min(y + tall, 1.5f); var p = new Vector3[6, 6];
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++)
            {
                float f = i / 5f, yy = Mathf.Lerp(y, y1, j / 5f) - f * turn * tall * .4f, fy = Mathf.Clamp01((yy + GashTall) / GashTall), w = len * f * (.35f + .65f * fy), g = Mathf.Max(.1f, Gash(fy, w));
                p[i, j] = P(s * (g + (i == 0 ? .5f : -.25f * f - .2f * Mathf.Sin(f * 3 + j))), yy, i == 0 ? -.03f : w);
            }
            Color col = Color.Lerp(at.y + y > 0 ? new Color(.05f, .05f, .055f) : Red, Rust, Rnd(.05f, .5f)); Grid(p, (i, j) => i == 5 || j == 0 ? Bright : Color.Lerp(col, Steel, i / 5f), null); y = y1 + .05f; if (y1 >= 1.5f) break;
        }
        for (int k = 0; k < 40; k++) { float y = Rnd(-GashTall + 3, 1.2f), q = Rnd(-.8f, .8f); Vector3 a = bent(q, y, new Vector3(1.2f, 1.5f, 0)), b = bent(q * Rnd(.6f, 1), y, new Vector3(-Rnd(0, 2f), -Rnd(0, 2f), Rnd(-1.4f, .5f))); Color col = Rnd(0, 1) < .4f ? Cream * .7f : Rnd(0, 1) < .5f ? Rust : Steel; float w = Rnd(.1f, .3f); Bar(a, b, w, w, Vector3.up, col, col * .6f); }
    }

    /// What is left standing when a funnel is torn off. Oval, in the space of the funnel.
    public static Mesh Stump(float halfX, float halfZ, float midZ, int seed)
    {
        var w = new Wound(Vector3.zero, 1, 1, 1, seed); w.depth = 1000; const int N = 64, Rows = 8; Color buff = new Color(.78f, .52f, .26f);
        for (int s = 0; s < 2; s++)
        {
            var p = new Vector3[N + 1, Rows + 1];
            for (int i = 0; i <= N; i++)
            {
                float a = i % N / (float)N * Mathf.PI * 2, tall = 2.6f + 1.1f * Mathf.Sin(a * 2 + seed) + .9f * Tri(a * 5 + seed) + .7f * Tri(a * 11 + seed * 2);
                for (int j = 0; j <= Rows; j++) { float f = j / (float)Rows, flare = 1 + .34f * f * f * f * Tri(a * 5 + seed + 1.3f) + .05f * Mathf.Sin(a * 7) * f - s * .03f; p[i, j] = new Vector3(Mathf.Sin(a) * halfX * flare, tall * f - .1f, midZ - tall * f * .2f + Mathf.Cos(a) * halfZ * flare); }
            }
            w.Grid(p, (i, j) => j == Rows ? Bright : Color.Lerp(s == 0 ? buff : Rust, Char, Mathf.Clamp01(.15f + j / (float)Rows * .8f)), null);
        }
        var lid = new Vector3[N + 1, 2]; for (int i = 0; i <= N; i++) { float a = i % N / (float)N * Mathf.PI * 2; lid[i, 0] = new Vector3(0, .25f, midZ); lid[i, 1] = new Vector3(Mathf.Sin(a) * halfX, .25f, midZ + Mathf.Cos(a) * halfZ); } w.Grid(lid, (i, j) => Char, null);
        for (int i = 0; i < w.uv.Count; i++) w.uv[i] = Vector2.one; return w.Done();
    }

    /// A small bent piece of plate or plank, for flying wreckage.
    public static Mesh Scrap(int seed)
    {
        var w = new Wound(Vector3.zero, 1, 1, 1, seed); w.depth = 1000; Color col = Color.Lerp(seed % 2 == 0 ? Wood : Steel, Char, .35f);
        if (seed % 2 == 0) for (int i = 0; i < 3; i++) w.Bar(new Vector3(i * .22f, w.Rnd(-.1f, .1f), -w.Rnd(.6f, 1.2f)), new Vector3(i * .24f, w.Rnd(-.1f, .1f), w.Rnd(.5f, 1.2f)), .2f, .07f, Vector3.up, col, Char);
        else { var p = new Vector3[5, 5]; for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) p[i, j] = new Vector3((i - 2) * .4f + w.Rnd(-.15f, .15f), Mathf.Sin(i * .7f + seed) * .3f + w.Rnd(-.08f, .08f), (j - 2) * .35f + w.Rnd(-.15f, .15f)); w.Grid(p, (i, j) => i == 0 || j == 0 ? Bright : col, null); }
        for (int i = 0; i < w.uv.Count; i++) w.uv[i] = Vector2.one; return w.Done();
    }

    Mesh Done()
    { var m = new Mesh { name = "Wound" }; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }

    /// kind: 0 side blown in, 1 deck, 2 side blown out, 3 seam cut by ice, 4 cut by a bow. curl: share of the plates bent outward.
    public static Mesh Build(Vector3 place, float size, int kind, float shipSide, float seed, float curl = -1)
    {
        var w = new Wound(place, size, kind, shipSide, seed); if (curl < 0) curl = kind == 1 ? .45f : kind == 2 ? .97f : .06f;
        if (kind == 3) w.SeamInside(); else if (kind == 4) w.GashInside(); else { if (kind == 1) w.DeckInside(); else w.SideInside(); w.Rim(curl); }
        return w.Done();
    }
}

using System.Collections.Generic;
using UnityEngine;

/// The world of Voyage: 8 islands and 4 danger zones, on a chart of 1180 x 820. One step on the chart is 14 m at sea.
/// The chart picture is drawn with the same sums (pictures/voyage/source/art.html): change both or neither.
public static class Isles
{
    public class Isle { public string name; public float x, y, rx, ry, lx, ly, dx, dy, high; public Vector3 port; public float yaw; }      // lx, ly: where its name stands. dx, dy: which way the port looks. port, yaw: the frame of the port in the world
    public class Zone { public string name; public float x, y, rx, ry; }
    public const float Step = 14; public const int Ice = 0, Mines = 1, Storm = 2, Subs = 3;
    static Isle I(string n, float x, float y, float rx, float ry, float lx, float ly, float dx, float dy, float high) { return new Isle { name = n, x = x, y = y, rx = rx, ry = ry, lx = lx, ly = ly, dx = dx, dy = dy, high = high }; }
    public static readonly Isle[] All = { I("Halden", 215, 600, 88, 58, -30, 92, 52, -34, .8f), I("Brightwater", 455, 425, 74, 60, -52, 96, -52, 24, .55f), I("Greyhaven", 735, 560, 92, 62, -46, 98, -60, -26, 1.25f), I("Farreach", 1010, 322, 84, 92, -40, 130, -60, 26, 1.5f), I("Merrow", 330, 215, 56, 42, -36, 74, 34, 22, .7f), I("Tamsin", 610, 690, 46, 34, -34, 64, -22, -24, .9f), I("Coldwater", 700, 165, 98, 54, -52, 88, -46, 30, 1.6f), I("Saltcliff", 985, 585, 66, 48, -46, 80, -44, -22, 1.1f) };
    public static readonly Zone[] Zones = { new Zone { name = "Ice", x = 545, y = 275, rx = 84, ry = 40 }, new Zone { name = "Mines", x = 592, y = 500, rx = 56, ry = 36 }, new Zone { name = "Storm", x = 862, y = 430, rx = 82, ry = 44 }, new Zone { name = "Submarines", x = 300, y = 730, rx = 72, ry = 42 } };
    static readonly float[] dots = new float[4096]; static readonly Vector2[] sizes = new Vector2[4];
    /// Story: zones have a fixed place and size, and the red line may go through the mines.
    public static bool Through; public static float Size(int i) { return Zones[i].rx / sizes[i].x; } public static bool Shown(int i) { return Zones[i].x > -900; }
    public static void Put(int i, float x, float y, float size) { var o = Zones[i]; o.x = x; o.y = y; o.rx = sizes[i].x * size; o.ry = sizes[i].y * size; }

    static Isles()
    {
        for (int i = 0; i < 4; i++) sizes[i] = new Vector2(Zones[i].rx, Zones[i].ry); long s = 7; for (int i = 0; i < 4096; i++) { s = s * 16807 % 2147483647; dots[i] = (float)(s / 2147483647.0); }
        foreach (var k in All) { float l = Mathf.Sqrt(k.dx * k.dx + k.dy * k.dy), r = 0, ux = k.dx / l, uy = k.dy / l; while (r < 140 && Raw(k.x + ux * r, k.y + uy * r) > 0) r++; k.dx = ux * r; k.dy = uy * r; k.yaw = Mathf.Atan2(ux, -uy) * Mathf.Rad2Deg; k.port = World(k.x + k.dx, k.y + k.dy) + Quaternion.Euler(0, k.yaw, 0) * new Vector3(0, 0, 250); }
    }
    public static Vector3 World(float x, float y) { return new Vector3((x - 590) * Step, 0, (410 - y) * Step); }
    public static Vector2 Chart(Vector3 w) { return new Vector2(w.x / Step + 590, 410 - w.z / Step); }

    // ---- the land
    static float N(float x, float y)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = x - i, b = y - j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); int i0 = i & 63, i1 = (i + 1) & 63, j0 = (j & 63) * 64, j1 = ((j + 1) & 63) * 64;
        return (dots[i0 + j0] * (1 - a) + dots[i1 + j0] * a) * (1 - b) + (dots[i0 + j1] * (1 - a) + dots[i1 + j1] * a) * b;
    }
    static float Fb(float x, float y) { return N(x, y) * .5f + N(x * 2.1f + 9, y * 2.1f) * .27f + N(x * 4.3f, y * 4.3f + 5) * .15f + N(x * 9, y * 9) * .08f; }
    static float Raw(float x, float y) { float h = -1; foreach (var k in All) { float dx = (x - k.x) / k.rx, dy = (y - k.y) / k.ry, d2 = dx * dx + dy * dy; if (d2 < 6.76f) h = Mathf.Max(h, 1 - Mathf.Sqrt(d2) + (Fb(x * .022f + k.x, y * .022f) - .5f) * 1.25f); } return h; }
    static float S(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

    /// How much land: above 0 it is land, -.22 the edge of the shallows, -1 the open sea. town: 1 where the port stands, l: that place in the frame of the port.
    static float V(float x, float z, out float town, out Vector3 l, out Isle at)
    {
        Vector2 c = new Vector2(x / Step + 590, 410 - z / Step); float v = Raw(c.x, c.y); town = 0; l = Vector3.zero; at = null; float near = 1e9f;
        foreach (var k in All) { float dx = x - k.port.x, dz = z - k.port.z, d = dx * dx + dz * dz; if (d < near) { near = d; at = k; } } if (near > 1900f * 1900f) return v;
        l = Quaternion.Euler(0, -at.yaw, 0) * new Vector3(x - at.port.x, 0, z - at.port.z); float a = Mathf.Abs(l.x) - (N(c.x * .16f + 3, c.y * .16f) - .3f) * 190; if (Mathf.Abs(l.x) < 462) a = Mathf.Min(a, 460);
        town = (1 - S((a - 460) / 280)) * (1 - S((l.z - 900) / 600)) * (1 - S((-l.z - 700) / 350)); return town <= 0 ? v : Mathf.Lerp(v, l.z < -250 ? Mathf.Min(.45f, (-250 - l.z) / 300) : Mathf.Max(-.7f, (-250 - l.z) / 60), town);
    }
    public static float V(float x, float z) { float t; Vector3 l; Isle k; return V(x, z, out t, out l, out k); }
    /// Metres above the sea; below it the depth, 60 m in the open.
    public static float Height(float x, float z)
    {
        float town; Vector3 l; Isle k; float v = V(x, z, out town, out l, out k); if (v <= 0) return v * 60; float n = Mathf.PerlinNoise(x * .0021f + 90, z * .0021f + 70) * .55f + (1 - Mathf.Abs(Mathf.PerlinNoise(x * .0062f + 50, z * .0062f + 30) * 2 - 1)) * .32f + Mathf.PerlinNoise(x * .021f + 40, z * .021f + 60) * .13f;
        float h = 6 * Mathf.Clamp01(v / .035f) + 30 * v + 520 * k.high * Mathf.Pow(v, 1.7f) * (.28f + n * 1.15f); return town > 0 ? Mathf.Lerp(h, Mathf.Max(1.5f, Port.Hill(l.x, l.z)), town) : h;
    }
    /// Which way the water gets deeper.
    public static Vector3 Down(float x, float z) { const float e = 25; Vector3 d = new Vector3(V(x - e, z) - V(x + e, z), 0, V(x, z - e) - V(x, z + e)); return d.sqrMagnitude < 1e-9f ? Vector3.forward : d.normalized; }

    // ---- danger
    /// 0 in the middle of a danger zone, 1 on its edge.
    public static float In(Zone o, Vector3 w) { Vector2 c = Chart(w); float dx = c.x - o.x, dy = c.y - o.y; const float cs = .98877f, sn = -.14944f; return new Vector2((dx * cs + dy * sn) / o.rx, (dy * cs - dx * sn) / o.ry).magnitude; }

    public static int Nearest(Vector3 w) { int n = 0; for (int i = 1; i < All.Length; i++) if ((All[i].port - w).sqrMagnitude < (All[n].port - w).sqrMagnitude) n = i; return n; }

    /// A new place for every danger zone, for each trip: on open water, clear of the ports and of each other, and always with a free way round to every port.
    public static bool Scatter(int seed, int from = 0)
    {
        Through = false; for (int i = 0; i < Zones.Length; i++) Put(i, Zones[i].x, Zones[i].y, 1); var dice = new System.Random(seed); System.Func<float, float, float> R = (a, b) => a + (float)dice.NextDouble() * (b - a);
        for (int round = 0; round < 40; round++)
        {
            int set = 0; for (; set < Zones.Length; set++) { var o = Zones[set]; bool ok = false; for (int k = 0; k < 700 && !ok; k++) { int a = R(0, 1) < .6f ? from : dice.Next(All.Length), b = dice.Next(All.Length); if (a == b) continue; Vector2 c = Vector2.Lerp(Chart(Gate(a)), Chart(Gate(b)), R(.2f, .8f)); o.x = c.x + R(-45, 45); o.y = c.y + R(-45, 45); if (k > 300) { o.x = R(o.rx + 20, 1160 - o.rx); o.y = R(o.ry + 20, 800 - o.ry); } ok = Fits(o, set); } if (!ok) break; }      // on or near the ways between the ports, most of them from the port you are in
            if (set == Zones.Length && AllReached()) return true;
        }
        return false;
    }
    /// How many islands have a danger on the way from this one.
    public static int Met(int from) { int n = 0; for (int b = 0; b < All.Length; b++) { if (b == from) continue; var w = Way(All[from].port, b); bool hit = false; for (int k = 1; k < w.Count && !hit; k++) for (float q = 0; q < 1 && !hit; q += .1f) foreach (var z in Zones) if (In(z, Vector3.Lerp(w[k - 1], w[k], q)) < 1.1f) hit = true; if (hit) n++; } return n; }
    static bool Free(Zone o, float x0, float x1, float y0, float y1) { return o.x + o.rx < x0 || o.x - o.rx > x1 || o.y + o.ry * 1.05f < y0 || o.y - o.ry * 1.05f > y1; }
    static bool Fits(Zone o, int before)
    {
        if (o.x < o.rx + 20 || o.x > 1160 - o.rx || o.y < o.ry + 20 || o.y > 800 - o.ry || !Free(o, 0, 320, 0, 135) || !Free(o, 1010, 1180, 0, 180) || !Free(o, 850, 1180, 695, 820) || !Free(o, 0, 160, 740, 820)) return false; foreach (var k in All) if (!Free(o, k.x + k.lx, k.x + k.lx + 118, k.y + k.ly - 18, k.y + k.ly + 6)) return false;      // not under the words on the chart
        for (int i = 0; i < before; i++) { var q = Zones[i]; if (new Vector2((o.x - q.x) / (o.rx + q.rx + 14), (o.y - q.y) / (o.ry + q.ry + 20)).sqrMagnitude < 1) return false; } Vector3 mid = World(o.x, o.y); foreach (var k in All) if ((k.port - mid).magnitude < o.rx * Step + 1000) return false;
        for (int i = 0; i <= 16; i++) { float a = i * Mathf.PI / 4, r = i == 16 ? 0 : i < 8 ? 1 : .5f; Vector3 p = World(o.x + Mathf.Cos(a) * o.rx * r, o.y + Mathf.Sin(a) * o.ry * r); if (V(p.x, p.z) > -.4f) return false; } return true;
    }
    static Vector3 Gate(int i) { return All[i].port + Quaternion.Euler(0, All[i].yaw, 0) * new Vector3(60, 0, 950); }
    static bool AllReached()
    {
        Deep(); var free = new bool[W * H]; for (int i = 0; i < free.Length; i++) { free[i] = deep[i]; if (free[i]) foreach (var o in Zones) if (In(o, Mid(i)) < 1.1f) free[i] = false; } var go = new Queue<int>(); int c = CellOf(Gate(0)); go.Enqueue(c); free[c] = false; var been = new HashSet<int> { c };
        while (go.Count > 0) { c = go.Dequeue(); int x = c % W, y = c / W; for (int k = 0; k < 4; k++) { int u = x + (k == 0 ? 1 : k == 1 ? -1 : 0), v = y + (k == 2 ? 1 : k == 3 ? -1 : 0), m = u + v * W; if (u < 0 || v < 0 || u >= W || v >= H || !free[m]) continue; free[m] = false; been.Add(m); go.Enqueue(m); } }
        for (int i = 0; i < All.Length; i++) if (!been.Contains(CellOf(Gate(i)))) return false; return true;
    }
    static void Deep() { if (deep != null) return; deep = new bool[W * H]; for (int i = 0; i < deep.Length; i++) { Vector3 p = Mid(i); deep[i] = V(p.x, p.z) <= -.5f; } }

    // ---- the red line: the shortest way over deep water, a little round the mines
    const int Cell = 10, W = 126, H = 90; static bool[] deep;      // from -40,-40
    static Vector3 Mid(int c) { return World(c % W * Cell - 40, c / W * Cell - 40); }
    static int CellOf(Vector3 w) { Vector2 c = Chart(w); return Mathf.Clamp(Mathf.RoundToInt((c.x + 40) / Cell), 0, W - 1) + Mathf.Clamp(Mathf.RoundToInt((c.y + 40) / Cell), 0, H - 1) * W; }
    static bool Clear(Vector3 a, Vector3 b) { float far = (b - a).magnitude; for (float k = 0; k <= far; k += 60) { Vector3 p = Vector3.Lerp(a, b, k / Mathf.Max(1, far)); if (V(p.x, p.z) > -.5f || !Through && In(Zones[Mines], p) < 1) return false; } return true; }
    /// One piece of the way, pulled tight.
    static void Leg(float[] cost, List<Vector3> path, Vector3 begin, Vector3 gate)
    {
        int a = CellOf(begin), b = CellOf(gate); var g = new float[W * H]; var was = new int[W * H]; for (int i = 0; i < g.Length; i++) { g[i] = 1e9f; was[i] = -1; } var open = new SortedSet<(float, int)>(); g[a] = 0; open.Add((0, a));
        while (open.Count > 0)
        {
            var o = open.Min; open.Remove(o); int c = o.Item2; if (c == b) break; int x = c % W, y = c / W; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int u = x + i, v = y + j; if (i == 0 && j == 0 || u < 0 || v < 0 || u >= W || v >= H) continue; int m = u + v * W; float t = g[c] + (i != 0 && j != 0 ? 1.4142f : 1) * cost[m]; if (t >= g[m]) continue; g[m] = t; was[m] = c; open.Add((t + new Vector2(u - b % W, v - b / W).magnitude, m)); }
        }
        var cells = new List<Vector3>(); for (int c = was[b]; c >= 0 && c != a; c = was[c]) cells.Add(Mid(c)); cells.Reverse(); cells.Insert(0, begin); cells.Add(gate); int s = 0; while (s < cells.Count - 1) { int e = cells.Count - 1; while (e > s + 1 && !Clear(cells[s], cells[e])) e--; path.Add(cells[e]); s = e; }      // pull the line tight
    }
    public static List<Vector3> Way(Vector3 from, int to, List<Vector3> via = null)
    {
        Deep(); var cost = new float[W * H]; for (int i = 0; i < cost.Length; i++) cost[i] = !deep[i] ? 40 : !Through && In(Zones[Mines], Mid(i)) < 1.12f ? 3 : 1;
        var k = All[to]; Quaternion q = Quaternion.Euler(0, k.yaw, 0); Vector3 gate = Gate(to), end = k.port + q * new Vector3(60, 0, 400), begin = from; var path = new List<Vector3> { from }; int n = Nearest(from); if ((All[n].port - from).magnitude < 650) { begin = All[n].port + Quaternion.Euler(0, All[n].yaw, 0) * new Vector3(0, 0, 950); path.Add(begin); }
        if (via != null) foreach (var stop in via) { Leg(cost, path, begin, stop); begin = stop; } Leg(cost, path, begin, gate);
        path.Add(end); for (int r = 0; r < 4; r++) { var l = new List<Vector3> { path[0] }; for (int i = 0; i < path.Count - 1; i++) { Vector3 d = path[i + 1] - path[i]; float cut = Mathf.Min(.25f, 260 / Mathf.Max(1, d.magnitude)); if (i > 0) l.Add(path[i] + d * cut); if (i < path.Count - 2) l.Add(path[i + 1] - d * cut); } l.Add(path[path.Count - 1]); path = l; }      // round the corners
        return path;
    }
}

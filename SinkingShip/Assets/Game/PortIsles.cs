using System.Collections.Generic;
using UnityEngine;

/// The port in Voyage: it can stand at any island. People, ropes and crashes are at the nearest one; hills, pier and town stand at all eight.
public partial class Port
{
    static Vector3 origin; static Quaternion turn = Quaternion.identity; static bool isle; public static float Yaw { get; private set; } public static int Island { get; private set; }
    /// Which island the port stands at. Less than 0: the old port of Halden, on the mainland.
    public static void Stand(int i) { isle = i >= 0; Island = i; origin = isle ? Isles.All[i].port : Vector3.zero; Yaw = isle ? Isles.All[i].yaw : 0; turn = Quaternion.Euler(0, Yaw, 0); if (me) me.Settle(); }
    public static Vector3 In(Vector3 w) { return isle ? Quaternion.Inverse(turn) * (w - origin) : w; }
    public static Vector3 Out(Vector3 l) { return isle ? origin + turn * l : l; }
    public static bool OnIsle { get { return isle; } } public static Vector2 Landward { get { Vector3 d = turn * Vector3.back; return new Vector2(d.x, d.z); } }        // the way from the open sea to the quay
    public static Vector3 Berth { get { return Out(Vessel.Berth); } }

    Bulk.One pier;
    void Settle() { transform.SetPositionAndRotation(origin, turn); if (pier != null) { pier.at = Out(new Vector3((Edge + Back) * .5f, 0, (Head + Quay) * .5f)); pier.yaw = Yaw; } }

    static float GroundIsle(float x, float z) { float h = Mathf.Max(-9, Isles.Height(x, z)); Vector3 l = In(new Vector3(x, 0, z)); if (Mathf.Abs(l.x) > 460 || l.z > 200 || l.z < Quay - 420) return h; return Mathf.Max(h, Built(l.x, l.z, h)); }
    static bool SolidIsle(Vector3 p) { Vector3 l = In(p); return OnPier(l) || l.x > 424 && l.x < 450 && l.z < 170 && l.z > Quay - 20 || Isles.Height(p.x, p.z) > -2; }
    static Vector3 LandIsle(Vector3 p, Vector3 l) { if (Mathf.Abs(l.x) < 440 && l.z > -600 && l.z < Quay + 40) { float deep = Quay - 8 + (l.x > 105 && l.x < 205 || l.x > -345 && l.x < -225 ? 26 : 9) - l.z; return deep > 0 ? turn * new Vector3(0, 0, Mathf.Min(deep, 4)) : Vector3.zero; } if (l.x > 422 && l.x < 452 && l.z < 172 && l.z > Quay - 20) return turn * new Vector3(l.x < 437 ? 422 - l.x : 452 - l.x, 0, 0); return Isles.Height(p.x, p.z) > -2.5f ? Isles.Down(p.x, p.z) * 4 : Vector3.zero; }

    // ---- the letters the old sign did not need, as strokes on a grid of 4 by 4
    static readonly Dictionary<char, string> Strokes = new Dictionary<char, string> { { 'B', "0004 0434 3443 4332 0232 3241 4130 0030" }, { 'R', "0004 0434 3443 4332 0232 2240" }, { 'I', "2024" }, { 'G', "4334 3414 1403 0301 0110 1030 3041 4142 4222" }, { 'T', "0444 2024" }, { 'W', "0410 1023 2330 3044" }, { 'Y', "0422 4422 2022" }, { 'V', "0420 4420" }, { 'F', "0004 0444 0232" }, { 'C', "4334 3414 1403 0301 0110 1030 3041" }, { 'M', "0004 0422 2244 4440" }, { 'O', "4334 3414 1403 0301 0110 1030 3041 4143" }, { 'S', "4334 3414 1403 0312 1232 3241 4130 3010 1001" } };
    void Stroke(char c, Vector3 a, Vector3 w, Vector3 u, float r) { string s; if (!Strokes.TryGetValue(c, out s)) return; foreach (var l in s.Split(' ')) Beam(a + w * (l[0] - '0') / 4 + u * (l[1] - '0') / 4, a + w * (l[2] - '0') / 4 + u * (l[3] - '0') / 4, r); }
    void Signs(string s) { Look(Plain, 236, 230, 212); Letters(s, new Vector3(-40.25f, Deck + 4.6f, 108.3f), Vector3.left, Mathf.Min(1.6f, 13.2f / (s.Length * .84f))); Look(Plain, 60, 40, 30); Letters(s, new Vector3(60, Deck + 17.4f, Quay - 20.7f), Vector3.left, 2.5f); }

    // ---- the islands
    class Spot { public Vector3 at; public List<Renderer> all = new List<Renderer>(); } readonly Spot[] spots = new Spot[8]; Renderer townHere, pierHere;
    static readonly Color32[] Grass = { new Color32(92, 95, 58, 0), new Color32(108, 108, 58, 0), new Color32(82, 90, 62, 0), new Color32(98, 92, 66, 0), new Color32(100, 108, 62, 0), new Color32(112, 104, 62, 0), new Color32(92, 96, 78, 0), new Color32(116, 108, 80, 0) };
    void Raise(int n)
    {
        var k = Isles.All[n]; var s = spots[n] = new Spot { at = k.port }; float long_ = Mathf.Max(k.rx, k.ry) * Isles.Step, half = long_ * 1.45f + 350; Vector3 mid = Isles.World(k.x, k.y); const int M = 190; var index = new int[(M + 1) * (M + 1)]; var h = new float[(M + 1) * (M + 1)]; float step = half * 2 / M; dice = new System.Random(100 + n);
        for (int i = 0; i <= M; i++) for (int j = 0; j <= M; j++) { float x = mid.x - half + i * step, z = mid.z - half + j * step; h[i * (M + 1) + j] = Mathf.Max(-20, Isles.Height(x, z)); index[i * (M + 1) + j] = -1; }
        for (int i = 0; i < M; i++) for (int j = 0; j < M; j++)
        {
            int a = i * (M + 1) + j; if (Mathf.Max(Mathf.Max(h[a], h[a + 1]), Mathf.Max(h[a + M + 1], h[a + M + 2])) < -19) continue; for (int c = 0; c < 4; c++) { int o = a + (c & 1) + (c >> 1) * (M + 1); if (index[o] >= 0) continue; index[o] = v.Count; Vector3 p = new Vector3(mid.x - half + (i + (c >> 1)) * step, h[o], mid.z - half + (j + (c & 1)) * step); Vector3 l = Quaternion.Euler(0, -k.yaw, 0) * (p - k.port); bool paved = Mathf.Abs(l.x) < 460 && l.z > Quay - 88 && l.z < Quay + 6; if (paved) { Look(Land, 122, 120, 115); if (l.z > Quay - 30) p.y = Mathf.Min(p.y, 3); } else Look(Land, Grass[n].r, Grass[n].g, Grass[n].b); v.Add(p); uv.Add(Vector2.zero); col.Add(paint); }
            int q0 = index[a], q1 = index[a + 1], q2 = index[a + M + 1], q3 = index[a + M + 2]; t.Add(q0); t.Add(q1); t.Add(q2); t.Add(q1); t.Add(q3); t.Add(q2);
        }
        s.all.Add(Free(Done(k.name))); int want = 420; for (int i = 0; i < 3000 && want > 0; i++)
        {
            float x = mid.x + R(-half, half), z = mid.z + R(-half, half), y = Isles.Height(x, z); if (y < 5 || y > 190 || Mathf.PerlinNoise(x * .009f + 500, z * .009f + 500) < .45f) continue; Vector3 l = Quaternion.Euler(0, -k.yaw, 0) * (new Vector3(x, 0, z) - k.port); if (Mathf.Abs(l.x) < 460 && l.z > -700) continue;
            float b = R(.8f, 1.5f); int g = dice.Next(26); Look(Leaf, 52 + g, 74 + g, 50 + g / 2); Spike(x, z, y - .5f + 1.4f * b, 3.4f * b, 8 * b, 6); Spike(x, z, y - .5f + 5 * b, 2.5f * b, 7.5f * b, 6); want--;
        }
        if (v.Count > 0) s.all.Add(Free(Done(k.name + " trees"))); Signs(k.name.ToUpperInvariant()); var sign = Free(Done(k.name + " sign")); s.all.Add(sign); foreach (var r in new[] { pierHere, townHere }) s.all.Add(Free(Instantiate(r, transform))); for (int i = s.all.Count - 3; i < s.all.Count; i++) s.all[i].transform.SetPositionAndRotation(k.port, Quaternion.Euler(0, k.yaw, 0));
    }
    Transform fixed_;
    /// Out of the port's own frame: it stays where it is in the world.
    Renderer Free(Renderer r) { if (!fixed_) fixed_ = new GameObject("Islands").transform; r.transform.SetParent(fixed_, false); r.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); return r; }
    System.Collections.IEnumerator Others() { while (true) { int best = -1; float near = 1e18f; Vector3 p = ship.transform.position; for (int i = 0; i < 8; i++) if (spots[i] == null) { float d = (Isles.All[i].port - p).sqrMagnitude; if (d < near) { near = d; best = i; } } if (best < 0) yield break; Raise(best); yield return null; yield return null; } }
    void ShowIsles(bool show) { Vector3 p = ship.transform.position; foreach (var s in spots) if (s != null) { bool on = show && (s.at - p).sqrMagnitude < 7200f * 7200f; foreach (var r in s.all) if (r.enabled != on) r.enabled = on; } }
}

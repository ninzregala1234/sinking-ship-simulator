using System.Collections.Generic;
using UnityEngine;

/// What War mode needs from the builder: guns that turn, a submarine, a bomber.
public partial class ShipMaker
{
    /// A turret or the laser cannon as its own part, so it can turn. at: its foot in ship space. mouth: the end of the barrel, from the pivot. dir: 1 looks ahead, -1 back.
    public class Gun { public Mesh body, tube; public Vector3 at, mouth; public float dir, pivot, wide; public int barrels; public bool laser; }
    public readonly List<Gun> guns = new List<Gun>(); readonly bool loose; bool apart;

    /// Build something on the side, into its own mesh, with the foot at 0.
    Mesh Aside(string n, System.Action go) { var a = v; var b = uv; var c = col; var d = t; bool was = apart; apart = true; New(); go(); var m = Done(n); v = a; uv = b; col = c; t = d; apart = was; return m; }

    static readonly Color32 Gold = ShipPlan.C(168, 112, 28), Brown = ShipPlan.C(120, 78, 20), Blue = ShipPlan.C(30, 120, 140), Blood = ShipPlan.C(60, 8, 8), Black = ShipPlan.C(26, 4, 4), Lit = ShipPlan.C(230, 30, 20);
    /// A fat cannon with a wide black mouth, on a turning mount. Gold for you, dark red for the Bulllens.
    void Cannon(Vector3 at, float k)
    {
        Look(Plate, Grey); Tube(at, at + Vector3.up * 1.6f * k, 5.4f * k, 5 * k, 28); if (!loose) { Yoke(at, k); Barrel(at + new Vector3(0, 5.6f, -6) * k, at + new Vector3(0, 8.6f, 12.5f) * k, k); return; }
        guns.Add(new Gun { laser = true, dir = 1, barrels = 1, at = at, pivot = 6.8f * k, wide = k, mouth = new Vector3(0, 0, 13 * k), body = Aside("Cannon mount", () => Yoke(Vector3.zero, k)), tube = Aside("Cannon", () => Barrel(new Vector3(0, 0, -6 * k), new Vector3(0, 0, 12.8f * k), k)) });
    }
    void Yoke(Vector3 at, float k) { Look(Plate, Grey); for (int d = -1; d <= 1; d += 2) Box(at + new Vector3(d * 3.3f * k, 4 * k, 0), new Vector3(1.1f, 5.6f, 4.4f) * k); }
    void Barrel(Vector3 a, Vector3 b, float k)
    {
        Vector3 f = (b - a).normalized; Look(Shiny, p.evil ? Blood : Gold); Tube(a - f * 1.4f * k, a, 1.4f * k, 2.7f * k, 24); Tube(a, Vector3.Lerp(a, b, .8f), 2.7f * k, 2.2f * k, 24); Tube(Vector3.Lerp(a, b, .8f), b, 2.2f * k, 3.1f * k, 24);
        for (int i = 0; i < 4; i++) { Vector3 m = Vector3.Lerp(a, b, .12f + i * .19f); Look(Shiny, i % 2 == 0 ? (p.evil ? Black : Brown) : p.evil ? Lit : Blue); Tube(m, m + f * .7f * k, 3.0f * k, 3.0f * k, 24); } Look(Plain, ShipPlan.C(6, 6, 8)); Tube(b, b + f * .04f * k, 2.6f * k, 2.6f * k, 24);
    }

    /// Hull and funnels in one mesh: other ships are drawn in one go.
    public Mesh Whole()
    {
        var l = new List<CombineInstance> { new CombineInstance { mesh = hull, transform = Matrix4x4.identity } }; int n = hull.vertexCount; for (int i = 0; i < funnelMeshes.Count; i++) { l.Add(new CombineInstance { mesh = funnelMeshes[i], transform = Matrix4x4.Translate(funnelAt[i]) }); n += funnelMeshes[i].vertexCount; }
        var m = new Mesh { name = p.name }; if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.CombineMeshes(l.ToArray(), true, true); m.RecalculateBounds(); return m;
    }
    public void Toss() { Object.Destroy(hull); foreach (var m in funnelMeshes) Object.Destroy(m); foreach (var m in wireMeshes) Object.Destroy(m); }

    // ---- not ships
    ShipMaker() { New(); }
    /// A smooth round body along +Z from rows of: z, half width, half height, height of the middle.
    void Loft(System.Func<Vector3, Vector3> put, int around, params float[] s) { Grid(around, s.Length / 4 - 1, (i, j) => { float a = i * Mathf.PI * 2 / around; int k = j * 4; return put(new Vector3(-Mathf.Cos(a) * s[k + 1], s[k + 3] + Mathf.Sin(a) * s[k + 2], s[k])); }); }
    static readonly System.Func<Vector3, Vector3> Same = q => q;

    /// 92 m long, black, with a red band. Later levels get a second gun and red eyes.
    public static Mesh Submarine(int level)
    {
        var m = new ShipMaker(); Color32 dark = level > 2 ? ShipPlan.C(16, 16, 19) : level > 1 ? ShipPlan.C(48, 52, 58) : ShipPlan.C(66, 76, 84), grey = ShipPlan.C(92, 98, 102), red = ShipPlan.C(170, 28, 20), steel = ShipPlan.C(120, 122, 122);
        m.Look(Plate, dark); m.Loft(Same, 24, -46, .05f, .05f, 0, -40, 1.6f, 1.6f, 0, -28, 3.7f, 3.6f, 0, -8, 4.6f, 4.4f, 0, 22, 4.6f, 4.4f, 0, 36, 3.7f, 3.6f, 0, 43, 2.1f, 2.2f, 0, 46, .05f, .05f, 0); m.Look(Wall, dark); m.Box(new Vector3(0, 4.2f, 2), new Vector3(3.6f, 1.3f, 66));
        m.Look(Plate, dark); m.Loft(Same, 20, -4.5f, .1f, 4.4f, 8, -3, 1.7f, 4.6f, 8, 3, 2.1f, 4.8f, 8, 7, 1.5f, 4.6f, 8, 8.6f, .1f, 4.2f, 8); m.Look(Plain, red); m.Box(new Vector3(0, 10, 2), new Vector3(4.3f, .7f, 4)); m.Look(Plain, steel); m.Tube(new Vector3(0, 12, 1), new Vector3(0, 19, 1), .25f, .25f, 8); m.Tube(new Vector3(0, 12, -1.5f), new Vector3(0, 17.2f, -1.5f), .2f, .2f, 8); m.Box(new Vector3(0, 19, 1.3f), new Vector3(.7f, .9f, .9f), true);
        m.Look(Plate, dark); m.Box(new Vector3(0, 9.5f, 5), new Vector3(10, .35f, 2.2f), true); m.Box(new Vector3(0, 0, -40), new Vector3(11, .4f, 3), true); m.Box(new Vector3(0, 1.4f, -40), new Vector3(.4f, 7, 3), true);
        for (int d = 1; d >= (level > 1 ? -1 : 1); d -= 2) { Vector3 g = new Vector3(0, 4.8f, d > 0 ? 18 : -14); m.Look(Plain, grey); m.Tube(g, g + Vector3.up * 1.6f, 1.3f, 1.2f, 14); m.Tube(g + Vector3.up * 1.9f, g + new Vector3(0, 2.7f, 7.5f * d), .3f, .22f, 8); }
        if (level > 2) { m.Look(Plain, ShipPlan.C(255, 40, 24)); for (int d = -1; d <= 1; d += 2) m.Box(new Vector3(d * 1.9f, 11.4f, 4), new Vector3(.8f, .5f, 1.6f), true); } return m.Done("Submarine");
    }

    /// A four-engined bomber, 78 m from tip to tip (drawn bigger than life, so you can see it).
    public static Mesh Bomber(int level)
    {
        var m = new ShipMaker(); Color32 dark = level > 2 ? ShipPlan.C(20, 20, 24) : level > 1 ? ShipPlan.C(58, 62, 70) : ShipPlan.C(84, 94, 92), red = ShipPlan.C(190, 26, 18), grey = ShipPlan.C(70, 74, 78), steel = ShipPlan.C(150, 150, 148); const float S = 1.7f; System.Func<Vector3, Vector3> big = q => q * S;
        m.Look(Wall, dark); m.Loft(big, 20, -17, .1f, .2f, 1.2f, -12, .9f, 1.1f, .7f, -3, 1.7f, 1.9f, .1f, 8, 1.8f, 2, 0, 13, 1.4f, 1.6f, -.2f, 15.6f, .1f, .1f, -.4f); m.Look(Shiny, ShipPlan.C(30, 50, 62)); m.Loft(big, 14, 7, .1f, .1f, 1.5f, 8.4f, 1, 1, 1.6f, 11.4f, 1, .9f, 1.2f, 13, .1f, .1f, .9f);
        for (int d = -1; d <= 1; d += 2)
        {
            Quaternion out_ = Quaternion.Euler(0, d * 90, 0); System.Func<float, System.Func<Vector3, Vector3>> at = z => q => (out_ * q + Vector3.forward * z) * S;
            m.Look(Wall, dark); m.Loft(at(3), 14, 0, 3.1f, .55f, 0, 11, 2.4f, .38f, .5f, 22, 1.25f, .2f, 1.1f, 23.2f, .2f, .05f, 1.2f); m.Loft(at(-14), 12, 0, 1.6f, .25f, 1.3f, 7.5f, .9f, .12f, 1.5f, 8, .1f, .05f, 1.5f); m.Look(Plain, red); m.Loft(at(3), 14, 16.6f, 1.92f, .34f, .82f, 19.6f, 1.62f, .31f, .97f);
            foreach (float e in new[] { 6.2f, 12.4f }) { Vector3 c = new Vector3(d * e, .25f, 1); m.Look(Plain, grey); m.Loft(q => (q + c) * S, 14, -1, .2f, .2f, 0, 1.5f, 1, 1, 0, 6.4f, 1.05f, 1.05f, 0, 7, .4f, .4f, 0, 7.7f, .05f, .05f, 0); m.Look(Plain, steel); for (int b = 0; b < 3; b++) { float a = e * .4f + b * Mathf.PI * 2 / 3; Vector3 w = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), h = new Vector3(-w.y, w.x, 0) * .17f, o = c + Vector3.forward * 7.4f; m.Quad((o + h) * S, (o - h) * S, (o + w * 2.7f - h) * S, (o + w * 2.7f + h) * S); } }
        }
        m.Look(Plain, red); m.Loft(q => new Vector3(q.y, q.z + 1.2f, -q.x - 14.4f) * S, 12, 0, 1.9f, .2f, 0, 5.5f, 1, .12f, 0, 6, .1f, .05f, 0); return m.Done("Bomber");
    }
}

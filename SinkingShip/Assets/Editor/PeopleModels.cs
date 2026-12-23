using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// Our own people of 1912, made with sums: a man in a long coat, a lady in a long skirt and hat, a sailor. And an oar.
/// uv0: which colour, which body part. uv1: number of the person in the mesh, dark places.
public static class PeopleModels
{
    const int Skin = 0, Coat = 1, Low = 2, Hat = 3, Shoe = 4, Hair = 5, Shirt = 6, Belt = 7, Dark = 8, Brass = 9;
    const int Body = 0, Head = 1, Arm = 2, Leg = 3, Skirt = 4, Vest = 5, Cap = 6;
    static List<Vector3> v, n; static List<Vector4> k; static List<int> t; static bool fine;

    /// A body part from rings: height, middle x, middle z, half width, half depth. square: 2 is round, more is boxier.
    static void Loft(int colour, int part, int sides, float square, float[][] rings, System.Func<Vector3, Vector3> bend = null, float dark = 0)
    {
        if (!fine) { sides = Mathf.Max(4, sides / 2 + 1); var few = new List<float[]>(); for (int i = 0; i < rings.Length; i++) if (i % 2 == 0 || i == rings.Length - 1 || rings.Length < 5) few.Add(rings[i]); rings = few.ToArray(); }
        int o = v.Count, m = rings.Length;
        for (int i = 0; i < m; i++) for (int j = 0; j < sides; j++)
        {
            float a = (j + .5f) / sides * Mathf.PI * 2, c = Mathf.Cos(a), s = Mathf.Sin(a), e = 2 / square; var r = rings[i];
            Vector3 p = new Vector3(r[1] + Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * r[3], r[0], r[2] + Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * r[4]);
            int up = Mathf.Min(i + 1, m - 1), dn = Mathf.Max(i - 1, 0); float slope = (rings[dn][3] + rings[dn][4] - rings[up][3] - rings[up][4]) * .5f / Mathf.Max(.01f, Mathf.Abs(rings[up][0] - rings[dn][0])) * Mathf.Sign(rings[up][0] - rings[dn][0]);
            Vector3 q = new Vector3(c / Mathf.Max(.01f, r[3]), 0, s / Mathf.Max(.01f, r[4])).normalized; q.y = Mathf.Clamp(slope, -4, 4); if (bend != null) p = bend(p);
            v.Add(p); n.Add(q.normalized); k.Add(new Vector4(colour, part, 0, dark));
        }
        for (int i = 0; i + 1 < m; i++) for (int j = 0; j < sides; j++) { int a = o + i * sides + j, b = o + i * sides + (j + 1) % sides; t.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides }); }
        for (int e = 0; e < 2; e++) { int b = o + e * (m - 1) * sides; for (int j = 1; j + 1 < sides; j++) t.AddRange(new[] { b, b + j, b + j + 1 }); }
    }
    static float[] R(float y, float x, float z, float w, float d) { return new[] { y, x, z, w, d }; }

    static void HeadOf(bool lady)
    {
        Loft(Skin, Head, 8, 2, new[] { R(1.42f, 0, -.01f, .066f, .064f), R(1.53f, 0, .002f, .056f, .058f) });
        Loft(Skin, Head, 12, 2.1f, new[] { R(1.505f, 0, .03f, .02f, .025f), R(1.522f, 0, .025f, .046f, .056f), R(1.55f, 0, .016f, .060f, .076f), R(1.60f, 0, .008f, .070f, .089f), R(1.65f, 0, .003f, .075f, .094f), R(1.70f, 0, 0, .070f, .088f), R(1.735f, 0, -.003f, .052f, .067f), R(1.755f, 0, -.004f, .015f, .02f) });
        float puff = lady ? 1.24f : 1.07f; System.Func<Vector3, Vector3> face = p => p.z > .005f && p.y < 1.69f ? new Vector3(p.x * .94f, p.y, .005f) : p;
        Loft(Hair, Head, 12, 2, new[] { R(lady ? 1.53f : 1.565f, 0, -.022f, .060f, .070f), R(1.60f, 0, -.012f, .074f * puff, .088f * puff), R(1.65f, 0, -.006f, .076f * puff, .093f * puff), R(1.70f, 0, -.003f, .072f * puff, .088f * puff), R(1.745f, 0, -.004f, .052f * puff, .066f * puff), R(1.772f, 0, -.005f, .012f, .015f) }, face);
        if (!fine) return;
        Loft(Skin, Head, 6, 2, new[] { R(1.592f, 0, .096f, .013f, .016f), R(1.604f, 0, .102f, .013f, .018f), R(1.645f, 0, .090f, .007f, .010f) });
        for (int s = -1; s <= 1; s += 2) { Loft(Dark, Head, 6, 2, new[] { R(1.638f, s * .028f, .086f, .003f, .003f), R(1.645f, s * .028f, .086f, .012f, .008f), R(1.652f, s * .028f, .086f, .003f, .003f) }); Loft(Skin, Head, 6, 2, new[] { R(1.605f, s * .074f, -.004f, .006f, .010f), R(1.645f, s * .078f, -.004f, .010f, .020f), R(1.665f, s * .076f, -.004f, .005f, .010f) }); }
        if (!lady) Loft(Hair, Head, 8, 2.4f, new[] { R(1.574f, 0, .084f, .028f, .014f), R(1.584f, 0, .088f, .030f, .016f), R(1.593f, 0, .088f, .012f, .012f) });       // moustache
    }

    static void Arms(int hand, float wide)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Loft(Coat, Arm, 8, 2, new[] { R(1.465f, s * (wide - .035f), 0, .022f, .03f), R(1.43f, s * wide, 0, .054f, .062f), R(1.34f, s * (wide + .014f), 0, .053f, .060f), R(1.22f, s * (wide + .024f), 0, .046f, .052f), R(1.13f, s * (wide + .028f), 0, .044f, .048f), R(1.05f, s * (wide + .028f), .006f, .043f, .046f), R(.92f, s * (wide + .024f), .014f, .037f, .040f), R(.90f, s * (wide + .024f), .014f, .02f, .02f) });
            Loft(hand, Arm, 6, 2.2f, new[] { R(.92f, s * (wide + .022f), .015f, .022f, .028f), R(.875f, s * (wide + .02f), .02f, .022f, .042f), R(.82f, s * (wide + .014f), .024f, .018f, .036f), R(.775f, s * (wide + .008f), .026f, .008f, .016f) });
        }
    }

    static void Legs(int colour, float top, float fat)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Loft(colour, Leg, 8, 2, new[] { R(top, s * .085f, 0, .085f * fat, .095f * fat), R(.76f, s * .09f, 0, .080f * fat, .086f * fat), R(.60f, s * .09f, 0, .066f * fat, .072f * fat), R(.50f, s * .09f, .004f, .060f * fat, .066f * fat), R(.38f, s * .09f, -.004f, .057f * fat, .064f * fat), R(.20f, s * .09f, -.004f, .050f * fat, .056f * fat), R(.075f, s * .09f, -.004f, .050f * fat, .060f * fat), R(.07f, s * .09f, -.004f, .02f, .02f) });
            Loft(Shoe, Leg, 8, 2.4f, new[] { R(0, s * .092f, .045f, .040f, .125f), R(.03f, s * .092f, .045f, .046f, .132f), R(.065f, s * .092f, .025f, .042f, .10f), R(.10f, s * .09f, -.004f, .036f, .045f) });
        }
    }

    static void Vests(float w, float d)          // cork lifebelt, only shown when worn
    {
        for (int f = -1; f <= 1; f += 2) for (int i = -1; i <= 1; i++) for (int r = 0; r < 2; r++)
        { float y = 1.10f + r * .15f, x = i * .105f, z = f * (d + .035f - Mathf.Abs(i) * .022f) + .004f; if (fine) Loft(Belt, Vest, 8, 5, new[] { R(y, x, z, .030f, .012f), R(y + .012f, x, z, .048f, .034f), R(y + .128f, x, z, .048f, .034f), R(y + .14f, x, z, .030f, .012f) }); }
        Loft(Belt, Vest, 12, 2.4f, new[] { R(1.08f, 0, 0, w + .012f, d + .014f), R(1.10f, 0, 0, w + .022f, d + (fine ? .020f : .055f)), R(1.24f, 0, 0, w + .024f, d + (fine ? .022f : .06f)), R(1.38f, 0, 0, w + .022f, d + (fine ? .020f : .055f)), R(1.44f, 0, 0, w - .05f, d - .01f) });
    }

    static void Man()
    {
        Legs(Low, .92f, 1); HeadOf(false); Arms(Skin, .215f);
        Loft(Coat, Body, 14, 2.5f, new[] { R(.90f, 0, -.004f, .172f, .125f), R(1.0f, 0, 0, .168f, .122f), R(1.10f, 0, .002f, .166f, .118f), R(1.22f, 0, .004f, .184f, .126f), R(1.34f, 0, 0, .202f, .122f), R(1.42f, 0, -.006f, .196f, .100f), R(1.475f, 0, -.012f, .12f, .078f), R(1.495f, 0, -.012f, .062f, .062f) });
        Loft(Coat, Skirt, 14, 2.4f, new[] { R(.96f, 0, 0, .172f, .126f), R(.80f, 0, 0, .182f, .138f), R(.66f, 0, -.004f, .192f, .148f), R(.52f, 0, -.006f, .202f, .158f), R(.515f, 0, -.006f, .17f, .13f) }, null, .1f);
        if (fine) { Loft(Shirt, Body, 6, 3, new[] { R(1.30f, 0, .112f, .006f, .016f), R(1.40f, 0, .095f, .034f, .018f), R(1.488f, 0, .040f, .050f, .032f) }); Loft(Dark, Body, 6, 3, new[] { R(1.32f, 0, .124f, .010f, .010f), R(1.45f, 0, .080f, .013f, .012f) }); for (int i = 0; i < 4; i++) Loft(Dark, Body, 5, 2, new[] { R(1.23f - i * .09f, .02f, .128f, .004f, .004f), R(1.24f - i * .09f, .02f, .128f, .011f, .006f), R(1.25f - i * .09f, .02f, .128f, .004f, .004f) }); }
        Loft(Hat, Cap, 14, 2, new[] { R(1.694f, 0, 0, .118f, .142f), R(1.700f, 0, 0, .128f, .154f), R(1.708f, 0, 0, .118f, .142f), R(1.712f, 0, 0, .083f, .102f), R(1.76f, 0, 0, .083f, .101f), R(1.80f, 0, 0, .070f, .086f), R(1.826f, 0, 0, .04f, .05f), R(1.832f, 0, 0, .008f, .01f) });
        Vests(.205f, .125f);
    }

    static void Lady()
    {
        Legs(Shoe, .55f, .8f); HeadOf(true); Arms(Skin, .185f);
        Loft(Coat, Body, 14, 2.3f, new[] { R(.86f, 0, -.006f, .190f, .150f), R(.95f, 0, -.004f, .168f, .128f), R(1.05f, 0, 0, .134f, .102f), R(1.15f, 0, .006f, .142f, .110f), R(1.26f, 0, .014f, .162f, .128f), R(1.36f, 0, .002f, .168f, .110f), R(1.43f, 0, -.006f, .158f, .088f), R(1.475f, 0, -.012f, .10f, .070f), R(1.505f, 0, -.012f, .056f, .056f) });
        Loft(Low, Skirt, 14, 2.1f, new[] { R(1.0f, 0, 0, .14f, .11f), R(.88f, 0, -.004f, .176f, .140f), R(.70f, 0, -.010f, .186f, .160f), R(.50f, 0, -.014f, .196f, .178f), R(.28f, 0, -.018f, .212f, .198f), R(.07f, 0, -.022f, .232f, .222f), R(.065f, 0, -.022f, .19f, .18f) }, null, .12f);
        if (fine) Loft(Shirt, Body, 6, 2.6f, new[] { R(1.36f, 0, .100f, .010f, .012f), R(1.44f, 0, .068f, .036f, .018f), R(1.51f, 0, .030f, .042f, .026f) });
        Loft(Hat, Cap, 16, 2, new[] { R(1.708f, 0, 0, .19f, .205f), R(1.718f, 0, 0, .214f, .232f), R(1.728f, 0, 0, .19f, .205f), R(1.734f, 0, 0, .104f, .122f), R(1.79f, 0, -.004f, .108f, .124f), R(1.825f, 0, -.006f, .085f, .10f), R(1.838f, 0, -.006f, .01f, .012f) });
        if (fine) Loft(Shirt, Cap, 7, 2, new[] { R(1.735f, .095f, .05f, .018f, .02f), R(1.77f, .10f, .05f, .040f, .046f), R(1.80f, .10f, .045f, .034f, .04f), R(1.825f, .095f, .04f, .01f, .012f) });      // a flower
        Vests(.172f, .13f);
    }

    static void Sailor()
    {
        Legs(Low, .92f, 1.02f); HeadOf(false); Arms(Skin, .22f);
        Loft(Coat, Body, 14, 2.6f, new[] { R(.80f, 0, -.004f, .185f, .138f), R(.92f, 0, 0, .176f, .130f), R(1.06f, 0, .002f, .168f, .120f), R(1.22f, 0, .004f, .190f, .130f), R(1.34f, 0, 0, .208f, .126f), R(1.42f, 0, -.006f, .200f, .102f), R(1.48f, 0, -.012f, .11f, .078f), R(1.51f, 0, -.012f, .060f, .060f) });
        if (fine) for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) Loft(Brass, Body, 5, 2, new[] { R(1.34f - i * .085f, s * .05f, .124f, .003f, .003f), R(1.351f - i * .085f, s * .05f, .126f, .012f, .007f), R(1.362f - i * .085f, s * .05f, .124f, .003f, .003f) });
        Loft(Dark, Cap, 12, 2, new[] { R(1.69f, 0, 0, .080f, .098f), R(1.735f, 0, 0, .082f, .100f) }); Loft(Hat, Cap, 14, 2, new[] { R(1.725f, 0, .002f, .084f, .102f), R(1.752f, 0, .006f, .101f, .119f), R(1.768f, 0, .004f, .098f, .115f), R(1.782f, 0, 0, .07f, .08f), R(1.785f, 0, 0, .01f, .01f) });
        if (fine) { Loft(Dark, Cap, 10, 2, new[] { R(1.688f, 0, .10f, .055f, .055f), R(1.694f, 0, .096f, .060f, .058f), R(1.700f, 0, .092f, .055f, .05f) }); Loft(Brass, Cap, 6, 2, new[] { R(1.725f, 0, .104f, .008f, .006f), R(1.745f, 0, .112f, .016f, .010f), R(1.762f, 0, .118f, .005f, .005f) }); }
        Vests(.21f, .13f);
    }

    /// Lies along x with the hand end inside, turning point at (0, .93, 0) like a hip.
    static void Oar()
    {
        fine = false; int o = v.Count; float[] x = { -1.1f, -.2f, 2.5f, 2.6f, 3.4f, 3.45f }, h = { .025f, .034f, .028f, .03f, .012f, .01f }, w = { .025f, .034f, .028f, .08f, .10f, .05f };
        for (int i = 0; i < 6; i++) for (int j = 0; j < 5; j++) { float a = j / 5f * 6.2832f; v.Add(new Vector3(x[i], .93f + Mathf.Cos(a) * h[i], Mathf.Sin(a) * w[i])); n.Add(new Vector3(0, Mathf.Cos(a), Mathf.Sin(a))); k.Add(new Vector4(Low, Body, 0, 0)); }
        for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { int a = o + i * 5 + j, b = o + i * 5 + (j + 1) % 5; t.AddRange(new[] { a, a + 5, b, b, a + 5, b + 5 }); }
    }

    /// Many copies of one person in one mesh, so a whole crowd is one thing to draw.
    public static Mesh Many(string name, int kind, bool detail, int copies)
    {
        v = new List<Vector3>(); n = new List<Vector3>(); k = new List<Vector4>(); t = new List<int>(); fine = detail; if (kind == 0) Man(); else if (kind == 1) Lady(); else if (kind == 2) Sailor(); else Oar();
        int one = v.Count, tri = t.Count; var V = new List<Vector3>(); var N = new List<Vector3>(); var K = new List<Vector4>(); var I = new int[tri * copies];
        for (int c = 0; c < copies; c++) { V.AddRange(v); N.AddRange(n); foreach (var q in k) K.Add(new Vector4(q.x, q.y, c, q.w)); for (int i = 0; i < tri; i++) I[c * tri + i] = t[i] + c * one; }
        var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, K); m.SetTriangles(I, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); Debug.Log(name + ": " + tri / 3 + " triangles each"); return Models.Save(m, name);
    }

    /// The lifeboat of the ship model, split in the boat itself and the two cranes that stay behind.
    public static void Boat(out Mesh hull, out Mesh cranes)
    {
        Mesh whole = null; foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Ship/Titanic.fbx")) if (o is Mesh && (o.name.StartsWith("Lifeboat_01") || whole == null && o.name.StartsWith("Lifeboat"))) whole = (Mesh)o;
        var p = whole.vertices; var q = whole.normals; var u = whole.uv; var tr = whole.triangles; var a = new List<int>(); var b = new List<int>();
        for (int i = 0; i < tr.Length; i += 3) { Vector3 x = p[tr[i]], y = p[tr[i + 1]], z = p[tr[i + 2]]; bool crane = Crane(x) && Crane(y) && Crane(z); (crane ? b : a).AddRange(new[] { tr[i], tr[i + 1], tr[i + 2] }); }
        hull = Part("Boat_Hull", p, q, u, a); cranes = Part("Boat_Cranes", p, q, u, b);
    }
    static bool Crane(Vector3 p) { return Mathf.Abs(p.x - .01f) < .06f && Mathf.Abs(Mathf.Abs(p.z) - 4.14f) < .19f && p.y > -.76f; }
    static Mesh Part(string name, Vector3[] p, Vector3[] q, Vector2[] u, List<int> t)
    {
        var map = new Dictionary<int, int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var I = new List<int>();
        foreach (int i in t) { int j; if (!map.TryGetValue(i, out j)) { j = V.Count; map[i] = j; V.Add(p[i]); N.Add(q[i]); U.Add(u[i]); } I.Add(j); }
        var m = new Mesh { name = name }; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(I, 0); m.RecalculateBounds(); return Models.Save(m, name);
    }
}

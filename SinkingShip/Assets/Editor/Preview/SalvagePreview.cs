using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Pictures of how salvage could look. Only for the preview: nothing in the game uses this.
public static class SalvagePreview
{
    const string Here = "Assets/Editor/Preview/"; const int Plain = 0, Stone = 1, Planks = 6, Shiny = 8, Cobble = 14;
    static readonly List<Vector3> v = new List<Vector3>(); static readonly List<Vector2> uv = new List<Vector2>(); static readonly List<Color32> col = new List<Color32>(); static readonly List<int> t = new List<int>(); static Color32 paint;
    static void Look(int kind, int r, int g, int b) { paint = new Color32((byte)r, (byte)g, (byte)b, (byte)Mathf.RoundToInt(kind * 255f / 32)); }
    static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float w, float h) { int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(Vector2.zero); uv.Add(new Vector2(w, 0)); uv.Add(new Vector2(w, h)); uv.Add(new Vector2(0, h)); for (int i = 0; i < 4; i++) col.Add(paint); t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 }); }
    static void Box(float x0, float x1, float y0, float y1, float z0, float z1)
    {
        float w = x1 - x0, h = y1 - y0, l = z1 - z0; Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        Quad(P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), w, h); Quad(P(x1, y0, z0), P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), w, h); Quad(P(x1, y0, z1), P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), l, h); Quad(P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), l, h); Quad(P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0), P(x0, y1, z0), w, l); Quad(P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1), w, l);
    }
    static void Beam(Vector3 a, Vector3 b, float r, int n = 4)
    {
        Vector3 f = (b - a).normalized, s = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.forward : Vector3.up).normalized, u = Vector3.Cross(s, f); int o = v.Count; float len = (b - a).magnitude;
        for (int i = 0; i <= n; i++) { float q = (i + .5f) * Mathf.PI * 2 / n; Vector3 d = (s * Mathf.Cos(q) + u * Mathf.Sin(q)) * r; v.Add(a + d); v.Add(b + d); uv.Add(new Vector2(i, 0)); uv.Add(new Vector2(i, len)); col.Add(paint); col.Add(paint); }
        for (int i = 0; i < n; i++) { int k = o + i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
    }
    /// A crane arm of crossed bars, from a to b, w0 and w1 wide.
    static void Lattice(Vector3 a, Vector3 b, float w0, float w1, Vector3 side, int n, float r)
    {
        Vector3 f = (b - a).normalized; side = (side - f * Vector3.Dot(side, f)).normalized; Vector3 up = Vector3.Cross(f, side); Vector3 C(int i, int k) { float q = i / (float)n, w = Mathf.Lerp(w0, w1, q) * .5f; return Vector3.Lerp(a, b, q) + side * (k == 0 || k == 3 ? -w : w) + up * (k < 2 ? -w : w); }
        for (int k = 0; k < 4; k++) { Beam(C(0, k), C(n, k), r, 6); for (int i = 0; i < n; i++) { int m = (k + 1) % 4; Beam(C(i, i % 2 == 0 ? k : m), C(i + 1, i % 2 == 0 ? m : k), r * .5f); Beam(C(i, k), C(i, m), r * .5f); } }
    }
    static GameObject Done(string n, Material m)
    {
        var q = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; q.SetVertices(v); q.SetUVs(0, uv); q.SetColors(col); q.SetTriangles(t, 0); q.RecalculateNormals(); q.RecalculateBounds(); v.Clear(); uv.Clear(); col.Clear(); t.Clear();
        var g = new GameObject(n); g.AddComponent<MeshFilter>().sharedMesh = q; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g;
    }
    static Material Metal() { var m = new Material(Object.FindAnyObjectByType<Port>(FindObjectsInactive.Include).look) { shader = AssetDatabase.LoadAssetAtPath<Shader>(Here + "Dock.shader") }; return m; }

    /// Rust, moss and barnacles on her.
    public static void Age(float age, float from = 0, bool part = false)
    {
        var s = Object.FindAnyObjectByType<Game>().ship; var old = AssetDatabase.LoadAssetAtPath<Shader>(Here + "OldShip.shader");
        foreach (var r in s.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.materials) if (m.shader.name == "Sinking Ship/Ship") m.shader = old;
        Shader.SetGlobalFloat("_Age", age); Shader.SetGlobalVector("_Old", new Vector4(from, part ? 1 : 0));
    }
    static void Freeze(Sinking s) { s.crowd.enabled = false; s.enabled = false; s.GetComponent<ShipFloat>().enabled = false; }
    static void Pose(Sinking s, Vector3 at, Quaternion q, Vector3 at2, Quaternion q2)
    {
        s.transform.SetPositionAndRotation(at, q); var aft = s.Body(-999); aft.SetPositionAndRotation(at2, q2); Shader.SetGlobalMatrix("_ShipFromWorld", s.transform.worldToLocalMatrix); Shader.SetGlobalMatrix("_SternFromWorld", aft.worldToLocalMatrix);
    }

    /// The front half comes up beside the salvage ship. She must lie broken on the seabed first.
    public static Vector3 Lift()
    {
        var s = Object.FindAnyObjectByType<Game>().ship; Freeze(s); OrbitCamera.Surface(); if (!s.Broken) s.Snap(); Vector3 c = new Vector3(0, 0, 1700); float yaw = 150; foreach (var f in s.GetComponentsInChildren<Transform>()) if (f.name.StartsWith("Funnel_")) f.gameObject.SetActive(false); Quaternion flat = Quaternion.Euler(0, yaw, 0); Vector3 W(float x, float y, float z) => c + flat * new Vector3(x, y, z);
        Pose(s, W(0, 2.5f, 0), Quaternion.Euler(-2.2f, yaw, 5), W(0, -400, 0), flat); Age(1); var paintMat = Object.FindAnyObjectByType<Rescue>().paint;
        var plan = new ShipPlan { id = "salvage", kind = ShipPlan.Kind.Cargo, style = 2, length = 236, beam = 42, draft = 9, side = 8, funnels = 1, hull = ShipPlan.C(176, 62, 28), upper = ShipPlan.C(236, 233, 224), funnel = ShipPlan.C(30, 60, 96), deck = ShipPlan.C(96, 110, 104) };
        var ship = new ShipMaker(plan).Build(paintMat, s.crowd.boatCranes, s.crowd.boatPaint, s.crowd.boatHull); ship.transform.SetPositionAndRotation(W(56, 0, 48), flat);
        foreach (float z in new[] { 6f, 92f })
        {
            Vector3 foot = new Vector3(46, 8, z), tip = new Vector3(0, 92, z); Look(Plain, 232, 176, 40); Beam(foot, foot + Vector3.up * 13, 6, 16); Box(39, 60, 21, 31, z - 6.5f, z + 6.5f); Look(Shiny, 60, 80, 96); Box(38.6f, 42, 25, 29.5f, z - 7.4f, z - 6.4f); Look(Plain, 70, 72, 76); Box(60, 66, 21, 30, z - 6, z + 6);
            Look(Plain, 232, 176, 40); Vector3 root = new Vector3(40, 29, z), mast = new Vector3(60, 62, z); Lattice(root, tip, 8, 3.4f, Vector3.forward, 13, .42f); Beam(new Vector3(57, 31, z - 5), mast, .7f, 6); Beam(new Vector3(57, 31, z + 5), mast, .7f, 6); Beam(new Vector3(47, 31, z), mast, .6f, 6);
            Look(Plain, 34, 34, 36); for (int k = -1; k <= 1; k += 2) { Beam(mast + Vector3.forward * k, tip + Vector3.forward * k, .16f); for (int i = 0; i < 3; i++) Beam(tip + new Vector3(i - 1, 0, k), new Vector3((i - 1) * .8f, 53, z + k), .13f); }
            Look(Plain, 206, 60, 34); Box(-15.5f, 15.5f, 48, 50.5f, z - 1.2f, z + 1.2f); Box(-1.8f, 1.8f, 50.5f, 54, z - 1.4f, z + 1.4f);
            Look(Plain, 60, 58, 54); for (int k = -1; k <= 1; k += 2) for (int j = -1; j <= 1; j++) { Beam(new Vector3(k * 15, 48, z), new Vector3(k * 15.1f, 8, z + j * 9), .24f, 6); Beam(new Vector3(k * 15.1f, 8, z + j * 9), new Vector3(k * 13.5f, -8, z + j * 9), .24f, 6); }
        }
        Done("Cranes", Metal()).transform.SetPositionAndRotation(c, flat); return c;
    }
    /// The button on the left, in the look of the game.
    public static void Button()
    {
        var n = Object.FindAnyObjectByType<Notice>(); var under = GameObject.Find("Menu button").GetComponent<RectTransform>(); UnityEngine.UI.Image Pill(string name, Transform parent, Color c, float grow) { var i = new GameObject(name).AddComponent<UnityEngine.UI.Image>(); i.sprite = n.disc; i.type = UnityEngine.UI.Image.Type.Sliced; i.pixelsPerUnitMultiplier = 47 / 26f; i.color = c; var r = i.rectTransform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(232 + grow, 52 + grow); return i; }
        var edge = Pill("Salvage", under.parent, new Color(1, 1, 1, .38f), 3); edge.rectTransform.anchoredPosition = new Vector2(26.5f, -161); var back = Pill("Back", edge.transform, new Color(.03f, .10f, .15f, 1), 0); back.rectTransform.anchoredPosition = new Vector2(1.5f, -1.5f);
        var t = new GameObject("Text").AddComponent<UnityEngine.UI.Text>(); var q = t.rectTransform; q.SetParent(back.transform, false); q.anchorMin = Vector2.zero; q.anchorMax = Vector2.one; q.offsetMin = q.offsetMax = Vector2.zero; t.font = n.font; t.fontSize = 20; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.text = "Call salvage ship";
    }
    /// Water runs off her while the pictures are taken.
    public static void Drip()
    {
        float end = Time.realtimeSinceStartup + 14, was = 0; void Tick()
        {
            if (!Application.isPlaying || Time.realtimeSinceStartup > end) { EditorApplication.update -= Tick; return; } if (Time.time - was < .02f) return; was = Time.time; var g = Object.FindAnyObjectByType<Game>(); var s = g.ship;
            for (int i = 0; i < 9; i++) { float z = Random.Range(-30f, 118f), side = Random.value < .5f ? -1 : 1, y = Random.Range(3f, 11f); g.effects.Pour(s.World(side * (ShipMap.Half(y, z) + .3f), y, z), s.transform.right * side + Vector3.down * .5f, Vector3.zero); }
        }
        EditorApplication.update += Tick;
    }

    /// The dry dock beside the pier. A fresh ship.
    public static void Dock()
    {
        var g = Object.FindAnyObjectByType<Game>(); var s = g.ship; Freeze(s); foreach (var l in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)) l.enabled = false; var sea = AssetDatabase.LoadAssetAtPath<Shader>(Here + "Sea.shader");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.sharedMaterial && r.sharedMaterial.shader.name == "Sinking Ship/Ocean") r.material.shader = sea;
        Vector3 at = new Vector3(7, -.2f, 0); Pose(s, at, Quaternion.identity, at, Quaternion.identity); Age(1, -18, true);
        const float F = -13.2f, D = 5.2f, X0 = -19, X1 = 33, Z0 = -152, Z1 = 160; Look(Stone, 196, 190, 178); Box(X0 - .1f, X1, F - 2, F, Z0, Z1 + 3);
        for (int i = 0; i < 4; i++) { float y = D - i * 4.4f, w = 1.3f * (i + 1); Box(X0 - .1f, X0 + w - .8f, F, y - .05f, Z0, Z1); Box(X1 - w, X1, F, y, Z0, Z1); Box(X0, X1, F, y, Z0 - 1, Z0 + w * 2); }
        Look(Cobble, 214, 208, 198); Box(X1, 98, F, D, Z0 - 92, Z1 + 5); for (int i = v.Count - 24; i < v.Count; i++) uv[i] *= .3f; Box(X0, X1, F, D, Z0 - 92, Z0); for (int i = v.Count - 24; i < v.Count; i++) uv[i] *= .3f;
        Look(Plain, 92, 40, 34); Box(X0, X1, F, D + .7f, Z1, Z1 + 5); Look(Planks, 120, 96, 70); for (float z = -126; z < 130; z += 4) Box(4, 10, F, F + 1.8f, z, z + 1.7f);
        Look(Planks, 150, 120, 84); for (float z = -100; z < 112; z += 13) for (int k = -1; k <= 1; k += 2) { float h = ShipMap.Half(0, z); Beam(new Vector3(7 + k * h, 0, z), new Vector3(k < 0 ? X0 + 4.5f : X1 - 5.2f, 0, z), .35f, 6); }        // wooden props between her and the walls
        for (int k = -1; k <= 1; k += 2) for (float z = -112; z < -14; z += 3.5f)                                       // scaffolding along the old part
        {
            float a = 7 + k * 16.2f, b = 7 + k * 18.2f; Look(Plain, 168, 170, 172); Beam(new Vector3(a, D - 9, z), new Vector3(a, 19, z), .09f); Beam(new Vector3(b, D - 9, z), new Vector3(b, 19, z), .09f);
            for (float y = -2; y < 19; y += 2.7f) { Look(Planks, 196, 160, 110); Box(Mathf.Min(a, b), Mathf.Max(a, b), y, y + .1f, z, z + 3.5f); Look(Plain, 168, 170, 172); Beam(new Vector3(b, y + 1.1f, z), new Vector3(b, y + 1.1f, z + 3.5f), .06f); if ((int)(z + 200) % 2 == 0) Beam(new Vector3(b, y, z), new Vector3(b, y + 2.7f, z + 3.5f), .06f); }
        }
        float gz = Vessel.Funnels[2].z, top = 84; Look(Plain, 222, 168, 38);                                             // the big gantry crane
        for (int k = -1; k <= 1; k += 2) { Lattice(new Vector3(-23.5f, D + 2, gz + k * 13), new Vector3(-23.5f, top, gz + k * 5), 2.6f, 2.6f, Vector3.right, 16, .3f); Lattice(new Vector3(52, D + 2, gz + k * 13), new Vector3(52, top, gz + k * 5), 3.4f, 3.4f, Vector3.right, 16, .34f); Box(-34, 66, top, top + 6, gz + k * 5 - 1.4f, gz + k * 5 + 1.4f); }
        foreach (float x in new[] { -23.5f, 52f }) { Box(x - 1.6f, x + 1.6f, D + .9f, D + 3, gz - 16, gz + 16); Box(x - 1.6f, x + 1.6f, top - 1, top + 5, gz - 6, gz + 6); Look(Plain, 48, 48, 52); for (int i = 0; i < 8; i++) Beam(new Vector3(x - .8f, D + .7f, gz - 15 + i * 4.3f), new Vector3(x + .8f, D + .7f, gz - 15 + i * 4.3f), .7f, 10); Box(x - .5f, x + .5f, D, D + .12f, Z0, Z1); Look(Plain, 222, 168, 38); }
        Look(Plain, 176, 48, 36); Box(1.5f, 12.5f, top + 6, top + 9.5f, gz - 6.5f, gz + 6.5f); Look(Plain, 34, 34, 36);
        Transform Part(string n) { foreach (var q in s.GetComponentsInChildren<Transform>(true)) if (q.name == n) return q; return null; }
        for (int i = 3; i <= 4; i++) { var wires = Part("Funnel_" + i + "_Wires"); if (wires) wires.gameObject.SetActive(false); } Part("Funnel_4").gameObject.SetActive(false); for (int i = 1; i <= 3; i++) foreach (var r in Part("Funnel_" + i).GetComponentsInChildren<Renderer>(true)) foreach (var m in r.materials) m.SetFloat("_Solid", 1);
        var pipe = Part("Funnel_3"); pipe.position += Vector3.up * 19; Bounds bb = pipe.GetComponentInChildren<Renderer>().bounds; foreach (var r in pipe.GetComponentsInChildren<Renderer>()) bb.Encapsulate(r.bounds); float hy = bb.max.y; Vector3 m0 = new Vector3(bb.center.x, 0, bb.center.z);
        for (int k = -1; k <= 1; k += 2) { for (int j = -1; j <= 1; j += 2) { Beam(new Vector3(m0.x + k * 2.4f, hy + 6, m0.z), new Vector3(m0.x + k * 1.9f, hy - 1.5f, m0.z + j * 2.6f), .14f); Beam(new Vector3(m0.x + k * .8f, top + 6, m0.z + j * .6f), new Vector3(m0.x + k * .8f, hy + 7, m0.z + j * .6f), .12f); } }
        Look(Plain, 206, 60, 34); Box(m0.x - 3, m0.x + 3, hy + 6, hy + 7.4f, m0.z - .7f, m0.z + .7f); Done("Dock", Metal());
    }
}

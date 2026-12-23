using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Our own 3D models, made with sums: sea mine, iceberg, ice blocks, cargo ship. No downloads.
public static class Models
{
    const string Dir = "Assets/Game/";

    /// Collects points and triangles, one list of triangles for each material.
    class Shape
    {
        public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int>[] t;
        public Shape(int parts) { t = new List<int>[parts]; for (int i = 0; i < parts; i++) t[i] = new List<int>(); }
        public void Grid(int part, int a, int b, System.Func<int, int, Vector3> p, System.Func<int, int, Vector2> w = null)
        {
            int o = v.Count; for (int i = 0; i <= a; i++) for (int j = 0; j <= b; j++) { v.Add(p(i, j)); uv.Add(w == null ? new Vector2(i / (float)a, j / (float)b) : w(i, j)); }
            for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { int k = o + i * (b + 1) + j; t[part].AddRange(new[] { k, k + 1, k + b + 1, k + 1, k + b + 2, k + b + 1 }); }
        }
        public void Box(int part, Vector3 mid, Vector3 size, float lean = 0)
        {
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = f < 2 ? Vector3.right : f < 4 ? Vector3.up : Vector3.forward; if (f % 2 == 1) n = -n; Vector3 a = f < 2 ? Vector3.up : f < 4 ? Vector3.forward : Vector3.right, b = Vector3.Cross(n, a);
                Grid(part, 1, 1, (i, j) => { Vector3 q = Vector3.Scale(n + a * (i * 2 - 1) + b * (j * 2 - 1), size) * .5f; q.z += lean * (q.y / size.y); return mid + q; });
            }
        }
        public void Tube(int part, Vector3 a, Vector3 b, float ra, float rb, int n = 12, bool cap = true)
        {
            Vector3 f = (b - a).normalized, r = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.forward : Vector3.up).normalized, u = Vector3.Cross(r, f);
            System.Func<int, Vector3> d = i => r * Mathf.Cos(i * Mathf.PI * 2 / n) + u * Mathf.Sin(i * Mathf.PI * 2 / n);
            Grid(part, n, 1, (i, j) => (j == 0 ? a : b) + d(i) * (j == 0 ? ra : rb)); if (cap) { Grid(part, n, 1, (i, j) => b + d(i) * (j == 0 ? rb : .001f)); Grid(part, n, 1, (i, j) => a + d(-i) * (j == 0 ? ra : .001f)); }
        }
        public Mesh Done(string name)
        {
            var m = new Mesh(); if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetUVs(0, uv); m.subMeshCount = t.Length; for (int i = 0; i < t.Length; i++) m.SetTriangles(t[i], i); m.RecalculateNormals(); m.RecalculateBounds(); return Models.Save(m, name);
        }
    }
    public static Mesh Save(Mesh m, string name) { string p = Dir + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (old) { EditorUtility.CopySerialized(m, old); old.name = name; EditorUtility.SetDirty(old); return old; } AssetDatabase.CreateAsset(m, p); return m; }

    // ---- sea mine. 0 iron, 1 horns
    public static Mesh Mine()
    {
        var s = new Shape(2); const float R = 2.5f;
        s.Grid(0, 40, 24, (i, j) => { float a = i * Mathf.PI * 2 / 40, b = j * Mathf.PI / 24; return new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * R; }, (i, j) => new Vector2(i / 40f * 3, j / 24f * 1.5f));
        s.Grid(0, 40, 3, (i, j) => { float a = i * Mathf.PI * 2 / 40, r = R + (j == 0 || j == 3 ? -.05f : .13f); return new Vector3(Mathf.Cos(a) * r, (j - 1.5f) * .16f, Mathf.Sin(a) * r); });          // seam where the halves join
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + .2f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + .12f); s.Tube(0, d - Vector3.up * .3f, d + Vector3.up * .3f, .09f, .09f, 6); }
        for (int ring = 0; ring < 3; ring++) { int n = ring == 0 ? 4 : ring == 1 ? 6 : 5; float b = ring == 0 ? 62 : ring == 1 ? 24 : -28; for (int i = 0; i < n; i++) { Vector3 d = Quaternion.Euler(0, 360f / n * i + ring * 25, 0) * Quaternion.Euler(-b, 0, 0) * Vector3.forward; s.Tube(0, d * (R - .1f), d * (R + .16f), .5f, .42f); s.Tube(1, d * (R + .1f), d * (R + .85f), .27f, .22f); s.Tube(1, d * (R + .85f), d * (R + 1.02f), .22f, .06f); } }
        s.Tube(0, Vector3.up * (R - .1f), Vector3.up * (R + .18f), .62f, .56f, 16);
        s.Grid(0, 14, 6, (i, j) => { float a = i * Mathf.PI / 14, b = j * Mathf.PI / 3; float r = .55f + .1f * Mathf.Cos(b); return new Vector3(Mathf.Cos(a) * r, R + .15f + Mathf.Sin(a) * r, .1f * Mathf.Sin(b)); });       // lifting ring
        return s.Done("Mine");
    }

    // ---- ice
    static float Noise(Vector3 p) { return (Mathf.PerlinNoise(p.x + 50, p.y + 50) + Mathf.PerlinNoise(p.y + 80, p.z + 20) + Mathf.PerlinNoise(p.z + 10, p.x + 90)) / 1.5f - 1; }

    /// Broken chunks: every piece of space has its own small tilt and step, like snapped ice.
    static float Chunks(Vector3 p, float cell, int seed)
    {
        p /= cell; int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z); float best = 9, second = 9, val = 0;
        for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) for (int k = -1; k < 2; k++)
        {
            int h = (x + i) * 73856093 ^ (y + j) * 19349663 ^ (z + k) * 83492791 ^ seed * 2654435; System.Func<float> r = () => { h = h * 1103515245 + 12345; return ((h >> 16) & 0x7fff) / 32767f; }; r();
            Vector3 c = new Vector3(x + i + r(), y + j + r(), z + k + r()), d = p - c, tilt = new Vector3(r() - .5f, r() - .5f, r() - .5f); float off = r() - .5f, m = d.sqrMagnitude; if (m < best) { second = best; best = m; val = off + Vector3.Dot(d, tilt) * 1.7f; } else if (m < second) second = m;
        }
        return val - .5f * Mathf.Clamp01(1 - (Mathf.Sqrt(second) - Mathf.Sqrt(best)) * 7);                       // and a crack between the pieces
    }

    /// Blocks cut by flat planes, some of them peaks, joined and roughened. The sea hides the lower part.
    public static Mesh Berg(string name, int seed, int na, int nb, Vector3 size, bool block)
    {
        var dice = new System.Random(seed); System.Func<float, float, float> rnd = (a, b) => a + (b - a) * (float)dice.NextDouble(); int lobes = block ? 1 : 5;
        var mid = new Vector3[lobes]; var planes = new List<Vector4>[lobes];
        for (int l = 0; l < lobes; l++)
        {
            planes[l] = new List<Vector4>(); float big = l == 0 ? 1 : rnd(.45f, .8f); mid[l] = l == 0 ? Vector3.zero : new Vector3(rnd(-.35f, .35f), rnd(-.05f, .3f), rnd(-.62f, .62f)); int n = block ? 11 : 17;
            for (int i = 0; i < n; i++) { float a = (i + rnd(-.3f, .3f)) / n * 6.283f * 3, up = block ? rnd(-1, 1) : i < 11 ? rnd(-.12f, .42f) : rnd(.5f, 1.1f); Vector3 d = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).normalized; planes[l].Add(new Vector4(d.x, d.y, d.z, big * (up > .45f && !block ? rnd(.42f, .95f) : rnd(.62f, 1)))); }
        }
        var s = new Shape(1);
        s.Grid(0, na, nb, (i, j) =>
        {
            float a = i % na * Mathf.PI * 2 / na, b = Mathf.Lerp(.0f, Mathf.PI, j / (float)nb); Vector3 d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); float best = .3f;
            for (int l = 0; l < lobes; l++) { float lo = 0, hi = 3; foreach (var p in planes[l]) { Vector3 n = p; float q = Vector3.Dot(n, d), g = p.w - Vector3.Dot(n, Vector3.zero - mid[l]); if (Mathf.Abs(q) < 1e-5f) { if (g < 0) hi = -1; } else if (q > 0) hi = Mathf.Min(hi, g / q); else lo = Mathf.Max(lo, g / q); } if (hi > lo) best = Mathf.Max(best, hi); }
            Vector3 w = d * Mathf.Min(best, 1.5f); float rough = block ? .06f : .035f * Noise(w * 1.7f) + .105f * Chunks(Vector3.Scale(w, new Vector3(1, .62f, 1.3f)), .42f, 3) + .036f * Chunks(w, .17f, 8) + .02f * Chunks(w, .075f, 5); w += d * rough; if (block) w += d * .05f * Noise(w * 3 + Vector3.one * seed); if (!block) { float notch = Mathf.Clamp01(1 - Mathf.Abs(w.y * size.y - 1.2f) / 3); w.x *= 1 - .07f * notch; w.z *= 1 - .07f * notch; } return Vector3.Scale(w, size);          // the waves eat a notch at the water
        });
        var m = s.Done(name); var v = m.vertices; var nn = m.normals; int row = nb + 1; for (int j = 0; j < row; j++) { Vector3 q = (nn[j] + nn[na * row + j]).normalized; nn[j] = nn[na * row + j] = q; } m.normals = nn; EditorUtility.SetDirty(m); return m;
    }
    /// How far the ice sticks out sideways near the water.
    public static float Reach(Mesh m, float side) { float r = 0; foreach (var p in m.vertices) if (p.y > -2 && p.y < 7) r = Mathf.Max(r, p.x * side); return r; }

    // ---- cargo ship, 118 m. Parts: 0 hull, 1 deck, 2 white, 3 dark, 4 funnel, 5 masts
    const float Half = 59, Beam = 8.4f, Foot = -6;
    static float Deck(float z) { float bow = Mathf.Clamp01((z - 20) / 39), st = Mathf.Clamp01((-z - 25) / 34); return 6.4f + bow * bow * 2.8f + st * st * 1.3f + (z > 38 ? 2.5f : 0) + (z < -46 ? 2.3f : 0); }
    static float Wide(float z, float y)
    {
        float low = Mathf.Clamp01((y - Foot) / 7), bow = Mathf.Pow(Mathf.Clamp01((Half - z) / Mathf.Lerp(48, 30, Mathf.Clamp01((y + 2) / 11))), .68f), st = Mathf.Pow(Mathf.Clamp01((z + Half) / Mathf.Lerp(26, 9, Mathf.Clamp01((y + 3) / 9)) + .02f), .55f); return Beam * bow * st * Mathf.Pow(low + .02f, .22f);
    }
    static Vector3 Skin(float z, float y, float s) { float bow = Mathf.Clamp01((z - 25) / (Half - 25)), st = Mathf.Clamp01((-z - 40) / 19); return new Vector3(Mathf.Max(Wide(z, y), .06f) * s, y, z + bow * bow * (y * .42f) - st * (y + 2) * .25f); }

    public static Mesh Cargo()
    {
        var s = new Shape(6); const int NZ = 96, NY = 14;
        for (int side = -1; side <= 1; side += 2)
        {
            int k = side; s.Grid(0, NZ, NY, (i, j) => { float f = i / (float)NZ, z = Mathf.Lerp(-Half, Half, k > 0 ? f : 1 - f), y = Mathf.Lerp(Foot, Deck(z) + .9f, j / (float)NY); return Skin(z, y, k); }, (i, j) => { float f = i / (float)NZ, z = Mathf.Lerp(0, 1, k > 0 ? f : 1 - f); return new Vector2(z, Mathf.Lerp(0, (Deck(Mathf.Lerp(-Half, Half, z)) + .9f - Foot) / 20, j / (float)NY)); });
            s.Grid(3, NZ, 1, (i, j) => { float f = i / (float)NZ, z = Mathf.Lerp(-Half, Half, k > 0 ? 1 - f : f), y = Deck(z) + .9f; Vector3 p = Skin(z, y, k); p.x -= k * (j == 0 ? -.03f : .3f); p.y += .02f; return p; });
        }
        s.Grid(0, 8, NY, (i, j) => { float y = Mathf.Lerp(Foot, Deck(-Half) + .9f, j / (float)NY); Vector3 p = Skin(-Half, y, 1); p.x *= 1 - i / 4f; return p; }, (i, j) => new Vector2(.01f, j / (float)NY * .8f));
        s.Grid(1, NZ, 6, (i, j) => { float z = Mathf.Lerp(-Half, Half, i / (float)NZ), y = Deck(z); Vector3 p = Skin(z, y, 1); return new Vector3(Mathf.Lerp(-1, 1, j / 6f) * Mathf.Max(0, p.x - .1f), y + .12f * (1 - Mathf.Pow(j / 3f - 1, 2)), p.z); });
        for (int i = 0; i < 2; i++) { float z = i == 0 ? 38 : -46, a = Deck(z - (i == 0 ? .1f : -.1f)), b = Deck(z + (i == 0 ? .1f : -.1f)); s.Box(2, new Vector3(0, (a + b) / 2, z + (i == 0 ? .3f : -.3f)), new Vector3(Wide(z, a) * 1.92f, b - a, .5f)); for (int d = -1; d <= 1; d += 2) s.Box(3, new Vector3(d * 3.2f, a + 1, z), new Vector3(1, 1.9f, .5f)); }
        float y0 = 6.4f;                                                                                          // the house in the middle, with bridge, windows and funnel
        s.Box(2, new Vector3(0, y0 + 1.4f, -6), new Vector3(14.2f, 2.8f, 25)); s.Box(2, new Vector3(0, y0 + 4.1f, -5), new Vector3(12.4f, 2.6f, 21)); s.Box(2, new Vector3(0, y0 + 6.7f, 1.5f), new Vector3(11.4f, 2.6f, 7.4f)); s.Box(2, new Vector3(0, y0 + 9.2f, 1.9f), new Vector3(10, 2.5f, 5.2f));
        s.Box(1, new Vector3(0, y0 + 8.05f, 1.9f), new Vector3(17.4f, .18f, 5.6f)); s.Box(2, new Vector3(0, y0 + 8.6f, 4.75f), new Vector3(17.4f, 1, .14f)); s.Box(1, new Vector3(0, y0 + 10.55f, 1.9f), new Vector3(10.8f, .2f, 6)); s.Box(1, new Vector3(0, y0 + 5.45f, -5), new Vector3(13.6f, .16f, 22)); s.Box(1, new Vector3(0, y0 + 2.85f, -6), new Vector3(15, .16f, 25.8f));
        for (int i = 0; i < 9; i++) s.Box(3, new Vector3(-4 + i, y0 + 9.6f, 4.53f), new Vector3(.74f, 1, .06f));
        for (int lv = 0; lv < 3; lv++) for (int i = 0; i < 12; i++) { float z = (lv == 2 ? -1.2f : -16) + i * (lv == 2 ? .62f : 1.95f), x = lv == 0 ? 7.11f : lv == 1 ? 6.21f : 5.71f; if (lv == 1 && z < -14.8f) continue; for (int d = -1; d <= 1; d += 2) s.Box(3, new Vector3(d * x, y0 + 1.7f + lv * 2.65f, z), new Vector3(.06f, .72f, lv == 2 ? .36f : .62f)); }
        s.Tube(4, new Vector3(0, y0 + 5, -7), new Vector3(0, y0 + 14.6f, -8.7f), 2.05f, 1.95f, 28, false); s.Tube(3, new Vector3(0, y0 + 13.1f, -8.43f), new Vector3(0, y0 + 14.75f, -8.72f), 2.1f, 2.08f, 28); s.Tube(2, new Vector3(0, y0 + 10.2f, -7.92f), new Vector3(0, y0 + 11.6f, -8.17f), 2.1f, 2.09f, 28, false);
        for (int d = -1; d <= 1; d += 2) { for (int i = 0; i < 2; i++) { float z = -12 + i * 8.5f; s.Grid(2, 12, 8, (a, b) => { float u = a / 6f - 1, w = b * Mathf.PI / 8, r = Mathf.Sqrt(Mathf.Max(0, 1 - u * u * u * u)); return new Vector3(d * 6.9f + Mathf.Cos(w) * r * 1.1f, y0 + 4.9f - Mathf.Sin(w) * r * 1.1f, z + u * 3.4f * d); }); s.Box(1, new Vector3(d * 6.9f, y0 + 4.92f, z), new Vector3(1.7f, .1f, 5.8f)); } s.Tube(5, new Vector3(d * 3.4f, y0 + 5.4f, -13.5f), new Vector3(d * 3.4f, y0 + 7.6f, -13.5f), .5f, .5f); s.Tube(3, new Vector3(d * 3.4f, y0 + 7.4f, -13.7f), new Vector3(d * 3.4f, y0 + 7.8f, -12.6f), .55f, .9f); }
        foreach (float z in new[] { 26f, 13f, -24f, -36f }) { float y = Deck(z); s.Box(2, new Vector3(0, y + .7f, z), new Vector3(7.4f, 1.5f, 8)); s.Box(3, new Vector3(0, y + 1.5f, z), new Vector3(7.8f, .3f, 8.4f)); }
        foreach (float z in new[] { 19.6f, -30f })                                                                 // masts with cargo booms
        {
            float y = Deck(z); s.Tube(5, new Vector3(0, y, z), new Vector3(0, y + 21, z - 1), .48f, .22f); s.Box(5, new Vector3(0, y + 13.5f, z - .6f), new Vector3(4.4f, .3f, .5f));
            for (int d = -1; d <= 1; d += 2) for (int e = -1; e <= 1; e += 2) { s.Tube(5, new Vector3(d * 1.5f, y + 1.2f, z), new Vector3(d * 3, y + 11.5f, z + e * 9), .2f, .13f, 8); s.Tube(3, new Vector3(d * .4f, y + 19, z - .9f), new Vector3(d * 3, y + 11.4f, z + e * 9), .05f, .05f, 4, false); }
            for (int d = -1; d <= 1; d += 2) s.Tube(3, new Vector3(0, y + 20.4f, z - 1), new Vector3(d * 7.6f, y + .6f, z - 4), .055f, .055f, 4, false);
        }
        s.Tube(5, new Vector3(0, Deck(50), 50), new Vector3(0, Deck(50) + 6, 50), .16f, .1f, 8); for (int d = -1; d <= 1; d += 2) { s.Tube(3, new Vector3(d * 1.9f, Deck(49) + .1f, 47), new Vector3(d * 1.9f, Deck(49) + 1.2f, 47), .7f, .8f); s.Box(3, Skin(51, 4.6f, d) + new Vector3(d * .1f, 0, 0), new Vector3(.4f, 2, 1.3f)); }
        for (int i = 0; i < 34; i++) for (int d = -1; d <= 1; d += 2) { float z = 40 + i * .56f; if (z > 57) break; Vector3 p = Skin(z, Deck(z) + .9f, d); if (i % 4 == 0) s.Tube(2, p, p + Vector3.up * 1.1f, .05f, .05f, 4, false); }
        return s.Done("Cargo");
    }

    // ---- textures
    static float Tile(float x, float y, int cells, int seed)
    {
        System.Func<int, int, float> h = (a, b) => { int n = ((a % cells + cells) % cells) * 374761393 + ((b % cells + cells) % cells) * 668265263 + seed * 69069; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; };
        x *= cells; y *= cells; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mathf.Lerp(Mathf.Lerp(h(i, j), h(i + 1, j), u), Mathf.Lerp(h(i, j + 1), h(i + 1, j + 1), u), v);
    }
    public static float Fbm(float x, float y, int cells, int seed) { float n = 0, a = .5f; for (int o = 0; o < 5; o++) { n += a * Tile(x, y, cells << o, seed + o); a *= .5f; } return Mathf.Clamp01((n - .485f) * 1.75f + .5f); }

    static Texture2D Picture(string name, int w, int h, bool colour, TextureWrapMode wrap, System.Func<float, float, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f((x + .5f) / w, (y + .5f) / h); t.SetPixels(px);
        string p = Dir + name + ".png"; File.WriteAllBytes(p, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(p); var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.sRGBTexture = colour; ti.wrapMode = wrap; ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.alphaSource = name == "Bolt" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    /// Cloud and ice noise that repeats without a seam.
    public static Texture2D NoisePicture() { return Picture("Noise", 512, 512, false, TextureWrapMode.Repeat, (x, y) => { float n = Fbm(x, y, 5, 3); return new Color(n, n, n); }); }
    /// Bright in the middle, soft to both edges.
    public static Texture2D BoltPicture() { return Picture("Bolt", 8, 64, true, TextureWrapMode.Clamp, (x, y) => { float d = Mathf.Abs(y * 2 - 1); return new Color(1, 1, 1, Mathf.Pow(1 - d, 2.2f)); }); }
    public static Texture2D IronPicture() { return Picture("Iron", 256, 256, true, TextureWrapMode.Repeat, (x, y) => { float a = Fbm(x, y, 5, 11), b = Fbm(x, y, 14, 23); Color c = Color.Lerp(new Color(.17f, .175f, .18f), new Color(.40f, .20f, .10f), Mathf.Clamp01((a - .52f) * 4)); return c * (.75f + .5f * b); }); }
    /// Hull paint: red below, a white line, dark green sides with plates, portholes and rust running down.
    public static Texture2D HullPicture()
    {
        return Picture("Cargo", 1024, 256, true, TextureWrapMode.Clamp, (x, y) =>
        {
            float m = y * 20 - 6, n = Fbm(x * 4, y, 6, 5); Color c = m < .5f ? new Color(.42f, .10f, .07f) : m < .95f ? new Color(.80f, .79f, .74f) : new Color(.055f, .15f, .13f); c *= .82f + .32f * n;
            float px = x * 118, seam = Mathf.Min(Mathf.Abs(px % 6 - 3) < .06f ? 0 : 1, Mathf.Abs((m + 6) % 2.2f - 1.1f) < .05f ? 0 : 1); if (seam < 1) c *= .72f;
            float run = Mathf.Pow(Tile(x * 1, .3f, 190, 9), 5) * Mathf.Clamp01((m + 1) / 2) * (.45f + .55f * n), low = Mathf.Clamp01(1 - Mathf.Abs(m - .3f) / 1.6f) * Mathf.Clamp01((n - .45f) * 3); c = Color.Lerp(c, new Color(.30f, .14f, .07f), Mathf.Clamp01(run * 1.1f + low * .7f));
            if (Mathf.Abs(m - 4.2f) < .26f && Mathf.Abs(px % 2.6f - 1.3f) < .26f && px > 12 && px < 90) c = new Color(.02f, .025f, .03f); c.a = 1; return c;
        });
    }
}

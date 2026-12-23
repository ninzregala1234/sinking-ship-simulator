using UnityEngine;

/// The true shape of the ship you play with: how wide she is at each height, and how high the deck is at each place.
/// The Titanic was measured once in the editor. Ships from our own builder are measured when they are made.
public static class ShipMap
{
    public static float Step = .5f, Z0 = -136, Y0 = -12, X0 = -15; public static int NZ = 545, NY = 90, NX = 61; public const float StepY = .5f;
    static float[] wide, high;
    public static void Titanic() { Step = .5f; Z0 = -136; Y0 = -12; X0 = -15; NZ = 545; NY = 90; NX = 61; }
    public static void Load(TextAsset a)                  // 2 bytes a number, in centimetres; first the widths, then the decks (plus 20 m)
    {
        Titanic(); var d = a.bytes; System.Func<int, float> read = i => (d[i * 2] | d[i * 2 + 1] << 8) * .01f; wide = new float[NY * NZ]; high = new float[NX * NZ];
        for (int i = 0; i < wide.Length; i++) wide[i] = read(i); for (int i = 0; i < high.Length; i++) high[i] = read(wide.Length + i) - 20;
    }
    static float Wide(int y, int z) { return wide[Mathf.Clamp(y, 0, NY - 1) * NZ + Mathf.Clamp(z, 0, NZ - 1)]; }
    static float High(int x, int z) { return high[Mathf.Clamp(x, 0, NX - 1) * NZ + Mathf.Clamp(z, 0, NZ - 1)]; }

    /// Looks at her from the side and from above, triangle by triangle.
    public static void Measure(ShipMaker m)
    {
        float H = m.p.Half, W = m.p.beam * .5f; Step = Mathf.Clamp(Mathf.Sqrt(m.p.length * m.p.beam / 7532) * .375f, .5f, 1); Z0 = -(H + 2); X0 = -Mathf.Ceil((W + 1) / Step) * Step; Y0 = -(m.p.draft + .8f); NZ = Mathf.CeilToInt((H + 2) * 2 / Step) + 1; NX = Mathf.RoundToInt(-X0 * 2 / Step) + 1; NY = Mathf.CeilToInt((m.top + 8 - Y0) / StepY);
        var raw = new float[NY * NZ]; wide = new float[NY * NZ]; high = new float[NX * NZ]; for (int i = 0; i < high.Length; i++) high[i] = -20; var v = m.hull.vertices; var t = m.hull.triangles;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; float az = (a.z - Z0) / Step, bz = (b.z - Z0) / Step, cz = (c.z - Z0) / Step;
            Fill(raw, NY, new Vector2(az, (a.y - Y0) / StepY), new Vector2(bz, (b.y - Y0) / StepY), new Vector2(cz, (c.y - Y0) / StepY), Mathf.Abs(a.x), Mathf.Abs(b.x), Mathf.Abs(c.x));
            Fill(high, NX, new Vector2(az, (a.x - X0) / Step), new Vector2(bz, (b.x - X0) / Step), new Vector2(cz, (c.x - X0) / Step), a.y, b.y, c.y);
        }
        var five = new float[5]; for (int y = 0; y < NY; y++) for (int z = 0; z < NZ; z++) { for (int k = 0; k < 5; k++) five[k] = raw[y * NZ + Mathf.Clamp(z + k - 2, 0, NZ - 1)]; System.Array.Sort(five); float w = five[2]; if (w <= 0 && y > 0 && Y0 + y * StepY < 9) w = wide[(y - 1) * NZ + z]; wide[y * NZ + z] = w; }
    }
    static void Fill(float[] to, int rows, Vector2 a, Vector2 b, Vector2 c, float va, float vb, float vc)
    {
        float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y); if (Mathf.Abs(area) < 1e-5f) return; float k = 1 / area;
        int x0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - .01f)), x1 = Mathf.Min(NZ - 1, Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + .01f)), y0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - .01f)), y1 = Mathf.Min(rows - 1, Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + .01f));
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            float wb = ((x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y)) * k, wc = ((b.x - a.x) * (y - a.y) - (x - a.x) * (b.y - a.y)) * k, wa = 1 - wb - wc; if (wa < -.01f || wb < -.01f || wc < -.01f) continue;
            float q = va * wa + vb * wb + vc * wc; int i = y * NZ + x; if (q > to[i]) to[i] = q;
        }
    }

    /// Half the width of the ship at a height and place along her. Smooth, so small fittings do not count.
    public static float Half(float y, float z)
    {
        float fz = (z - Z0) / Step, fy = (y - Y0) / StepY; int iz = Mathf.FloorToInt(fz), iy = Mathf.FloorToInt(fy); fz -= iz; fy -= iy;
        return Mathf.Lerp(Mathf.Lerp(Wide(iy, iz), Wide(iy, iz + 1), fz), Mathf.Lerp(Wide(iy + 1, iz), Wide(iy + 1, iz + 1), fz), fy);
    }
    /// The highest thing here, small fittings and masts too.
    public static float Top(float x, float z) { return High(Mathf.RoundToInt((x - X0) / Step), Mathf.RoundToInt((z - Z0) / Step)); }

    /// A mast or funnel stands here. Wires are high too, but thin.
    public static bool Tall(float x, float z) { float up = Vessel.DeckHigh + 6; return Top(x, z) > up && (Top(x - Step, z) > up || Top(x + Step, z) > up) && (Top(x, z - Step) > up || Top(x, z + Step) > up); }

    /// The deck here: the middle height of the places around, so a rail or a wire does not count.
    static readonly float[] near = new float[25];
    public static float Deck(float x, float z)
    {
        for (int i = 0; i < 25; i++) near[i] = Top(x + (i % 5 - 2) * .9f, z + (i / 5 - 2) * .9f);
        System.Array.Sort(near); return near[12];
    }
}

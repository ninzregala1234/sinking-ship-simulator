using System.Collections.Generic;
using UnityEngine;

/// The plan of the inside of the ship, true size: decks, passages, cabins, saloons, stairs, boiler rooms and holds.
/// It knows what is solid, so somebody can walk in it, and RoomMaker turns the same plan into something to look at.
/// Ship space. Along the ship it goes in bays of 3.4 m, counted from the place where she breaks: bay 0 is just in front of it, bay -1 just behind.
public static class Interior
{
    public const float Bay = 3.4f, Storey = 2.7f, Tall = 2.48f, Way = .75f, DoorWide = .9f, DoorHigh = 2.02f, Walker = .25f; public const int Off = 160;      // Way: half the width of a passage
    public enum Zone { None, Cabins, Saloon, Stairs, Lobby, Boilers, Engine, Hold }
    public struct Block { public float x0, x1, z0, z1; }
    public class Flight { public Level low, high; public float x0, x1, z0, z1; public bool outside; public float Y(float z) { return Mathf.Lerp(low.y, top, (z - z0) / (z1 - z0)); } public float top; }      // goes up towards the bow
    public class Level { public float[] ways = { 0 }; public int k; public float y, tall; public bool hall; public bool[] ok = new bool[Off * 2]; public float[] w = new float[Off * 2]; public Dictionary<int, List<Block>> solid = new Dictionary<int, List<Block>>(); public List<Flight> up = new List<Flight>(), down = new List<Flight>(); public bool Has(int i) { return i > -Off && i < Off - 1 && ok[i + Off]; } public float Wide(int i) { return w[i + Off]; } }
    public class Exit { public Level from; public Vector3 inside, outside; }              // a door to the open deck
    public static readonly List<Level> levels = new List<Level>(); public static readonly List<Exit> exits = new List<Exit>(); public static float Low; static object made; static float madeCut; static float Main { get { return Ships.Now.titanic ? 9.7f : Vessel.Side; } }      
    public static ShipPlan.Kind Kind { get { return Ships.Now.titanic ? ShipPlan.Kind.Liner : Ships.Now.kind; } }

    public static float Z(int i) { return Vessel.Cut + i * Bay; } public static int BayAt(float z) { return Mathf.FloorToInt((z - Vessel.Cut) / Bay); }
    /// Half the width inside the walls. On the Titanic's upper decks the promenade stays free.
    public static float Wide(float y, float z)
    {
        float w = ShipMap.Half(y, z); if (y > Vessel.Side + .6f) for (int i = 0; i < 9; i++) w = Mathf.Max(w, ShipMap.Half(y + (i % 3 - 1) * 1.1f, z + (i / 3 - 1) * 2));        // big windows are not the end of the wall
        return Mathf.Max(0, w - .32f - (Ships.Now.titanic && y > Vessel.Side + 2.6f ? 4.3f : 0));
    }

    /// How wide the rooms are, for the shader that keeps the model of the ship out of them. One row a deck, one dot a bay.
    static Texture2D wide; public static void Show() { if (!wide) wide = new Texture2D(Off * 2, 32, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave }; var d = new float[Off * 2 * 32]; foreach (var l in levels) if (!l.hall && l.k + 16 >= 0 && l.k + 16 < 32) for (int i = 0; i < Off * 2; i++) if (l.ok[i]) d[(l.k + 16) * Off * 2 + i] = l.w[i] + .04f; foreach (var l in levels) foreach (var f in l.up) if (f.outside) for (int u = 1; u < 3; u++) for (int b = 0; b < 2; b++) { int at = (l.k + u + 16) * Off * 2 + BayAt(f.z0) + b + Off; if (l.k + u + 16 < 32) d[at] = Mathf.Max(d[at], 2.35f); }        /* the stairs up to the open deck */ wide.SetPixelData(d, 0); wide.Apply(false); Shader.SetGlobalTexture("_RoomWide", wide); Shader.SetGlobalVector("_RoomPlan", new Vector4(Vessel.Cut, Main, Bay, Storey)); }

    /// Makes the plan for the ship you play with. Quick; does nothing when it is there already.
    public static void Plan()
    {
        if (made == (object)Ships.Now && madeCut == Vessel.Cut) return; made = Ships.Now; madeCut = Vessel.Cut; levels.Clear(); exits.Clear(); Low = 1.25f - Vessel.Keel; bool cargo = Kind == ShipPlan.Kind.Cargo || Kind == ShipPlan.Kind.Tanker;
        int low = 0; Shader.SetGlobalFloat("_RoomBase", Main); if (!cargo) while (Main + (low - 1) * Storey >= Low + Mathf.Min(6.5f, (Vessel.Side - Low) * .42f)) low--;
        for (int k = low; k < 12; k++) { var l = new Level { k = k, y = Main + k * Storey, tall = Tall }; if (!Measure(l)) { if (k >= 0) break; continue; } levels.Add(l); } if (levels.Count == 0) return;
        var hall = new Level { k = low - 1, y = Low, tall = levels[0].y - Low - .24f, hall = true }; for (int i = -Off + 1; i < Off - 1; i++) { float w = Mathf.Min(Wide(Low + .5f, Z(i)), Wide(Low + .5f, Z(i + 1))); hall.w[i + Off] = w; hall.ok[i + Off] = w > 2.9f && ShipMap.Deck(0, Z(i) + Bay * .5f) > levels[0].y - .5f; } levels.Insert(0, hall);
        for (int n = 0; n + 1 < levels.Count; n++) Join(levels[n], levels[n + 1]);
        foreach (var l in levels) if (!l.hall) Doors(l); foreach (var l in levels) if (!l.hall) Trim(l); foreach (var l in levels) for (int i = -Off + 1; i < Off - 1; i++) if (l.ok[i + Off]) { var s = l.solid[i] = new List<Block>(); RoomMaker.Fill(null, l, i, s); }
    }
    /// On cargo ships only the deckhouses have rooms, not the stacks of containers.
    static bool House(float z) { if (Kind != ShipPlan.Kind.Cargo && Kind != ShipPlan.Kind.Tanker) return true; if (Mathf.Abs(z - Vessel.Bridge.z) < 14) return true; foreach (var f in Vessel.Funnels) if (Mathf.Abs(z - f.z) < 14) return true; return false; }
    static bool Measure(Level l)
    {
        var all = new List<float>(); for (int i = -Off + 1; i < Off - 1; i++)
        {
            float a = Z(i), m = a + Bay * .5f, b = a + Bay; if (a < -Vessel.Half || b > Vessel.Half) continue; float w = Mathf.Min(Mathf.Min(Wide(l.y + .3f, a), Wide(l.y + .3f, b)), Mathf.Min(Wide(l.y + 2.2f, a), Wide(l.y + 2.2f, b))); if (w < 1 || !House(m)) continue;
            if (l.k >= 0) for (float x = 0; x <= w; x += 1) if (ShipMap.Deck(x, m) < l.y + 2.3f) { w = x - .6f; break; } if (w < 1) continue; l.w[i + Off] = w; all.Add(w);
        }
        if (all.Count < 2) return false; all.Sort(); float out_ = all[(int)(all.Count * .6f)] - 5.6f; var c = new List<float>(); if (out_ < 2.4f) c.Add(0); else { float x = out_; for (; x > 7.5f; x -= 11.1f) { c.Add(x); c.Add(-x); } if (x > 2.4f) { c.Add(x); c.Add(-x); } else c.Add(0); } c.Sort(); l.ways = c.ToArray(); float need = l.ways[l.ways.Length - 1] + Way + .15f;      // passages: about as many as she is wide
        bool any = false; for (int i = -Off + 1; i < Off - 1; i++) l.ok[i + Off] = l.w[i + Off] >= need; for (int i = -Off + 1; i < Off - 1; i++) if (l.ok[i + Off] && !l.ok[i + Off - 1] && !l.ok[i + Off + 1]) l.ok[i + Off] = false; foreach (var b in l.ok) any |= b; return any;
    }
    /// Parts nobody can get to, no stair and no door, get no rooms.
    static void Trim(Level l)
    {
        int from = 0; for (int i = -Off + 2; i < Off - 2; i++) { if (l.Has(i) && !l.Has(i - 1)) from = i; if (!l.Has(i) || l.Has(i + 1)) continue; bool way = false; foreach (var f in l.down) way |= BayAt(f.z0) >= from && BayAt(f.z0) <= i; foreach (var f in l.up) way |= BayAt(f.z0) >= from && BayAt(f.z0) <= i; foreach (var e in exits) way |= e.from == l && BayAt(e.inside.z) >= from && BayAt(e.inside.z) <= i; if (!way) for (int q = from; q <= i; q++) l.ok[q + Off] = false; }
    }
    static int Mod(int a, int n) { return (a % n + n) % n; }
    static bool Four(Level l, int i) { return l.Has(i) && l.Has(i + 1) && l.Wide(i) > 2.75f && l.Wide(i + 1) > 2.75f; }
    static void Join(Level low, Level high)
    {
        for (int i = -Off + 2; i < Off - 3; i++) if (Mod(i, 18) == 7 && Four(low, i) && Four(high, i)) Stair(low, high, i);
        int from = int.MinValue; for (int i = -Off + 2; i < Off - 2; i++)                    // every separate part of a deck needs a stair
        {
            if (high.Has(i) && !high.Has(i - 1)) from = i; if (!high.Has(i) || high.Has(i + 1)) continue; bool has = false; foreach (var f in high.down) { int b = BayAt(f.z0); has |= b >= from && b <= i; } if (has) continue;
            int mid = (from + i) / 2; for (int d = 0; d <= i - from; d++) { int q = mid + (d % 2 == 0 ? d / 2 : -(d + 1) / 2); if (q >= from && q + 1 <= i && Four(low, q) && Four(high, q)) { Stair(low, high, q); has = high.down.Count > 0 && BayAt(high.down[high.down.Count - 1].z0) >= from; break; } }
            if (!has && high.k > 0) for (int q = from; q <= i; q++) high.ok[q + Off] = false;                        // no way up there: no rooms there
        }
    }
    static void Stair(Level low, Level high, int i)
    {
        foreach (var f in low.down) if (Mathf.Abs(BayAt(f.z0) - i) == 1) i = BayAt(f.z0); if (!Four(low, i) || !Four(high, i)) return; float s = Mod(low.k, 2) == 0 ? 1 : -1; var t = new Flight { low = low, high = high, z0 = Z(i) + 1.05f, z1 = Z(i) + 5.75f, x0 = s > 0 ? .95f : -2.25f, x1 = s > 0 ? 2.25f : -.95f, top = high.y }; low.up.Add(t); high.down.Add(t);
    }
    static float Clear(float[] ways, float x) { float best = ways[0]; foreach (var c in ways) if (Mathf.Abs(c - x) < Mathf.Abs(best - x)) best = c; return best; }
    static void Doors(Level l)
    {
        for (int i = -Off + 1; i < Off - 1; i++) if (l.Has(i)) for (int d = -1; d <= 1; d += 2)
        {
            if (l.Has(i + d)) continue; float x = Clear(l.ways, .01f), z = d > 0 ? Z(i + 1) : Z(i); for (float go = 1.2f; go < 4.3f; go += 1) if (Mathf.Abs(ShipMap.Deck(x, z + d * go) - l.y) < .9f) { exits.Add(new Exit { from = l, inside = new Vector3(x, l.y, z - d * .5f), outside = new Vector3(x, ShipMap.Deck(x, z + d * go), z + d * go) }); break; }
        }
        for (int i = -Off + 2; i < Off - 3; i++)                                              // the top of a stairway: one flight more, up to the open deck
        {
            Flight under = null; foreach (var f in l.down) if (BayAt(f.z0) == i) under = f; if (under == null) continue; bool more = false; foreach (var f in l.up) more |= BayAt(f.z0) == i; var above = levels.Find(o => o.k == l.k + 1); if (more || above != null && (above.Has(i) || above.Has(i + 1))) continue; float s = Mod(l.k, 2) == 0 ? 1 : -1, zt = Z(i) + 6.3f, side = float.NaN, deck = 0;
            for (float x = 1.6f; x < Vessel.Beam; x += .5f) { float h = ShipMap.Deck(s * x, zt); if (h > l.y + 2.3f && h < l.y + 4.2f) { side = x; deck = h; break; } } if (float.IsNaN(side)) continue;
            var t = new Flight { low = l, z0 = Z(i) + 1.05f, z1 = Z(i) + 5.75f, x0 = s > 0 ? .95f : -2.25f, x1 = s > 0 ? 2.25f : -.95f, top = deck, outside = true }; l.up.Add(t); exits.Add(new Exit { from = l, inside = new Vector3((t.x0 + t.x1) * .5f, deck, t.z1), outside = new Vector3(s * Mathf.Max(side, 1.6f), deck, zt) });
        }
    }

    public static Zone At(Level l, int i)
    {
        if (!l.Has(i)) return Zone.None; foreach (var f in l.up) { int b = BayAt(f.z0); if (i == b || i == b + 1) return Zone.Stairs; } foreach (var f in l.down) { int b = BayAt(f.z0); if (i == b || i == b + 1) return Zone.Stairs; }
        if (l.hall)
        {
            if (Kind == ShipPlan.Kind.Tanker || Vessel.Funnels.Length == 0) return Zone.Hold; float z = Z(i) + Bay * .5f, a = Vessel.Funnels[0].z + 16, b = Vessel.Funnels[Vessel.Funnels.Length - 1].z - 8; if (Vessel.Funnels.Length == 1) b -= 4; return z < a && z > b ? Zone.Boilers : z <= b && z > b - 34 ? Zone.Engine : Zone.Hold;
        }
        if (!l.Has(i - 1) || !l.Has(i + 1)) return Zone.Lobby; if (Kind == ShipPlan.Kind.Liner && Vessel.Half > 80 && (l.k == 1 && i >= -5 && i <= 4 || l.k == -1 && i >= 10 && i <= 16 || l.k == 2 && i >= 10 && i <= 16 || l.k == 1 && i >= -16 && i <= -12)) return Zone.Saloon; return Zone.Cabins;
    }

    /// Somebody standing or walking inside. On a flight of stairs, flight is set.
    public struct Spot { public Level level; public Flight flight; public Vector3 p; }

    public static bool Free(Level l, float x, float z, float r = Walker)
    {
        int i = BayAt(z); if (!l.Has(i) || Mathf.Abs(x) > l.Wide(i) - r) return false; if (!l.Has(BayAt(z - r)) || !l.Has(BayAt(z + r))) return false;
        for (int d = -1; d <= 1; d++) { List<Block> s; if (!l.solid.TryGetValue(i + d, out s)) continue; foreach (var b in s) if (x > b.x0 - r && x < b.x1 + r && z > b.z0 - r && z < b.z1 + r) return false; } return true;
    }
    static Flight On(Level l, float x, float z) { foreach (var f in l.up) if (x > f.x0 && x < f.x1 && z > f.z0 && z < f.z1) return f; foreach (var f in l.down) if (x > f.x0 && x < f.x1 && z > f.z0 && z < f.z1) return f; return null; }
    /// One step. Walls and furniture stop you, stairs take you up and down. Gives back whether you moved.
    public static bool Step(ref Spot s, Vector2 by) { bool a = by.x != 0 && One(ref s, by.x, 0), b = by.y != 0 && One(ref s, 0, by.y); return a || b; }
    static bool One(ref Spot s, float dx, float dz)
    {
        float x = s.p.x + dx, z = s.p.z + dz;
        if (s.flight != null)
        {
            var f = s.flight; if (x < f.x0 + Walker || x > f.x1 - Walker) return false; if (z > f.z0 && z < f.z1) { s.p = new Vector3(x, f.Y(z), z); return true; }
            var to = z <= f.z0 ? f.low : f.high; if (to == null || !Free(to, x, z)) return false; s = new Spot { level = to, p = new Vector3(x, to.y, z) }; return true;
        }
        if (!Free(s.level, x, z)) return false; var g = On(s.level, x, z); s.p = new Vector3(x, g != null ? g.Y(z) : s.level.y, z); s.flight = g; return true;
    }
}

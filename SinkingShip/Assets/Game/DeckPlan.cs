using System.Collections.Generic;
using UnityEngine;

/// Where people can walk: every open deck in squares of half a metre, and the way to the nearest lifeboat from each square.
public class DeckPlan
{
    public const int None = 65535; static int NX { get { return ShipMap.NX; } } static int NZ { get { return ShipMap.NZ; } }
    public readonly float[] high = new float[NX * NZ]; readonly bool[] open = new bool[NX * NZ], shut = new bool[NX * NZ]; public readonly int[] area = new int[NX * NZ]; public readonly int[] way = new int[NX * NZ];
    public readonly List<int> cells = new List<int>(), doors = new List<int>(); readonly Queue<int> todo = new Queue<int>();
    readonly int[] Next = { 1, -1, NX, -NX, NX + 1, NX - 1, -NX + 1, -NX - 1 };

    public readonly bool[] door = new bool[NX * NZ], tall = new bool[NX * NZ];
    /// The closest door on the same deck, or -1.
    public int NearDoor(int c) { int best = -1; float near = 1e9f; Vector2 p = Place(c); foreach (int d in doors) { if (area[d] != area[c] || !Free(d)) continue; float q = (Place(d) - p).sqrMagnitude; if (q < near) { near = q; best = d; } } return best; }
    public static Vector2 Place(int c) { return new Vector2(ShipMap.X0 + c % NX * ShipMap.Step, ShipMap.Z0 + c / NX * ShipMap.Step); }
    public static int At(float x, float z) { return Mathf.Clamp(Mathf.RoundToInt((z - ShipMap.Z0) / ShipMap.Step), 0, NZ - 1) * NX + Mathf.Clamp(Mathf.RoundToInt((x - ShipMap.X0) / ShipMap.Step), 0, NX - 1); }
    public bool Free(int c) { return c >= 0 && c < open.Length && open[c] && !shut[c]; }

    public DeckPlan(IList<Vector3> boats)
    {
        for (int c = 0; c < high.Length; c++)
        {
            Vector2 p = Place(c); float top = ShipMap.Top(p.x, p.y); if (top < Vessel.DeckLow || top > Vessel.DeckHigh) { high[c] = -20; continue; } float d = high[c] = ShipMap.Deck(p.x, p.y); tall[c] = top > d + .5f;
            open[c] = d > Vessel.DeckLow && Mathf.Abs(top - d) < .22f && c % NX > 0 && c % NX < NX - 1 && Mathf.Abs(p.x) < ShipMap.Half(d - .6f, p.y) - .55f;
            foreach (var f in Vessel.Funnels) if (Mathf.Abs(p.x) < Vessel.PipeR + .2f && Mathf.Abs(p.y - f.z) < Vessel.PipeR * 1.37f) open[c] = false;
            foreach (var b in boats) if (Mathf.Abs(p.x - b.x) < 1.75f && Mathf.Abs(p.y - b.z) < 5) open[c] = false;
        }
        int n = 0; var one = new List<int>();
        for (int s = 0; s < high.Length; s++)
        {
            if (!open[s] || area[s] != 0) continue; n++; one.Clear(); area[s] = n; todo.Enqueue(s);
            while (todo.Count > 0) { int c = todo.Dequeue(); one.Add(c); for (int i = 0; i < 4; i++) { int o = c + Next[i]; if (o < 0 || o >= high.Length || !open[o] || area[o] != 0 || Mathf.Abs(high[o] - high[c]) > .3f) continue; area[o] = n; todo.Enqueue(o); } }
            if (one.Count < 18 / (ShipMap.Step * ShipMap.Step)) foreach (int c in one) open[c] = false; else cells.AddRange(one);
        }
        foreach (int c in cells) for (int i = 0; i < 4; i++) { int o = c + Next[i] * 2; if (o >= 0 && o < high.Length && ShipMap.Top(Place(o).x, Place(o).y) > high[c] + 1.8f && Mathf.Abs(Place(c).x) < Vessel.Beam * .72f && !open[o]) { doors.Add(c); door[c] = true; break; } }
        if (cells.Count == 0) cells.Add(At(0, Vessel.Half * .7f)); if (doors.Count == 0) doors.AddRange(cells.GetRange(0, 1));
    }

    /// Nobody walks where the deck is blown away.
    public void Shut(Vector3 at, float size) { foreach (int c in cells) { Vector2 p = Place(c); if ((new Vector3(p.x, high[c], p.y) - at).sqrMagnitude < size * size) shut[c] = true; } }
    /// Nobody walks over the break.
    public void Band(float z, float wide) { foreach (int c in cells) if (Mathf.Abs(Place(c).y - z) < wide) shut[c] = true; }
    public void Reset() { System.Array.Clear(shut, 0, shut.Length); }

    /// Steps to the nearest of these places, for every square.
    public void Lead(List<Vector2> goals)
    {
        for (int i = 0; i < way.Length; i++) way[i] = None; todo.Clear();
        foreach (var g in goals) { int best = -1; float near = 9; for (int dz = -4; dz <= 4; dz++) for (int dx = -4; dx <= 4; dx++) { int c = At(g.x + dx * ShipMap.Step, g.y + dz * ShipMap.Step); float d = dx * dx + dz * dz; if (Free(c) && d < near * near && (best < 0 || d < near)) { near = d; best = c; } } if (best >= 0 && way[best] != 0) { way[best] = 0; todo.Enqueue(best); } }
        while (todo.Count > 0) { int c = todo.Dequeue(); for (int i = 0; i < 8; i++) { int o = c + Next[i]; if (!Free(o) || way[o] != None || area[o] != area[c]) continue; if (i > 3 && !(Free(c + Next[i] % NX) || true)) continue; way[o] = way[c] + 1; todo.Enqueue(o); } }
    }
    /// A few squares further along the way.
    public int Follow(int c, int steps, int taste)
    {
        for (int s = 0; s < steps && way[c] > 0 && way[c] != None; s++) { int best = c; for (int i = 0; i < 8; i++) { int o = c + Next[(i + taste) % 8]; if (Free(o) && way[o] < way[best] && area[o] == area[c]) best = o; } if (best == c) break; c = best; }
        return c;
    }
}

using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// Somebody walks through the whole ship, starting at the doors to the open deck: which rooms can they reach, using only the real walking steps?
public static class WalkTest
{
    public static string Run()
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); Interior.Plan(); long plan = w.ElapsedMilliseconds; var s = new StringBuilder(Ships.Now.id + " plan " + plan + " ms, doors out " + Interior.exits.Count + "\n"); if (Interior.exits.Count == 0) return s + "NO DOORS " + Interior.levels.Count;
        const float G = .2f; var seen = new HashSet<long>(); var todo = new Queue<Interior.Spot>(); System.Func<Interior.Spot, long> key = q => ((long)(q.flight != null ? 50 + q.flight.low.k : q.level.k) + 30) * 1000000000L + (Mathf.RoundToInt(q.p.x / G * 2) + 1000) * 100000L + Mathf.RoundToInt(q.p.z / G * 2) + 20000;      /* half steps: rounding must never make two places look like one */
        foreach (var e in Interior.exits) { Interior.Spot a = new Interior.Spot { level = e.from, p = e.inside }; if (e.inside.y > e.from.y + .1f) { a.flight = e.from.up.Find(f => Mathf.Abs(f.z1 - e.inside.z) < .1f); a.p.z -= .3f; a.p.y = a.flight.Y(a.p.z); }
        if (a.flight == null && !Interior.Free(a.level, a.p.x, a.p.z)) s.Append("start is blocked\n"); if (seen.Add(key(a))) todo.Enqueue(a); } var reach = new Dictionary<int, HashSet<long>>(); string miss = ""; int outside = 0; var doors = new HashSet<Interior.Exit>();
        while (todo.Count > 0)
        {
            var q = todo.Dequeue(); if (q.flight == null) { HashSet<long> r; if (!reach.TryGetValue(q.level.k, out r)) reach[q.level.k] = r = new HashSet<long>(); r.Add(Interior.BayAt(q.p.z) * 1000L + Block(q.level, q.p.x)); }
            foreach (var x in Interior.exits) if (!doors.Contains(x) && (x.inside - q.p).sqrMagnitude < .35f) { doors.Add(x); outside++; }
            for (int d = 0; d < 4; d++) { var n = q; if (Interior.Step(ref n, d == 0 ? new Vector2(G, 0) : d == 1 ? new Vector2(-G, 0) : d == 2 ? new Vector2(0, G) : new Vector2(0, -G)) && seen.Add(key(n))) todo.Enqueue(n); }
        }
        foreach (var l in Interior.levels) { int bays = 0, got = 0, rooms = 0, in_ = 0; for (int i = -150; i < 150; i++) if (l.Has(i)) { bays++; bool any = false; foreach (var x in Centres(l, i)) { rooms++; if (reach.ContainsKey(l.k) && reach[l.k].Contains(i * 1000L + Block(l, x))) { in_++; any = true; } else if (miss.Length < 160) miss += " " + l.k + ":" + i + ":" + x.ToString("F1"); } if (any) got++; } string at_ = " bays"; bool on = false; for (int i = -150; i < 150; i++) if (l.Has(i) != on) { on = !on; at_ += (on ? " from " : " to ") + i; } at_ += " stairs"; foreach (var f in l.up) at_ += " " + Interior.BayAt(f.z0) + (f.outside ? "out" : ""); s.Append((l.hall ? "deep " : "deck ") + l.k + " floor " + l.y.ToString("F1") + " bays " + got + "/" + bays + " places " + in_ + "/" + rooms + at_ + "\n"); }
        return s + (miss == "" ? "" : "missed" + miss + "\n") + "doors reached " + outside + "/" + Interior.exits.Count + ", " + seen.Count + " steps, " + w.ElapsedMilliseconds + " ms";
    }
    static int Block(Interior.Level l, float x) { int n = 0; foreach (var c in l.ways) { if (x > c - .75f) n++; if (x > c + .75f) n++; } return n; }
    /// Every passage, and every cabin wide enough to have a door.
    static IEnumerable<float> Centres(Interior.Level l, int i)
    {
        if (l.hall) { yield return 0; yield break; } foreach (var c in l.ways) yield return c; if ( Interior.At(l, i) != Interior.Zone.Cabins) yield break; float far = l.ways[l.ways.Length - 1] + .75f; if (l.Wide(i) - far > 1.9f) { yield return far + .5f; yield return -far - .5f; } for (int k = 0; k + 1 < l.ways.Length; k++) yield return l.ways[k + 1] - 1.2f;
    }
}

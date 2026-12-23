using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// 1st person view: how much of the open deck can be reached, on every ship. Report() is for the ship in play, Run("titanic orlando") sails them in turn (key pt).
/// Every ship: switch on, walk about, go in and out through each door with the real steps, switch off.
public static class PersonTest
{
    public static string Report()
    {
        var w = Object.FindAnyObjectByType<Walker>(); var plan = w.crowd.Plan; var seen = new HashSet<int>(); var todo = new Queue<int>(); bool hops = false; int start = DeckPlan.At(w.Feet.x, w.Feet.z), all = 0; foreach (int c in plan.cells) if (plan.Free(c)) all++;
        System.Action fill = () => { while (todo.Count > 0) { int c = todo.Dequeue(); foreach (int d in new[] { 1, -1, ShipMap.NX, -ShipMap.NX }) { int o = c + d; if (plan.Free(o) && Mathf.Abs(plan.high[o] - plan.high[c]) <= .5f && seen.Add(o)) todo.Enqueue(o); } if (hops) { var p = DeckPlan.Place(c); for (int k = 0; k < 8; k++) { int o = w.Hop(p, plan.high[c], new Vector2(Mathf.Cos(k * .7854f), Mathf.Sin(k * .7854f))); if (o >= 0 && seen.Add(o)) todo.Enqueue(o); } } } };
        seen.Add(start); todo.Enqueue(start); fill(); int first = seen.Count, doors = 0; foreach (var g in w.gates) if (seen.Contains(DeckPlan.At(g.stand.x, g.stand.z))) doors++; if (doors > 0) foreach (var g in w.gates) { int c = DeckPlan.At(g.stand.x, g.stand.z); if (seen.Add(c)) todo.Enqueue(c); } fill(); int second = seen.Count; hops = true; foreach (int c in seen) todo.Enqueue(c); fill();
        string left = ""; var rest = new Dictionary<int, int>(); foreach (int c in plan.cells) if (plan.Free(c) && !seen.Contains(c)) { int n; rest.TryGetValue(plan.area[c], out n); rest[plan.area[c]] = n + 1; } float m2 = ShipMap.Step * ShipMap.Step; foreach (var r in rest) if (r.Value * m2 > 40) { foreach (int c in plan.cells) if (plan.area[c] == r.Key) { var p = DeckPlan.Place(c); left += " [" + (r.Value * m2).ToString("F0") + " m2 at " + p.x.ToString("F0") + "," + plan.high[c].ToString("F1") + "," + p.y.ToString("F0") + "]"; break; } }
        return Ships.Now.id + " doors " + w.gates.Count + "/" + Interior.exits.Count + ", from the start " + doors + ", deck " + (first * m2).ToString("F0") + " with doors " + (second * m2).ToString("F0") + " with ladders " + (seen.Count * m2).ToString("F0") + " of " + (all * m2).ToString("F0") + " m2; not reached" + left;
    }
    public static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/" + name + ".png"), 1); }

    static List<ShipPlan> list; static int at, stage, gate, inside, outside, errors; static float next, limit; static string line, first;
    public static void Run(string only)
    {
        list = new List<ShipPlan>(); foreach (var p in Ships.All) if (only == "" || (" " + only + " ").Contains(" " + p.id + " ")) list.Add(p); at = stage = 0; next = 0; SessionState.SetString("pt", ""); Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }
    static void Heard(string m, string s, LogType k) { if (k == LogType.Error || k == LogType.Exception || k == LogType.Assert) { errors++; if (errors < 3) first += " ERROR " + m + " " + s.Substring(0, Mathf.Min(220, s.Length)).Replace("\n", " "); } }
    static void Tick()
    {
        if (!Application.isPlaying || at >= list.Count) { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; SessionState.SetString("pt", SessionState.GetString("pt", "") + "END"); return; }
        if (Time.realtimeSinceStartup < next) return; var w = Object.FindAnyObjectByType<Walker>();
        if (stage == 0) { errors = 0; first = ""; Fleet.Sail(list[at]); stage = 1; next = Time.realtimeSinceStartup + 2.5f; return; } if (!w) return;
        if (stage == 1) { w.Press(); stage = 2; next = Time.realtimeSinceStartup + 1.5f; return; }
        if (stage == 2) { if (!Walker.On) { line = list[at].id + " DID NOT START"; stage = 9; return; } line = Report(); Shot("w_" + list[at].id); gate = inside = outside = 0; stage = 3; next = Time.realtimeSinceStartup + .5f; return; }
        if (stage == 3) { if (gate >= w.gates.Count) { stage = 6; next = Time.realtimeSinceStartup + .6f; return; } w.Put(w.gates[gate]); w.push = Vector2.up * .6f; stage = 5; limit = Time.realtimeSinceStartup + 2.5f; return; }
        if (stage == 5) { if (!w.Indoors && Time.realtimeSinceStartup < limit) return; w.push = Vector2.zero; if (w.Indoors) { inside++; w.yaw += 180; w.push = Vector2.up * .6f; stage = 7; limit = Time.realtimeSinceStartup + 2.5f; } else { line += " NOT IN " + gate + " at " + w.Feet; gate++; stage = 3; } return; }
        if (stage == 7) { if (w.Indoors && Time.realtimeSinceStartup < limit) return; w.push = Vector2.zero; if (!w.Indoors) outside++; else line += " NOT OUT " + gate; gate++; stage = 3; return; }
        if (stage == 6) { line += " | went in " + inside + ", came out " + outside + " | fps " + (1 / Time.smoothDeltaTime).ToString("F0"); w.Press(); stage = 8; next = Time.realtimeSinceStartup + 1; return; }
        if (stage == 8) { line += " off " + !Walker.On; stage = 9; return; }
        SessionState.SetString("pt", SessionState.GetString("pt", "") + line + " errors " + errors + first + "\n"); at++; stage = 0;
    }
}

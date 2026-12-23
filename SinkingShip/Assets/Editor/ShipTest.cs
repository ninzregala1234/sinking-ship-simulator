using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// Sails every ship in turn, hits her, watches her sink and writes down what happened. Runs by itself while the game plays.
public static class ShipTest
{
    static List<ShipPlan> list; static int at, stage; static float next, start; static string line; static int errors;
    public static void Run(string only)
    {
        list = new List<ShipPlan>(); foreach (var p in Ships.All) if (only == "" || (" " + only + " ").Contains(" " + p.id + " ")) list.Add(p); foreach (var p in Ships.Mine) if ((" " + only + " ").Contains(" mine ")) list.Add(p); at = 0; stage = 0; next = 0; SessionState.SetString("st", ""); Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; if (errors < 4) line += " ERROR " + m + " " + s.Substring(0, Mathf.Min(200, s.Length)).Replace("\n", " "); } }
    static void Tick()
    {
        if (!Application.isPlaying || at >= list.Count) { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; SessionState.SetString("st", SessionState.GetString("st", "") + "END"); return; }
        if (Time.realtimeSinceStartup < next) return; var g = Object.FindAnyObjectByType<Game>(); var p = list[at];
        if (stage == 0) { errors = 0; line = p.id; Fleet.Sail(p); stage = 1; next = Time.realtimeSinceStartup + 3; return; }
        if (!g) return; var s = g.ship; var c = g.crowd;
        if (stage == 1) { line += " fps " + (1 / Time.smoothDeltaTime).ToString("F0") + " people " + c.people + " boats " + c.boats.Count; Vector3 m = s.transform.position; float L = Vessel.Half * 2; Peek.World("a_" + p.id, new[] { Camera.main.transform.position }, new[] { m + Vector3.up * Camera.main.GetComponent<OrbitCamera>().look.y }, 40); g.helm.Set(4); stage = 2; next = Time.realtimeSinceStartup + 2.5f; g.SetSpeed(2); return; }
        if (stage == 2) { line += " sails " + s.Velocity.magnitude.ToString("F1") + " bomb " + g.DropBomb(new Vector3(0, 0, -Vessel.Half * .1f)) + " torpedo " + g.Fire(new Vector3(0, 0, Vessel.Half * .5f)); stage = 3; start = Time.time; next = Time.realtimeSinceStartup + 4; return; }
        if (stage == 3) { line += " ram " + g.others[3].Launch(new Vector3(0, 0, -Vessel.Half * .3f), true, 1); Vector3 m = s.transform.position; float L = Vessel.Half * 2; Vector3 r = s.transform.right, f = s.transform.forward; float side = Mathf.Sign(Vector3.Dot(Camera.main.transform.position - m, r)); Peek.World("b_" + p.id, new[] { m + r * side * L * .42f + f * L * .42f + Vector3.up * L * .16f }, new[] { m + f * L * .12f + Vector3.up * 6 }, 40); g.SetSpeed(3); stage = 4; next = Time.realtimeSinceStartup + 7; return; }
        if (stage == 4) { Peek.World("c_" + p.id, new[] { Camera.main.transform.position }, new[] { new Vector3(s.transform.position.x, 14, s.transform.position.z) }, 40); line += " y" + s.flood.y.ToString("F0") + " pitch " + s.flood.pitch.ToString("F0") + " list " + s.flood.list.ToString("F0"); stage = 5; }
        if (stage == 5) { float t = Time.time - start; bool gone = s.flood.y < -40 * Vessel.Large; if (gone && line.IndexOf("gone") < 0) line += " gone at " + t.ToString("F0") + " funnels " + s.FunnelsDown + "/" + Vessel.Funnels.Length; if (c.AllSafe && gone || t > 620) { line += " all safe " + c.AllSafe + " at " + t.ToString("F0"); foreach (Crowd.Do d in System.Enum.GetValues(typeof(Crowd.Do))) if (d != Crowd.Do.Ashore && c.Count(d) > 0) line += " " + d + " " + c.Count(d); SessionState.SetString("st", SessionState.GetString("st", "") + line + " errors " + errors + "\n"); at++; stage = 0; } next = Time.realtimeSinceStartup + .5f; }
    }
}

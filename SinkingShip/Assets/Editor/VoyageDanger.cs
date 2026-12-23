using System.IO;
using UnityEditor;
using UnityEngine;

/// Puts her just before one danger of Voyage and sails on, with pictures. kind: ice, head (straight into a berg), mines, storm, subs, turn (subs, and she turns away), shore, retry. Result in Temp/vd-<kind>.txt, ends with END.
public static class VoyageDanger
{
    static int stage, errors, shots; static double next; static string log, kind, id, all; static float t; static Voyage v; static string rest;
    public static void Run(string ship, string kinds) { id = ship; all = rest = kinds; errors = 0; log = ""; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; File.WriteAllText("Temp/vd.txt", "running"); Take(); }
    static void Take() { int c = rest.IndexOf(' '); kind = c < 0 ? rest : rest.Substring(0, c); rest = c < 0 ? "" : rest.Substring(c + 1); stage = 0; next = 0; }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { if (errors++ < 6) log += "ERROR " + m + " " + s.Split('\n')[0] + "\n"; } }
    static void Stop() { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; Time.timeScale = 1; File.WriteAllText("Temp/vd.txt", log + "errors " + errors + " END"); }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (EditorApplication.timeSinceStartup < next) return; float wait = .25f; v = Object.FindFirstObjectByType<Voyage>();
        try
        {
            if (stage == 0) { PlayerPrefs.SetInt("voyage port", 0); Voyage.Begin(Ships.Get(id)); stage++; wait = 3; }
            else if (stage == 1) { v.Chart(false); v.Set(3); v.helm.Set(4); stage++; wait = 1; }
            else if (stage == 2)
            {
                var z = Isles.Zones[kind == "mines" ? Isles.Mines : kind == "storm" || Sea ? Isles.Storm : kind == "subs" || kind == "turn" || kind == "away" ? Isles.Subs : Isles.Ice]; Vector3 m = Isles.World(z.x, z.y), from = Isles.World(z.x - z.rx * .95f, z.y); float yaw = 90; if (z == Isles.Zones[Isles.Subs]) from.x -= 420;
                if (kind == "head" || kind == "graze") { Vector3 b = Nearest(m); m = b; from = b + new Vector3(-420, 0, kind == "graze" ? Vessel.Beam + 24 : 0); } if (kind == "shore") { var k = Isles.All[3]; m = Isles.World(k.x, k.y); from = Isles.World(k.x + k.rx * 1.9f, k.y); yaw = -90; }
                if (kind == "tsunami") { from = Port.Out(new Vector3(0, 0, 440)); yaw = Port.Yaw; } if (kind != "storm") v.Tempt(kind == "typhoon" || kind == "rogue", kind == "rogue", kind == "tsunami" ? 1 : 0); else v.Tempt(false, false, 0);
                v.ship.Carry(from, yaw); v.cam.yaw = yaw + (kind == "shore" ? 150 : 25); v.cam.tilt = 14; v.cam.distance *= 1.15f; v.cam.Jump(); t = 0; shots = 0; stage++; wait = 1.5f;
            }
            else if (stage == 3)
            {
                float speed = 4; Time.timeScale = speed; v.helm.Set(kind == "shore" && t > 75 ? 0 : 4); t += wait * speed; if ((kind == "turn" || kind == "away") && v.Shots > 0) v.helm.Turn(140 * Side() * (kind == "turn" ? 1 : -1));
                float[] at = kind == "head" || kind == "graze" ? new float[] { 14, 44, 90 } : kind == "shore" ? new float[] { 30, 70, 110 } : kind == "subs" || kind == "turn" || kind == "away" ? new float[] { 13, 24, 44, 90 } : kind == "storm" || Sea ? new float[] { 12, 34, 60, 72, 120 } : new float[] { 2, 40, 100 };
                if (shots < at.Length && t > at[shots]) { Time.timeScale = 1; VoyageWalk.Pic(kind + "-" + shots); shots++; } if (t > (kind == "storm" || Sea ? 200 : kind == "shore" ? 130 : 170) || kind != "storm" && !Sea && kind != "subs" && kind != "turn" && v.ship.Power < .02f && t > 60) { log += kind + ": " + v.log.Replace("\n", ", ") + " shots " + v.Shots + " hits " + v.Hits + ", power " + v.ship.Power.ToString("F2") + ", water " + v.ship.flood.Average.ToString("F2") + ", low " + v.ship.flood.y.ToString("F1") + ", speed " + v.ship.Velocity.magnitude.ToString("F1") + ", near " + v.Close + ", ground " + Isles.Height(v.ship.transform.position.x, v.ship.transform.position.z).ToString("F0") + ", fps " + (1 / Time.smoothDeltaTime * Time.timeScale).ToString("F0") + "\n"; stage++; }
            }
            else { if (rest == "") { Stop(); return; } Take(); }
        }
        catch (System.Exception e) { log += kind + " stage " + stage + " " + e.GetType().Name + " " + e.Message + " " + e.StackTrace.Split('\n')[0] + "\n"; if (errors++ > 3) { Stop(); return; } stage = 4; }
        next = EditorApplication.timeSinceStartup + wait;
    }
    static bool Sea { get { return kind == "typhoon" || kind == "rogue" || kind == "tsunami"; } }
    static float Side() { float s = 1; foreach (Transform t in v.transform) if (t.gameObject.activeSelf && t.name.StartsWith("Torpedo(Clone)")) s = Mathf.Sign(v.ship.ToFlat(t.position).x); return s; }
    static Vector3 Nearest(Vector3 m) { Vector3 best = m; float d = 1e18f; foreach (var b in Bulk.all) if (b.name.StartsWith("ice ") && (b.at - m).sqrMagnitude < d) { d = (b.at - m).sqrMagnitude; best = b.at; } return best; }
}

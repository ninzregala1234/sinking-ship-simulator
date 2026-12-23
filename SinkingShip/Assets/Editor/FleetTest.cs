using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Every kind of ship: can you walk through her, does she split, do both halves come to rest on the seabed? One picture each of the split and of the wreck.
public static class FleetTest
{
    static List<ShipPlan> list; static int at, stage; static float next, start; static string line; static int errors; static Texture2D t; const int W = 480, H = 270;
    public static void Run(string only) { list = new List<ShipPlan>(); foreach (var p in Ships.All) if ((" " + only + " ").Contains(" " + p.id + " ")) list.Add(p); if (only.Contains("mine")) { var y = JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(Ships.Get("orlando"))); y.id = "yard"; y.name = "Test"; y.length = 95; y.beam = 15; y.draft = 5; y.side = 5; y.tiers = 2; y.funnels = 0; list.Add(y); y = JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(y)); y.id = "yard2"; y.length = 400; y.beam = 50; y.draft = 13; y.side = 12; y.tiers = 5; y.funnels = 6; list.Add(y); }       /* like ships from the Shipyard; never saved */ at = stage = 0; next = 0; t = new Texture2D(W * 4, H * ((list.Count + 1) / 2), TextureFormat.RGB24, false); SessionState.SetString("ft", ""); Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Heard(string m, string s, LogType k) { if (k == LogType.Error || k == LogType.Exception || k == LogType.Assert) { errors++; if (errors < 3) line += " ERROR " + m + " " + s.Substring(0, Mathf.Min(220, s.Length)).Replace("\n", " "); } }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (at >= list.Count) { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; File.WriteAllBytes(Root + "fleet.jpg", t.EncodeToJPG(85)); SessionState.SetString("ft", SessionState.GetString("ft", "") + "END"); return; }
        if (Time.realtimeSinceStartup < next) return; var g = Object.FindAnyObjectByType<Game>(); if (stage == 0) { errors = 0; line = ""; Fleet.Sail(list[at]); stage = 1; next = Time.realtimeSinceStartup + 2; return; } if (!g) return; var s = g.ship; float L = Vessel.Half * 2;
        if (stage == 1) { var r = (Vessel.Half > 300 ? "walk test skipped, too slow" : WalkTest.Run()).Split('\n'); int a = 0, b = 0; foreach (var x in r) { int i = x.IndexOf(" places "); if (i < 0) continue; var q = x.Substring(i + 8).Split(' ')[0].Split('/'); a += int.Parse(q[0]); b += int.Parse(q[1]); } line = list[at].id + ": rooms " + a + "/" + b + " decks " + Interior.levels.Count + " " + r[r.Length - 1] + " | cut " + (Vessel.Cut / Vessel.Half).ToString("F2"); g.SetSpeed(1); line += " split " + g.others[5].Launch(Vector3.zero, true, 1); start = Time.time; stage = 2; return; }
        float time = Time.time - start; if (stage == 2 && time > 12) { Shot(s, s.Middle + s.FlatDir(L * .62f, L * -.1f) + Vector3.up * L * .2f, s.Middle + s.FlatDir(0, Vessel.Cut * .6f), at * 2); line += " fps " + (Time.timeScale / Time.smoothDeltaTime).ToString("F0"); g.SetSpeed(3); OrbitCamera.Dive = false; stage = 3; return; }
        if (stage == 3 && (s.flood.Resting || time > 500)) { line += " rest " + s.flood.Resting + " after " + time.ToString("F0") + " s depth " + s.flood.y.ToString("F0") + " saved " + g.crowd.AllSafe; stage = 4; OrbitCamera.Dive = true; g.SetSpeed(0); next = Time.realtimeSinceStartup + 5; return; }
        if (stage == 4) { Vector3 h = s.Heart; Shot(s, h + s.FlatDir(L * .62f, -L * .12f) + Vector3.up * L * .2f, h, at * 2 + 1); SessionState.SetString("ft", SessionState.GetString("ft", "") + line + " errors " + errors + "\n"); at++; stage = 0; }
    }
    static string Root { get { return Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName + "/pictures/check/"; } }
    static void Shot(Sinking s, Vector3 from, Vector3 look, int cell)
    {
        var c = Camera.main; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; c.transform.position = from; c.transform.LookAt(look); var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), cell % 4 * W, t.height - H * (cell / 4 + 1)); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt); c.transform.SetPositionAndRotation(p, q);
    }
}
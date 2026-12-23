using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Sinks ships, calls the salvage ship and watches the whole film. Runs by itself while the game plays. Result in SessionState "sv", pictures in pictures/check.
/// Each word: id, or id:skip (Skip in every part after half a second), id:whole (sinks in one piece), id:storm.
public static class SalvageTest
{
    static string[] list; static int at, stage, shots, errors, frames, taken; static bool again; static float next, start, slow; static string line, part, mode; const string Key = "sv";
    public static void Run(string what, int pictures = 3) { list = what.Split(' '); at = stage = 0; next = 0; shots = pictures; SessionState.SetString(Key, ""); Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert || m.StartsWith("Salvage stopped")) { errors++; if (errors < 4) line += " ERROR " + m + " " + s.Substring(0, Mathf.Min(260, s.Length)).Replace("\n", " "); } }
    static void Say(string s) { SessionState.SetString(Key, SessionState.GetString(Key, "") + s + "\n"); }
    static void Wait(float s) { next = Time.realtimeSinceStartup + s; }
    public static void Picture(string name)
    {
        var c = Camera.main; var rt = new RenderTexture(1180, 820, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; var t = new Texture2D(1180, 820, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1180, 820), 0, 0);
        File.WriteAllBytes(Path.Combine(Application.dataPath, "../../pictures/check/" + name + ".jpg"), t.EncodeToJPG(85)); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt); Object.Destroy(t);
    }
    static void Tick()
    {
        if (!Application.isPlaying || at >= list.Length) { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; Say("END"); return; } if (Time.realtimeSinceStartup < next) return;
        var w = list[at].Split(':'); mode = w.Length > 1 ? w[1] : ""; if (stage == 0) { errors = 0; line = list[at]; var p = w[0] == "mine" ? Ships.Mine[0] : Ships.All.Find(q => q.id == w[0]); if (mode == "none") { p = JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(p)); p.funnels = 0; } again = false; Fleet.Sail(p); stage = 1; Wait(3); return; }
        var g = Object.FindAnyObjectByType<Game>(); if (!g) return; var s = g.ship; var v = Object.FindAnyObjectByType<Salvage>();
        if (stage == 1) { if (mode == "storm") g.others[2].Launch(Vector3.zero, true, 1); for (int i = -2; i <= 2; i++) s.Hit(new Vector3(ShipMap.Half(0, i * .3f * Vessel.Half), 0, i * .3f * Vessel.Half), i % 2 == 0 ? 1 : -1); if (mode != "whole") s.Snap(); g.SetSpeed(3); stage = 2; start = Time.realtimeSinceStartup; if (v.Ready) line += " READY TOO EARLY"; }
        else if (stage == 2)
        {
            if (Time.realtimeSinceStartup - start > 150) { line += " NEVER READY y" + s.flood.y; stage = 9; return; } if (!v.Ready) return; line += " ready " + (Time.realtimeSinceStartup - start).ToString("F0") + "s funnels down " + s.FunnelsDown + "/" + Vessel.Funnels.Length; Shoot("button"); stage = 3; Wait(1.2f);
        }
        else if (stage == 3) { v.Call(); part = ""; stage = 4; start = Time.realtimeSinceStartup; frames = taken = 0; slow = 0; }
        else if (stage == 4)
        {
            frames++; slow = Mathf.Max(slow, Time.unscaledDeltaTime); if (v.Part != part) { if (part != "") line += " [" + part + " " + (Time.realtimeSinceStartup - start).ToString("F0") + "s fps " + (frames / (Time.realtimeSinceStartup - start)).ToString("F0") + " worst " + (slow * 1000).ToString("F0") + "ms]"; part = v.Part; start = Time.realtimeSinceStartup; frames = taken = 0; slow = 0; }
            float t = Time.realtimeSinceStartup - start; if (!Salvage.On) { stage = 5; Wait(3); return; } if (part != "" && taken < shots * (part == "launch" || part == "dock" ? 2 : 1) && t > 1.3f + (part == "years" ? 3 : 0) + taken * 3.9f) { Picture("sv_" + w[0] + "_" + part + taken); taken++; } if ((mode == "skip" || mode == "twice" || mode == "none") && t > .5f && t < 60) v.Skip(); if (t > 60) { line += " STUCK in " + part; stage = 9; }
        }
        else if (stage == 5)
        {
            Picture("sv_" + w[0] + "_end"); line += " end: whole " + !s.Broken + " y " + s.flood.y.ToString("F1") + " holes " + s.Wounds + " funnels down " + s.FunnelsDown + " speed " + s.Velocity.magnitude.ToString("F1") + " moored " + s.Moored + " age " + Shader.GetGlobalFloat("_Age") + " attack " + g.attackButton.gameObject.activeInHierarchy + " people " + g.crowd.enabled + " cam " + g.walker.orbit.enabled; int off = 0; foreach (var f in s.GetComponentsInChildren<Transform>(true)) if (f.name.StartsWith("Funnel_") && !f.gameObject.activeInHierarchy) off++; line += " hidden funnels " + off; foreach (var b in g.crowd.boats) if (!b.hull.gameObject.activeInHierarchy) off += 100; line += " boats missing " + off / 100 + " left over " + (GameObject.Find("Dry dock") || GameObject.Find("Site") || GameObject.Find("Divers"));
            if (mode == "twice" && !again) { again = true; stage = 1; Wait(1); return; }
            g.Restart(); stage = 6; Wait(2);
        }
        else if (stage == 6) { line += " restart: moored " + s.Moored + " at " + s.transform.position.ToString("F0") + " bomb " + g.DropBomb(new Vector3(0, 0, 0)); stage = 9; Wait(5); }
        else { line += " wounds " + s.Wounds + " errors " + errors; Say(line); at++; stage = 0; }
    }
    static void Shoot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../../pictures/check/sv_" + list[at].Split(':')[0] + "_" + n + ".png")); }
}

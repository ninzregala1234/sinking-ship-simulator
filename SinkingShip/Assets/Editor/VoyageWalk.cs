using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// Plays a whole Voyage with the real buttons: menu, ship, chart, set sail, fast forward, dangers by hand, docking, next island, back to the menu and Sandbox. Result in Temp/vw.txt, ends with END.
public static class VoyageWalk
{
    static int stage, errors, legs, leg; static double next, began; static string log, was, id; static float slow; static Voyage v; static readonly HashSet<string> seen = new HashSet<string>();
    public static void Run(string ship, int trips = 2) { id = ship; legs = trips; leg = stage = errors = 0; next = 0; slow = 0; seen.Clear(); log = ship + "\n"; was = Ships.Now.id; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; File.WriteAllText("Temp/vw.txt", "running"); }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { if (errors++ < 6) log += "ERROR " + m + " " + s.Split('\n')[0] + "\n"; } }
    static Button Find(string n) { foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name.StartsWith(n) && b.gameObject.activeInHierarchy) return b; return null; }
    static bool Press(string n) { var b = Find(n); if (!b || !b.interactable) { log += "NO BUTTON " + n + "\n"; return false; } b.onClick.Invoke(); return true; }
    public static void Pic(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/voy-" + n + ".png")); }
    static void Stop() { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; Time.timeScale = 1; File.WriteAllText("Temp/vw.txt", log + "errors " + errors + " END"); }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (EditorApplication.timeSinceStartup < next) return; float wait = .4f; v = Object.FindFirstObjectByType<Voyage>();
        try
        {
            switch (stage++)
            {
                case 0: Pic("menu"); break;
                case 1: Press("Voyage"); wait = 1.5f; break;
                case 2: Pic("ships"); break;
                case 3: PlayerPrefs.SetInt("voyage port", 0); Voyage.Begin(Ships.Get(id)); wait = 3.5f; break;
                case 4: log += "on " + Voyage.On + ", ship " + Ships.Now.id + ", chart " + v.ChartUp + "\n"; Pic("chart0-" + leg); break;
                case 5: { int[] go = { 2, 1, 7, 3, 6, 4 }; string n = Isles.All[go[leg % go.Length]].name; Press(n); log += "to " + n + "\n"; break; }
                case 6: Pic("chart1-" + leg); break;
                case 7: Press("Set sail"); wait = 1; break;
                case 8: Pic("leave-" + leg); log += "target " + Voyage.Target + ", moored " + v.ship.Moored + ", way " + (v.Line != null ? v.Line.Count : 0) + "\n"; began = EditorApplication.timeSinceStartup; wait = 3; break;
                case 9:      // on the way: 100x where it can, else 10x the clock (only this test may do that)
                    {
                        if (v.ship.Moored && Voyage.Target < 0) { log += "leg " + leg + " done in " + (EditorApplication.timeSinceStartup - began).ToString("F0") + " s, slow part " + slow.ToString("F0") + "; " + v.log.Replace("\n", ", ") + "\n"; slow = 0; wait = 2.5f; break; }
                        stage--; wait = .1f; string c = v.Close.ToString(); if (v.Danger && seen.Add(c + leg)) { log += "  near " + c + " at " + Isles.Chart(v.ship.transform.position) + "\n"; Pic(c + "-" + leg); }
                        if (v.CanRush) { if (v.Gear < 2) { v.Rush(v.Gear + 1); if (v.Gear == 1 && seen.Add("ten" + leg)) wait = 1; } if (v.Gear == 2 && seen.Add("rush" + leg)) Pic("rush-" + leg); } else { Time.timeScale = 6; slow += .6f; if (v.Line != null) Follow(); }
                        if (EditorApplication.timeSinceStartup - began > 170) { log += "TOO LONG at " + Isles.Chart(v.ship.transform.position) + " " + v.Close + "\n"; stage = 12; } break;
                    }
                case 10: Pic("docked-" + leg); log += "port " + Isles.All[Voyage.At].name + "\n"; break;
                case 11: if (++leg < legs) { Press("Next island"); stage = 4; wait = .6f; } break;
                case 12: log += "power " + v.ship.Power.ToString("F2") + "\n"; Press("Menu"); wait = 3; break;
                case 13: log += "menu open " + MainMenu.Open + ", voyage on " + Voyage.On + ", ship " + Ships.Now.id + " (was " + was + ")\n"; Press("Sandbox"); wait = 1.5f; break;
                case 14: Press("Sail"); wait = 2; break;
                case 15: Pic("sandbox"); log += "sandbox: attack " + (Find("Attack button") != null) + ", voyage " + (v && v.enabled) + ", moored " + v.ship.Moored + " at " + v.ship.transform.position + "\n"; break;
                default: Stop(); return;
            }
        }
        catch (System.Exception e) { log += "stage " + (stage - 1) + " " + e.GetType().Name + " " + e.Message + " " + e.StackTrace.Split('\n')[0] + "\n"; errors++; if (errors > 4) { Stop(); return; } }
        next = EditorApplication.timeSinceStartup + wait;
    }
    /// A hand on the wheel: along the red line.
    static void Follow() { v.helm.Set(4); Vector3 p = v.ship.transform.position; int best = 0; float d = 1e9f; for (int i = 0; i < v.Line.Count; i++) { float k = (v.Line[i] - p).sqrMagnitude; if (k < d) { d = k; best = i; } } int at = best; while (at < v.Line.Count - 1 && (v.Line[at] - p).magnitude < 260) at++; Vector3 w = v.Line[at] - p; v.helm.Turn(Mathf.Clamp(Mathf.DeltaAngle(v.ship.Heading, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg) * 5, -140, 140)); }
}

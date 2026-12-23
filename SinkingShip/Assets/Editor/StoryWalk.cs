using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// Plays Story with the real buttons, like a careful person. Words: 0 1 2 = play that mission to the end; pass = mission 0 but sail on past the SOS; sink = sink before and after a checkpoint and try again; away = leave in the middle for Voyage and Sandbox. Start on the main menu. Result in Temp/sw.txt, ends with END.
public static class StoryWalk
{
    static int stage, errors, tries; static double next, began; static string log, kind, rest; static Voyage v; static float slow; static readonly HashSet<string> seen = new HashSet<string>(); static int m;
    public static void Run(string kinds) { rest = kinds; errors = 0; log = ""; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; File.WriteAllText("Temp/sw.txt", "running"); Take(); }
    static void Take() { int c = rest.IndexOf(' '); kind = c < 0 ? rest : rest.Substring(0, c); rest = c < 0 ? "" : rest.Substring(c + 1); stage = 0; next = 0; seen.Clear(); slow = boatsFor = 0; tries = 0; hold = 0; m = kind == "1" ? 1 : kind == "2" ? 2 : 0; log += "== " + kind + "\n"; }
    static void Heard(string a, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { if (errors++ < 6) log += "ERROR " + a + " " + s.Split('\n')[0] + "\n"; } }
    static Button Find(string n) { foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name.StartsWith(n) && b.gameObject.activeInHierarchy) return b; return null; }
    static bool Press(string n) { var b = Find(n); if (!b || !b.interactable) { log += "NO BUTTON " + n + "\n"; return false; } b.onClick.Invoke(); return true; }
    static void Pic(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/tale-" + kind + "-" + n + ".png")); }
    static void Stop() { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; Time.timeScale = 1; File.WriteAllText("Temp/sw.txt", log + "errors " + errors + " END"); }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (EditorApplication.timeSinceStartup < next) return; float wait = .4f; v = Object.FindFirstObjectByType<Voyage>();
        try
        {
            switch (stage++)
            {
                case 0: if (!MainMenu.Open) { Press("Main menu"); wait = 3; break; } PlayerPrefs.SetInt("story done", Mathf.Max(m, Story.Done)); Pic("menu"); break;
                case 1: if (kind == "0" || kind == "1") PlayerPrefs.DeleteKey("captain"); Press("Story"); wait = 3; break;
                case 2: if (v.Naming) { log += "asks the name\n"; Pic("name"); stage = 30; wait = .6f; break; } if (Story.Now != m) v.Choose(m); log += "chart " + v.ChartUp + ", mission " + Story.Now + ", ship " + Ships.Now.name + "\n"; wait = .6f; break;
                case 3: Pic("chart"); break;
                case 4: Press("Set sail"); wait = 3; break;
                case 5: log += "talking " + v.Talking + ", moored " + v.ship.Moored + "\n"; Pic("start"); began = EditorApplication.timeSinceStartup; wait = 1; break;
                case 6: stage--; wait = .1f; Sail(); if (v.Carded) stage = 7; if (kind == "away" && v.Part > .45f) stage = 20; if (EditorApplication.timeSinceStartup - began > 170) { log += "TOO LONG part " + v.Part.ToString("F2") + " near " + v.Close + " power " + v.ship.Power.ToString("F2") + "\n" + v.log; stage = 9; } break;
                case 7: Time.timeScale = 1; wait = 1; break;
                case 8: Pic("card"); log += "done in " + (EditorApplication.timeSinceStartup - began).ToString("F0") + " s, by hand " + slow.ToString("F0") + " s of the game; saved " + Story.Saved + ", best " + Story.Best(m) + ", open " + Story.Done + "\n" + v.log; wait = .6f; break;
                case 9: if (rest == "") { Stop(); return; } Take(); break;
                // left in the middle
                case 30: v.Named(kind == "1" ? "" : "  <b>Marco "); log += "named \"" + Story.Captain + "\", " + Story.Say("Hello, Captain *!") + "\n"; stage = 2; break;
                case 20: Pic("middle"); Press("Menu"); wait = 3; break;
                case 21: log += "menu " + MainMenu.Open + ", story " + Story.On + ", ship " + Ships.Now.id + "\n"; Voyage.Begin(Ships.Get("orlando")); wait = 3; break;
                case 22: log += "voyage: story " + Story.On + ", sizes " + Isles.Size(0) + Isles.Size(1) + Isles.Size(2) + Isles.Size(3) + ", through " + Isles.Through + ", fog " + Shader.GetGlobalVector("_Mist").x + ", chart " + v.ChartUp + "\n"; Pic("voyage"); wait = .6f; break;
                case 23: v.Chart(false); Press("Menu"); wait = 3; break;
                case 24: Press("Sandbox"); wait = 1.5f; break;
                case 25: Press("Sail"); wait = 2; break;
                case 26: log += "sandbox: attack " + (Find("Attack button") != null) + ", voyage " + v.enabled + ", moored " + v.ship.Moored + "\n"; Pic("sandbox"); v.menu.menuButton.onClick.Invoke(); wait = 3; stage = 9; break;
                default: Stop(); return;
            }
        }
        catch (System.Exception e) { log += "stage " + (stage - 1) + " " + e.GetType().Name + " " + e.Message + " " + e.StackTrace.Split('\n')[0] + "\n"; errors++; if (errors > 4) { Stop(); return; } }
        next = EditorApplication.timeSinceStartup + wait; if (File.ReadAllText("Temp/sw.txt").IndexOf(" END") < 0) File.WriteAllText("Temp/sw.txt", log + "stage " + stage);
    }
    static void Once(string n) { if (seen.Add(n)) Pic(n); }
    static void Sail()
    {
        if (EditorApplication.timeSinceStartup < hold) return; if (v.Talking) { Time.timeScale = 1; talk += .1f; if (talk > 2.8f) { talk = 0; v.Tapped_(); said++; } else if (talk > 2.3f) Once("talk" + v.Beat + "-" + said); return; }
        talk = said = 0; if (v.Carded || v.ship.Moored) return; var sh = v.ship; if (kind == "sink") { if (tries == 0 && v.Part > .2f || tries == 1 && v.Part > .5f || tries == 2 && v.Part > .74f) { tries++; for (int i = -1; i <= 1; i++) sh.Mined(new Vector3(ShipMap.Half(-3, i * 40), -3, i * 40), 1); log += "holed at " + v.Part.ToString("F2") + "\n"; } if (sh.flood.Hit) { if (sh.Power > .02f) { Time.timeScale = 6; return; } Time.timeScale = 1; Pic("sunk" + tries); Press("Try again"); seen.Add("again" + tries); wait0 = 3; next = 0; stage = 6; again = true; return; } if (again) { again = false; log += "again at " + v.Part.ToString("F2") + ", beat " + v.Beat + ", moored " + sh.Moored + ", tries " + Story.Tries + "\n"; if (tries == 3) { stage = 9; v.menu.menuButton.onClick.Invoke(); } } }
        if (kind != "sink" && sh.flood.Hit && sh.Power < .04f) { log += "  sunk at " + v.Part.ToString("F2") + "\n"; Time.timeScale = 1; if (++tries > 3) { stage = 9; v.menu.menuButton.onClick.Invoke(); return; } Press("Try again"); hold = EditorApplication.timeSinceStartup + 3; return; }
        if (v.CanRush) { Time.timeScale = 1; if (v.Gear < 2) v.Rush(v.Gear + 1); return; }
        Time.timeScale = 8; slow += .8f; Once(v.Close + (v.Close == Voyage.Near_.Port ? v.Part < .5f ? "0" : "1" : "")); if (seen.Add(v.Close + "!")) log += "  " + v.Close + " at " + v.Part.ToString("F2") + "\n"; int n = (int)(slow / 20); if (v.Close == Voyage.Near_.Ships || v.Close == Voyage.Near_.Mines || v.Close == Voyage.Near_.Ice || v.Close == Voyage.Near_.Storm) Once(v.Close + "-" + n);
        var wreck = v.transform.Find("Wreck"); bool stop = wreck && kind != "pass" && v.Close == Voyage.Near_.Sos && (wreck.position - sh.transform.position).magnitude < 300; v.helm.Set(stop ? 1 : 4); if (stop) { Once("sos-near"); if (GameObject.Find("Guest boat")) { boatsFor += .1f; if (boatsFor > .9f) Once("sos-rowing"); if (boatsFor > 1.6f) Once("sos-rowing2"); for (int q = 3; q < 9; q++) if (boatsFor > q * .7f) Once("sos-rowing" + q); } if (Story.Saved > 30) Once("sos-boats"); return; }
        // along the line, round what is in the way
        Vector3 p = sh.transform.position; if (v.Line == null) return; int best = 0; float d = 1e9f; for (int i = 0; i < v.Line.Count; i++) { float k = (v.Line[i] - p).sqrMagnitude; if (k < d) { d = k; best = i; } } while (best < v.Line.Count - 1 && ((v.Line[best] - p).magnitude < 240 || Vector3.Dot(v.Line[best] - p, sh.FlatDir(0, 1)) < 0 && (v.Line[best] - p).magnitude < 700)) best++; Vector3 w = (v.Line[best] - p).normalized;
        float turn = Mathf.DeltaAngle(sh.Heading, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg) * 4; float push = 0; foreach (var o in Things()) { Vector3 l = sh.ToFlat(o); float room = o.y > 0 ? 95 : 34; if (l.z < -Vessel.Half || l.z > 330 || Mathf.Abs(l.x) > room + Vessel.Beam) continue; push += (l.x > 0 ? -1 : 1) * (1 - Mathf.Abs(l.x) / (room + Vessel.Beam)) * (1 - Mathf.Max(0, l.z) / 420) * 190; }
        if (v.Close == Voyage.Near_.Ships) turn = Mathf.Sin(slow * .18f) * 140 + turn * .5f; float trail = Trail(); if (trail != 0) { turn = trail * 140; Once("torpedo"); } if (Mathf.Abs(push) > 4) turn = push + turn * .25f; v.helm.Turn(Mathf.Clamp(turn, -140, 140));
    }
    static float boatsFor; static int said; static double hold; static float Trail() { foreach (Transform t in v.transform) if (t.gameObject.activeSelf && t.name.StartsWith("Torpedo(Clone)")) return Mathf.Sign(v.ship.ToFlat(t.position).x); return 0; }
    static float talk, wait0; static bool again;
    /// Bergs (y 1) and mines (y 0).
    static IEnumerable<Vector3> Things() { foreach (var b in Bulk.all) if (b.name.StartsWith("ice ")) yield return new Vector3(b.at.x, 1, b.at.z); var s = GameObject.Find("Dangers"); if (s) foreach (Transform t in s.transform) if (t.gameObject.activeSelf && t.name != "Berg" && t.name != "Submarine") yield return new Vector3(t.position.x, 0, t.position.z); }
}

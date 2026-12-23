using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// Presses the real buttons of War one after the other, with pictures: menu, ship choice, weapons, dive, upgrade, lost, try again, back to the menu and Sandbox. Result in Temp/ww.txt, ends with END.
public static class WarWalk
{
    static int stage, errors; static double next; static string log, was, id; static float hp;
    public static void Run(string ship) { id = ship; stage = errors = 0; next = 0; log = ship + "\n"; was = Ships.Now.id; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; File.WriteAllText("Temp/ww.txt", "running"); }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { if (errors++ < 6) log += "ERROR " + m + " " + s.Split('\n')[0] + "\n"; } }
    static Button Find(string n) { foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name.StartsWith(n) && b.gameObject.activeInHierarchy) return b; return null; }
    static bool Press(string n) { var b = Find(n); if (!b) { log += "NO BUTTON " + n + "\n"; return false; } b.onClick.Invoke(); return true; }
    static void Pic(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/walk-" + id + "-" + n + ".png")); }
    static void Stop() { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; Time.timeScale = 1; File.WriteAllText("Temp/ww.txt", log + "errors " + errors + " END"); }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (EditorApplication.timeSinceStartup < next) return; float wait = .5f; var war = Object.FindFirstObjectByType<War>();
        try
        {
            switch (stage++)
            {
                case 0: Pic("menu"); break;
                case 1: Press("War"); wait = 2.5f; break;
                case 2: { var h = Object.FindFirstObjectByType<Harbour>(); var l = new List<string>(); foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) l.Add(b.name); log += "buttons in War: " + string.Join(", ", l) + "\n"; Pic("choose"); break; }
                case 3: if (id == "press") Press("Start"); else War.Begin(Ships.Get(id), 2); wait = 3.5f; break;
                case 4: log += "on " + War.On + ", ship " + Ships.Now.id + ", enemies " + war.foes.Count + ", friends " + war.friends.Count + ", hp " + war.hp + "\n"; Press("Weapons"); break;
                case 5: Pic("weapons"); break;
                case 6: Press("Big guns"); log += "weapon " + war.weapon + ", fire " + war.Fire(1) + "\n"; wait = 1; break;
                case 7: Pic("guns"); log += "laser " + war.Fire(0) + "\n"; break;
                case 8: Pic("laser"); log += "rockets " + war.Fire(2) + "\n"; wait = 1.3f; break;
                case 9: Pic("rockets"); log += "depth on ships " + war.Fire(5) + "\n"; break;
                case 10: Pic("hint"); hp = war.hp; Press("Dive"); wait = 1; break;
                case 11: Pic("dive"); wait = 1.6f; break;
                case 12: Pic("under"); log += "dived " + war.Dived + ", fire while under " + war.Fire(3) + "\n"; wait = 6; break;
                case 13: { int n = 0; foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "Funnel") n++; log += "up again " + !war.Dived + ", funnels standing pieces " + n + "\n"; Pic("up"); foreach (var f in war.foes) f.hp = 1; foreach (var f in war.foes) war.SendMessage("Test", f); wait = 4.5f; break; }
                case 14: log += "stage after all sunk " + war.Stage + "\n"; Pic("upgrade"); break;
                case 15: Press("Card 1"); log += "wave " + (War.Wave + 1) + ", most " + war.most + "\n"; wait = 3; break;
                case 16: war.Hurt(99999, war.ship.World(new Vector3(0, 20, 0)), false); wait = 8; break;
                case 17: Pic("lost"); log += "stage " + war.Stage + "\n"; break;
                case 18: Press("Try again"); wait = 2.5f; break;
                case 19: log += "again: wave " + (War.Wave + 1) + ", hp " + war.hp + " of " + war.most + ", stage " + war.Stage + "\n"; Press("Menu"); wait = 3; break;
                case 20: log += "menu open " + MainMenu.Open + ", war on " + War.On + ", ship " + Ships.Now.id + " (was " + was + ")\n"; Press("Sandbox"); wait = 1.5f; break;
                case 21: Press("Sail"); wait = 2; break;
                case 22: Pic("sandbox"); log += "sandbox: attack " + (Find("Attack button") != null) + ", dive " + (Find("Dive") != null) + ", war " + (war && war.enabled) + ", game " + Object.FindFirstObjectByType<Game>().enabled + "\n"; wait = .6f; break;
                default: Stop(); return;
            }
        }
        catch (System.Exception e) { log += "stage " + (stage - 1) + " " + e.GetType().Name + " " + e.Message + " " + e.StackTrace.Split('\n')[0] + "\n"; errors++; if (errors > 4) { Stop(); return; } }
        next = EditorApplication.timeSinceStartup + wait;
    }
}

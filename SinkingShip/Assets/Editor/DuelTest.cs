using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// Two players in Unity against tools/battle/bot.py. Presses the real buttons, plays by itself, takes pictures check/duel-*.png. Needs battle_server.py. Result in Temp/du.txt, ends with END.
/// DuelTest.Run(5, 60): number of your ship (War.DuelShips), seconds of fighting.
public static class DuelTest
{
    static int ship, stage, errors, n; static double next, stop; static string log;
    public static void Run(int mine, float seconds) { ship = mine; stage = errors = n = 0; next = 0; stop = EditorApplication.timeSinceStartup + seconds + 25; log = War.DuelShips[mine] + "\n"; EditorUtility.audioMasterMute = true; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; File.WriteAllText("Temp/du.txt", "running"); }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { if (errors++ < 6) log += "ERROR " + m + " " + s.Split('\n')[0] + "\n"; } else if (m.StartsWith("Two players")) log += m; }
    static bool Press(string n) { foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == n && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return true; } log += "NO BUTTON " + n + "\n"; return false; }
    static void Pic(string s) { ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/duel-" + ship + "-" + s + ".png")); }
    static void End() { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; File.WriteAllText("Temp/du.txt", log + "errors " + errors + " END"); }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } double now = EditorApplication.timeSinceStartup; if (now < next) return; next = now + 1; var war = Object.FindFirstObjectByType<War>();
        if (now > stop) { log += "time is up, stage " + war.Stage + ", hp " + war.hp.ToString("F0") + " to " + (war.foes.Count > 0 ? war.foes[0].hp.ToString("F0") : "-") + "\n"; End(); return; }
        switch (stage)
        {
            case 0: Pic("menu"); Press("Two players"); stage++; break;
            case 1: Press(War.DuelPlan(ship).name); stage++; break;
            case 2: Pic("card"); Press("Ready"); stage++; break;
            case 3: if (!War.Duel) { if (++n == 3) Pic("wait"); if (n > 15) { log += "nobody came\n"; End(); } break; } n = 0; stage++; next = now + 4; break;
            case 4: log += "role " + War.Role + ", hp " + war.hp + ", against " + war.foes[0].name + ", fps " + (1 / Time.smoothDeltaTime).ToString("F0") + "\n"; war.DuelAuto("1"); stage++; break;
            case 5: if (++n % 6 == 0 && n < 61) Pic("fight" + (n / 6).ToString("00")); if (war.Stage > 1) { stage++; next = now + 7; } break;
            default: Pic("end"); log += "end, stage " + war.Stage + "\n"; next = now + 1; if (stage++ > 6) { Press("Menu"); End(); } break;
        }
    }
}

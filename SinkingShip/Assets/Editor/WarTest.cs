using System.IO;
using UnityEditor;
using UnityEngine;

/// Plays War by itself and writes down each wave. Result in the key "wt", ends with END.
/// WarTest.Run("orlandowar", 2, 4, 0): ship, allies, how fast, wave to start with (0 is the first). until: stop after this many waves. The waves have no end, so it stops there or when the ship is lost.
public static class WarTest
{
    static double next; static string log; static int errors, stage, shots; static float quick, worst; static int from, last; static string id; static int allies; static bool pics; static War war;
    public static void Run(string ship, int friends, float speed = 4, int wave = 0, bool pictures = false, int until = 40) { last = until; id = ship; allies = friends; quick = speed; from = wave; pics = pictures; stage = errors = shots = 0; next = 0; worst = 999; log = ship + "\n"; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; SessionState.SetString("wt", "running"); File.WriteAllText("Temp/wt.txt", "running"); }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { if (errors++ < 6) log += "ERROR " + m + " " + s.Split('\n')[0] + "\n"; } }
    static void End(string s) { log += s + ", errors " + errors + ", slowest " + worst.ToString("F0") + " fps END"; Time.timeScale = 1; SessionState.SetString("wt", log); File.WriteAllText("Temp/wt.txt", log); Application.logMessageReceived -= Heard; EditorApplication.update -= Tick; }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } double now = EditorApplication.timeSinceStartup; if (now < next) return; next = now + .25;
        if (stage == 0) { War.Begin(id == "mine" ? Ships.Mine[0] : Ships.Get(id), allies); War.Wave = from; stage = 1; next = now + 3; return; }
        if (stage == 1) { war = Object.FindFirstObjectByType<War>(); war.auto = true; stage = 2; next = now + .5; return; }
        if (!war) { End("war is gone"); return; } if (Time.timeScale != quick) Time.timeScale = quick; if (Time.smoothDeltaTime > 0) worst = Mathf.Min(worst, 1 / Time.smoothDeltaTime * Time.timeScale);
        if (pics && ++shots % 8 == 0 && shots < 1200) ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/war-play" + from + "-" + (shots / 8).ToString("00") + ".png"));
        SessionState.SetString("wt", log + war.log + "stage " + war.Stage + " wave " + (War.Wave + 1) + " hp " + war.hp.ToString("F0") + " foes " + war.foes.Count + " running"); if (war.Stage > 2 || War.Wave >= last) End(war.log + (war.Stage > 2 ? "LOST" : "STOPPED") + ", friends " + war.friends.Count + ", best " + Raid.Best);
    }
}

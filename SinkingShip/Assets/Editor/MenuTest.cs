using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// Goes from the menu to play and back with every ship named, with a picture of each menu, and writes down what is wrong. Result in the key "mt", ends with END.
public static class MenuTest
{
    static string[] ids; static int at, stage, errors; static double next; static string log; static Color sky; static float sun; static bool known;
    public static void Run(string names) { ids = names.Split(' '); at = stage = errors = 0; next = 0; log = ""; known = false; Application.runInBackground = true; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; SessionState.SetString("mt", "running"); }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception) { errors++; log += "ERROR " + m + "\n"; } }
    static Button Find(string n) { foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == n && b.gameObject.activeInHierarchy) return b; return null; }
    static void Wait(double s) { next = EditorApplication.timeSinceStartup + s; stage++; }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (EditorApplication.timeSinceStartup < next) return;
        if (at >= ids.Length) { SessionState.SetString("mt", log + "errors " + errors + " END"); EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; return; }
        var mist = Shader.GetGlobalVector("_Mist"); var all = new System.Collections.Generic.List<ShipPlan>(Ships.All); all.AddRange(Ships.Mine); var plan = all.Find(p => p.id.StartsWith(ids[at]));
        if (stage == 0) { if (plan == null) { log += ids[at] + " unknown\n"; at++; return; } Ships.Pick(plan); MainMenu.Open = true; Fleet.Again(); Wait(4.2); }
        else if (stage == 1) { log += plan.name + ": menu fog " + mist.x.ToString("F1") + ", Sandbox " + (Find("Sandbox") != null) + ", play buttons " + (Find("Attack button") || Find("Restart button") || Find("Menu button")) + ", fps " + (1 / Time.smoothDeltaTime).ToString("F0"); ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/menu-" + ids[at] + ".png")); Wait(.4); }
        else if (stage == 2) { Find("Sandbox").onClick.Invoke(); var s = Find("Sail"); if (!s) { log += " NO SAIL\n"; at++; stage = 0; return; } s.onClick.Invoke(); Wait(1.4); }
        else if (stage == 3)
        {
            var ship = Object.FindFirstObjectByType<Sinking>(); var l = Object.FindFirstObjectByType<Storm>().sun; bool same = !known || sky == RenderSettings.ambientSkyColor && Mathf.Abs(sun - l.intensity) < .001f; sky = RenderSettings.ambientSkyColor; sun = l.intensity; known = true;
            log += " | play fog " + mist.x.ToString("F1") + ", moored " + ship.Moored + ", ship " + Ships.Now.name + ", Attack " + (Find("Attack button") != null) + ", Menu " + (Find("Menu button") != null) + ", Sandbox gone " + (Find("Sandbox") == null) + ", light same " + same; Object.FindFirstObjectByType<Game>().Restart(); Wait(.4);
        }
        else if (stage == 4) { log += ", after Restart moored " + Object.FindFirstObjectByType<Sinking>().Moored + " fog " + mist.x; Find("Menu button").onClick.Invoke(); Wait(.8); }
        else { log += ", back in menu " + (MainMenu.Open && Find("Sandbox") != null) + "\n"; at++; stage = 0; }
    }
}

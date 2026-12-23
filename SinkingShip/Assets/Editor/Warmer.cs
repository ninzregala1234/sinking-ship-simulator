using System.Reflection;
using UnityEditor;
using UnityEngine;

/// Plays through everything with the picture settings of the web version and keeps a list of the shaders it needed, so the game can make them ready before it starts and does not stop for them later.
/// In Play mode: Warmer.Run(). Result in the key "warm", ends with END. It overwrites Assets/Game/Warm.shadervariants, also with shaders of Unity itself: keep only ours (see HANDOVER.md, Speed), or the colours of the web version change.
public static class Warmer
{
    const string Path_ = "Assets/Game/Warm.shadervariants"; static int at; static double next; static int was; static string log;
    // what to do | how many seconds to wait then
    static readonly string[] Steps = { "menu|4", "press Shipyard|2", "sail titanic|4", "hit 0|5", "hit 1|4", "hit 2|5", "hit 3|6", "hit 5|6", "rush 3|10", "sail liberty|3", "hit 6|5", "rush 3|9", "sail olympic|3", "hit 7|4", "rush 3|25", "press Dive button|4", "press Salvage button|3", "wait|85", "sail orlando2|3", "press Walk button|5", "sea titanic|3", "hit 4|14", "sea titanic|3", "hit 8|45", "sea titanic|3", "hit 9|16", "sail titanic|3", "hit 10|20",
        "war orlandowar 8 0|5", "auto|12", "war orlandowar 8 4|4", "auto|12", "war orlandowar 8 9|4", "auto|25", "war orlandowar 8 13|4", "auto|15", "menu|3", "voyage titanic|4", "press Greyhaven|1", "press Set sail|20", "menu|3", "story 0|8", "story 1|5", "story 2|5", "menu|3" };
    static object Call(string n, params object[] a) { return typeof(ShaderUtil).GetMethod(n, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, a); }
    public static void Run() { at = 0; next = 0; log = ""; was = QualitySettings.GetQualityLevel(); QualitySettings.SetQualityLevel(0, true); Application.runInBackground = true; Call("ClearCurrentShaderVariantCollection"); SessionState.SetString("warm", "running"); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; QualitySettings.SetQualityLevel(was, true); return; } if (EditorApplication.timeSinceStartup < next) return;
        log += " " + Call("GetCurrentShaderVariantCollectionVariantCount"); SessionState.SetString("warm", "step " + at + "/" + Steps.Length + log);
        if (at >= Steps.Length) { EditorApplication.update -= Tick; Call("SaveCurrentShaderVariantCollection", Path_); QualitySettings.SetQualityLevel(was, true); SessionState.SetString("warm", log + " END"); return; }
        var w = Steps[at++].Split('|'); if (w[0] != "wait") try { GameObject.Find("Probe").GetComponent<Probe>().Do(w[0]); } catch (System.Exception e) { log += " [" + w[0] + " " + e.Message + "]"; } next = EditorApplication.timeSinceStartup + double.Parse(w[1]);
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// Plays one big weather after the other and writes down what the ship did. WeatherTest.Run("titanic", "rogue-side rogue-bow typhoon-side typhoon-bow tsunami tsunami-sea").
/// Pictures go where Peek puts them: from the camera the player has. Speed: how fast time runs.
public static class WeatherTest
{
    static List<string> todo; static string ship, now, line; static int stage, errors; static float next, start, high, low, roll, pitch, most, shot, worst; static float speed; static bool shots;
    public static void Run(string ship_, string what, float speed_ = 2, bool shots_ = true)
    {
        ship = ship_; todo = new List<string>(what.Split(' ')); stage = 0; next = 0; speed = speed_; shots = shots_; SessionState.SetString("wt", ""); Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; if (errors < 4) line += " ERROR " + m + " " + s.Substring(0, Mathf.Min(300, s.Length)).Replace("\n", " "); } }
    static void Log(string s) { SessionState.SetString("wt", SessionState.GetString("wt", "") + s + "\n"); }
    static void Tick()
    {
        if (!Application.isPlaying || todo.Count == 0) { EditorApplication.update -= Tick; Application.logMessageReceived -= Heard; if (Application.isPlaying) Time.timeScale = 1; Log("END"); return; }
        if (Time.realtimeSinceStartup < next) return; now = todo[0]; var g = Object.FindAnyObjectByType<Game>();
        if (stage == 0) { errors = 0; line = ship + " " + now; Sinking.AtSea = now != "tsunami" && now != "typhoon-port" && now != "rogue-port"; Ships.Pick(ship == "mine" ? Ships.Mine[0] : Ships.All.Find(p => p.id == ship)); MainMenu.Open = false; Fleet.Again(); stage = 1; next = Time.realtimeSinceStartup + 4; return; }
        if (!g) return; var s = g.ship; Transform t = s.transform; float r = Mathf.DeltaAngle(0, t.eulerAngles.z), q = Mathf.DeltaAngle(0, t.eulerAngles.x);
        if (stage == 1)
        {
            high = low = roll = pitch = most = worst = 0; shot = 0; start = Time.time; Time.timeScale = speed; g.helm.Set(4); if (now.StartsWith("typhoon") && Sinking.AtSea) s.Ride.Steer(Mathf.DeltaAngle(s.Heading, 28 + (now.EndsWith("side") ? 90 : 180)));
            bool ok = g.others[(now.StartsWith("typhoon") ? Game.Typhoon : now.StartsWith("rogue") ? Game.Rogue : Game.Tsunami) - Game.Mine].Launch(Vector3.zero, true, 1); line += ok ? "" : " NOT STARTED"; stage = 2; return;
        }
        float time = Time.time - start; high = Mathf.Max(high, t.position.y); low = Mathf.Min(low, t.position.y - s.flood.y); if (Mathf.Abs(r) > Mathf.Abs(roll)) roll = r; if (Mathf.Abs(q) > Mathf.Abs(pitch)) pitch = q; most = Mathf.Max(most, s.flood.Average); if (time > 3) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        if (now == "rogue-bow" && Waves.giant != null) { Vector2 w = Waves.giant.way; float want = Mathf.Atan2(-w.x, -w.y) * Mathf.Rad2Deg; s.Ride.Steer(Mathf.Clamp(Mathf.DeltaAngle(s.Heading, want), -1, 1) * 2.1f * Time.deltaTime); }
        float every = now.StartsWith("typhoon") ? 14 : now.StartsWith("tsunami") ? 6 : 6.5f; if (shots && time > shot) { shot += every; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.temporaryCachePath, "wt_" + ship + "_" + now + "_" + time.ToString("000") + ".png")); line += "\n   " + time.ToString("F0") + "s y" + t.position.y.ToString("F0") + " roll " + r.ToString("F0") + " pitch " + q.ToString("F0") + " fill " + s.flood.Average.ToString("F2") + (Notice.Now != null ? " '" + Notice.Now + "'" : ""); }
        float end = now.StartsWith("typhoon") ? 165 : now == "tsunami" ? 80 : 75; if (time < end) return; int swim = 0; foreach (Crowd.Do d in new[] { Crowd.Do.Swim, Crowd.Do.Jump }) swim += g.crowd.Count(d);
        line += "\n   MOST: y " + low.ToString("F0") + ".." + high.ToString("F0") + " roll " + roll.ToString("F0") + " pitch " + pitch.ToString("F0") + " fill " + most.ToString("F2") + " holes " + s.Wounds + " funnels down " + s.FunnelsDown + " swimming " + swim + " hit " + s.flood.Hit + " held " + s.Held + " worst frame " + (worst * 1000).ToString("F0") + "ms";
        g.Restart(); bool clear = !Waves.Wild && Waves.swell == 0 && !s.Held && s.Ride.Stuck == 0 && Shader.GetGlobalVector("_Eye").x == 0 && Shader.GetGlobalVector("_Gale").z == 0; line += " | restart clean " + clear + " errors " + errors; Log(line); todo.RemoveAt(0); stage = 0; next = Time.realtimeSinceStartup + .5f;
    }
}

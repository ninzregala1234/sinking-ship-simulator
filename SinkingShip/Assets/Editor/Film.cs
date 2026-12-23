using System.IO;
using UnityEditor;
using UnityEngine;

/// One sheet of small pictures over time, to see how she breaks and sinks. Runs by itself while the game plays.
/// Film.Run("titanic", 7, new[]{2f,4f}, eye): weapon number, seconds after the hit (game time), eye: side, height, along, look at height, as parts of her length.
public static class Film
{
    static float[] times; static int at, weapon, gear; static float start, next; static string id, line; static Texture2D sheet; const int W = 640, H = 360, Cols = 3; static int stage, errors; static Vector4 eye;
    public static float dive = -1;                       // press Dive after so many seconds
    public static void Run(string ship, int what, float[] when, Vector4 from, int speed = 0)
    { id = ship; weapon = what; times = when; eye = from; gear = speed; at = stage = errors = 0; line = ""; next = 0; sheet = new Texture2D(W * Cols, H * ((when.Length + Cols - 1) / Cols), TextureFormat.RGB24, false); SessionState.SetString("film", ""); Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Heard(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; if (errors < 3) line += "\nERROR " + m + " " + s.Substring(0, Mathf.Min(300, s.Length)); } }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } if (Time.realtimeSinceStartup < next) return; var g = Object.FindAnyObjectByType<Game>(); if (!g) return;
        if (stage == 0) { if (id != "") Fleet.Sail(id == "mine" ? Ships.Mine[0] : Ships.All.Find(p => p.id == id)); stage = 1; next = Time.realtimeSinceStartup + 3; return; }
        var s = g.ship; if (stage == 1) { bool ok = weapon >= 2 ? g.others[weapon - 2].Launch(new Vector3(0, 0, Vessel.Half * .4f), true, 1) : weapon == 1 ? g.DropBomb(new Vector3(0, 0, 0)) : weapon == 0 && g.Fire(new Vector3(0, 0, Vessel.Half * .5f)); line += "go " + ok; start = Time.time; g.SetSpeed(gear); stage = 2; return; }
        float t = Time.time - start; if (dive >= 0 && t > dive) { OrbitCamera.Dive = true; dive = -1; } if (at < times.Length) { if (t >= times[at]) { Shot(s, t); at++; } return; }
        SessionState.SetString("film", line + "\nerrors " + errors + " END"); string root = Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName; File.WriteAllBytes(Path.Combine(root, "pictures/check/film.jpg"), sheet.EncodeToJPG(82)); EditorApplication.update -= Tick; Application.logMessageReceived -= Heard;
    }
    static void Shot(Sinking s, float t)
    {
        var c = Camera.main; float L = Vessel.Half * 2; Vector3 p0 = c.transform.position; Quaternion q0 = c.transform.rotation;
        if (!OrbitCamera.Dive) { Vector3 m = s.Middle + s.FlatDir(0, eye.z * L); c.transform.position = m + s.FlatDir(eye.x * L, 0) + Vector3.up * eye.y * L; c.transform.LookAt(m + Vector3.up * eye.w * L); }
        var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), at % Cols * W, sheet.height - H * (at / Cols + 1)); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt); c.transform.SetPositionAndRotation(p0, q0);
        line += "\n" + t.ToString("F0") + "s"; foreach (var p in s.flood.parts) line += " | y " + p.y.ToString("F0") + " tip " + p.pitch.ToString("F0") + " list " + p.list.ToString("F0") + " along " + p.along.ToString("F0") + " full " + p.Average.ToString("F2") + " touch " + p.touch; line += " fps " + (1 / Time.smoothDeltaTime * Time.timeScale).ToString("F0") + " under " + OrbitCamera.Under;
    }
}

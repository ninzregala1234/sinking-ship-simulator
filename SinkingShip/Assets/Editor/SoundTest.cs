using UnityEditor;
using UnityEngine;

/// Adds up what every AudioSource plays right now, from the sound files themselves, so it works with the PC muted. Run while a mode plays; result in the key "snd": the loudest moment and how much of the time it is over the limit of 1 (that is the harsh noise).
public static class SoundTest
{
    static readonly System.Collections.Generic.Dictionary<AudioClip, float[]> data = new System.Collections.Generic.Dictionary<AudioClip, float[]>(); static double end; static float peak; static long over, all; static string at; static float[] mix = new float[1024];
    public static void Run(float seconds) { end = EditorApplication.timeSinceStartup + seconds; peak = 0; over = all = 0; at = ""; SessionState.SetString("snd", "running"); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!Application.isPlaying || EditorApplication.timeSinceStartup > end) { EditorApplication.update -= Tick; SessionState.SetString("snd", "peak " + peak.ToString("F2") + ", over the limit " + (100f * over / Mathf.Max(1, all)).ToString("F2") + " %, loudest with: " + at + " END"); return; }
        System.Array.Clear(mix, 0, mix.Length); string who = "";
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (!s.isPlaying || s.volume < .004f) continue; var c = s.clip; float[] d; if (!data.TryGetValue(c, out d)) { d = new float[c.samples * c.channels]; c.GetData(d, 0); data[c] = d; }
            int p = s.timeSamples; who += c.name + " " + s.volume.ToString("F2") + ", "; for (int i = 0; i < mix.Length; i++) { int k = (p + (int)(i * s.pitch)) * c.channels; if (k < d.Length) mix[i] += d[k] * s.volume; }
        }
        foreach (var m in mix) { float a = Mathf.Abs(m); all++; if (a > 1) over++; if (a > peak) { peak = a; at = who; } }
    }
}

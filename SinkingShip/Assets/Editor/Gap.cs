using UnityEditor;
using UnityEngine;

/// Splits her, waits, stops the clock and takes three pictures into the break.
public static class Gap
{
    static float wait, start; static bool gone;
    public static void Run(float after) { wait = after; gone = false; SessionState.SetString("gap", ""); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } var g = Object.FindAnyObjectByType<Game>(); if (!g) return; var s = g.ship; if (!gone) { gone = true; Time.timeScale = 1; g.others[5].Launch(Vector3.zero, true, 1); start = Time.time; return; }
        if (Time.time - start < wait) return; EditorApplication.update -= Tick; Time.timeScale = 0; g.effects.Clear(); float c = Vessel.Cut, B = Vessel.Beam, H = Vessel.DeckHigh; var f = s.transform; var a = s.Body(c - 1);
        Peek.World("gap", new[] { f.TransformPoint(new Vector3(B * 1.5f, H * .9f, c - B * 1.7f)), a.TransformPoint(new Vector3(B * 1.5f, H * .8f, c + B * 1.7f)), f.TransformPoint(new Vector3(B * .3f, H * .62f, c - 6.5f)) }, new[] { f.TransformPoint(new Vector3(-1, H * .33f, c + 1)), a.TransformPoint(new Vector3(-1, H * .33f, c - 1)), f.TransformPoint(new Vector3(-B * .1f, H * .42f, c + 6)) }, 45);
        string d = System.IO.Directory.GetParent(System.IO.Directory.GetParent(Application.dataPath).FullName).FullName + "/pictures/check/"; var t = new Texture2D(980, 1380, TextureFormat.RGB24, false); var p = new Texture2D(2, 2);
        for (int i = 0; i < 3; i++) { p.LoadImage(System.IO.File.ReadAllBytes(d + "gap-" + i + ".png")); var rt = RenderTexture.GetTemporary(980, 460); Graphics.Blit(p, rt); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 980, 460), 0, 1380 - 460 * (i + 1)); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); }
        System.IO.File.WriteAllBytes(d + "gap.jpg", t.EncodeToJPG(88)); Time.timeScale = 1; SessionState.SetString("gap", "END");
    }
}
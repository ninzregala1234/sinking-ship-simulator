using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Pictures in the 1st person view on one sheet, key ps. Each place: level (99 = open deck), x, z, yaw, tip. The buttons are not in them.
public static class PersonSheet
{
    static float[] f; static int at, wait; static Texture2D t; static string file; const int W = 700, H = 486;
    public static void Run(string name, params float[] places) { f = places; file = name; at = wait = 0; int n = f.Length / 5; t = new Texture2D(W * 2, H * ((n + 1) / 2), TextureFormat.RGB24, false); SessionState.SetString("ps", ""); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    /// Six pictures while something happens to the ship, every few seconds of game time, until the normal view comes back. Notes in key ps.
    static float every, due, began; 
    public static void Film(string name, float seconds) { file = name; every = seconds; at = 0; began = Time.time; due = began + 1; t = new Texture2D(W * 2, H * 3, TextureFormat.RGB24, false); SessionState.SetString("ps", ""); EditorApplication.update -= Roll; EditorApplication.update += Roll; }
    static void Roll()
    {
        var w = Object.FindAnyObjectByType<Walker>(); if (!Application.isPlaying || !w) { EditorApplication.update -= Roll; return; } if (at < 6 && Walker.On && Time.time < due) return;
        if (at >= 6 || !Walker.On) { EditorApplication.update -= Roll; File.WriteAllBytes(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName + "/pictures/check/" + file + ".jpg", t.EncodeToJPG(85)); SessionState.SetString("ps", SessionState.GetString("ps", "") + (Walker.On ? "still on board" : w.why + ", back to normal view at " + (Time.time - began).ToString("F0") + " s, orbit camera " + Camera.main.GetComponent<OrbitCamera>().enabled + " view " + Camera.main.fieldOfView) + " END"); return; }
        due += every; Grab(); Vector3 p = w.ship.World(w.Feet); SessionState.SetString("ps", SessionState.GetString("ps", "") + (Time.time - began).ToString("F0") + " s feet " + w.Feet + " height " + p.y.ToString("F1") + " water " + w.Level(w.Feet.z).ToString("F1") + " pitch " + w.ship.flood.Tip(w.Feet.z).ToString("F0") + " lamp " + w.ship.inner.Lit.ToString("F1") + "\n"); at++;
    }
    static void Grab() { var c = Camera.main; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), at % 2 * W, t.height - H * (at / 2 + 1)); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt); }
    static void Tick()
    {
        var w = Object.FindAnyObjectByType<Walker>(); if (!Application.isPlaying || !w || !Walker.On) { EditorApplication.update -= Tick; SessionState.SetString("ps", "STOPPED at " + at + " END"); return; }
        if (at * 5 + 4 >= f.Length) { EditorApplication.update -= Tick; File.WriteAllBytes(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName + "/pictures/check/" + file + ".jpg", t.EncodeToJPG(85)); SessionState.SetString("ps", SessionState.GetString("ps", "") + "END"); return; }
        int o = at * 5; if (wait++ == 0) { if (f[o] > 90) w.PutOutside(f[o + 1], f[o + 2], f[o + 3]); else { var l = Interior.levels.Find(x => x.k == (int)f[o]); if (l == null) { at++; wait = 0; return; } w.PutInside(l, f[o + 1], f[o + 2], f[o + 3]); } w.tip = f[o + 4]; return; }
        if (wait < 45) return; wait = 0; var c = Camera.main; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), at % 2 * W, t.height - H * (at / 2 + 1)); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt);
        SessionState.SetString("ps", SessionState.GetString("ps", "") + w.Feet + (w.Indoors ? " in" : " out") + " | "); at++;
    }
}

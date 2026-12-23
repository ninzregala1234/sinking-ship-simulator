using System.IO;
using UnityEditor;
using UnityEngine;

/// True game pictures from any place: moves the real camera, waits a few frames, saves what the screen shows.
public static class Snap
{
    static Vector3[] from, to; static string name; static int at, wait; static float fov, old;
    public static void Take(string n, Vector3[] f, Vector3[] t, float view = 45) { from = f; to = t; fov = view; name = n; at = 0; wait = 0; old = Camera.main.fieldOfView; Camera.main.GetComponent<OrbitCamera>().enabled = false; SessionState.SetString("snap", ""); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } var c = Camera.main;
        if (at >= from.Length) { c.fieldOfView = old; c.GetComponent<OrbitCamera>().enabled = true; EditorApplication.update -= Tick; SessionState.SetString("snap", "END"); return; }
        c.transform.position = from[at]; c.transform.LookAt(to[at]); c.fieldOfView = fov; wait++;
        if (wait == 5) ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "pictures/check/" + name + "-" + at + ".png"), 1);
        if (wait > 9) { wait = 0; at++; }
    }
}

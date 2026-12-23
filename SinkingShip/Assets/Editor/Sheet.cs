using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Pictures from inside the ship on one sheet, as somebody standing there would see it. Ship space; loads only the rooms near each eye.
public static class Sheet
{
    static List<Vector3> from, to; static int at, wait; static Texture2D t; const int W = 800, H = 450;
    public static void Inside(params float[] f) { from = new List<Vector3>(); to = new List<Vector3>(); for (int i = 0; i + 5 < f.Length; i += 6) { from.Add(new Vector3(f[i], f[i + 1], f[i + 2])); to.Add(new Vector3(f[i + 3], f[i + 4], f[i + 5])); } at = wait = 0; t = new Texture2D(W * 2, H * ((from.Count + 1) / 2), TextureFormat.RGB24, false); SessionState.SetString("sheet", ""); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } var s = Object.FindAnyObjectByType<Sinking>(); if (at >= from.Count) { s.inner.eye = null; string root = Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName; File.WriteAllBytes(Path.Combine(root, "pictures/check/sheet.jpg"), t.EncodeToJPG(85)); SessionState.SetString("sheet", SessionState.GetString("sheet", "") + "END"); EditorApplication.update -= Tick; return; }
        s.inner.eye = from[at]; if (++wait < 30 || !s.inner.Ready) return; wait = 0; var c = Camera.main; float near = c.nearClipPlane, fov = c.fieldOfView; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; c.nearClipPlane = .08f; c.fieldOfView = 62; c.transform.position = s.World(from[at]); c.transform.rotation = Quaternion.LookRotation(s.World(to[at]) - s.World(from[at]), s.Body(from[at].z).up);
        var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), at % 2 * W, t.height - H * (at / 2 + 1)); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt); c.nearClipPlane = near; c.fieldOfView = fov; c.transform.SetPositionAndRotation(p, q); int tris = 0; foreach (var r in s.GetComponentsInChildren<MeshFilter>()) if (r.name.StartsWith("Rooms ") && r.sharedMesh) tris += (int)r.sharedMesh.GetIndexCount(0) / 3; SessionState.SetString("sheet", SessionState.GetString("sheet", "") + s.inner.Pieces + " pieces " + tris + " triangles | "); at++;
    }
}
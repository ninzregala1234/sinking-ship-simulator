using System.IO;
using UnityEngine;

/// Takes pictures from any place while the game runs, without moving the play camera for long.
public static class Peek
{
    /// from, to: ship space (tips with her) or, with flat, level with the sea.
    public static void At(string name, Vector3[] from, Vector3[] to, float fov = 38, bool flat = false)
    {
        var s = Object.FindAnyObjectByType<Sinking>(); var f = new Vector3[from.Length]; var t = new Vector3[from.Length];
        for (int i = 0; i < from.Length; i++) { f[i] = flat ? s.Flat(from[i].x, from[i].z) + Vector3.up * from[i].y : s.transform.TransformPoint(from[i]); t[i] = flat ? s.Flat(to[i].x, to[i].z) + Vector3.up * to[i].y : s.transform.TransformPoint(to[i]); }
        World(name, f, t, fov);
    }
    public static void World(string name, Vector3[] from, Vector3[] to, float fov = 38)
    {
        var c = Camera.main; var o = c.GetComponent<OrbitCamera>(); o.enabled = false; float old = c.fieldOfView; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; c.fieldOfView = fov; var crowd = Object.FindAnyObjectByType<Crowd>(); var draw = typeof(Crowd).GetMethod("Draw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = 0; i < from.Length; i++)
        {
            c.transform.position = from[i]; c.transform.LookAt(to[i]); if (crowd) draw.Invoke(crowd, null); var rt = new RenderTexture(1960, 920, 24) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
            var t = new Texture2D(1960, 920, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1960, 920), 0, 0); File.WriteAllBytes(Path.Combine(Application.dataPath, "../../pictures/check/" + name + "-" + i + ".png"), t.EncodeToPNG()); c.targetTexture = null; RenderTexture.active = null; Object.Destroy(rt); Object.Destroy(t);
        }
        c.fieldOfView = old; c.transform.SetPositionAndRotation(p, q); o.enabled = true;
    }
    /// Close by one person, to look at the body.
    public static void Person(string name, params int[] who)
    {
        var s = Object.FindAnyObjectByType<Sinking>(); var c = Object.FindAnyObjectByType<Crowd>(); var f = new Vector3[who.Length]; var t = new Vector3[who.Length];
        for (int i = 0; i < who.Length; i++) { var p = c.all[who[i]]; Vector3 w = s.transform.TransformPoint(p.at); t[i] = w + Vector3.up * .95f; f[i] = t[i] + Quaternion.Euler(0, p.yaw + s.Heading + 28, 0) * Vector3.forward * 4 + Vector3.up * .7f; }
        World(name, f, t, 34);
    }
}

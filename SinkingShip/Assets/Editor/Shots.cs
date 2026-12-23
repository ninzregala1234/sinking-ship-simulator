using System.IO;
using UnityEngine;

/// Takes preview pictures from set places while the game runs. "name yaw tilt distance" per picture.
public static class Shots
{
    public static string Take(params string[] list)
    {
        var c = Camera.main; var o = c.GetComponent<OrbitCamera>(); o.enabled = false; string dir = "../pictures/check/"; Directory.CreateDirectory(dir);
        foreach (var l in list)
        {
            var p = l.Split(' '); var at = new Vector3(0, 14, 0);
            c.transform.position = at + Quaternion.Euler(float.Parse(p[2]), float.Parse(p[1]), 0) * new Vector3(0, 0, -float.Parse(p[3])); c.transform.LookAt(at);
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; c.targetTexture = rt; c.Render();
            RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
            RenderTexture.active = null; c.targetTexture = null; File.WriteAllBytes(dir + p[0] + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); rt.Release();
        }
        o.enabled = true; var s = GameObject.Find("Ship").transform;
        return "time " + Time.time + " ship y " + s.position.y + " rot " + s.eulerAngles;
    }
}

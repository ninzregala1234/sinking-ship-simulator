using UnityEngine;

/// A clean side picture of a ship with nothing behind her, bow to the right. The same scale for every ship.
public static class Portrait
{
    public const float Dots = 2, Under = 2.5f;       // dots for each metre, and how much shows below the waterline
    const int Layer = 31;
    public static Texture2D Take(Transform ship, float length, float high)
    {
        var parts = ship.GetComponentsInChildren<Transform>(); var old = new int[parts.Length]; for (int i = 0; i < parts.Length; i++) { old[i] = parts[i].gameObject.layer; parts[i].gameObject.layer = Layer; }
        float wide = length * 1.03f, tall = high + Under; int w = Mathf.CeilToInt(wide * Dots), h = Mathf.CeilToInt(tall * Dots); var g = new GameObject("Portrait camera"); var c = g.AddComponent<Camera>(); c.enabled = false; c.orthographic = true; c.orthographicSize = tall * .5f; c.aspect = wide / tall; c.cullingMask = 1 << Layer; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0, 0, 0, 0); c.allowHDR = false; c.nearClipPlane = 1; c.farClipPlane = 300;
        g.transform.SetPositionAndRotation(ship.TransformPoint(new Vector3(120, tall * .5f - Under, 0)), ship.rotation * Quaternion.Euler(0, -90, 0));
        int big = w * 2 <= 4096 ? 2 : 1; var rt = RenderTexture.GetTemporary(w * big, h * big, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); rt.filterMode = FilterMode.Bilinear; c.targetTexture = rt; c.Render(); var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, small);
        var was = RenderTexture.active; RenderTexture.active = small; var t = new Texture2D(w, h, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); var px = t.GetPixels32(); for (int i = 0; i < px.Length; i++) { int k = px[i].a; if (k > 0 && k < 255) { px[i].r = (byte)Mathf.Min(255, px[i].r * 255 / k); px[i].g = (byte)Mathf.Min(255, px[i].g * 255 / k); px[i].b = (byte)Mathf.Min(255, px[i].b * 255 / k); } } t.SetPixels32(px); t.wrapMode = TextureWrapMode.Clamp; t.Apply(true, false);
        RenderTexture.active = was; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(small); Object.DestroyImmediate(g); for (int i = 0; i < parts.Length; i++) parts[i].gameObject.layer = old[i]; return t;
    }
}

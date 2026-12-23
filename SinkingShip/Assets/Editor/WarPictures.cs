using System.IO;
using UnityEditor;
using UnityEngine;

/// Draws the buttons and icons of War mode with sums (own work): white icons from thick lines, round button backs.
public static class WarPictures
{
    const string Dir = "Assets/Game/"; const int S = 192;
    public static readonly string[] Icons = { "Laser", "Guns", "Rockets", "Torpedo", "Minigun", "Depth", "Shield", "Clock", "Repair", "List", "Dive" };
    /// Lines of: from x, y, to x, y, half thickness. The picture is 0 to 100 wide and high. A minus thickness cuts away.
    static readonly float[][] Lines = {
        new float[] { 12, 42, 46, 50, 9, 40, 49, 52, 51, 13, 66, 55, 94, 61, 2.6f, 64, 64, 86, 80, 2.6f, 66, 46, 88, 38, 2.6f, 18, 24, 34, 24, 5, 26, 26, 28, 42, 5 },
        new float[] { 24, 38, 46, 38, 15, 46, 47, 92, 62, 4.6f, 48, 34, 95, 49, 4.6f, 12, 17, 58, 17, 4.5f },
        new float[] { 34, 34, 70, 70, 9.5f, 70, 70, 84, 84, 4.5f, 28, 28, 14, 32, 4, 28, 28, 32, 14, 4, 30, 30, 20, 20, 5, 56, 42, 42, 56, -1.8f },
        new float[] { 26, 52, 80, 52, 10.5f, 14, 52, 26, 52, 4, 14, 38, 14, 66, 4, 66, 41, 66, 63, -1.8f, 8, 26, 30, 26, 2.6f, 42, 26, 66, 26, 2.6f, 78, 26, 92, 26, 2.6f },
        new float[] { 24, 50, 34, 50, 16, 34, 62, 92, 62, 4, 34, 50, 92, 50, 4, 34, 38, 92, 38, 4, 78, 34, 78, 66, 3.4f, 22, 34, 14, 18, 6 },
        new float[] { 34, 74, 66, 74, 9, 34, 50, 66, 50, 13, 34, 36, 66, 36, 11, 24, 62, 76, 62, -1.9f, 24, 44, 76, 44, -1.9f, 26, 12, 34, 16, 2.6f, 46, 14, 54, 10, 2.6f, 66, 16, 74, 12, 2.6f },
        new float[] { 30, 76, 70, 76, 9, 30, 56, 70, 56, 9, 32, 66, 68, 66, 10, 36, 42, 64, 42, 10, 44, 28, 56, 28, 8, 50, 18, 50, 24, 4, 50, 34, 50, 72, -2.6f, 34, 58, 66, 58, -2.6f },
        new float[] { 50, 50, 50, 50, 38, 50, 50, 50, 50, -29, 50, 50, 50, 70, 4, 50, 50, 64, 42, 4 },
        new float[] { 24, 24, 62, 62, 8, 66, 66, 68, 68, 18, 72, 72, 90, 90, -9, 24, 24, 24, 24, -3.4f },
        new float[] { 24, 72, 76, 72, 5, 24, 50, 76, 50, 5, 24, 28, 76, 28, 5 },
        new float[] { 50, 92, 50, 44, 5.5f, 50, 42, 32, 60, 5.5f, 50, 42, 68, 60, 5.5f, 12, 22, 25, 29, 3.4f, 25, 29, 38, 22, 3.4f, 38, 22, 50, 29, 3.4f, 50, 29, 62, 22, 3.4f, 62, 22, 75, 29, 3.4f, 75, 29, 88, 22, 3.4f } };

    static float Far(float x, float y, float ax, float ay, float bx, float by) { Vector2 p = new Vector2(x - ax, y - ay), b = new Vector2(bx - ax, by - ay); float t = Mathf.Clamp01(Vector2.Dot(p, b) / Mathf.Max(.0001f, b.sqrMagnitude)); return (p - b * t).magnitude; }
    static void Save(string n, int w, int h, System.Func<float, float, Color> f) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, f(x + .5f, y + .5f)); File.WriteAllBytes(Dir + n + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(Dir + n + ".png"); }
    static void Round(string n, Color c) { Save(n, 256, 256, (x, y) => { float r = new Vector2(x - 128, y - 128).magnitude, k = 1.16f - .34f * Mathf.Clamp01(new Vector2(x - 104, y - 178).magnitude / 190); Color q = Color.Lerp(c * k, new Color(.96f, .95f, .92f), Mathf.Clamp01(r - 113)); q.a = Mathf.Clamp01(121 - r); if (r > 120.5f) return new Color(0, 0, 0, .30f * Mathf.Clamp01((127 - r) / 7)); return q; }); }

    public static void Make()
    {
        for (int k = 0; k < Icons.Length; k++) { var l = Lines[k]; Save("War_" + Icons[k], S, S, (x, y) => { float a = 0, u = x * 100 / S, w = y * 100 / S; for (int i = 0; i < l.Length; i += 5) { float half = Mathf.Abs(l[i + 4]), s = Mathf.Clamp01((half - Far(u, w, l[i], l[i + 1], l[i + 2], l[i + 3])) * S / 100 + .5f); a = l[i + 4] > 0 ? Mathf.Max(a, s) : Mathf.Min(a, 1 - s); } return new Color(1, 1, 1, a); }); }
        Round("War_Gold", new Color(.86f, .56f, .12f)); Round("War_Slate", new Color(.21f, .28f, .34f)); Round("War_Blue", new Color(.11f, .40f, .55f)); Save("War_Disc", 96, 96, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(47.5f - new Vector2(x - 48, y - 48).magnitude)));
        Save("War_Level", 96, 64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(9 - Mathf.Min(Far(x, y, 14, 16, 48, 48), Far(x, y, 48, 48, 82, 16)))));
    }
    public static Sprite Get(string n, bool stretch = false)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + n + ".png"); ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.textureCompression = stretch ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; if (stretch) { ti.spriteBorder = Vector4.one * 47; var s = new TextureImporterSettings(); ti.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(s); } ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(Dir + n + ".png");
    }
}

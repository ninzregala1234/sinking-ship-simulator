using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Reads the real people made in Blender (Game/People) and packs many copies of each into one mesh.
public static class FolkModels
{
    [StructLayout(LayoutKind.Sequential)] struct Dot { public Vector3 p; public Color32 n; public ushort u, v; public Color32 k, bone, weight; }
    static readonly VertexAttributeDescriptor[] Form = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.UNorm8, 4) };
    static byte S(float f) { return unchecked((byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 127)); }
    static Mesh Save(string name, List<Dot> one, List<int> tri, int copies)
    {
        var all = new Dot[one.Count * copies]; var t = new int[tri.Count * copies]; for (int c = 0; c < copies; c++) { for (int i = 0; i < one.Count; i++) { var d = one[i]; d.k.b = (byte)c; all[c * one.Count + i] = d; } for (int i = 0; i < tri.Count; i++) t[c * tri.Count + i] = tri[i] + c * one.Count; }
        var m = new Mesh { name = name }; m.SetVertexBufferParams(all.Length, Form); m.SetVertexBufferData(all, 0, 0, all.Length); m.SetIndexBufferParams(t.Length, all.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16);
        if (all.Length > 65000) m.SetIndexBufferData(t, 0, 0, t.Length); else { var s = new ushort[t.Length]; for (int i = 0; i < t.Length; i++) s[i] = (ushort)t[i]; m.SetIndexBufferData(s, 0, 0, s.Length); }
        m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, t.Length), MeshUpdateFlags.DontRecalculateBounds); m.bounds = new Bounds(Vector3.up, Vector3.one * 4); string path = "Assets/Game/" + name + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return m;
    }
    /// Three detail levels of one kind of person: close, middle, far.
    public static Mesh[] Read(string who, int[] copies)
    {
        var made = new Mesh[3];
        using (var r = new BinaryReader(File.OpenRead("Assets/Game/People/" + who + ".bytes")))
        {
            int levels = r.ReadInt32();
            for (int l = 0; l < levels; l++)
            {
                int n = r.ReadInt32(), q = r.ReadInt32(); var d = new Dot[n]; for (int i = 0; i < n; i++) d[i].p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < n; i++) d[i].n = new Color32(S(r.ReadSingle()), S(r.ReadSingle()), S(r.ReadSingle()), 0);
                for (int i = 0; i < n; i++) { d[i].u = (ushort)(Mathf.Clamp01(r.ReadSingle()) * 65535); d[i].v = (ushort)(Mathf.Clamp01(r.ReadSingle()) * 65535); }
                for (int i = 0; i < n; i++) d[i].k = new Color32((byte)r.ReadInt32(), (byte)r.ReadInt32(), 0, 0);
                for (int i = 0; i < n; i++) d[i].bone = new Color32((byte)r.ReadInt32(), (byte)r.ReadInt32(), (byte)r.ReadInt32(), (byte)r.ReadInt32());
                for (int i = 0; i < n; i++) { float a = r.ReadSingle(), b = r.ReadSingle(), c = r.ReadSingle(); r.ReadSingle(); int x = Mathf.RoundToInt(a * 255), y = Mathf.RoundToInt(b * 255), z = Mathf.RoundToInt(c * 255); d[i].weight = new Color32((byte)x, (byte)y, (byte)z, (byte)Mathf.Max(0, 255 - x - y - z)); }
                var t = new List<int>(); for (int i = 0; i < q * 3; i++) t.Add(r.ReadInt32()); made[l] = Save("People_" + who + "_" + l, new List<Dot>(d), t, copies[l]);
            }
        }
        return made;
    }
    /// All movements of all kinds in one picture: three dots for every bone, one line for every moment.
    public static Texture2D Moves(string[] who, int rows)
    {
        int w = 66; var all = new ushort[w * who.Length * rows * 4];
        for (int k = 0; k < who.Length; k++) { var b = File.ReadAllBytes("Assets/Game/People/" + who[k] + "_moves.bytes"); if (b.Length != w * rows * 8) throw new System.Exception(who[k] + " moves " + b.Length); for (int y = 0; y < rows; y++) System.Buffer.BlockCopy(b, y * w * 8, all, (y * who.Length + k) * w * 8, w * 8); }
        var t = new Texture2D(w * who.Length, rows, TextureFormat.RGBAHalf, false, true) { name = "People_Moves", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t.SetPixelData(all, 0); t.Apply(false, false); AssetDatabase.DeleteAsset("Assets/Game/People_Moves.asset"); AssetDatabase.CreateAsset(t, "Assets/Game/People_Moves.asset"); return t;
    }
    public static Texture2D Look(string who)
    {
        string p = "Assets/Game/People/" + who + ".png"; AssetDatabase.ImportAsset(p); var i = (TextureImporter)AssetImporter.GetAtPath(p);
        if (i.anisoLevel != 2 || i.maxTextureSize != 1024) { i.maxTextureSize = 1024; i.alphaIsTransparency = false; i.sRGBTexture = true; i.anisoLevel = 2; i.mipmapEnabled = true; i.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    /// The port's photo stacks and its real pieces.
    static Texture Stack(string name, int columns, int rows, int max)
    {
        string p = "Assets/Game/Port/" + name + ".png"; AssetDatabase.ImportAsset(p); var i = (TextureImporter)AssetImporter.GetAtPath(p);
        if (i.textureShape != TextureImporterShape.Texture2DArray || i.maxTextureSize != max) { var s = new TextureImporterSettings(); i.ReadTextureSettings(s); s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = columns; s.flipbookRows = rows; s.wrapMode = TextureWrapMode.Repeat; s.sRGBTexture = true; s.alphaIsTransparency = false; s.mipmapEnabled = true; s.aniso = 4; i.SetTextureSettings(s); i.maxTextureSize = max; i.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2DArray>(p);
    }
    public static void Harbour(Port port, Material look)
    {
        look.SetTexture("_Walls", Stack("Walls", 4, 2, 4096)); look.SetTexture("_Kit", Stack("Kit", 4, 3, 2048)); var n = new[] { "Wall", "Crate", "Chest", "Barrel", "Truck", "Lamp", "Ring" }; port.bits = new TextAsset[n.Length]; for (int i = 0; i < n.Length; i++) port.bits[i] = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Port/" + n[i] + ".bytes");
    }
    public static Mesh Oar(Mesh old, int copies)
    {
        var v = old.vertices; var n = old.normals; var t = old.triangles; int c = v.Length / copies; var one = new List<Dot>(); for (int i = 0; i < c; i++) one.Add(new Dot { p = v[i], n = new Color32(S(n[i].x), S(n[i].y), S(n[i].z), 0), k = new Color32(9, 0, 0, 0), weight = new Color32(255, 0, 0, 0) });
        var tri = new List<int>(); for (int i = 0; i < t.Length / copies; i++) tri.Add(t[i]); return Save("People_Oar", one, tri, copies);
    }
}

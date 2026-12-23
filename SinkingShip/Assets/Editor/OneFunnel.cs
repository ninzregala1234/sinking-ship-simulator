using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// In the Titanic model the shell of the last funnel is a piece of the stern, and Funnel_4 holds only its pipes and ladder. So the shell stayed up when the funnel fell.
/// This makes a stern without the shell and a Funnel_4 with it (its stays go to Funnel_4_Wires). GameBuilder puts the three on the ship.
public static class OneFunnel
{
    const string Model = "Assets/Ship/Titanic.fbx", Dir = "Assets/Ship/"; static readonly string[] Names = { "Hull_Stern", "Funnel_4", "Funnel_4_Wires" }; public static string Report = "";
    static string File(string n) { return Dir + n + ".asset"; }
    public static void Fit(GameObject ship)
    {
        foreach (var n in Names) if (!AssetDatabase.LoadAssetAtPath<Mesh>(File(n))) { Make(); break; }
        foreach (var f in ship.GetComponentsInChildren<MeshFilter>(true)) if (System.Array.IndexOf(Names, f.name) >= 0) { f.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(File(f.name)); EditorUtility.SetDirty(f); }
    }
    public static void Make()
    {
        var im = (ModelImporter)AssetImporter.GetAtPath(Model); bool was = im.isReadable; if (!was) { im.isReadable = true; im.SaveAndReimport(); } Report = "";
        try
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Model); var part = new Dictionary<string, MeshFilter>(); foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) part[f.name] = f;
            var stern = part[Names[0]]; var src = stern.sharedMesh; Matrix4x4 to = go.transform.worldToLocalMatrix * stern.transform.localToWorldMatrix;
            // pieces that hang together
            var v = src.vertices; var id = new int[v.Length]; var seen = new Dictionary<Vector3Int, int>(); for (int i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); var k = Vector3Int.RoundToInt(v[i] * 200); int j; if (!seen.TryGetValue(k, out j)) seen[k] = j = i; id[i] = j; }
            System.Func<int, int> root = i => { while (id[i] != i) i = id[i] = id[id[i]]; return i; }; for (int s = 0; s < src.subMeshCount; s++) { var t = src.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) for (int k = 1; k < 3; k++) { int a = root(t[i]), b = root(t[i + k]); if (a != b) id[a] = b; } }
            var box = new Dictionary<int, Bounds>(); for (int i = 0; i < v.Length; i++) { int r = root(i); Bounds b; if (box.TryGetValue(r, out b)) { b.Encapsulate(v[i]); box[r] = b; } else box[r] = new Bounds(v[i], Vector3.zero); }
            var hit = new HashSet<int>(); foreach (var p in box) { var b = p.Value; if (Mathf.Abs(b.center.x) < 1 && b.max.y > 36 && b.max.y < 42 && b.min.y > 17 && b.center.z > -50 && b.center.z < -40 && b.size.x < 24 && b.size.z < 20) hit.Add(p.Key); }

            var keep = Object.Instantiate(src); var shell = new List<int>(); var stays = new List<int>();
            for (int s = 0; s < src.subMeshCount; s++) { var t = src.GetTriangles(s); var l = new List<int>(); for (int i = 0; i < t.Length; i += 3) { var into = l; if (hit.Contains(root(t[i]))) { bool near = true; for (int k = 0; k < 3; k++) near &= Mathf.Abs(v[t[i + k]].x) < 3.6f; into = near ? shell : stays; } for (int k = 0; k < 3; k++) into.Add(t[i + k]); } keep.SetTriangles(l, s); }
            Report = "shell " + shell.Count / 3 + " stays " + stays.Count / 3; if (shell.Count == 0) throw new System.Exception("funnel shell not found in the stern"); Save(keep, Names[0]); Join(part[Names[1]], stern, shell); Join(part[Names[2]], stern, stays); AssetDatabase.SaveAssets();
        }
        finally { if (!was) { im.isReadable = false; im.SaveAndReimport(); } }
    }
    static void Join(MeshFilter f, MeshFilter stern, List<int> tris)
    {
        var bit = Object.Instantiate(stern.sharedMesh); bit.subMeshCount = 1; bit.SetTriangles(tris, 0); bit.Optimize(); var m = new Mesh();
        m.CombineMeshes(new[] { new CombineInstance { mesh = f.sharedMesh, transform = Matrix4x4.identity }, new CombineInstance { mesh = bit, transform = f.transform.worldToLocalMatrix * stern.transform.localToWorldMatrix } }, true, true); Report += "\n" + f.name + " " + m.vertexCount + " " + m.bounds; Save(m, f.name); Object.DestroyImmediate(bit);
    }
    static void Save(Mesh m, string name) { m.name = name; m.Optimize(); m.UploadMeshData(true); AssetDatabase.DeleteAsset(File(name)); AssetDatabase.CreateAsset(m, File(name)); }
}

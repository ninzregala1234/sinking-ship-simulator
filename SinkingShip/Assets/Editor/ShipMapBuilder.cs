using System.IO;
using UnityEditor;
using UnityEngine;

/// Measures the ship model with rays and saves her shape for ShipMap. Run again when the model changes.
public static class ShipMapBuilder
{
    [MenuItem("Sinking Ship/3b Measure ship shape")]
    public static string Build()
    {
        ShipMap.Titanic();                   // the last ship played may have left her own size behind
        var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ship/Titanic.fbx")); model.transform.position = new Vector3(5000, 0, 0); var off = model.transform.position;
        var parts = new System.Collections.Generic.List<Collider>();
        foreach (var m in model.GetComponentsInChildren<MeshFilter>(true)) if (m.name.StartsWith("Hull")) { var c = m.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = m.sharedMesh; parts.Add(c); }
        Physics.SyncTransforms(); bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;      // some decks in the model face down
        var w = new float[ShipMap.NY, ShipMap.NZ]; var data = new MemoryStream(); RaycastHit h;
        for (int y = 0; y < ShipMap.NY; y++) for (int z = 0; z < ShipMap.NZ; z++)
        {
            float best = 0; foreach (var c in parts) if (c.Raycast(new Ray(off + new Vector3(30, ShipMap.Y0 + y * ShipMap.Step, ShipMap.Z0 + z * ShipMap.Step), Vector3.left), out h, 30)) best = Mathf.Max(best, 30 - h.distance); w[y, z] = best;
        }
        var five = new float[5];
        for (int y = 0; y < ShipMap.NY; y++) for (int z = 0; z < ShipMap.NZ; z++)
        { for (int k = 0; k < 5; k++) five[k] = w[y, Mathf.Clamp(z + k - 2, 0, ShipMap.NZ - 1)]; System.Array.Sort(five); Put(data, five[2]); }
        for (int x = 0; x < ShipMap.NX; x++) for (int z = 0; z < ShipMap.NZ; z++)
        {
            float best = -20; foreach (var c in parts) if (c.Raycast(new Ray(off + new Vector3(ShipMap.X0 + x * ShipMap.Step, 90, ShipMap.Z0 + z * ShipMap.Step), Vector3.down), out h, 110)) best = Mathf.Max(best, 90 - h.distance); Put(data, best + 20);
        }
        Physics.queriesHitBackfaces = back; Object.DestroyImmediate(model); File.WriteAllBytes("Assets/Ship/ShipShape.bytes", data.ToArray()); AssetDatabase.ImportAsset("Assets/Ship/ShipShape.bytes");
        ShipMap.Load(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Ship/ShipShape.bytes")); var s = "";
        foreach (float z in new[] { -120f, -80, -50, -20, 10, 47, 75, 90, 110, 125 }) s += "z" + z + " half@1.5 " + ShipMap.Half(1.5f, z).ToString("F1") + " @8 " + ShipMap.Half(8, z).ToString("F1") + " deck x0 " + ShipMap.Deck(0, z).ToString("F1") + " x6 " + ShipMap.Deck(6, z).ToString("F1") + " x11 " + ShipMap.Deck(11, z).ToString("F1") + "\n"; return s;
    }
    static void Put(Stream s, float m) { int v = Mathf.Clamp(Mathf.RoundToInt(m * 100), 0, 65535); s.WriteByte((byte)v); s.WriteByte((byte)(v >> 8)); }
}

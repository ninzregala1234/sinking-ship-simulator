using UnityEngine;

/// The ground far below. It is made once she goes under, right below her, and only drawn when you look under water.
public class Seabed : MonoBehaviour
{
    public Material look; GameObject land; MeshRenderer show; public static float Deep { get { return Vessel.Half * 2.2f + 70; } }

    /// Height of the ground at a place in the world.
    public static float Ground(float x, float z) { x += 7000; z += 7000; return -Deep + (Mathf.PerlinNoise(x * .0061f, z * .0061f) - .5f) * 26 * Mathf.Min(1, Vessel.Size) + (Mathf.PerlinNoise(x * .031f, z * .027f) - .5f) * 3.4f; }

    public void Lay(Sinking ship)
    {
        if (land) return; land = new GameObject("Seabed"); land.transform.SetParent(transform, false); Vector3 c = ship.Middle; land.transform.position = new Vector3(c.x, 0, c.z);
        const int Seg = 96; var rings = new System.Collections.Generic.List<float>(); for (float r = 5; r < 2600; r += Mathf.Max(5, r * .06f)) rings.Add(r); var v = new Vector3[rings.Count * Seg + 1]; var t = new int[(rings.Count * 2 - 1) * Seg * 3]; int o = 0; v[0] = new Vector3(0, Ground(c.x, c.z), 0);
        for (int i = 0; i < rings.Count; i++) for (int s = 0; s < Seg; s++)
        {
            float a = s * Mathf.PI * 2 / Seg, x = Mathf.Sin(a) * rings[i], z = Mathf.Cos(a) * rings[i]; int b = 1 + i * Seg + s, d = 1 + i * Seg + (s + 1) % Seg; v[b] = new Vector3(x, Ground(c.x + x, c.z + z), z);
            if (i == 0) { t[o++] = 0; t[o++] = b; t[o++] = d; } else { t[o++] = b - Seg; t[o++] = b; t[o++] = d; t[o++] = b - Seg; t[o++] = d; t[o++] = d - Seg; }
        }
        var m = new Mesh { name = "Seabed", vertices = v, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); land.AddComponent<MeshFilter>().sharedMesh = m; show = land.AddComponent<MeshRenderer>(); show.sharedMaterial = look; show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void Away() { if (land) { Destroy(land.GetComponent<MeshFilter>().sharedMesh); Destroy(land); } land = null; }
    void LateUpdate() { if (show) show.enabled = OrbitCamera.Under; }
}
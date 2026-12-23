using System.Collections.Generic;
using UnityEngine;

/// Shows the rooms inside the ship, only where they can be seen: at the break, and close to somebody inside. One piece a frame, so the game never stops.
public class Inside : MonoBehaviour
{
    public Material look; public Sinking ship; const int Long = 3; Material[] skin; readonly Dictionary<int, GameObject> live = new Dictionary<int, GameObject>(); readonly List<int> want = new List<int>(), old = new List<int>();
    public bool broken;                              // show the rooms at the break
    public Vector3? eye;                             // somebody inside looks from here (ship space)
    public int Pieces { get { return live.Count; } } public bool Ready { get; private set; }
    static int Key(int level, int piece) { return level * 1000 + piece + 500; } static int Floor(int a, int b) { return a >= 0 ? a / b : -((-a + b - 1) / b); }

    bool indoors; void Indoors(bool on) { if (on == indoors) return; indoors = on; if (on) { Interior.Plan(); Interior.Show(); } Shader.SetGlobalFloat("_Indoors", on ? 1 : 0); ship.ShowHoles(); foreach (var g in live.Values) Drop(g); live.Clear(); }        // built again: at the break the pieces have an end wall only when nobody is inside
    public bool Indoor { get { return indoors; } }

    void Update()
    {
        Indoors(eye != null);
        if (!broken && eye == null) { if (live.Count > 0) Clear(); return; } Interior.Plan(); want.Clear(); var all = Interior.levels;
        for (int n = 0; n < all.Count; n++)
        {
            if (broken) { want.Add(Key(n, 0)); want.Add(Key(n, -1)); } if (eye == null) continue; Vector3 e = eye.Value; float up = e.y - all[n].y; if (up < -3.4f || up > all[n].tall + 1.6f) continue; bool here = up > -.3f && up < all[n].tall; int p = Floor(Interior.BayAt(e.z), Long), far = here ? 4 : 1; for (int d = 0; d <= far; d++) for (int s = -1; s <= 1; s += 2) { int k = Key(n, p + d * s); if (!want.Contains(k)) want.Add(k); }
        }
        old.Clear(); foreach (var k in live.Keys) if (!want.Contains(k)) old.Add(k); foreach (var k in old) { Drop(live[k]); live.Remove(k); }
        Ready = true; foreach (var k in want) if (!live.ContainsKey(k)) { live[k] = Build(k / 1000, k % 1000 - 500); Ready = false; break; }
    }
    GameObject Build(int n, int piece)
    {
        if (skin == null) { skin = new[] { new Material(look), new Material(look) }; skin[1].SetFloat("_Half", -1); Lamps(Lit); } var m = RoomMaker.Make(Interior.levels[n], piece * Long, Long, eye != null ? 0 : piece < 0 ? -1 : 1); if (!m) return null; int h = piece < 0 ? 1 : 0; var g = new GameObject(m.name); g.transform.SetParent(ship.Body(h == 0 ? Vessel.Cut + 1 : Vessel.Cut - 1), false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = skin[h]; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }
    public float Lit = 1; public void Lamps(float k) { Lit = k; if (skin != null) foreach (var m in skin) m.SetFloat("_Glow", k); }
    static void Drop(GameObject g) { if (!g) return; Destroy(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); }
    public void Clear() { foreach (var g in live.Values) Drop(g); live.Clear(); broken = false; Lamps(1); }
    void OnDestroy() { Shader.SetGlobalFloat("_Indoors", 0); Clear(); if (skin != null) foreach (var m in skin) Destroy(m); }
}

using System.Collections.Generic;
using UnityEngine;

/// The part of Sinking that breaks her in two and lays her on the seabed.
/// The back part hangs under the object Aft all the time. Whole: Aft lies still in the ship. Broken: both are placed on their own.
public partial class Sinking
{
    static readonly int Half = Shader.PropertyToID("_Half"), BreakAt = Shader.PropertyToID("_Break"), Crushed = Shader.PropertyToID("_Crush"), FromFore = Shader.PropertyToID("_ShipFromWorld"), FromAft = Shader.PropertyToID("_SternFromWorld");
    public Inside inner; Transform aft; GameObject[] rooms; Material[] roomMat; Vector3 where; readonly List<Object> made = new List<Object>(); float crack, down, ragged, crushed, glow; int landed; bool slapped; float[] tipWas = new float[2]; float trail;
    public Seabed seabed;
    public bool Broken { get { return flood.Broken; } } public bool Cracking { get { return crack > 0; } }
    public Vector3 Middle { get { Vector3 p = Broken ? where : transform.position; p.y = 0; return p; } }
    /// The part of her that this place belongs to.
    public Transform Body(float z) { return aft && z < Vessel.Cut ? aft : transform; }
    /// From ship space to the world, whichever half it is on.
    public Vector3 World(Vector3 p) { return Body(p.z).TransformPoint(p); } public Vector3 World(float x, float y, float z) { return World(new Vector3(x, y, z)); }
    float BedAt(float z) { Vector3 p = Flat(0, z); return Seabed.Ground(p.x, p.z); }
    /// Between the two halves, or the middle of the whole ship. The Dive view looks here.
    public Vector3 Heart { get { Vector3 a = World(0, 4, Broken ? (Vessel.Cut + Vessel.Half) * .5f : Vessel.Half * .3f), b = World(0, 4, Broken ? (Vessel.Cut - Vessel.Half) * .5f : -Vessel.Half * .3f); return (a + b) * .5f; } }

    void Divide()
    {
        aft = new GameObject("Aft").transform; aft.SetParent(transform, false); var holders = new List<Transform>(); foreach (Transform t in transform) if (t != aft) holders.Add(t); var skins = new Dictionary<Material, Material>();
        foreach (var holder in holders)
        {
            var twin = new GameObject(holder.name + " aft").transform; twin.SetParent(aft, false); twin.localPosition = holder.localPosition; twin.localRotation = holder.localRotation; twin.localScale = holder.localScale; var parts = new List<Transform>(); foreach (Transform t in holder) parts.Add(t);
            foreach (var t in parts)
            {
                bool back; if (t.name == "Hull") { Saw(t, twin, skins); continue; } if (t.name == "Hull_Stern") back = true; else if (t.name == "Hull_Bow") back = false; else if (t.name.EndsWith("_Wires")) back = Vessel.Funnels[int.Parse(t.name.Split('_')[1]) - 1].z < Vessel.Cut; else back = t.localPosition.z < Vessel.Cut;
                if (back) { t.SetParent(twin, false); Paint(t, skins); }
            }
        }
    }
    /// The same paint, but it knows it is on the back part.
    void Paint(Transform t, Dictionary<Material, Material> skins)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { var l = r.sharedMaterials; for (int i = 0; i < l.Length; i++) { if (!l[i] || !l[i].HasProperty(Half)) continue; Material m; if (!skins.TryGetValue(l[i], out m)) { m = new Material(l[i]); m.SetFloat(Half, -1); skins[l[i]] = m; made.Add(m); } l[i] = m; } r.sharedMaterials = l; }
    }
    /// Ships from our own builder are one piece of steel: saw it. Triangles over the line go in both, the shader trims them.
    void Saw(Transform hull, Transform twin, Dictionary<Material, Material> skins)
    {
        var f = hull.GetComponent<MeshFilter>(); var m = f.sharedMesh; var v = m.vertices; var n = m.normals; var uv = m.uv; var c = m.colors32; var t = m.triangles;
        for (int h = 0; h < 2; h++)
        {
            var map = new int[v.Length]; var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nc = new List<Color32>(); var nt = new List<int>();
            for (int i = 0; i < t.Length; i += 3)
            {
                bool any = false; for (int k = 0; k < 3; k++) any |= h == 0 ? v[t[i + k]].z > Vessel.Cut : v[t[i + k]].z < Vessel.Cut; if (!any) continue;
                for (int k = 0; k < 3; k++) { int o = t[i + k]; if (map[o] == 0) { nv.Add(v[o]); nn.Add(n[o]); nu.Add(uv[o]); nc.Add(c[o]); map[o] = nv.Count; } nt.Add(map[o] - 1); }
            }
            var q = new Mesh { name = h == 0 ? "Fore" : "Aft" }; if (nv.Count > 65000) q.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; q.SetVertices(nv); q.SetNormals(nn); q.SetUVs(0, nu); q.SetColors(nc); q.SetTriangles(nt, 0); q.RecalculateBounds(); made.Add(q);
            if (h == 0) { f.sharedMesh = q; continue; } var g = new GameObject("Hull_Stern"); g.transform.SetParent(twin, false); g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = hull.GetComponent<Renderer>().sharedMaterials; Paint(g.transform, skins);
        }
        made.Add(m);
    }

    void Furnish()
    {
        if (rooms == null)
        {
            rooms = new GameObject[2]; roomMat = new Material[2]; var kind = Ships.Now.titanic ? ShipPlan.Kind.Liner : Ships.Now.kind;
            for (int h = 0; h < 2; h++) { var m = Wound.Section(Vessel.Cut, h == 0 ? 1 : -1, kind); made.Add(m); var g = rooms[h] = new GameObject("Rooms"); g.transform.SetParent(h == 0 ? transform : aft, false); g.AddComponent<MeshFilter>().sharedMesh = m; var a = roomMat[h] = new Material(inside); made.Add(a); a.SetFloat(Half, h == 0 ? 1 : -1); g.AddComponent<MeshRenderer>().sharedMaterial = a; }
        }
        inner.broken = true; glow = 1; foreach (var g in rooms) g.SetActive(true); Lamps(1);
    }
    void Lamps(float k) { inner.Lamps(k); foreach (var m in roomMat) m.SetColor("_BaseColor", new Color(1, 1, 1, k)); }

    /// The crack runs down from the top deck. to: 0 not yet, 1 down to the keel.
    public void Crack(float to)
    {
        if (crack <= 0) Furnish(); crack = Mathf.Max(crack, .001f); down = Mathf.Lerp(Vessel.DeckHigh + 8, -Vessel.Keel - 6, to); ragged = .10f + .28f * to; Tear();
    }
    void Tear() { Shader.SetGlobalVector(BreakAt, new Vector4(Vessel.Cut, ragged, down, crack > 0 ? 1 : 0)); Shader.SetGlobalVector(Crushed, new Vector4(crushAt, Vessel.Half * (Broken ? .17f : .30f), crushed * (Broken ? .6f : 1), 0)); ShowHoles(); }
    float crushAt;

    /// Two halves from now on.
    public void Snap()
    {
        if (Broken) return; Crack(1); down = -100; where = Middle; flood.Break(); ride.halves = Lay; slapped = false; tipWas[0] = tipWas[1] = flood.pitch; if (crowd) crowd.Break(Vessel.Cut); Lay2(0, 0, 0);
    }
    float waveY, waveP, waveR;
    void Lay(float y, float p, float r) { waveY = y; waveP = p; waveR = r; Lay2(y, p, r); }
    void Lay2(float y, float p, float r)
    {
        for (int h = 1; h >= 0; h--)                                                                          // the back part hangs under the front part, so place it last
        {
            int k = 1 - h; var b = flood.parts[k]; float calm = Mathf.Clamp01(1 - b.Average * 1.4f) * Mathf.Clamp01(1 + b.y / 30); Quaternion q = Quaternion.Euler(b.pitch + p * calm, Heading, b.list + r * calm);
            Vector3 at = Middle + FlatDir(0, b.mid + b.along) + Vector3.up * (b.y + y * calm) - q * new Vector3(0, 0, b.mid); (k == 0 ? transform : aft).SetPositionAndRotation(at, q);
        }
        Shader.SetGlobalMatrix(FromFore, transform.worldToLocalMatrix); Shader.SetGlobalMatrix(FromAft, aft.worldToLocalMatrix);
    }

    /// Each frame: the tear opens, a half that falls back slaps the sea, and she meets the seabed.
    void Wreck(float dt)
    {
        if (crack > 0)
        {
            bool open = Broken; if (open && ragged < 1) { ragged = Mathf.MoveTowards(ragged, 1, dt * 2.2f); Tear(); }
            if (open && glow > 0) { glow -= dt / 22; Lamps(glow <= 0 ? 0 : Mathf.PerlinNoise(Time.time * 6, 3) > .72f - glow ? .35f + .65f * glow : .05f); }
        }
        if (Broken) for (int h = 0; h < 2; h++)
        {
            var b = flood.parts[h]; float was = tipWas[h]; tipWas[h] = b.pitch; float ends = h == 0 ? -b.vp : b.vp;
            if (!slapped && h == 1 && b.y > -Vessel.Height * .6f && b.vp < -1.2f && was > 1.2f && b.pitch <= 1.2f)                       // the stern slams back
            { slapped = true; for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) effects.Splash(World(s * Vessel.Beam, 0, Mathf.Lerp(b.a, b.mid, i / 2f)), 1.4f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, 1.1f); Sounds.Play("Crash", World(0, 0, b.mid), 1, .7f); Sounds.Play("Groan_2", World(0, 0, b.mid), 1, .8f, .4f); }
            float level = b.Depth(Vessel.Cut) - Flood.Keel; if (b.y > -Vessel.Height * 1.4f && level > -Flood.Keel && level < Vessel.DeckHigh && b.Average < .9f)      // the sea rushes into the open rooms
                for (trail += dt * 40; trail > 1; trail--) { float x = Random.Range(-1f, 1f) * ShipMap.Half(level, Vessel.Cut); effects.Pour(World(x, level + .3f, Vessel.Cut + (h == 0 ? .5f : -.5f)), FlatDir(0, h == 0 ? 1 : -1), Vector3.zero); if (Random.value < .10f) effects.Bubbles(World(x, level, Vessel.Cut)); }
        }
        if (flood.y < -Vessel.Height && seabed) seabed.Lay(this);
        for (int h = 0; h < flood.parts.Length; h++)
        {
            var b = flood.parts[h]; int bit = 1 << (h * 2); if (b.touch > 0 && (landed & bit) == 0)                                 // the first end digs in, and its sides buckle
            {
                landed |= bit; float z = b.first > 0 ? b.b : b.a; if (crushed <= 0) { crushAt = z; crushed = .02f; } Dust(z, 1); Thud(z, 1);
            }
            if (b.touch == 2 && (landed & bit * 2) == 0)                                                                     // the other end slams down
            {
                landed |= bit * 2; float z = b.first > 0 ? b.a : b.b; Dust(z, 1.4f); Dust(b.mid, 1); Thud(z, 1.2f); if (!Broken) { landed |= 15; Snap(); flood.parts[1].lean = flood.parts[1].list > 0 ? 7 : -7; flood.parts[1].bury += 2.2f; flood.parts[1].touch = flood.parts[0].touch = 2; flood.parts[1].along -= 3; flood.parts[1].vp = 0; glow = 0; Lamps(0); }
            }
        }
        if (crushed > 0 && crushed < 1) { crushed = Mathf.MoveTowards(crushed, 1, dt * .8f); Tear(); }
        if (OrbitCamera.Under && flood.y < -Vessel.Height && !flood.Resting && dt > 0) for (int i = 0; i < 3; i++) { float z = Random.Range(-.95f, .95f) * Vessel.Half; effects.Steam(World(Random.Range(-1f, 1f) * Flood.HalfWidth(z) * .8f, Vessel.Side + 4, z), Vector3.up * Random.Range(4f, 9f), Random.Range(.7f, 2.2f), Random.Range(2f, 5f)); }          // air still leaking out
    }
    void Thud(float z, float loud) { if (!OrbitCamera.Under) return; Sounds.Play("Crash", World(0, 0, z), loud, .55f); Sounds.Play("Groan_1", World(0, 0, z), loud, .7f, .3f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, 1.1f * loud); }
    void Dust(float z, float big) { if (!OrbitCamera.Under) return; for (int i = 0; i < 5; i++) { Vector3 p = World(Random.Range(-1f, 1f) * Vessel.Beam, -Vessel.Keel, z + Random.Range(-14f, 14f)); p.y = Seabed.Ground(p.x, p.z) + 2; effects.Mud(p, big * Mathf.Sqrt(Vessel.Large)); } }

    /// Whole again, for Restart.
    void Mend()
    {
        if (rooms != null) foreach (var g in rooms) g.SetActive(false); if (inner) inner.Clear(); ride.halves = null; aft.localPosition = Vector3.zero; aft.localRotation = Quaternion.identity; crack = crushed = ragged = glow = 0; landed = 0; slapped = false; Tear(); if (seabed) seabed.Away();
    }
    void Forget() { foreach (var o in made) Destroy(o); Shader.SetGlobalVector(BreakAt, Vector4.zero); Shader.SetGlobalVector(Crushed, Vector4.zero); }
}
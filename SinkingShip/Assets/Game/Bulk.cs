using System.Collections.Generic;
using UnityEngine;

/// Every big thing that floats: the liner, the rescue ship, the ramming ship, the iceberg. Nothing may pass through them.
public static class Bulk
{
    public class One { public string name; public Object owner; public Vector3 at; public float yaw, half; public System.Func<float, float> wide; public bool on, loose; }       // wide: half the width at the water, z metres from the middle. loose: nothing sticks in it on purpose
    public static readonly List<One> all = new List<One>();

    public static One Add(string name, Object owner, float half, System.Func<float, float> wide) { all.RemoveAll(o => !o.owner || o.name == name); var n = new One { name = name, owner = owner, half = half, wide = wide, loose = true }; all.Add(n); return n; }
    static float Wide(One o, float z) { return Mathf.Abs(z) >= o.half ? 0 : o.wide(z); }

    /// How far a round thing of this size must move to be out of this one. Zero: it does not touch.
    public static Vector3 Out(One o, Vector3 p, float r)
    {
        if (!o.on || !o.owner) return Vector3.zero; Vector3 d = p - o.at; d.y = 0; float far = o.half + r; if (d.sqrMagnitude > far * far) return Vector3.zero; Quaternion q = Quaternion.Euler(0, o.yaw, 0); Vector3 l = Quaternion.Inverse(q) * d;
        float w = Wide(o, Mathf.Clamp(l.z, .5f - o.half, o.half - .5f)); if (w <= 0) return Vector3.zero; float side = w + r - Mathf.Abs(l.x), end = o.half + r - Mathf.Abs(l.z); if (side <= 0 || end <= 0) return Vector3.zero;
        return q * (side <= end ? new Vector3((l.x >= 0 ? 1 : -1) * side, 0, 0) : new Vector3(0, 0, (l.z >= 0 ? 1 : -1) * end));
    }
    /// The same for everything that floats. hit: what it touches.
    public static Vector3 Out(Vector3 p, float r, out One hit, One not = null) { Vector3 best = Vector3.zero; hit = null; foreach (var o in all) { if (o == not) continue; Vector3 v = Out(o, p, r); if (v.sqrMagnitude > best.sqrMagnitude) { best = v; hit = o; } } return best; }

    /// How far ship a must move to be out of ship b.
    public static Vector3 Apart(One a, One b, float gap = 0)
    {
        if (a == null || b == null || !a.on || !b.on || !a.owner || !b.owner) return Vector3.zero; float far = a.half + b.half + gap; Vector3 d = a.at - b.at; d.y = 0; if (d.sqrMagnitude > far * far) return Vector3.zero; Vector3 best = Vector3.zero;
        for (int k = 0; k < 2; k++) { One m = k == 0 ? a : b, o = k == 0 ? b : a; Quaternion q = Quaternion.Euler(0, m.yaw, 0); for (int i = -8; i <= 8; i++) for (int s = -1; s <= 1; s += 2) { float z = i / 8f * (m.half - .6f); Vector3 v = Out(o, m.at + q * new Vector3(s * Wide(m, z), 0, z), gap); if (v.sqrMagnitude > best.sqrMagnitude) best = k == 0 ? v : -v; } }
        return best;
    }
    /// Is this strip of water free, as wide as a ship: no pier, no land, nothing that floats.
    public static bool Free(Vector3 from, Vector3 to, float wide, params One[] not)
    {
        Vector3 d = to - from; d.y = 0; float far = d.magnitude; Vector3 f = d / Mathf.Max(.01f, far), r = new Vector3(f.z, 0, -f.x) * wide; One hit;
        for (float k = 0; k <= far; k += 9) for (int s = -1; s <= 1; s++) { Vector3 p = from + f * k + r * s; if (Port.Solid(p)) return false; foreach (var o in all) { if (System.Array.IndexOf(not, o) >= 0) continue; if (Out(o, p, 6) != Vector3.zero) return false; } }
        return true;
    }
}

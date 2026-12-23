using UnityEngine;

/// The one list of waves. The water picture (Ocean.shader) and everything that floats
/// both read it, so the ship always sits on the waves you see.
[ExecuteAlways]
public class Waves : MonoBehaviour
{
    const int N = 8;
    // direction in degrees, length m, height (half, crest to middle) m, sharpness 0..1
    static readonly Vector4[] List =
    {
        new Vector4( 28, 190, 1.15f, .55f), new Vector4( 47, 118, .80f, .60f),
        new Vector4( 12,  74, .52f, .65f), new Vector4( 66,  47, .34f, .70f),
        new Vector4(-14,  31, .22f, .70f), new Vector4( 38,  20, .14f, .75f),
        new Vector4( 85,  13, .09f, .75f), new Vector4(-35, 8.5f, .06f, .75f),
    };

    // a typhoon: the four longest waves grow into these. They change over while they are flat, so nothing slides.
    static readonly Vector4[] Long = { new Vector4(28, 330, 13f, .8f), new Vector4(47, 205, 7.6f, .8f), new Vector4(8, 131, 4.4f, .75f), new Vector4(66, 74, 2.3f, .75f) };
    static readonly float[] Chop = { 1.05f, .65f, .34f, .17f };
    /// 0 is a normal sea, 1 the full typhoon. Set by Typhoon.
    public static float swell; const float Flat = .3f;

    /// One giant wave that runs through the normal sea. way: where it goes. at: how far along that way its crest is. level: the sea ahead of it stands this much higher or lower.
    public class Giant { public Vector2 way = Vector2.up; public float at, high, front = 44, back = 85, trough, wide, middle, curl, foam, level; }
    public static Giant giant;
    /// Waves so big that they go over a deck without sinking anything.
    public static bool Wild { get { return giant != null || swell > Flat; } }
    static readonly int R0 = Shader.PropertyToID("_Roll"), R1 = Shader.PropertyToID("_RollB"), R2 = Shader.PropertyToID("_RollC"), R3 = Shader.PropertyToID("_RollD");

    [Range(0, 2.5f)] public float roughness = .7f;      // later: calm sea or storm

    static readonly Vector4[] a = new Vector4[N];      // dir x, dir z, k, speed
    static readonly Vector4[] b = new Vector4[N];      // height, sideways push
    static float now;
    static readonly int A = Shader.PropertyToID("_WaveA"), B = Shader.PropertyToID("_WaveB"), T = Shader.PropertyToID("_WaveTime");

    public Transform follow;                            // the sea travels with the ship, so there is no edge

    void OnEnable() { Push(); }
    void OnDestroy() { swell = 0; giant = null; Shader.SetGlobalVector(R0, Vector4.zero); }
    void Update() { Push(); }
    void LateUpdate() { if (follow && Application.isPlaying) transform.position = new Vector3(follow.position.x, 0, follow.position.z); }

    void Push()
    {
        // in fast forward the waves go at most twice as fast, or the sea would shake
        now = Application.isPlaying ? now + Mathf.Min(Time.deltaTime, Time.unscaledDeltaTime * 2) : 20f;
        for (int i = 0; i < N; i++)
        {
            bool big = swell > Flat && i < 4; Vector4 w = big ? Long[i] : List[i]; float grow = Mathf.Clamp01((swell - Flat) / (1 - Flat));
            float r = w.x * Mathf.Deg2Rad, k = 2 * Mathf.PI / w.y, h = big ? w.z * grow : i < 4 ? w.z * roughness * (1 - swell / Flat) : Mathf.Lerp(w.z * roughness, Chop[i - 4], swell);
            a[i] = new Vector4(Mathf.Sin(r), Mathf.Cos(r), k, Mathf.Sqrt(9.81f * k));
            b[i] = new Vector4(h, Mathf.Min(w.w * h * 1.6f, .9f / (k * N) * Mathf.Lerp(1, 2.2f, swell)), 0, 0);
        }
        Shader.SetGlobalVectorArray(A, a);
        Shader.SetGlobalVectorArray(B, b);
        Shader.SetGlobalFloat(T, now);
        var g = Application.isPlaying ? giant : null; if (g == null) { Shader.SetGlobalVector(R0, Vector4.zero); return; }
        Shader.SetGlobalVector(R0, new Vector4(g.way.x, g.way.y, g.at, 1)); Shader.SetGlobalVector(R1, new Vector4(g.high, g.front, g.back, g.trough)); Shader.SetGlobalVector(R2, new Vector4(g.curl, g.wide, g.foam, g.level)); Shader.SetGlobalVector(R3, new Vector4(g.middle, 0, 0, 0));
    }

    /// Height of the giant wave alone: the same sums as in Roll.hlsl.
    static float Roll(float x, float z)
    {
        var g = giant; float s = x * g.way.x + z * g.way.y - g.at, t = -x * g.way.y + z * g.way.x - g.middle; if (s < -3.4f * g.back - 23) return 0; if (s > 6.6f * g.front + 23) return g.level;
        s += Mathf.Sin(t * .011f) * 14 + Mathf.Sin(t * .029f + 1) * 6 + Mathf.Sin(t * .071f + 2) * 2.2f; float side = g.wide > 0 ? Mathf.Exp(-Mathf.Pow(Mathf.Abs(t) / g.wide, 2.4f)) : 1, q = s > 0 ? s / g.front : -s / g.back, k = (s - g.front * 2.7f) / (g.front * 1.4f);
        return g.high * side * (1 + .10f * Mathf.Sin(t * .019f + 2) + .05f * Mathf.Sin(t * .063f)) * Mathf.Exp(-Mathf.Pow(q, 1.55f)) - g.trough * side * Mathf.Exp(-k * k) + g.level * Mathf.SmoothStep(0, 1, s / (g.front * 2.2f));
    }

    /// Water height at a place in the world.
    public static float Height(float x, float z) { float big; return Height(x, z, out big); }
    /// big: the part of it that is typhoon waves or a giant wave.
    public static float Height(float x, float z, out float big)
    {
        float px = x, pz = z, y = 0; big = 0;
        for (int pass = 0; pass < 2; pass++)            // waves push water sideways, so look back to where it came from
        {
            float dx = 0, dz = 0; y = 0; if (swell > Flat) big = 0;
            for (int i = 0; i < N; i++)
            {
                float f = a[i].z * (a[i].x * px + a[i].y * pz) - a[i].w * now;
                float c = Mathf.Cos(f) * b[i].y;
                float up = b[i].x * Mathf.Sin(f); dx += a[i].x * c; dz += a[i].y * c; y += up; if (i < 4 && swell > Flat) big += up;
            }
            px = x - dx; pz = z - dz;
        }
        if (giant != null) { float r = Roll(x, z); y += r; big += r; }
        return y;
    }
}

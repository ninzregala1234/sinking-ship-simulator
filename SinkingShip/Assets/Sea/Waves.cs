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

    [Range(0, 2.5f)] public float roughness = .7f;      // later: calm sea or storm

    static readonly Vector4[] a = new Vector4[N];      // dir x, dir z, k, speed
    static readonly Vector4[] b = new Vector4[N];      // height, sideways push
    static float now;
    static readonly int A = Shader.PropertyToID("_WaveA"), B = Shader.PropertyToID("_WaveB"), T = Shader.PropertyToID("_WaveTime");

    public Transform follow;                            // the sea travels with the ship, so there is no edge

    void OnEnable() { Push(); }
    void Update() { Push(); }
    void LateUpdate() { if (follow && Application.isPlaying) transform.position = new Vector3(follow.position.x, 0, follow.position.z); }

    void Push()
    {
        // in fast forward the waves go at most twice as fast, or the sea would shake
        now = Application.isPlaying ? now + Mathf.Min(Time.deltaTime, Time.unscaledDeltaTime * 2) : 20f;
        for (int i = 0; i < N; i++)
        {
            Vector4 w = List[i];
            float r = w.x * Mathf.Deg2Rad, k = 2 * Mathf.PI / w.y, h = w.z * roughness;
            a[i] = new Vector4(Mathf.Sin(r), Mathf.Cos(r), k, Mathf.Sqrt(9.81f * k));
            b[i] = new Vector4(h, Mathf.Min(w.w * h * 1.6f, .9f / (k * N)), 0, 0);
        }
        Shader.SetGlobalVectorArray(A, a);
        Shader.SetGlobalVectorArray(B, b);
        Shader.SetGlobalFloat(T, now);
    }

    /// Water height at a place in the world.
    public static float Height(float x, float z)
    {
        float px = x, pz = z, y = 0;
        for (int pass = 0; pass < 2; pass++)            // waves push water sideways, so look back to where it came from
        {
            float dx = 0, dz = 0; y = 0;
            for (int i = 0; i < N; i++)
            {
                float f = a[i].z * (a[i].x * px + a[i].y * pz) - a[i].w * now;
                float c = Mathf.Cos(f) * b[i].y;
                dx += a[i].x * c; dz += a[i].y * c; y += b[i].x * Mathf.Sin(f);
            }
            px = x - dx; pz = z - dz;
        }
        return y;
    }
}

using UnityEngine;

/// The small 3D picture with chance numbers that Lump() in Damage.hlsl reads: stains, rust, grass. It repeats after 64 steps. Always there, also while not playing.
public static class Grain
{
    static Texture3D picture; static readonly int Lumps = Shader.PropertyToID("_Lumps");
    #if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    #endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Make()
    {
        const int S = 64; if (!picture)
        {
            var b = new byte[S * S * S]; var a = new float[S * 3]; for (int i = 0; i < S; i++) { a[i] = F(i * .3183099f + .71f) * 17; a[S + i] = F(i * .3183099f + .113f) * 17; a[2 * S + i] = F(i * .3183099f + .419f) * 17; }
            for (int z = 0, n = 0; z < S; z++) for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float p = a[x], q = a[S + y], r = a[2 * S + z]; b[n++] = (byte)(F(p * q * r * (p + q + r)) * 255.99f); }
            picture = new Texture3D(S, S, S, TextureFormat.R8, false) { name = "Lumps", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; picture.SetPixelData(b, 0); picture.Apply(false, true);
        }
        Shader.SetGlobalTexture(Lumps, picture);
    }
    static float F(float v) { return v - Mathf.Floor(v); }
}

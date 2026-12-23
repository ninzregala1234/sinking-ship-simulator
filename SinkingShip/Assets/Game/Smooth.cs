using UnityEngine;
using UnityEngine.Rendering.Universal;

/// Keeps the game smooth on a slow graphics chip. When it stays under about 48 pictures a second, the 3D picture is drawn a little less sharp (buttons and words stay sharp).
/// If that does not help (the iPad's Low Power Mode, or something else is slow), the sharp picture comes back and it does not try again.
public class Smooth : MonoBehaviour
{
    const float Slow = 1 / 48f, Window = 2.5f, Better = .94f; static readonly float[] Sharp = { .8f, .66f, .54f };
    float time, before; int frames, bad, step; bool trying; UniversalRenderPipelineAsset look;
    /// For tests: how sharp now, and the last average time of a picture.
    public static float Scale = Sharp[0], Average;

    #if (UNITY_WEBGL || UNITY_ANDROID) && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void First() { var g = new GameObject("Smooth"); DontDestroyOnLoad(g); g.AddComponent<Smooth>(); if (Application.isMobilePlatform && Application.platform == RuntimePlatform.Android) { Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; } }
    #endif
    void Awake() { look = UniversalRenderPipeline.asset; if (!look) enabled = false; else Sharp[0] = Scale = look.renderScale; }
    void Update()
    {
        float d = Time.unscaledDeltaTime; if (d > .25f || Time.timeSinceLevelLoad < 3) { time = 0; frames = 0; return; }        // loading or away: not counted
        time += d; frames++; if (time < Window) return; float now = Average = time / frames; time = 0; frames = 0;
        if (trying)
        {
            trying = false; bad = 0; if (now > before * Better) { Set(step - 1); enabled = false; return; } if (step == Sharp.Length - 1) { enabled = false; return; }
        }
        bad = now > Slow ? bad + 1 : 0; if (bad >= 2) { before = now; trying = true; Set(step + 1); }
    }
    void Set(int s) { step = s; look.renderScale = Scale = Sharp[s]; Debug.Log("Sharpness " + Scale); }
}

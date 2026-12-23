using System.Collections.Generic;
using UnityEngine;

/// Everything you hear. One-off sounds: Sounds.Play("Blast", where). Sounds that go on: set a level each frame, they fade by themselves.
public class Sounds : MonoBehaviour
{
    public AudioClip[] clips; public Sinking ship;
    static Sounds me; readonly Dictionary<string, AudioClip> named = new Dictionary<string, AudioClip>(); readonly Dictionary<string, float> last = new Dictionary<string, float>();
    readonly AudioSource[] pool = new AudioSource[12]; readonly float[] loud = new float[12], from = new float[12]; float gain = 1; int next; float groan = 8; const float Near = 190;

    /// A sound without an end. Two copies, half a length apart, fade over each other, so you never hear a seam.
    class Loop { public AudioSource a, b; public float want, now, slow; }
    static readonly string[] Names = { "Sea", "Wash", "Engine", "Rain", "Wind", "Fire", "Flood", "Grind" };
    readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>();

    public static bool Off { get { return AudioListener.volume < .5f; } set { AudioListener.volume = value ? 0 : 1; PlayerPrefs.SetInt("SoundOff", value ? 1 : 0); PlayerPrefs.Save(); } }

    void Awake()
    {
        me = this; AudioListener.volume = PlayerPrefs.GetInt("SoundOff", 0) == 1 ? 0 : 1; foreach (var c in clips) named[c.name] = c;
        for (int i = 0; i < pool.Length; i++) pool[i] = Source();
        foreach (var n in Names) { var l = new Loop { a = Source(), b = Source(), slow = n == "Grind" || n == "Flood" ? 5 : 1.6f }; l.a.clip = l.b.clip = named[n]; l.a.loop = l.b.loop = true; loops[n] = l; }
    }
    AudioSource Source() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.dopplerLevel = 0; return s; }
    void OnEnable() { Helm.Rang += Ring; }
    void OnDisable() { Helm.Rang -= Ring; }
    void Ring(int order) { Play("Bell", .55f); }

    /// Close to the button or the player: always the same loudness.
    public static void Play(string name, float loud = 1, float pitch = 1, float wait = 0) { if (me) me.Begin(name, loud, pitch, 0, wait); }
    /// Somewhere in the world: softer when far, from the left or the right.
    public static void Play(string name, Vector3 at, float loud = 1, float pitch = 1, float wait = 0)
    {
        if (!me) return; var c = Camera.main.transform; Vector3 d = at - c.position; float far = d.magnitude; me.Begin(name, loud * Far(far), pitch, Vector3.Dot(d / Mathf.Max(1, far), c.right) * .7f, wait);
    }
    static float Far(float d) { return Mathf.Min(1, Near / Mathf.Max(1, d)); }
    /// How loud a sound without an end should be right now. The loudest wish in a frame wins.
    public static void Level(string name, float loud) { if (!me) return; var l = me.loops[name]; l.want = Mathf.Max(l.want, loud); }
    public static void Level(string name, Vector3 at, float loud) { Level(name, loud * Far((at - Camera.main.transform.position).magnitude)); }
    /// Restart: long sounds stop at once.
    public static void Hush() { if (!me) return; foreach (var s in me.pool) s.Stop(); me.groan = 8; }

    void Begin(string name, float loud, float pitch, float pan, float wait)
    {
        float t; if (last.TryGetValue(name, out t) && Time.unscaledTime - t < .09f) return; last[name] = Time.unscaledTime;          // ten splashes at once sound like one
        AudioSource s = null; for (int i = 0; i < pool.Length && !s; i++) { var p = pool[next++ % pool.Length]; if (!p.isPlaying) s = p; } if (!s) s = pool[next++ % pool.Length];
        s.Stop(); s.clip = named[name]; int k = System.Array.IndexOf(pool, s); this.loud[k] = Mathf.Min(1, loud); from[k] = Time.unscaledTime + wait; s.volume = Mathf.Min(1, loud) * gain; s.pitch = pitch * Random.Range(.97f, 1.03f); s.panStereo = pan; if (wait > 0) s.PlayDelayed(wait); else s.Play();
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime, speed = Mathf.Clamp01(ship.Velocity.magnitude / ship.cruise); Vector3 at = ship.transform.position; bool afloat = ship.flood.y > -30;
        Level("Sea", OrbitCamera.Under ? .07f : .34f); if (afloat) { Level("Wash", at, speed * .5f); Level("Engine", at, .42f * Mathf.Clamp01(ship.Power * 1.4f) * (.25f + .75f * speed)); }
        Even(dt);
        foreach (var l in loops.Values)
        {
            l.now = Mathf.MoveTowards(Mathf.Lerp(l.now, l.want, 1 - Mathf.Exp(-dt * l.slow)), l.want, dt * .02f); l.want = 0; bool on = l.now > .004f;
            if (!on) { if (l.a.isPlaying) { l.a.Stop(); l.b.Stop(); } continue; }
            float len = l.a.clip.length; if (!l.a.isPlaying) { l.a.time = 0; l.a.Play(); l.b.time = len * .5f; l.b.Play(); }
            l.a.volume = l.now * gain * Window(l.a.time / len); l.b.volume = l.now * gain * Window(l.b.time / len);
        }
        // bending steel, more often as she fills
        if (!ship.flood.Hit || ship.flood.y < -70 || ship.flood.Average < .06f || (groan -= dt) > 0) return;
        groan = Random.Range(5f, 12f) * (1.3f - ship.flood.Average * .6f); Play("Groan_" + Random.Range(1, 4), at, Mathf.Clamp01(.35f + ship.flood.Average), Random.Range(.85f, 1.1f));
    }
    /// Many loud sounds at once would add up to a harsh noise. Then all of them go softer together, and come back slowly.
    public static float Most = .8f;
    void Even(float dt)
    {
        float sum = 0; foreach (var l in loops.Values) { float v = Mathf.Min(1, l.now) * .75f; sum += v * v; }
        for (int i = 0; i < pool.Length; i++) { float age = Time.unscaledTime - from[i]; if (!pool[i].isPlaying || age < 0) continue; float v = loud[i] * .9f * Mathf.Exp(-age / 2.5f); sum += v * v; }
        float want = Mathf.Min(1, Most / Mathf.Sqrt(Mathf.Max(.0001f, sum))); gain = want < gain ? want : Mathf.MoveTowards(gain, want, dt * .35f);
        for (int i = 0; i < pool.Length; i++) if (pool[i].isPlaying) pool[i].volume = loud[i] * gain;
    }
    static float Window(float t) { float s = Mathf.Sin(Mathf.PI * t); return s * s; }
}

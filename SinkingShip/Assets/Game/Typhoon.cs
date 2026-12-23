using UnityEngine;

/// The biggest storm there is. First one side of it, then the calm eye with blue sky and a wall of cloud all round, then the other side with the wind turned about.
/// It breaks windows and slowly lets water in: less with her bow to the waves, much more across them.
public class Typhoon : BigSea
{
    float time = -1, strong, open, side = 1, next, slam, held; bool eye, told; static readonly Vector2 Way = new Vector2(Mathf.Sin(28 * Mathf.Deg2Rad), Mathf.Cos(28 * Mathf.Deg2Rad));     // the way of the longest wave in Waves.cs
    static readonly int Gale = Shader.PropertyToID("_Gale"), Tone = Shader.PropertyToID("_GaleTone"), Eye = Shader.PropertyToID("_Eye"), EyeSun = Shader.PropertyToID("_EyeSun");
    static readonly Vector3 Rain = new Vector3(13, -52, 6); Light sun { get { return storm.sun; } }
    public bool Raging { get { return time >= 0 || held > 0; } } public bool InEye { get { return open > .5f; } } public float Strength { get { return strong; } } public static bool Blowing { get; private set; }
    public const float Lasts = 150;

    public override bool Launch(Vector3 at, bool onShip, float s) { if (time >= 0 && time < Lasts - 20) return false; time = 0; told = false; side = 1; next = 16; Notice.Say("Typhoon! Keep the bow to the waves", 9); return true; }
    /// Voyage: it goes on as long as she is in it. eye: she is in the calm middle.
    public void Keep(bool middle) { if (held <= 0) next = 14; held = 3; if (middle && !eye) side = -side; eye = middle; }

    void Awake() { Set(); }
    void OnDestroy() { strong = open = 0; Set(); Blowing = false; }
    void Set()
    {
        float s = Smooth(strong), o = Smooth(open); Shader.SetGlobalVector(Gale, new Vector4(.95f, .3f, Mathf.Max(s * .9f, o * .15f), 0)); Shader.SetGlobalVector(Tone, new Vector4(.92f, 1.04f, 1, s)); Shader.SetGlobalVector(Eye, new Vector4(o, -.1f, .35f, 0));
        if (storm && sun) { Vector3 d = -sun.transform.forward; Vector2 v = new Vector2(d.x, d.z).normalized; Shader.SetGlobalVector(EyeSun, v); }
    }

    void Update()
    {
        float dt = Time.deltaTime; if (time < 0 && held <= 0 && strong <= 0 && open <= 0) return; if (dt <= 0) return; bool blow;
        if (time >= 0)
        {
            time += dt; eye = time > 55 && time < 82; blow = time < 128 && !eye; if (time > 55 && time < 60 && !told) { told = true; Notice.Say("The eye. Calm, but only for a moment", 9); } if (time > 80 && told) { told = false; side = -1; Notice.Say("Here comes the other side!", 7); } if (time > Lasts) time = -1;
        }
        else { held -= dt; blow = held > 0 && !eye; if (held <= 0) eye = false; }
        strong = Mathf.MoveTowards(strong, blow ? 1 : 0, dt / (blow ? 9 : eye ? 9 : 18)); open = Mathf.MoveTowards(open, eye ? 1 : 0, dt / (eye ? 10 : 5)); Blowing = strong > 0 || open > 0;
        Watch(blow || eye, dt); if (blow || eye) storm.Hold(blow ? 1 : 0, true); effects.wind = Vector3.Lerp(Rain, new Vector3(57 * side, -26, 18 * side), strong);
        float most = Port.Near(ship.transform.position) ? .44f : 1, want = Mathf.Max(Smooth(strong) * most, Smooth(open) * Mathf.Min(most, .5f)); Waves.swell = Mathf.MoveTowards(Waves.swell, want, dt / 7); if (strong <= 0 && open <= 0) Waves.swell = 0; Set();
        if (strong > .5f) { Sounds.Level("Wind", .8f * strong); Sounds.Level("Sea", .55f * strong); }
        if (Afloat(ship) && !ship.Held && ship.flood.y > -9 * Vessel.Large) Batter(dt, most);
    }

    void Batter(float dt, float most)
    {
        Vector2 w = Way; float across = Beam(w), hard = strong * strong * (most < 1 ? .15f : 1), small = Mathf.Clamp(1 / Mathf.Sqrt(Vessel.Size), 1, 1.5f) * (time < 0 ? .5f : 1);       // in Voyage it takes longer to get through, so it is kinder
        ship.flood.Wash(across > .6f ? Random.Range(-.8f, .8f) * Vessel.Half : Vessel.Half * .75f, hard * (.0011f + .0033f * across * across) * small * dt);
        // the bow goes under
        slam -= dt; for (int end = 1; end >= -1; end -= 2) { Vector3 b = ship.World(0, Vessel.Side * .75f, end * Vessel.Half * .95f); float under = Waves.Height(b.x, b.z) - b.y; if (under <= 0 || strong < .3f) continue; BowSpray(150 * Mathf.Clamp01(.35f + under / 6) * strong, end, effects.wind * .4f); if (slam < 0 && under > 1.5f) { slam = 5; Sounds.Play("Blast_Water", b, .8f * strong, .75f); Sounds.Play("Splash", b, 1, .65f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .55f * strong); if (Random.value < .3f) Sounds.Play("Groan_" + Random.Range(1, 4), b, .8f, 1, .8f); } break; }
        if (across > .5f && strong > .6f) SideSpray(50 * across * strong * most, From(w), w);
        if (hard < .7f || (next -= dt) > 0) return; next = Random.Range(12f, 19f); if (Random.value > .35f + .65f * across) return; float z = Random.Range(-.7f, .7f) * Vessel.Half, s = From(w); ship.Smashed(z, s); Vector3 at = ship.World(s * Vessel.Beam, Vessel.Side, z); effects.Splash(at, .8f); Sounds.Play("Crash", at, .8f, 1.5f); ship.flood.Wash(z, .01f + .02f * across);
    }

    public override void Clear() { if (time >= 0 || strong > 0 || open > 0 || held > 0) Notice.Hush(); Rise(); time = -1; held = strong = open = 0; eye = false; side = 1; Waves.swell = 0; effects.wind = Rain; Blowing = false; Set(); }
}

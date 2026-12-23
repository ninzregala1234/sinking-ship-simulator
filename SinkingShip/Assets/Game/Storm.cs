using System.Collections.Generic;
using UnityEngine;

/// A lightning storm: black clouds roll in, rain, high seas, strikes on masts and funnels, fires that creep along the deck.
/// It blows over by itself. Picking Storm again while it rages brings more strikes.
public class Storm : Attack
{
    public Waves sea; public Light sun; public Material bolt; public float lasts = 80, roughSea = 1.75f;
    float level, left, wait, flash, calmSea, sunPower, glow, shadow; Color sunColour, sky, side, ground; int strikes;
    static readonly int Level = Shader.PropertyToID("_Storm"), Light_ = Shader.PropertyToID("_Flash"), Where = Shader.PropertyToID("_FlashDir");
    static Vector3[] Tops { get { return Vessel.Tops; } }      // masts first, then funnels
    readonly LineRenderer[] lines = new LineRenderer[7]; float shown = 9;

    class Blaze { public Effects.Fire fire; public Sinking.Hole mark; public Vector3 at; public bool big, weak; public float next; }
    readonly List<Blaze> fires = new List<Blaze>(); const int Most = 6;
    public bool Raging { get { return left > 0; } }

    void Awake()
    {
        calmSea = sea.roughness; sunPower = sun.intensity; sunColour = sun.color; shadow = sun.shadowStrength; sky = RenderSettings.ambientSkyColor; side = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor; glow = RenderSettings.reflectionIntensity;
        for (int i = 0; i < lines.Length; i++)
        {
            var l = new GameObject("Bolt").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = bolt; l.useWorldSpace = true; l.textureMode = LineTextureMode.Stretch; l.numCornerVertices = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; lines[i] = l;
        }
        Look();
    }
    void OnDestroy() { Shader.SetGlobalFloat(Level, 0); Shader.SetGlobalFloat(Light_, 0); }

    public override bool Launch(Vector3 at, bool onShip, float s) { most = 1; mild = false; wait = left > 0 ? .4f : 5.5f; if (left <= 0) strikes = 0; left = lasts; return true; }

    /// Voyage: it goes on as long as she is in it, and most lightning goes into the sea.
    public void Keep() { Hold(1, true); } bool mild; float most = 1;
    /// The typhoon and the rogue wave: hold the weather at this strength. strong: also when a storm of its own is raging.
    public void Hold(float level_, bool strong) { if (left > 4 && !strong) return; if (left <= 0) Launch(Vector3.zero, false, 1); mild = true; most = level_; left = 4; }
    void Look()
    {
        float k = Smooth(level); Shader.SetGlobalFloat(Level, level); Shader.SetGlobalFloat(Light_, flash); sea.roughness = Mathf.Lerp(calmSea, roughSea, k);
        sun.intensity = Mathf.Lerp(sunPower, .62f, k); sun.color = Color.Lerp(sunColour, new Color(.72f, .82f, .95f), k); sun.shadowStrength = Mathf.Lerp(shadow, .35f, k);
        RenderSettings.ambientSkyColor = Color.Lerp(sky, new Color(.30f, .34f, .385f), k); RenderSettings.ambientEquatorColor = Color.Lerp(side, new Color(.235f, .265f, .295f), k); RenderSettings.ambientGroundColor = Color.Lerp(ground, new Color(.045f, .065f, .08f), k); RenderSettings.reflectionIntensity = Mathf.Lerp(glow, .26f, k);
    }

    void Update()
    {
        float dt = Time.deltaTime; if (left > 0) left -= dt; bool on = left > 0; if (!on && level <= 0 && fires.Count == 0 && shown > 1) return;
        float was = level; level = Mathf.MoveTowards(level, on ? most : 0, dt / (on && level < most ? 6f : 14f)); effects.Rain(Mathf.Clamp01(level * 1.6f - .6f), dt);
        if (on && level > .75f && (wait -= dt) < 0) { Strike(); wait = Random.Range(3.2f, 7.5f); }
        shown += Mathf.Min(dt, Time.unscaledDeltaTime * 2); float s = shown < .07f ? 1 : shown < .12f ? .15f : shown < .26f ? .85f : Mathf.Max(0, .5f - (shown - .26f) * 2.2f); flash = s;
        for (int i = 0; i < lines.Length; i++) { var l = lines[i]; if (!l.enabled) continue; if (s <= .02f) { l.enabled = false; continue; } Color c = l.startColor; c.a = s * (i == 0 ? .16f : 1); l.startColor = c; if (i == 0) l.endColor = c; else { c.a *= i < 2 ? 1 : .35f; l.endColor = c; } }
        if (was != level || shown < 1.2f) Look(); Spread(dt);
    }

    /// Mostly her masts and funnels, now and then the sea.
    void Strike()
    {
        strikes++; Vector3 to; int top = -1;
        if (!mild && strikes % 4 != 3) for (int n = 0; n < 12 && top < 0; n++) { int i = n < 8 && Random.value < .6f ? Random.Range(0, Vessel.Masts) : Random.Range(0, Tops.Length); if ((i < Vessel.Masts || ship.Standing(i - Vessel.Masts)) && Dry(ship.World(Tops[i]), 6)) top = i; }
        if (top >= 0) to = ship.World(Tops[top]);
        else { float a = Random.value * 6.28f; to = ship.Flat(Mathf.Cos(a) * Random.Range(140f, 420f), Mathf.Sin(a) * (Vessel.Half + Random.Range(66f, 326f))); to.y = Waves.Height(to.x, to.z); effects.Splash(to, 1.1f); }
        Sounds.Play(top >= 0 ? "Thunder_Near" : "Thunder_Far", to, 1.4f, Random.Range(.9f, 1.1f), top >= 0 ? .12f : Random.Range(.5f, 1.1f));
        Draw(to); Vector3 d = to - Camera.main.transform.position; Shader.SetGlobalVector(Where, new Vector4(d.x, 0, d.z, 0).normalized); shown = 0;
        if (top < 0) return; effects.Zap(to, ship.Velocity); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .6f);
        Vector3 foot = new Vector3(Random.Range(-6f, 6f), 0, Tops[top].z + (top < Vessel.Masts ? Random.Range(-6f, 6f) : Random.Range(11f, 15f))); if (fires.Count < Most && Game.ClearDeck(ref foot)) Light(foot, fires.Count > 0 && Random.value < .4f);
    }
    static bool Dry(Vector3 w, float by) { return w.y > Waves.Height(w.x, w.z) + by; }

    static void Jag(Vector3[] p, float rough) { for (int step = p.Length - 1; step > 1; step /= 2) { for (int i = step / 2; i < p.Length; i += step) p[i] = (p[i - step / 2] + p[i + step / 2]) * .5f + Vector3.Scale(Random.insideUnitSphere, new Vector3(1, .35f, 1)) * rough; rough *= .6f; } }

    void Draw(Vector3 to)
    {
        var p = new Vector3[65]; p[64] = to; p[0] = to + new Vector3(Random.Range(-90f, 90f), 430, Random.Range(-90f, 90f)); Jag(p, 46);
        Line(0, p, 15, 15, new Color(.42f, .55f, 1f)); Line(1, p, 2.6f, 1.5f, new Color(.86f, .92f, 1f));
        for (int b = 2; b < lines.Length; b++)
        {
            int from = Random.Range(8, 50); var q = new Vector3[17]; Vector3 way = (p[from + 1] - p[from]).normalized; float len = Random.Range(50f, 150f); q[0] = p[from]; q[16] = p[from] + new Vector3(Random.Range(-1f, 1f), -Random.Range(.35f, 1f), Random.Range(-1f, 1f)).normalized * len + way * 12; Jag(q, len * .15f); Line(b, q, 1.7f, .6f, new Color(.7f, .8f, 1f));
        }
    }
    void Line(int i, Vector3[] p, float a, float b, Color c) { var l = lines[i]; l.positionCount = p.Length; l.SetPositions(p); l.startWidth = a; l.endWidth = b; l.startColor = l.endColor = c; l.enabled = true; }

    void Light(Vector3 at, bool small) { fires.Add(new Blaze { at = at, big = !small, next = Random.Range(7f, 12f), fire = effects.Burn(ship.Body(at.z), at, 1.7f, small ? 24 : 500, true), mark = ship.Scorched(at, 1.8f) }); }

    /// Big fires grow and creep along the deck, and in the end weaken the hull. Small ones burn out in the rain. The sea puts them out.
    void Spread(float dt)
    {
        for (int i = fires.Count - 1; i >= 0; i--)
        {
            var b = fires[i]; if (b.fire.age >= b.fire.life) { fires.RemoveAt(i); continue; } if (!b.big) continue;
            b.fire.size = Mathf.MoveTowards(b.fire.size, 5.4f, dt * .19f); if (b.mark != null) b.mark.size = Mathf.Max(b.mark.size, b.fire.size * 1.15f);
            if (b.fire.size > 4.8f && !b.weak) { b.weak = true; ship.Weaken(b.at.z); }
            if (b.fire.size < 3 || (b.next -= dt) > 0 || fires.Count >= Most) continue; b.next = Random.Range(9f, 15f);
            for (int n = 0; n < 6; n++)
            {
                Vector3 to = new Vector3(Mathf.Clamp(b.at.x + Random.Range(-5f, 5f), -Vessel.Beam * .65f, Vessel.Beam * .65f), 0, b.at.z + (Random.value < .5f ? -1 : 1) * Random.Range(8f, 13f)); if (!Game.ClearDeck(ref to) || !Dry(ship.World(to), 1)) continue;
                bool free = true; foreach (var o in fires) if ((o.at - to).magnitude < 7) free = false; if (free) { Light(to, false); break; }
            }
        }
    }

    public override void Clear() { most = 1; mild = false; left = level = flash = 0; shown = 9; fires.Clear(); foreach (var l in lines) l.enabled = false; Look(); }
}

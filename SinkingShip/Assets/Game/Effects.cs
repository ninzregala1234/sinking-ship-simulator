using System.Collections.Generic;
using UnityEngine;

/// Splashes, spray, explosions, fire, smoke, flying pieces, and white water painted on the sea.
public class Effects : MonoBehaviour
{
    public Material spray, blast, flame, soot, spark, scrap, drops;
    ParticleSystem water, mist, ball, fire, smoke, sparks, bits, tracers, trails; float flash; Vector3 flashAt;
    readonly Vector4[] boil = new Vector4[8]; readonly Vector2[] fade = new Vector2[8]; int next;   // fade: strength, seconds
    readonly Vector4[] shown = new Vector4[8], glows = new Vector4[4];
    static readonly int Boils = Shader.PropertyToID("_Boil"), Glows = Shader.PropertyToID("_Glows");
    static float Rich { get { return Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? .55f : 1; } }   // fewer puffs on the iPad

    /// Something burning on the ship.
    public class Fire { public Transform ship; public Vector3 local; public float size, life, age, puff, lick; public bool deck; }
    readonly List<Fire> fires = new List<Fire>();
    struct Chunk { public Vector3 at, v; public float left, trail; } readonly List<Chunk> chunks = new List<Chunk>();

    void Awake()
    {
        rain = Drops();
        water = Make("Water", spray, 1400, 1.6f, new Color(.93f, .97f, 1f, .8f), .3f, 2.1f, 0);
        mist = Make("Mist", spray, 400, .12f, new Color(.9f, .95f, 1f, .4f), .5f, 3f, 0);
        smoke = Make("Smoke", soot, 900, -.02f, new Color(.13f, .122f, .118f, .72f), .3f, 2.9f, .35f);
        ball = Make("Fireball", blast, 400, -.05f, new Color(.06f, .055f, .05f, 1f), .35f, 1.6f, 2.2f);
        fire = Make("Flames", flame, 500, -.12f, new Color(.07f, .06f, .055f, .95f), .8f, .7f, .3f);
        sparks = Make("Sparks", spark, 400, 1, new Color(1f, .62f, .25f, 1f), 1, .3f, .25f); var sr = sparks.GetComponent<ParticleSystemRenderer>(); sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = .045f; sr.lengthScale = 1; var sheet = sparks.textureSheetAnimation; sheet.enabled = false;
        bits = Make("Pieces", scrap, 260, 1, Color.white, 1, 1, .12f); var br = bits.GetComponent<ParticleSystemRenderer>(); br.renderMode = ParticleSystemRenderMode.Mesh; br.SetMeshes(new[] { Wound.Scrap(1), Wound.Scrap(2), Wound.Scrap(3), Wound.Scrap(4) }); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        br.alignment = ParticleSystemRenderSpace.World; sheet = bits.textureSheetAnimation; sheet.enabled = false; var co = bits.colorOverLifetime; co.enabled = false; var ro = bits.rotationOverLifetime; ro.separateAxes = true; ro.x = ro.y = ro.z = new ParticleSystem.MinMaxCurve(-5, 5); br.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
        if (War.On || Story.On) { tracers = Make("Tracers", spark, 600, 0, Color.white, 1, 1, 0); var tr = tracers.GetComponent<ParticleSystemRenderer>(); tr.renderMode = ParticleSystemRenderMode.Stretch; tr.velocityScale = .035f; tr.lengthScale = 1.5f; sheet = tracers.textureSheetAnimation; sheet.enabled = false; trails = Make("Trails", spray, 700, 0, new Color(.93f, .94f, .95f, .75f), .6f, 2.3f, .4f); }
        Shader.SetGlobalVectorArray(Boils, shown); Shader.SetGlobalVectorArray(Glows, glows);
    }

    ParticleSystem Make(string n, Material m, int max, float gravity, Color c, float from, float to, float drag)
    {
        var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop();
        var main = p.main; main.loop = false; main.playOnAwake = false; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = gravity; main.startColor = c; main.startRotation3D = false;
        var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
        var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from, 0, (to - from) * 2.4f), new Keyframe(1, to, 0, 0)));
        var col = p.colorOverLifetime; col.enabled = true; var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .05f), new GradientAlphaKey(.85f, .5f), new GradientAlphaKey(0, 1) }); col.color = grad;
        var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-.35f, .35f);
        if (drag > 0) { var lim = p.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 1000; lim.drag = drag; lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = false; }
        var sheet = p.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = sheet.numTilesY = 2; sheet.frameOverTime = 0; sheet.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
        var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 3; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX });
        return p;
    }

    static void Puff(ParticleSystem p, Vector3 at, Vector3 v, float size, float life)
    {
        var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, rotation = Random.value * 360 }; p.Emit(e, 1);
    }
    static Vector3 Dome(float up) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * up; return d; }

    public void Smoke(Vector3 at, Vector3 v, float size, float life) { if (Random.value < Rich + .2f) Puff(smoke, at, v, size, life); }
    /// Bright points of a rocket.
    public void Star(Vector3 at, Vector3 v, float size, float life, Color32 c, int n = 1) { for (int i = 0; i < n; i++) { var e = new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * .4f, velocity = v + Random.insideUnitSphere * 1.5f, startSize = size, startLifetime = life * Random.Range(.6f, 1f), startColor = c }; sparks.Emit(e, 1); } }
    public void Burst(Vector3 at) { for (int i = 0; i < 90; i++) Star(at, Random.onUnitSphere * Random.Range(9f, 17f) + Vector3.up * 4, Random.Range(1.1f, 2f), Random.Range(2.2f, 4f), new Color32(255, 250, 235, 255)); for (int i = 0; i < 9 * Rich; i++) Puff(mist, at + Random.insideUnitSphere * 4, Random.insideUnitSphere * 3, Random.Range(5f, 9f), Random.Range(3f, 6f)); }

    /// White steam from the whistle on the first funnel.
    public void Whistle(Vector3 at) { whistle = 3.6f; whistleAt = at; }
    float whistle, steamy; Vector3 whistleAt;

    // ---- War
    /// A shell or bullet in the air: a short bright streak. Call it every frame.
    public void Tracer(Vector3 at, Vector3 v, float size, Color32 c) { var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = Mathf.Max(.045f, Time.deltaTime * 1.5f), startColor = c }; tracers.Emit(e, 1); }
    /// White smoke behind a rocket.
    public void Trail(Vector3 at, float size) { if (Random.value < Rich + .1f) Puff(trails, at + Random.insideUnitSphere, Random.insideUnitSphere * 1.5f, size, Random.Range(1.6f, 2.6f)); }
    /// A shell hits: a small explosion, so that many at once still look good.
    public void Shot(Vector3 at, Vector3 up, Vector3 drift, float big)
    {
        Sounds.Play("Blast", at, .55f * big, 1.35f - .2f * big); for (int i = 0; i < 13 * Rich; i++) { Vector3 d = Dome(1); Puff(ball, at + d * 2 * big, (d * .8f + up * .6f) * Random.Range(5f, 15f) * big + drift, Random.Range(5f, 10f) * big, Random.Range(.6f, 1.4f)); }
        for (int i = 0; i < 7 * Rich; i++) Puff(smoke, at + Random.insideUnitSphere * 3 * big, new Vector3(Random.Range(-2f, 2f), Random.Range(4f, 10f), Random.Range(-2f, 2f)) * big + drift * .6f, Random.Range(5f, 9f) * big, Random.Range(2.5f, 5f)); for (int i = 0; i < 16 * Rich; i++) Puff(sparks, at, (Dome(1) + up * .4f) * Random.Range(8f, 26f) + drift, Random.Range(.3f, .7f) * big, Random.Range(.4f, 1.2f)); if (flash < 5000 * big) Flash(at + up * 6, 5000 * big);
    }
    /// Fire and smoke from the end of a gun.
    public void Muzzle(Vector3 at, Vector3 way, float big) { for (int i = 0; i < 7; i++) Puff(ball, at + way * i * big, way * Random.Range(8f, 34f) * big + Random.insideUnitSphere * 3 * big, Random.Range(2.5f, 5f) * big, Random.Range(.25f, .6f)); for (int i = 0; i < 5 * Rich; i++) Puff(mist, at + way * 3 * big, way * Random.Range(6f, 22f) * big + Random.insideUnitSphere * 3, Random.Range(4f, 7f) * big, Random.Range(1f, 2.2f)); if (flash < 2500 * big) Flash(at + way * 5, 2500 * big); }

    void Flash(Vector3 at, float strength) { flashAt = at; flash = strength; }

    /// Pieces thrown out by a blast. The big ones trail smoke and splash into the sea.
    void Pieces(Vector3 at, Vector3 way, Vector3 drift, int small, int big, float power)
    {
        for (int i = 0; i < small * Rich; i++) Puff(bits, at + Random.insideUnitSphere * 2, (Dome(1.3f) * .8f + way * .7f) * Random.Range(.35f, 1f) * power + drift, Random.Range(.35f, 1.3f), Random.Range(3f, 6f));
        for (int i = 0; i < 90 * Rich; i++) Puff(sparks, at + Random.insideUnitSphere * 2, (Dome(1) + way * .5f) * Random.Range(.5f, 1.7f) * power + drift, Random.Range(.25f, .6f), Random.Range(.6f, 2f));
        for (int i = 0; i < big; i++) { Vector3 v = (Dome(1.5f) + way * .5f) * Random.Range(.6f, 1f) * power + drift; Puff(bits, at, v, Random.Range(1.5f, 2.6f), 9); chunks.Add(new Chunk { at = at, v = v, left = 9 }); }
    }

    void Fireball(Vector3 at, Vector3 way, Vector3 drift, float big)
    {
        for (int i = 0; i < 62 * Rich; i++) { Vector3 d = Dome(1.2f); Puff(ball, at + d * 2 * big, (d * Random.Range(.3f, 1f) + way * .5f) * 27 * big + drift, Random.Range(7f, 14f) * big, Random.Range(1.1f, 2.5f)); }
        for (int i = 0; i < 46 * Rich; i++) Puff(smoke, at + Random.insideUnitSphere * 5 * big + Vector3.up * 4, new Vector3(Random.Range(-3f, 3f), Random.Range(5f, 15f), Random.Range(-3f, 3f)) * big + drift * .6f, Random.Range(8f, 15f) * big, Random.Range(6f, 12f));
    }

    /// Torpedo at the waterline: a tall column of water, a fireball in it, steel flying.
    /// tall: 1 is a torpedo. A mine deeper down throws up more water and shows less fire.
    public void Explosion(Vector3 at, Vector3 outward, Vector3 drift, float tall = 1)
    {
        Sounds.Play("Blast_Water", at, 1, tall > 1.2f ? .86f : 1);
        for (int i = 0; i < 420 * Rich * tall; i++)
        {
            float h = Random.value; Vector2 c = Random.insideUnitCircle;                                       // tall column, narrow at the top
            Puff(water, at + outward * 3 + new Vector3(c.x, 0, c.y) * 5 * tall, new Vector3(c.x, 0, c.y) * (12 - 8 * h) * tall + outward * 4 + Vector3.up * (8 + 42 * h) * Mathf.Sqrt(tall) + drift * .5f, Random.Range(3.5f, 11f) * (1.15f - .5f * h) * Mathf.Sqrt(tall), Random.Range(2.6f, 4.8f) * Mathf.Sqrt(tall));
        }
        for (int i = 0; i < 46 * Rich; i++) { Vector2 c = Random.insideUnitCircle.normalized; Puff(mist, at + Vector3.up * 3, new Vector3(c.x, Random.Range(.1f, .6f), c.y) * Random.Range(6f, 15f), Random.Range(10f, 18f), Random.Range(3f, 6f)); }
        Fireball(at + outward * 2 + Vector3.up * 3, outward * .8f + Vector3.up * .3f, drift, .85f / tall); Pieces(at + outward * 2 + Vector3.up * 3, outward, drift, 50, 6, 24);
        Flash(at + outward * 9 + Vector3.up * 7, 9000); Boil(at + outward * 6, 30, 1, 24);
    }

    /// Bomb on the deck: fireball rolling up into black smoke, planks and plates flying.
    public void Bomb(Vector3 at, Vector3 up, Vector3 drift)
    {
        Sounds.Play("Blast", at); Fireball(at + up * 2, up * .7f, drift, 1.15f); Pieces(at + up * 2, up, drift, 110, 11, 27); Flash(at + up * 9, 16000);
        for (int i = 0; i < 40 * Rich; i++) { float a = Random.value * 6.28f; Vector3 d = new Vector3(Mathf.Cos(a), .12f, Mathf.Sin(a)); Puff(smoke, at + d * 4 + up, d * Random.Range(12f, 24f) + drift, Random.Range(4f, 8f), Random.Range(1.5f, 3.2f)); }   // dust rolling along the deck
    }

    public Fire Burn(Transform ship, Vector3 local, float size, float life, bool deck) { var f = new Fire { ship = ship, local = local, size = size, life = life, deck = deck }; fires.Add(f); return f; }

    public void Steam(Vector3 at, Vector3 v, float size, float life) { if (Random.value < Rich + .2f) Puff(mist, at, v, size, life); }

    /// Fire and steam shooting out through her side.
    public void Jet(Vector3 at, Vector3 outward, Vector3 drift)
    {
        for (int i = 0; i < 26 * Rich; i++) Puff(ball, at, (outward + Random.insideUnitSphere * .45f) * Random.Range(10f, 34f) + drift, Random.Range(4f, 9f), Random.Range(.8f, 1.8f));
        for (int i = 0; i < 40 * Rich; i++) Puff(mist, at, (outward + Random.insideUnitSphere * .6f) * Random.Range(8f, 30f) + drift, Random.Range(5f, 11f), Random.Range(2f, 5f));
        Pieces(at, outward, drift, 40, 5, 25); Boil(at + outward * 12, 26, .9f, 16);
    }

    float grind;
    /// Steel on ice: ice dust, spray and a few sparks.
    public void Scrape(Vector3 at, Vector3 outward, Vector3 drift, float dt)
    {
        Sounds.Level("Grind", at, .6f);
        for (grind += dt * 70 * Rich; grind > 1; grind--)
        {
            Vector3 p = at + new Vector3(Random.Range(-3f, 3f), Random.Range(-1f, 6f), Random.Range(-3f, 3f)); float r = Random.value;
            if (r < .5f) Puff(mist, p, Random.insideUnitSphere * 5 + Vector3.up * 3 + drift, Random.Range(2.5f, 6f), Random.Range(1f, 2.6f)); else if (r < .8f) Puff(water, p, outward * Random.Range(1f, 6f) + Vector3.up * Random.Range(3f, 11f) + drift, Random.Range(1.5f, 3.5f), Random.Range(.8f, 1.6f)); else Puff(sparks, p, Random.insideUnitSphere * 9 + Vector3.up * 5 + outward * 4 + drift, Random.Range(.18f, .4f), Random.Range(.4f, 1f));
        }
    }
    /// One puff of flying water. fine: thin spray.
    public void Foam(bool fine, Vector3 at, Vector3 v, float size, float life) { if (Random.value < Rich) Puff(fine ? mist : water, at, v, size, life); }
    public void Frost(Vector3 at, Vector3 drift) { for (int i = 0; i < 7 * Rich; i++) Puff(mist, at + Random.insideUnitSphere, Random.insideUnitSphere * 3 + drift, Random.Range(1.2f, 3f), Random.Range(.6f, 1.5f)); }

    /// Steel tearing steel.
    public void Grind(Vector3 at, Vector3 outward, Vector3 drift, float dt)
    { Sounds.Level("Grind", at, Mathf.Clamp01(dt * 90) * .9f); for (grind += dt * 150 * Rich; grind > 1; grind--) { if (Random.value < .7f) Puff(sparks, at, (outward + Random.insideUnitSphere) * Random.Range(5f, 16f) + Vector3.up * 5 + drift, Random.Range(.2f, .5f), Random.Range(.5f, 1.3f)); else Puff(smoke, at, outward * 3 + Random.insideUnitSphere * 3 + drift, Random.Range(2f, 4.5f), Random.Range(1f, 2.4f)); } }

    /// Something heavy lands: dust and broken pieces, no fire.
    public void Crash(Vector3 at, Vector3 way, Vector3 drift, float big = 1)
    {
        Sounds.Play("Crash", at, Mathf.Clamp01(.35f + big * .6f), big < 1 ? 1.15f : .95f);
        for (int i = 0; i < 44 * Rich * big; i++) { Vector3 d = Random.onUnitSphere; Puff(smoke, at + d * 3 * big, (d + way * .6f) * Random.Range(5f, 17f) * big + drift, Random.Range(4f, 9f) * big, Random.Range(1.6f, 3.8f)); }
        Pieces(at, way, drift, (int)(70 * big), (int)(6 * big), 19 * Mathf.Sqrt(big)); Flash(at + way * 4, 2600 * big);
    }
    /// A slow brown cloud where something heavy hits the seabed.
    public void Mud(Vector3 at, float big) { for (int i = 0; i < 16 * Rich + 4; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * .5f; var e = new ParticleSystem.EmitParams { position = at + d * 5 * big, velocity = d * Random.Range(4f, 13f) * big, startSize = Random.Range(9f, 18f) * big, startLifetime = Random.Range(7f, 14f), rotation = Random.value * 360, startColor = new Color(.50f, .47f, .40f, .6f) }; smoke.Emit(e, 1); } }
    public void Bow(Vector3 at, Vector3 v) { at.y = Waves.Height(at.x, at.z); if (Random.value < Rich) Puff(water, at, v + Vector3.up * Random.Range(2f, 6f), Random.Range(1.6f, 3.6f), Random.Range(.7f, 1.4f)); }
    public void Zap(Vector3 at, Vector3 drift) { for (int i = 0; i < 80 * Rich; i++) Puff(sparks, at, Random.insideUnitSphere * 22 + Vector3.up * 4 + drift, Random.Range(.3f, .7f), Random.Range(.6f, 1.7f)); for (int i = 0; i < 6 * Rich; i++) Puff(mist, at, Random.insideUnitSphere * 3 + drift, Random.Range(1.5f, 3f), Random.Range(1f, 2f)); Flash(at, 5000); }

    /// Thousands of rain streaks. The shader moves them, always round the camera.
    MeshRenderer Drops()
    {
        int n = (int)(7000 * Rich); var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var t = new int[n * 6]; var old = Random.state; Random.InitState(5);
        for (int i = 0; i < n; i++)
        {
            Vector3 s = new Vector3(Random.value, Random.value, Random.value); for (int k = 0; k < 4; k++) { v[i * 4 + k] = s; uv[i * 4 + k] = new Vector2(k % 2 * 2 - 1, k / 2); }
            int o = i * 6, q = i * 4; t[o] = q; t[o + 1] = q + 1; t[o + 2] = q + 2; t[o + 3] = q + 1; t[o + 4] = q + 3; t[o + 5] = q + 2;
        }
        Random.state = old; var m = new Mesh { name = "Rain", vertices = v, uv = uv, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f) };
        var g = new GameObject("Rain"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = drops; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; return r;
    }

    [System.NonSerialized] public Vector3 wind = new Vector3(13, -52, 6); MeshRenderer rain; Vector3 fallen; static readonly int RainMove = Shader.PropertyToID("_RainMove"), RainWay = Shader.PropertyToID("_RainWay");
    /// Rain all round the camera. level: 0 to 1.
    public void Rain(float level, float dt)       // wind: Typhoon turns it
    {
        rain.enabled = level > 0; if (level <= 0) return; Sounds.Level("Rain", level * .5f); Sounds.Level("Wind", level * .75f); fallen += wind * Mathf.Min(dt, .05f);
        for (int i = 0; i < 3; i++) fallen[i] = Mathf.Repeat(fallen[i], 90);
        Vector3 way = wind.normalized; Shader.SetGlobalVector(RainMove, new Vector4(fallen.x, fallen.y, fallen.z, level)); Shader.SetGlobalVector(RainWay, way);
    }
    public void Splash(Vector3 at, float big)
    {
        at.y = Waves.Height(at.x, at.z); Sounds.Play("Splash", at, Mathf.Clamp01(big * .8f), Mathf.Lerp(1.25f, .8f, big * .6f));
        for (int i = 0; i < 60 * big; i++) { Vector2 c = Random.insideUnitCircle; Puff(water, at + new Vector3(c.x, 0, c.y) * 4 * big, new Vector3(c.x * 8, Random.Range(5f, 19f), c.y * 8) * Mathf.Sqrt(big), Random.Range(3f, 6f) * big, Random.Range(1.4f, 2.6f)); }
        Boil(at, 20 * big, 1, 14);
    }

    public void Bubbles(Vector3 at) { Sounds.Level("Flood", at, .95f); for (int i = 0; i < 5; i++) Puff(water, at + Random.insideUnitSphere * 4, new Vector3(Random.Range(-2f, 2f), Random.Range(3f, 9f), Random.Range(-2f, 2f)), Random.Range(3f, 7f), Random.Range(.8f, 1.6f)); }

    /// Sea rushing in through a hole: low white spray thrown into the ship.
    public void Pour(Vector3 at, Vector3 into, Vector3 drift) { Sounds.Level("Flood", at, .75f); Puff(water, at, into * Random.Range(3f, 9f) + Vector3.up * Random.Range(.5f, 3.2f) + drift, Random.Range(.7f, 1.9f), Random.Range(.4f, .9f)); }

    /// White water on the surface that spreads and fades.
    public void Boil(Vector3 at, float radius, float strength, float seconds)
    { int i = next++ % 8; boil[i] = new Vector4(at.x, at.z, radius, seconds); fade[i] = new Vector2(strength, seconds); }

    public void Clear()
    {
        foreach (var p in new[] { water, mist, ball, fire, smoke, sparks, bits }) p.Clear(); fires.Clear(); chunks.Clear(); flash = whistle = 0; rain.enabled = false;
        System.Array.Clear(boil, 0, 8); System.Array.Clear(fade, 0, 8);
    }

    void Flames(Fire f, int slot, float dt)
    {
        f.age += dt; Vector3 at = f.ship.TransformPoint(f.local), up = f.ship.up; float grow = Mathf.Clamp01(f.age / 2) * Mathf.Clamp01((f.life - f.age) / 12);
        if (at.y < Waves.Height(at.x, at.z) + .3f)                                                            // the sea puts it out, with steam
        { for (int i = 0; i < 26 * Rich * grow; i++) { if (i == 0 && f.size > 2) Sounds.Play("Steam", at, .8f); Puff(mist, at + Random.insideUnitSphere * f.size, Vector3.up * Random.Range(4f, 12f), Random.Range(5f, 10f), Random.Range(2f, 5f)); } f.age = f.life; return; }
        Sounds.Level("Fire", at, Mathf.Clamp01(f.size * grow / 6)); float s = f.size * grow, fast = Mathf.Max(1, Time.timeScale * .6f);
        for (f.lick += dt * 34 * Rich * grow / fast; f.lick > 1; f.lick--) { Vector2 c = Random.insideUnitCircle; Puff(fire, at + f.ship.TransformDirection(new Vector3(c.x, 0, c.y)) * s * .8f - up * (f.deck ? 1 : 0), Vector3.up * Random.Range(6f, 12f) + new Vector3(c.x, 0, c.y) * 1.2f + Drift(f) * .85f, s * Random.Range(.5f, 1.1f), Random.Range(.5f, 1.15f)); if (Random.value < .1f) Puff(sparks, at, new Vector3(c.x * 4, Random.Range(6f, 15f), c.y * 4), Random.Range(.15f, .3f), Random.Range(1f, 2.4f)); }
        for (f.puff += dt * 13 * Rich * grow / fast; f.puff > 1; f.puff--) Puff(smoke, at + Random.insideUnitSphere * s * .5f + Vector3.up * s * .8f, new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(6f, 10f), Random.Range(-1.2f, 1.2f)) + Drift(f) * .5f, s * Random.Range(1.4f, 2.5f), Random.Range(9f, 15f));
        if (slot < 4) { Vector3 g = at + up * s * .7f; glows[slot] = new Vector4(g.x, g.y, g.z, 15 * s * (.8f + .4f * Mathf.PerlinNoise(Time.time * 7, slot * 9))); }
    }
    Vector3 Drift(Fire f) { var s = f.ship.GetComponentInParent<Sinking>(); return s ? s.Velocity : Vector3.zero; }

    void Update()
    {
        float dt = Time.deltaTime; System.Array.Clear(glows, 0, 4);
        if (whistle > 0) { whistle -= Time.unscaledDeltaTime; for (steamy += Time.unscaledDeltaTime * 45 * Rich; steamy > 1; steamy--) Puff(mist, whistleAt, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(9f, 17f), Random.Range(-1.5f, 1.5f)), Random.Range(1.6f, 3f), Random.Range(1.2f, 2.4f)); }
        for (int i = fires.Count - 1; i >= 0; i--) { if (!fires[i].ship) { fires.RemoveAt(i); continue; } Flames(fires[i], i + 1, dt); if (fires[i].age >= fires[i].life) fires.RemoveAt(i); }
        if (flash > 1) { glows[0] = new Vector4(flashAt.x, flashAt.y, flashAt.z, flash); flash *= Mathf.Exp(-dt * 6); }
        Shader.SetGlobalVectorArray(Glows, glows);
        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            var c = chunks[i]; c.v += Physics.gravity * dt; c.v *= Mathf.Exp(-.12f * dt); c.at += c.v * dt; c.left -= dt; c.trail += dt * 22 * Rich;
            for (; c.trail > 1; c.trail--) Puff(smoke, c.at, Random.insideUnitSphere, Random.Range(1f, 2f), Random.Range(1.2f, 2.6f));
            if (c.at.y < Waves.Height(c.at.x, c.at.z)) { Splash(c.at, .28f); chunks.RemoveAt(i); } else if (c.left < 0) chunks.RemoveAt(i); else chunks[i] = c;
        }
        for (int i = 0; i < 8; i++)
        {
            boil[i].w = Mathf.Max(0, boil[i].w - dt); float left = fade[i].y > 0 ? boil[i].w / fade[i].y : 0;
            shown[i] = new Vector4(boil[i].x, boil[i].y, boil[i].z * (1.5f - .7f * left), fade[i].x * Mathf.Sqrt(left));
        }
        Shader.SetGlobalVectorArray(Boils, shown);
    }
}

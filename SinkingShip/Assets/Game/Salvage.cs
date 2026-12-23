using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Sandbox: raise the wreck and restore her. A film in six parts: the salvage ship comes and divers go down, ten years later, the front part is lifted,
/// the back part, the dry dock, the launch. While it runs the ship, the people and the play camera stand still; Finish puts everything back.
[DefaultExecutionOrder(300)]
public class Salvage : MonoBehaviour
{
    public Sinking ship; public Game game; public OrbitCamera orbit; public Crowd crowd; public Rescue rescue; public Helm helm; public Effects effects; public Port port; public Waves sea; public Material paint, water; public Sprite disc; public Font font, title; public RectTransform buttons;
    public static bool On { get; private set; } public string Part { get; private set; } = "";       // Part: for the tests
    static readonly int Age = Shader.PropertyToID("_Age"), Old = Shader.PropertyToID("_Old"), Noise = Shader.PropertyToID("_AgeNoise"), Dry = Shader.PropertyToID("_DryDock"), Under = Shader.PropertyToID("_Under"), Fore = Shader.PropertyToID("_ShipFromWorld"), Aft = Shader.PropertyToID("_SternFromWorld"), Shape = Shader.PropertyToID("_ShipShape"), Place = Shader.PropertyToID("_ShipPlace"), Wash = Shader.PropertyToID("_ShipWash"), Bend = Shader.PropertyToID("_ShipBend");
    static readonly Vector3 Site = new Vector3(0, 0, 1700); const float Yaw = 150;       // where she comes up: open water, Halden behind, the sun on her side
    Camera eye; GameObject call, film; CanvasGroup hidden; Image veil; Text words; Texture3D plain, noise; SalvageKit kit; Transform focus, before; bool skip; float idle, foam, boil; Coroutine running;

    // ---- start and end
    void Awake()
    {
        On = false; eye = orbit.GetComponent<Camera>(); plain = new Texture3D(1, 1, 1, TextureFormat.RGBA32, false); plain.SetPixels32(new[] { new Color32(128, 128, 128, 255) }); plain.Apply(); Shader.SetGlobalTexture(Noise, plain); Clean();
        call = Pill("Salvage button", buttons, new Vector2(0, 1), new Vector2(26.5f, -161), new Vector2(232, 52), "Call salvage ship", Call); call.SetActive(false);
        film = new GameObject("Salvage film", typeof(RectTransform)); var r = Fill(film.transform, buttons.parent); veil = Fill(new GameObject("Veil", typeof(RectTransform)).transform, r).gameObject.AddComponent<Image>(); veil.raycastTarget = false; veil.color = Color.clear;
        words = Fill(new GameObject("Words", typeof(RectTransform)).transform, r).gameObject.AddComponent<Text>(); words.font = title; words.fontSize = 54; words.alignment = TextAnchor.MiddleCenter; words.color = Color.clear; words.raycastTarget = false; var safe = Fill(new GameObject("Safe", typeof(RectTransform)).transform, r); safe.gameObject.AddComponent<SafeArea>();
        Pill("Skip button", safe, new Vector2(1, 0), new Vector2(-28, 28), new Vector2(120, 56), "Skip", () => skip = true); film.SetActive(false);
    }
    void OnDestroy() { On = false; Clean(); if (kit != null) kit.Scrap(); Destroy(plain); if (noise) Destroy(noise); Shader.SetGlobalTexture(Noise, null); }
    static void Clean() { Shader.SetGlobalFloat(Age, 0); Shader.SetGlobalVector(Old, Vector4.zero); Shader.SetGlobalVector(Dry, Vector4.zero); }
    static RectTransform Fill(Transform t, Transform parent) { var r = (RectTransform)t; r.SetParent(parent, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    GameObject Pill(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, string s, System.Action go)
    {
        System.Func<string, Transform, Color, Vector2, Vector2, Image> make = (n, p, c, a, z) => { var i = new GameObject(n).AddComponent<Image>(); i.sprite = disc; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 47 / 26f; i.color = c; var r = i.rectTransform; r.SetParent(p, false); r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = a; r.sizeDelta = z; return i; };
        var edge = make(name, parent, new Color(1, 1, 1, .38f), at, size + Vector2.one * 3); edge.raycastPadding = Vector4.one * -8; var back = make("Back", edge.transform, new Color(.03f, .10f, .15f, 1), new Vector2(corner.x > 0 ? -1.5f : 1.5f, corner.y > 0 ? -1.5f : 1.5f), size); back.raycastTarget = false;
        var t = Fill(new GameObject("Text", typeof(RectTransform)).transform, back.transform).gameObject.AddComponent<Text>(); t.font = font; t.fontSize = 20; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.text = s; t.raycastTarget = false;
        var b = edge.gameObject.AddComponent<Button>(); b.targetGraphic = back; var n2 = b.navigation; n2.mode = Navigation.Mode.None; b.navigation = n2; b.onClick.AddListener(() => { Sounds.Play("Tap", .5f); go(); }); return edge.gameObject;
    }

    /// Both halves lie on the seabed, and this is the Sandbox.
    public bool Ready { get { if (On || War.On || Story.On || Voyage.On || MainMenu.Open || Harbour.Busy || Walker.On || ship.Held || !ship.Broken) return false; foreach (var p in ship.flood.parts) if (p.touch < 2) return false; return true; } }
    void Update()
    {
        bool can = Ready; if (call.activeSelf != can) call.SetActive(can); if (!On) return;
        idle += Mathf.Min(.1f, Time.unscaledDeltaTime); if (idle > 6) { Debug.LogWarning("Salvage stopped in: " + Part); Finish(); veil.color = words.color = Color.clear; film.SetActive(false); }       // never leave the player stuck
    }
    public void Call() { if (!Ready) return; On = true; idle = 0; skip = false; running = StartCoroutine(Film()); }
    public void Skip() { skip = true; }
    /// For the web test: tear her in half at once.
    public void TestTear() { for (int i = -2; i <= 2; i++) ship.Hit(new Vector3(ShipMap.Half(0, i * .3f * Vessel.Half), 0, i * .3f * Vessel.Half), i % 2 == 0 ? 1 : -1); ship.Snap(); }

    IEnumerator Film()
    {
        call.SetActive(false); film.SetActive(true); game.SetSpeed(0); if (!hidden) hidden = buttons.gameObject.AddComponent<CanvasGroup>(); hidden.alpha = 0; hidden.blocksRaycasts = hidden.interactable = false; yield return Fade(1, .4f);
        foreach (var a in game.others) a.Clear(); effects.Clear(); Notice.Hush(); rescue.Clear(); crowd.Clear(); foreach (var b in crowd.boats) b.hull.gameObject.SetActive(false); crowd.enabled = rescue.enabled = ship.enabled = ship.Ride.enabled = orbit.enabled = false; OrbitCamera.Surface(); OrbitCamera.shake = 0; Sounds.Hush();
        if (!focus) focus = new GameObject("Salvage focus").transform; before = sea.follow; sea.follow = focus; foreach (var t in ship.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Funnel_")) t.gameObject.SetActive(false);
        yield return Arrive(); yield return Dive(); yield return Years(); yield return Lift(0); yield return Lift(1); yield return Restore(); yield return Fade(1, .5f); Finish(); yield return null; yield return null; yield return Fade(0, .7f); film.SetActive(false);
    }
    /// Everything as it was, with a whole ship at sea before the harbour.
    void Finish()
    {
        if (running != null && idle > 6) StopCoroutine(running); running = null; Clean(); if (kit != null) kit.Scrap(); kit = null; float z = Vessel.Berth.z + Vessel.Half * 2 + 130; if (before) sea.follow = before; Part = "";
        game.Restart(); ship.Refloat(new Vector3(Port.Edge + Vessel.Beam + 12, 0, z), 0, 7); helm.Clear(); orbit.enabled = ship.Ride.enabled = ship.enabled = rescue.enabled = crowd.enabled = true; orbit.Jump(); hidden.alpha = 1; hidden.blocksRaycasts = hidden.interactable = true; On = false; Notice.Say("Good as new! She sails again", 6);
    }

    // ---- tools
    IEnumerator Fade(float to, float seconds) { float a = veil.color.a; for (float t = 0; t < seconds; ) { t += Mathf.Min(.05f, Time.unscaledDeltaTime); idle = 0; veil.color = new Color(0, 0, 0, Mathf.Lerp(a, to, t / seconds)); yield return null; } veil.color = new Color(0, 0, 0, to); }
    IEnumerator Run(float seconds, System.Action<float> step) { for (float t = 0; t < seconds && !skip; ) { t += Mathf.Min(.1f, Time.deltaTime); idle = 0; step(Mathf.Clamp01(t / seconds)); yield return null; } }
    /// Black, throw away the last part, get the next one ready, and look at it.
    IEnumerator Next(string part, System.Action ready) { yield return Fade(1, .35f); if (kit != null) kit.Scrap(); kit = null; effects.Clear(); Part = part; skip = false; ready(); yield return null; idle = 0; yield return null; idle = 0; yield return Fade(0, .45f); }
    static float Ease(float u) { return Mathf.SmoothStep(0, 1, u); }
    float Big { get { return Mathf.Clamp(Mathf.Max(Vessel.Size, Vessel.Beam / 14), .55f, 3); } }
    void Look(Vector3 from, Vector3 at, bool under = false)
    {
        Vector3 p = at + (from - at) * Mathf.Max(1, 1.44f / eye.aspect); p.y = under ? Mathf.Min(-7, Mathf.Max(p.y, Seabed.Ground(p.x, p.z) + 4)) : Mathf.Max(p.y, Mathf.Max(Waves.Height(p.x, p.z) + 2.5f, Port.Ground(p.x, p.z) + 4));
        OrbitCamera.Under = under; Shader.SetGlobalVector(Under, under ? new Vector4(1, .8f / Mathf.Max(150, Vessel.Half * 2), p.y, 0) : Vector4.zero); eye.transform.position = p; eye.transform.LookAt(at); focus.position = new Vector3(at.x, 0, at.z);
    }
    void Pose(Vector3 a, Quaternion q, Vector3 b, Quaternion r) { ship.transform.SetPositionAndRotation(a, q); ship.Body(-9999).SetPositionAndRotation(b, r); Matrices(); }
    void Matrices() { Shader.SetGlobalMatrix(Fore, ship.transform.worldToLocalMatrix); Shader.SetGlobalMatrix(Aft, ship.Body(-9999).worldToLocalMatrix); }
    /// The sea sees this hull: foam along her side, and a wake.
    void Float(Transform hull, float half, float beam, float speed) { Vector3 p = hull.position, f = hull.forward; Shader.SetGlobalMatrix(Fore, hull.worldToLocalMatrix); Shader.SetGlobalMatrix(Aft, hull.worldToLocalMatrix); Shader.SetGlobalVector(Shape, new Vector4(half, beam, 1, 0)); Shader.SetGlobalVector(Place, new Vector4(p.x, p.z, f.x, f.z)); Shader.SetGlobalFloat(Bend, 0); Shader.SetGlobalFloat(Wash, speed); }
    void Sunk() { Shader.SetGlobalVector(Shape, new Vector4(Vessel.Half, Vessel.Beam, 0, 0)); Shader.SetGlobalFloat(Wash, 0); Matrices(); }
    SalvageKit.Lifter Salvor(Transform place, float from, float to, bool rigged)
    {
        float k = Big, mid = (from + to) * .5f; var z = new[] { -(to - from) * .25f, (to - from) * .25f }; for (int i = 0; i < 2; i++) for (int m = 0; m < Vessel.Masts; m++) if (Mathf.Abs(z[i] + mid - Vessel.Tops[m].z) < 4 * k) z[i] -= 7 * k * Mathf.Sign(z[i]);
        return kit.Salvor(z, k, Vessel.DeckHigh * 1.25f + 18 * k, Vessel.Beam, Vessel.Keel, Vessel.Side - 1, paint, crowd.boatCranes, crowd.boatPaint, crowd.boatHull, place, rigged);
    }
    void Kit(float low = 0) { kit = new SalvageKit(port.look, low); }
    Transform Spot() { var t = kit.Empty("Site"); t.SetPositionAndRotation(Site, Quaternion.Euler(0, Yaw, 0)); return t; }

    // ---- 1: the salvage ship comes, divers go down
    IEnumerator Arrive()
    {
        SalvageKit.Lifter l = null; Transform s = null; float k = Big, puff = 0; System.Action<float> step = u =>
        {
            float e = 1 - (1 - u) * (1 - u), z = Mathf.Lerp(-330 * k, 0, e); Vector3 at = l.ship.localPosition; at.z = z; l.ship.localPosition = at; at = l.ship.position; at.y = Waves.Height(at.x, at.z) * .35f; l.ship.position = at; Float(l.ship, 118 * k, 21 * k, 1 - u * .9f); Sounds.Level("Wash", .3f * (1 - u)); Sounds.Level("Engine", .25f);
            for (puff += Time.deltaTime * 9; puff > 1; puff--) effects.Smoke(l.ship.TransformPoint(l.funnel), new Vector3(1.5f, Random.Range(4f, 7f), 0), Random.Range(3f, 5f) * k, Random.Range(4f, 7f)); Look(s.TransformPoint((-120 - 60 * u) * k, 20 * k, (150 - 30 * u) * k), s.TransformPoint(40 * k, 24 * k, z * .55f));
        };
        yield return Next("arrive", () => { Kit(); s = Spot(); l = Salvor(s, Vessel.Cut, Vessel.Half, false); step(0); Sounds.Play("Horn_Other", 1, .8f); }); yield return Run(9, step);
    }
    IEnumerator Dive()
    {
        Transform d = null; Vector3 deck = Vector3.zero, way = Vector3.zero; float air = 0; System.Action<float> step = u =>
        {
            float e = Ease(u); d.position = deck + Vector3.up * Mathf.Lerp(40, 4, e); d.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(0, Mathf.Sin(Time.time * .5f) * 6, Mathf.Sin(Time.time * .8f) * 1.5f); Look(d.position + way * Mathf.Lerp(12, 25, e) + Vector3.up * Mathf.Lerp(4, 9, e), d.position + Vector3.up * Mathf.Lerp(1.6f, -2, e), true);
            for (air += Time.deltaTime * 14; air > 1; air--) effects.Steam(d.TransformPoint(Random.Range(-1, 2) * 1.6f + .3f, 2.2f, .1f), new Vector3(Random.Range(-.3f, .3f), Random.Range(3f, 5f), Random.Range(-.3f, .3f)), Random.Range(.2f, .6f), Random.Range(1.5f, 3f));
        };
        yield return Next("divers", () => { Kit(); Sunk(); d = kit.Divers(); float z = Mathf.Lerp(Vessel.Cut, Vessel.Half, .3f); deck = ship.World(0, ShipMap.Deck(0, z), z); way = ship.FlatDir(.55f, -1).normalized; step(0); Sounds.Play("Splash", .5f, .8f); }); yield return Run(9, step);
    }

    // ---- 2: ten years later
    IEnumerator Years()
    {
        yield return Fade(1, .6f); if (kit != null) kit.Scrap(); kit = null; Part = "years"; skip = false; Shader.SetGlobalFloat(Age, 1); if (!noise) { noise = Grain(); idle = 0; } Shader.SetGlobalTexture(Noise, noise); effects.Clear(); words.text = "10 years later"; Vector3 heart = ship.Heart;
        System.Action<float> step = u => { Look(heart + Quaternion.Euler(13 - 4 * u, ship.Heading + 236 - 26 * u, 0) * Vector3.back * Vessel.Half * (1.25f - .3f * u), heart, true); }; step(0);
        yield return Run(3, u => { step(0); words.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(u * 5, (1 - u) * 5))); }); words.color = Color.clear; skip = false; yield return Fade(0, 1); yield return Run(6, step);
    }
    /// Noise in red, green and blue, one number for every point, and in alpha how far the nearest barnacle is (16 of them along each side).
    static Texture3D Grain()
    {
        const int S = 64, C = 16; var d = new System.Random(7); var px = new Color32[S * S * S]; var seed = new Vector3[C * C * C]; for (int i = 0; i < seed.Length; i++) seed[i] = new Vector3((float)d.NextDouble(), (float)d.NextDouble(), (float)d.NextDouble()) * .5f + Vector3.one * .25f;
        for (int z = 0; z < S; z++) for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float a = (x + .5f) * C / S, b = (y + .5f) * C / S, c = (z + .5f) * C / S, near = 9; int i0 = Mathf.FloorToInt(a - .5f), j0 = Mathf.FloorToInt(b - .5f), k0 = Mathf.FloorToInt(c - .5f);
            for (int n = 0; n < 8; n++) { int i = i0 + (n & 1), j = j0 + (n >> 1 & 1), k = k0 + (n >> 2); Vector3 s = seed[((k + C) % C * C + (j + C) % C) * C + (i + C) % C]; float e = i + s.x - a, f = j + s.y - b, g = k + s.z - c; near = Mathf.Min(near, e * e + f * f + g * g); }
            int r = d.Next(); px[(z * S + y) * S + x] = new Color32((byte)r, (byte)(r >> 8), (byte)(r >> 16), (byte)(Mathf.Min(1, Mathf.Sqrt(near)) * 255));
        }
        var t = new Texture3D(S, S, S, TextureFormat.RGBA32, true) { name = "Age noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear }; t.SetPixels32(px); t.Apply(true, true); return t;
    }

    // ---- 3 and 4: the cranes lift the front part, then the back part
    IEnumerator Lift(int half)
    {
        SalvageKit.Lifter l = null; Transform s = null; float k = Big, a = half == 0 ? Vessel.Cut : -Vessel.Half, b = half == 0 ? Vessel.Half : Vessel.Cut, mid = (a + b) * .5f, len = b - a, mast = 0; for (int m = 0; m < Vessel.Masts; m++) if (Vessel.Tops[m].z > a && Vessel.Tops[m].z < b) mast = Mathf.Max(mast, Vessel.Tops[m].y);
        float low = -Mathf.Max(Vessel.DeckHigh + 8, mast * .8f), high = Vessel.Keel * .22f, wide = Mathf.Max(len, 140 * k); Quaternion flat = Quaternion.Euler(0, Yaw, 0); System.Action<float> step = u =>
        {
            float y = Mathf.Lerp(low, high, 1 - Mathf.Pow(1 - Mathf.Clamp01(u / .82f), 1.7f)), sway = Mathf.Sin(Time.time * .7f) * .5f; Quaternion q = flat * Quaternion.Euler(half == 0 ? -2.2f : 2.2f, 0, (half == 0 ? 4 : -4) + sway); Vector3 at = Site + Vector3.up * y - q * new Vector3(0, 0, mid), away = Site + Vector3.down * 500; if (half == 0) Pose(at, q, away, flat); else Pose(away, flat, at, q);
            l.rig.localPosition = Vector3.up * y; foreach (var w in l.lines) w.localScale = new Vector3(1, l.tip - (l.spread + 6 * k + y), 1); var body = half == 0 ? ship.transform : ship.Body(-9999); bool wet = u < .85f; Sounds.Level("Grind", wet ? .10f : 0); Sounds.Level("Flood", wet ? .55f : .1f);
            for (foam += Time.deltaTime * (wet ? 60 : 8); foam > 1; foam--)
            {
                float z = Random.Range(a + len * .04f, b - len * .04f), side = Random.value < .5f ? -1 : 1, deck = -y - .5f; if (deck > Vessel.Side + .5f) continue; Vector3 p = body.TransformPoint(side * (ShipMap.Half(Mathf.Min(deck, Vessel.Side - .6f), z) + .5f), deck, z), out_ = body.right * side; p.y = Mathf.Max(p.y, Waves.Height(p.x, p.z)); effects.Foam(Random.value < .3f, p, out_ * Random.Range(1f, 4f) + Vector3.up * Random.Range(.5f, 3f), Random.Range(1.6f, 3.4f) * Mathf.Sqrt(k), Random.Range(.6f, 1.3f));
            }
            if ((boil -= Time.deltaTime) < 0 && wet) { boil = 1.1f; effects.Boil(s.TransformPoint(0, 0, Random.Range(-.36f, .36f) * len), 26 * k, .9f, 6); } Look(s.TransformPoint(-wide * (1.12f - .1f * u), 17 * k + 8 * u, wide * (half == 0 ? -.55f : .50f) + wide * .12f * u), s.TransformPoint(0, 27 * k, 0));
        };
        yield return Next(half == 0 ? "bow" : "stern", () => { Kit(); s = Spot(); l = Salvor(s, a, b, true); boil = 0; step(0); Shader.SetGlobalVector(Shape, new Vector4(Vessel.Half, Vessel.Beam, 0, 0)); Shader.SetGlobalFloat(Wash, 0); Sounds.Play("Groan_" + (half + 1), 1, .8f, .5f); }); yield return Run(half == 0 ? 12 : 10, step);
    }

    // ---- 5 and 6: the dry dock, and the launch
    class Pipe { public Transform t, wires; public Vector3 rest, top; }
    IEnumerator Restore()
    {
        SalvageKit.Dock d = null; var pipes = new List<Pipe>(); float H = Vessel.Half, k = Big, spark = 0; Vector3 berth = Vector3.zero;
        yield return Next("dock", () =>
        {
            var gone = new List<int>(); for (int i = 0; i < Vessel.Funnels.Length; i++) if (!ship.Standing(i)) gone.Add(i); Kit(-Vessel.Keel - .1f); d = kit.DryDock(water); berth = new Vector3(d.x, 0, d.z);
            ship.ResetShip(); ship.Refloat(berth, 0, 0); Pose(berth, Quaternion.identity, berth, Quaternion.identity); Shader.SetGlobalVector(Shape, new Vector4(H, Vessel.Beam, 0, 0)); Shader.SetGlobalFloat(Wash, 0); Shader.SetGlobalVector(Dry, new Vector4(d.x0, d.x1, d.z0, d.z1 + 1)); foreach (var b in crowd.boats) { b.Reset(); b.hull.gameObject.SetActive(false); }
            foreach (int i in gone) { var p = new Pipe(); foreach (var t in ship.GetComponentsInChildren<Transform>(true)) { if (t.name == "Funnel_" + (i + 1)) p.t = t; if (t.name == "Funnel_" + (i + 1) + "_Wires") p.wires = t; } p.rest = p.t.position; var box = new Bounds(p.rest, Vector3.zero); foreach (var r in p.t.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds); p.top = new Vector3(d.x, box.max.y, p.rest.z + Vessel.PipeTop.z * .5f); pipes.Add(p); p.t.gameObject.SetActive(false); p.wires.gameObject.SetActive(false); }
            pipes.Sort((x, y) => y.rest.z.CompareTo(x.rest.z)); Work(0); Crane(d, null, d.gantry.localPosition.z, 1); View(Sweep(0));
        });
        float time = 0, whole = 14, phase = 0, from = d.gantry.localPosition.z, rest = 0; int now = 0; float see = Sweep(0);
        while (!skip && rest < 1.6f)
        {
            float dt = Mathf.Min(.1f, Time.deltaTime); idle = 0; time += dt; float u = Mathf.Clamp01(time / whole), edge = Work(u); if (u >= 1 && now >= pipes.Count) rest += dt;
            if (now < pipes.Count)
            {
                var p = pipes[now]; if (phase > 0 || edge < p.rest.z - d.z - 22 * k) { phase += dt; if (!p.t.gameObject.activeSelf) p.t.gameObject.SetActive(true); }
                if (phase > 0) { float move = Ease(phase / 1.7f), down = Ease((phase - 1.5f) / 2.3f); Crane(d, p, Mathf.Lerp(from, p.top.z, move), 1 - down); Sounds.Level("Grind", .05f); if (phase > 3.9f) { p.t.position = p.rest; p.wires.gameObject.SetActive(true); from = p.top.z; phase = 0; now++; Sounds.Play("Crash", .3f, 1.5f); } }
            }
            else if (phase < 1) { phase += dt; Crane(d, null, from, Mathf.Max(.0f, phase)); }
            if (u < 1) for (spark += dt * 30; spark > 1; spark--) { float s = Random.value < .5f ? -1 : 1, y = Random.Range(-Vessel.Keel * .6f, Vessel.Side), z = Mathf.Clamp(edge, -H * .96f, H * .96f); effects.Star(new Vector3(d.x + s * (ShipMap.Half(y, z) + .3f), y, d.z + z), new Vector3(s * 3, 2, 0), .45f, .6f, new Color32(255, 190, 90, 255)); }
            float goal = Sweep(u); if (now < pipes.Count && phase > 0) goal = Mathf.Max(goal, pipes[now].rest.z - d.z + 6 * k); see = Mathf.Lerp(see, goal, 1 - Mathf.Exp(-dt * 1.8f)); View(see); yield return null;
        }
        foreach (var p in pipes) { p.t.gameObject.SetActive(true); p.t.position = p.rest; p.wires.gameObject.SetActive(true); }

        yield return Fade(1, .3f); Part = "launch"; skip = false; Shader.SetGlobalFloat(Age, 0); Shader.SetGlobalVector(Old, Vector4.zero); foreach (var f in d.scaffold) f.gameObject.SetActive(false); foreach (var b in crowd.boats) b.hull.gameObject.SetActive(true); d.props.gameObject.SetActive(false); Crane(d, null, d.gantry.localPosition.z, 1); d.water.gameObject.SetActive(true);
        System.Action<float> fill = u => { float y = Mathf.Lerp(d.floor + .4f, 0, u); d.water.localPosition = Vector3.up * y; Look(new Vector3(d.x1 + 12 * k, 26 * k, d.z + H + 44 * k), new Vector3(d.x, -2, d.z + H * .62f)); Sounds.Level("Flood", .7f); for (foam += Time.deltaTime * 40; foam > 1; foam--) effects.Foam(Random.value < .4f, new Vector3(Random.Range(d.x0 + 4, d.x1 - 4), y + .3f, d.z1 - 1), new Vector3(Random.Range(-1f, 1f), Random.Range(1f, 4f), -Random.Range(4f, 13f)), Random.Range(1.5f, 3.6f), Random.Range(.6f, 1.3f)); };
        fill(0); yield return null; yield return Fade(0, .4f); yield return Run(6, fill);
        d.water.gameObject.SetActive(false); Shader.SetGlobalVector(Dry, Vector4.zero); effects.Clear(); Sounds.Play("Horn", 1); effects.Whistle(ship.transform.TransformPoint(Vessel.Whistle)); float far = H * 1.75f + 40, was = 0;
        yield return Run(15, u =>
        {
            d.gate.localPosition = Vector3.down * (Vessel.Keel + 8) * Ease(u / .2f); float v = Mathf.Clamp01((u - .14f) / .86f), go = far * Mathf.Pow(v, 1.7f), fast = Time.deltaTime > 0 ? (go - was) / Time.deltaTime : 0; was = go; Vector3 p = berth + Vector3.forward * go; p.y = Waves.Height(p.x, p.z) * .25f; Pose(p, Quaternion.identity, p, Quaternion.identity); Float(ship.transform, H, Vessel.Beam, Mathf.Clamp01(fast / Vessel.Cruise)); Sounds.Level("Wash", .5f * v); Sounds.Level("Engine", .4f * v);
            Look(new Vector3(d.x1 + 52 * k, 14 * k + 4, d.z1 + H * .95f), new Vector3(d.x, 13 * k, Mathf.Lerp(d.z + H * .75f, d.z + H * 1.5f, Ease(v))));
        });

        // new steel and paint run from bow to stern; the scaffolding goes with the old steel. Gives where the edge is
        float Work(float u) { float e = Mathf.Lerp(H + 9, -H - 32 * k, u); Shader.SetGlobalVector(Old, new Vector4(e, 1, 16 * k, 0)); for (int i = 0; i < d.scaffold.Count; i++) { bool there = d.at[i] < e - 2; if (d.scaffold[i].gameObject.activeSelf != there) d.scaffold[i].gameObject.SetActive(there); } foreach (var b in crowd.boats) if (!b.hull.gameObject.activeSelf && b.station.localPosition.z > e + 18 * k) b.hull.gameObject.SetActive(true); return e; }
        float Sweep(float u) { return Mathf.Lerp(H * .62f, -H * .50f, Ease(u)); }
        void View(float e) { Look(new Vector3(d.x1 + 12, 40 * k, d.z + e + 82 * k), new Vector3(d.x, 28 * k, d.z + e - 6 * k)); }
    }
    /// The gantry crane at z, with this funnel (or nothing) on its hook. up: 1 hangs high, 0 stands in its place.
    void Crane(SalvageKit.Dock d, Pipe p, float z, float up)
    {
        float over = Vessel.High + 6, high = d.top - over - 8, h = p == null ? Mathf.Lerp(8, high, up) : high * up, top = (p == null ? over : p.top.y) + h; d.gantry.localPosition = new Vector3(0, 0, z); d.hook.localPosition = new Vector3(d.x, top, 0); d.line.localPosition = new Vector3(d.x, d.top + 6, 0); d.line.localScale = new Vector3(1, Mathf.Max(.1f, d.top + 6 - top - 7.4f), 1);
        if (p != null) p.t.position = p.rest + new Vector3(0, h, z - p.top.z);
    }
}

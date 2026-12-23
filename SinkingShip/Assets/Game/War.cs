using System.Collections.Generic;
using UnityEngine;

/// War mode: endless waves of enemies (listed in Raid.cs) that sail and shoot by themselves, hit points, six weapons, dive, upgrades, allies.
/// The numbers to tune are at the top. The screen is in WarScreen.cs, the enemies in Foe.cs.
[DefaultExecutionOrder(150)]     // after the ships and the camera, before the people
public partial class War : MonoBehaviour
{
    public const int Laser = 0, Guns = 1, Rockets = 2, Torpedo = 3, Minigun = 4, Depth = 5, Waves_ = 6;
    public static readonly string[] Weapons = { "Laser", "Big guns", "Rockets", "Torpedo", "Minigun", "Depth bomb" };
    static readonly float[] Reload = { 5.5f, 4, 7, 8, .1f, 6 }, Range = { 1900, 1700, 1700, 1400, 1000, 1000 }, Damage = { 950, 1140, 230, 1500, 17, 900 };       // damage: laser all, guns all shells together, one rocket, one torpedo, one bullet, one depth bomb
    const float Points = 10000, DiveEvery = 15, Repair = .5f, Hard = 1.1f;                                     // hard: how much harder every hit on you is. repair: part of her hit points you get back after a wave

    // ---- kept while the sea starts again
    public static bool On, Under, Record; public static int Wave, Allies = 2; static readonly int[] up = new int[8]; static float healed = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void First() { On = Duel = false; Sinking.Nimble = 1; Wave = 0; Foe.Empty(); }
    /// Take this ship to war, from the first wave.
    public static void Begin(ShipPlan p, int allies) { On = true; Duel = false; Allies = allies; Wave = 0; healed = -1; Record = false; System.Array.Clear(up, 0, up.Length); PlayerPrefs.SetString("warship", p.id); PlayerPrefs.SetInt("allies", allies); PlayerPrefs.Save(); Ships.Borrow(p); MainMenu.Open = false; Fleet.Again(); }
    public static void Leave() { if (!On) return; if (Duel) Wire.Close(); On = Duel = false; Sinking.Nimble = 1; Foe.Empty(); Ships.Forget(); }
    /// The plan of your ship with the laser cannon on her, whatever she is.
    public static ShipPlan Arm(ShipPlan p) { var q = JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(p)); if (!p.titanic && p.id != "submarine") q.laser = true; return q; }
    public static bool Fits(ShipPlan p) { return !p.titanic && (p.id == "orlandowar" || p.kind == ShipPlan.Kind.Warship || p.id.StartsWith("mine") && p.kind == ShipPlan.Kind.Liner); }

    public Sinking ship; public Effects effects; public Game game; public Walker walker; public Harbour harbour; public OrbitCamera cam; public Helm helm; public Material paint, glow;
    public readonly List<Foe> foes = new List<Foe>(), friends = new List<Foe>(); readonly List<Foe> all = new List<Foe>();
    public float hp, most; public int weapon; public int Stage { get; private set; } public Foe Marked { get; private set; } float stage, clock;       // stage: 0 they are coming, 1 fight, 2 upgrade, 3 lost
    readonly float[] ready = new float[6]; float dive, dipping = -1, rattle, ping, regen, danger; int burns; bool holding; Transform[] wakes; ShipMaker.Placed cannon; readonly List<ShipMaker.Placed> turrets = new List<ShipMaker.Placed>(); public bool auto; public string log = ""; float hurtAll, dealt;
    float Reach { get { return Vessel.Half * .6f; } } public bool Dived { get { return ship.dip < (SubMine ? -9 : -Vessel.High * .45f); } } int Level { get { return Raid.Level(Wave + 1); } } float Might { get { return Raid.Might(Wave + 1); } } float Count(int u) { return up[u]; } float Quick { get { return Mathf.Pow(.85f, up[4]); } }

    void Start()
    {
        if (!On) { enabled = false; return; }
        game.enabled = false; walker.ready = false; helm.Set(3); var rescue = FindFirstObjectByType<Rescue>(); if (rescue) rescue.enabled = false; most = Duel ? Life[Mine_] : Points + 2000 * up[0]; hp = healed > 0 ? Mathf.Min(healed, most) : most; ping = 3; foreach (var g in Fleet.Placed) if (g.gun.laser) cannon = g; else turrets.Add(g);
        for (int i = 0; i < torps.Length; i++) { torps[i] = new Torp { t = Instantiate(game.torpedoModel, transform).transform }; torps[i].t.localScale = Vector3.one * 1.6f; torps[i].t.gameObject.SetActive(false); } for (int i = 0; i < bombs.Length; i++) { bombs[i] = Instantiate(game.bombModel, transform).transform; bombs[i].localScale = Vector3.one * 1.5f; bombs[i].gameObject.SetActive(false); }
        beam = Glow(); for (int i = 0; i < rays.Length; i++) rays[i] = new Ray_ { l = new[] { Line(), Line(), Line() } }; ring = Line(); ring.loop = true; ring.positionCount = 72;
        if (!Duel) Muster(0);
        cam.yaw = ship.Heading + 24; cam.tilt = 17; cam.distance = Mathf.Max(430, cam.distance * 1.05f); grand = Mathf.Clamp(Vessel.Half / 330, .3f, 1); cam.Jump(); Draw(); if (Duel) DuelStart(); else Call(); OrbitCamera.Tapped += Tap;
    }
    void OnDestroy() { Under = false; Sinking.Nimble = 1; OrbitCamera.Tapped -= Tap; if (beam) { Destroy(beam.mainTexture); Destroy(beam); } if (On && !MainMenu.Open) return; Foe.Empty(); }
    /// Fill the places of lost allies and mend the others. back: how far behind her the new ones come from.
    void Muster(float back)
    {
        int n = 0; foreach (var f in friends) if (!f.Dead) { n++; f.hp = f.most; }
        for (; n < Allies; n++) { var f = new Foe(Foe.Kind.Ally, 1, transform, paint, beam); Vector3 b = Berth(friends.Count); f.at = ship.Flat(b.x, b.z - back); f.yaw = ship.Heading; f.speed = 11; f.wait = 2 + n * .6f; friends.Add(f); all.Add(f); f.Place(1); }
    }
    /// Where an ally sails: on both sides, a little ahead and behind.
    Vector3 Berth(int i) { return new Vector3((i % 2 == 0 ? 1 : -1) * (Vessel.Beam + 120 + i / 2 % 2 * 90), 0, Vessel.Half * (.75f - i / 2 * .5f)); }

    // ---- waves
    void Call()
    {
        Stage = 0; stage = 0; if (Raid.Reach(Wave + 1)) Record = true; var l = Raid.Who(Wave + 1); for (int i = 0; i < l.Count; i++)
        {
            var f = new Foe(l[i], Level, transform, paint, beam); f.hp = f.most *= Might; float turn = l.Count < 2 ? 18 : Mathf.Lerp(-62, 62, i / (l.Count - 1f)), far = f.Plane ? 1500 + i * 420 : (f.near + Reach) * 1.45f + 220; for (int k = 0; k < 8; k++) { f.at = ship.Middle + Quaternion.Euler(0, ship.Heading + turn, 0) * Vector3.forward * far; if (!Port.Near(f.at) || !Port.Solid(f.at)) break; turn += 45; }
            f.yaw = ship.Heading + turn + 180; f.side = turn > 0 ? -1 : 1; f.speed = f.top; f.wait = 3 + i * 1.3f; f.up = Vessel.High + 95 + i * 14; if (f.Sub) { f.under = true; f.deep = -26; f.wait = 9 + i * 3; } if (f.Big) f.wait = 9; foes.Add(f); all.Add(f); f.Place(1);
        }
        Note((Wave == 0 ? "" : "Wave " + (Wave + 1) + ": ") + Raid.Tell(Wave + 1) + (l[0] == Foe.Kind.Bulllen ? "" : " ahead"), 5, false); Sounds.Play("Horn_Other", .5f, .7f); clock = 0; hurtAll = dealt = 0;
    }
    void Won()
    {
        log += "wave " + (Wave + 1) + " won in " + clock.ToString("F0") + " s, hp " + hp.ToString("F0") + "/" + most.ToString("F0") + "\n"; foreach (var t in torps) if (t.live && !t.mine) End(t); Marked = null; if (Boss) { Sounds.Play("Horn", 1, 1); effects.Whistle(ship.World(Vessel.Whistle)); for (int i = 0; i < 3; i++) effects.Burst(ship.World(new Vector3((i - 1) * 60, Vessel.High + 60, Vessel.Half * (.4f - i * .4f)))); }
        hp = Mathf.Min(most, hp + most * Repair); if ((Wave + 1) % 5 == 0) Muster(500); Foe.Thin(Level); Stage = 2; Offer(); Show(2); StartCoroutine(Ready(Wave + 1));
    }
    System.Collections.IEnumerator Ready(int w) { yield return null; foreach (var k in Raid.Who(w + 1)) { Foe.Prepare(k, Raid.Level(w + 1)); yield return null; } }
    bool Boss { get { return (Wave + 1) % 10 == 0; } }

    public static readonly string[] Names = { "Thicker armour", "Stronger laser", "More rockets", "Bigger guns", "Faster loading", "Better torpedoes", "Faster minigun", "Repair crew" }; readonly int[] offer = new int[3]; static readonly int[] Full = { 999, 999, 6, 999, 6, 999, 999, 8 };       // full: how often an upgrade can be taken
    string Tell(int u) { return u == 0 ? "+2,000 hit points" : u == 2 ? 6 + 2 * up[2] + " at once, not " + (4 + 2 * up[2]) : u == 4 ? "All weapons 15% faster" : u == 7 ? "+15 hit points a second" : u == 5 || u == 6 ? "+30% damage" : "+25% damage"; }
    void Offer() { var l = new List<int> { 1, 2, 3, 4, 5, 6 }; l.RemoveAll(u => up[u] >= Full[u]); offer[0] = up[7] < up[0] && up[7] < Full[7] ? 7 : 0; for (int i = 1; i < 3; i++) { int k = Random.Range(0, l.Count); offer[i] = l[k]; l.RemoveAt(k); } }
    public void Take(int card) { if (Stage != 2) return; int u = offer[card]; up[u]++; log += "took " + Names[u] + "\n"; if (u == 0) { most += 2000; hp += 2000; } Wave++; healed = hp; Show(0); Call(); }

    void Lost()
    {
        log += "lost in wave " + (Wave + 1) + " after " + clock.ToString("F0") + " s\n"; Stage = 3; stage = 0; healed = -1; ship.dip = ship.nose = 0; dipping = -1; Hold(false); Hush();
        for (int i = 0; i < 3; i++) { float z = Vessel.Half * (.45f - i * .4f), s = i == 1 ? -1 : 1; Vector3 l = new Vector3(s * ShipMap.Half(1, z), 1, z); ship.Hit(l, s); effects.Explosion(ship.World(l), ship.FlatDir(s, 0), ship.Velocity); } OrbitCamera.shake = 1.2f; Sounds.Play("Groan_2", 1);
    }
    public static void Retry() { Fleet.Again(); }

    // ---- hits
    public void Hurt(float d, Vector3 where, bool fire)
    {
        if (Duel) { DuelHurt(d, where, fire); return; } if (Stage > 1 || Dived) return; d *= Hard * Might; hp -= d; hurtAll += d; flash = .35f; OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, Mathf.Min(1.1f, .2f + d / 1300)); if (fire && burns < 3 && ship.dip == 0) { Vector3 l = ship.transform.InverseTransformPoint(where); burns++; effects.Burn(ship.Body(l.z), l, 3 + d / 400, 16, true); if (l.y > Vessel.Side - 2) ship.Scorched(l, 6 * Vessel.Big); } if (hp <= 0) { hp = 0; Lost(); }
    }
    void Strike(Foe f, float d, Vector3 where)
    {
        if (f.Dead) return; if (Duel) { DuelStrike(f, d); return; } if (f.Friend) d *= Might; else dealt += d; f.hp -= d; if (f.hp > 0) { if (!f.Plane && !f.Sub && f.burning < (f.hp < f.most * .3f ? 2 : f.hp < f.most * .6f ? 1 : 0)) { effects.Burn(f.t, new Vector3(0, f.high * .4f / f.size, f.half * (f.burning == 0 ? .2f : -.25f) / f.size), Mathf.Min(7, 2.4f + f.half * .02f), 200, true); f.burning++; } return; }
        f.hp = 0; f.gone = 0; f.under = false; if (Marked == f) Marked = null; effects.Bomb(f.Heart, Vector3.up, f.Velocity * .5f); if (f.half > 60) { effects.Explosion(f.at + f.Ahead * f.half * .4f, Vector3.right * f.side, f.Velocity * .3f); Sounds.Play("Groan_1", f.at, 1, .9f, .6f); } OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, f.Big ? 1.2f : .5f); if (!f.Friend) Note(f.name + (f.Plane ? " shot down" : " sunk"), 2.5f, false);
    }

    // ---- things in the air: 0 shell, 1 rocket, 2 bomb, 3 depth bomb
    class Shell { public int kind, bomb = -1; public Vector3 from, to, at, local; public float t, time, arc, d, wait, trail; public Foe prey; public bool mine, hits; } readonly List<Shell> air = new List<Shell>(); readonly Transform[] bombs = new Transform[14];
    static readonly Color32 Yellow = new Color32(255, 205, 110, 255), Red = new Color32(255, 90, 50, 255);
    /// A place on your own decks where something lands.
    Vector3 Deck() { float z = Random.Range(-.75f, .8f) * Vessel.Half, x = Random.Range(-.45f, .45f) * Vessel.Beam; return new Vector3(x, Mathf.Max(Vessel.Side, ShipMap.Deck(x, z)), z); }
    void Throw(int kind, Vector3 from, Foe prey, bool mine, float d, float chance, float quick, float arc, float wait = 0)
    {
        bool you = prey == null; Vector3 mid = you ? ship.Middle : prey.at, go = you ? ship.Velocity : prey.Velocity; var s = new Shell { kind = kind, from = from, at = from, prey = prey, mine = mine, d = d, wait = wait, hits = Random.value < chance }; float far = (mid - from).magnitude; s.time = Mathf.Max(.5f, far / quick); s.arc = far * arc;
        if (you) { s.local = Deck(); if (!s.hits) s.to = ship.Flat((Random.value < .5f ? -1 : 1) * (Vessel.Beam + Random.Range(16f, 60f)), s.local.z) + go * s.time; }
        else { s.local = new Vector3(0, prey.high * Random.Range(.1f, .5f) / prey.size, Random.Range(-.6f, .6f) * prey.half / prey.size); if (prey.Plane) s.local = Vector3.zero; if (!s.hits) { Vector2 o = Random.insideUnitCircle.normalized * (prey.Plane ? 40 : Random.Range(20f, 60f)); s.to = mid + go * s.time + new Vector3(o.x, prey.Plane ? prey.up : 0, o.y) + Quaternion.Euler(0, prey.yaw, 0) * Vector3.right * Mathf.Sign(o.x) * (prey.Plane ? 0 : 25); } }
        air.Add(s);
    }
    void Fly(float dt)
    {
        for (int i = air.Count - 1; i >= 0; i--)
        {
            var s = air[i]; if ((s.wait -= dt) > 0) continue; if (s.t == 0 && s.kind == 1) Sounds.Play("Rocket", s.from, .7f); s.t += dt / s.time; bool you = s.prey == null; if (s.hits) s.to = you ? ship.World(s.local) : s.prey.Dead && s.prey.gone > 1 ? s.to : s.prey.t.TransformPoint(s.local); Vector3 was = s.at; float k = Mathf.Min(1, s.t);
            if (s.kind == 2) { s.at = Vector3.Lerp(s.from, s.to, k); s.at.y = Mathf.Lerp(s.from.y, s.to.y, k * k); } else s.at = Vector3.Lerp(s.from, s.to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * s.arc; Vector3 v = (s.at - was) / Mathf.Max(.001f, dt);
            if (s.kind == 0) effects.Tracer(s.at, v, s.d > 120 ? 3.4f : 2.4f, s.mine ? Yellow : Red); else if (s.kind == 1) { effects.Tracer(s.at, v, 4.2f, s.mine ? Yellow : Red); for (s.trail += (s.at - was).magnitude / 7; s.trail > 1; s.trail--) effects.Trail(Vector3.Lerp(was, s.at, Random.value), 3.4f); }
            else { if (s.bomb < 0) for (int b = 0; b < bombs.Length && s.bomb < 0; b++) if (!bombs[b].gameObject.activeSelf) { s.bomb = b; bombs[b].gameObject.SetActive(true); } if (s.bomb >= 0 && v != Vector3.zero) bombs[s.bomb].SetPositionAndRotation(s.at, Quaternion.LookRotation(v)); }
            if (s.t < 1) continue; if (s.bomb >= 0) bombs[s.bomb].gameObject.SetActive(false); air.RemoveAt(i); Land(s, you);
        }
    }
    void Land(Shell s, bool you)
    {
        float big = s.kind == 0 ? Mathf.Clamp(s.d / 180, .5f, 1.1f) : 1.2f; if (s.kind == 3) { effects.Splash(s.to, 1); Vector3 deep = s.to; deep.y = 0; effects.Explosion(deep, Vector3.up, Vector3.zero, 1.3f); if (Duel) { Boom(s, deep); return; } foreach (var f in foes) if (!f.Plane && !f.Dead) { float far = Mathf.Max(0, (f.at - deep).magnitude - f.half * .5f); if (f.Sub && far < 90) Strike(f, s.d * (1 - far / 180), f.at); } return; }
        if (s.kind == 2) { Vector3 l = ship.ToFlat(s.to); s.hits = Mathf.Abs(l.z) < Vessel.Half && Mathf.Abs(l.x) < Flood.HalfWidth(l.z) + 5; if (s.hits) { l.y = Mathf.Max(Vessel.Side, ShipMap.Deck(l.x, l.z)); s.to = ship.World(l); } }
        if (you && Dived || !s.hits) { if (s.to.y < 60) effects.Splash(s.to, s.kind == 0 ? .55f : 1.1f); return; }
        if (you) { if (s.kind == 2) effects.Bomb(s.to, Vector3.up, ship.Velocity); else effects.Shot(s.to, Vector3.up, ship.Velocity, big); Hurt(s.d, s.to, s.d > 150); }
        else { if (s.prey.Hidden) { effects.Splash(s.to, .6f); return; } effects.Shot(s.to, Vector3.up, s.prey.Velocity, big); Strike(s.prey, s.d, s.to); }
    }

    // ---- torpedoes
    class Torp { public Transform t; public Vector2 start, head, way; public Foe prey; public float d, quick, left, wake; public bool live, mine; } readonly Torp[] torps = new Torp[Duel ? 8 : 3]; readonly Vector4[] line = new Vector4[3], power = new Vector4[3]; static readonly int Wake = Shader.PropertyToID("_Wake"), Power = Shader.PropertyToID("_WakePower");
    bool Send(Vector3 from, Vector3 to, Foe prey, bool mine, float d, float quick) { foreach (var t in torps) if (!t.live && t.wake < .4f) { t.start = t.head = new Vector2(from.x, from.z); t.way = (new Vector2(to.x, to.z) - t.head).normalized; t.prey = prey; t.mine = mine; t.d = d; t.quick = quick; t.left = 34; t.live = true; t.wake = 1; t.t.gameObject.SetActive(true); effects.Splash(from, .7f); return true; } return false; }
    void End(Torp t) { t.live = false; t.t.gameObject.SetActive(false); }
    void Swim(float dt)
    {
        for (int i = 0; i < torps.Length; i++)
        {
            var t = torps[i]; if (!t.live) t.wake = Mathf.Max(0, t.wake - dt / 5);
            else
            {
                if (t.prey != null && !t.prey.Dead) { Vector3 g = t.prey.at + t.prey.Velocity * Mathf.Min(6, (new Vector2(t.prey.at.x, t.prey.at.z) - t.head).magnitude / t.quick); Vector2 w = new Vector2(g.x, g.z) - t.head; t.way = ((Vector2)Vector3.RotateTowards(t.way, w.normalized, dt * .6f, 0)).normalized; } t.head += t.way * t.quick * dt; Vector3 p = new Vector3(t.head.x, 0, t.head.y); p.y = Waves.Height(p.x, p.z) - .1f; t.t.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(t.way.x, 0, t.way.y)));
                if ((t.left -= dt) < 0 || Port.Near(p) && Port.Solid(p)) End(t);
                else if (t.mine) { foreach (var f in foes) if (!f.Dead && !f.Plane && f.Holds(p, 3) && !(Duel && f.Hidden && !f.Sub)) { End(t); effects.Explosion(p, new Vector3(-t.way.x, 0, -t.way.y), f.Velocity); Strike(f, t.d, p); break; } }
                else { Vector3 l = ship.ToFlat(p); if ((!Dived || SubMine) && Mathf.Abs(l.z) < Vessel.Half * .97f && Mathf.Abs(l.x) < ShipMap.Half(0, l.z) + 2) { End(t); effects.Explosion(p, new Vector3(-t.way.x, 0, -t.way.y), ship.Velocity); Hurt(t.d, p, false); } else foreach (var f in friends) if (!f.Dead && f.Holds(p, 2)) { End(t); effects.Explosion(p, Vector3.up, f.Velocity); Strike(f, t.d, p); break; } }
            }
            if (i > 2) { if (t.live) effects.Trail(new Vector3(t.head.x, 1, t.head.y), 3); continue; }            // the sea can show three white lines
            line[i] = new Vector4(t.start.x, t.start.y, t.head.x, t.head.y); power[i] = new Vector4(t.wake, 0, 0, 0);
        }
        Shader.SetGlobalVectorArray(Wake, line); Shader.SetGlobalVectorArray(Power, power);
    }

    // ---- beams of light
    class Ray_ { public LineRenderer[] l; public ShipMaker.Placed gun; public Foe from, prey; public float left, time, d, wide, puff, z0; public bool red, thin; } readonly Ray_[] rays = new Ray_[8]; Material beam; LineRenderer ring; float ringed = -1;
    Material Glow() { var x = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) { float a = Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs((y + .5f) / 32 - 1)), 2.2f); for (int i = 0; i < 4; i++) x.SetPixel(i, y, new Color(1, 1, 1, a)); } x.Apply(false, true); return new Material(glow) { mainTexture = x }; }
    LineRenderer Line() { var l = new GameObject("Beam").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = beam; l.useWorldSpace = true; l.positionCount = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; return l; }
    void Beam(ShipMaker.Placed gun, Foe from, Foe prey, float d, float time, float wide, bool thin = false) { foreach (var r in rays) if (r.left <= 0) { r.gun = gun; r.from = from; r.prey = prey; r.d = d; r.left = r.time = time; r.wide = wide; r.red = from != null; r.thin = thin; r.z0 = Random.value < .5f ? -1 : 1; r.puff = 1; if (!thin) Sounds.Play("War_Laser", from == null ? ship.transform.position : from.at, wide > 30 ? 1.3f : .8f, wide > 40 ? .7f : wide > 30 ? 1 : 1.3f); return; } }
    static readonly Color[] Cold = { new Color(.05f, .45f, 1, .35f), new Color(.2f, .8f, 1, .9f), Color.white }, Hot = { new Color(1, .05f, .02f, .4f), new Color(1, .16f, .08f, 1), new Color(1, .9f, .8f, 1) }; static readonly float[] Thick = { 1, .4f, .15f };
    void Shine(float dt)
    {
        foreach (var r in rays)
        {
            if (r.left > 0 && (r.from != null && r.from.Dead || Stage == 3 && r.from == null)) r.left = 0; r.left -= dt; bool on = r.left > 0; for (int i = 0; i < 3; i++) if (r.l[i].enabled != (on && (!r.thin || i == 1))) r.l[i].enabled = on && (!r.thin || i == 1); if (!on) continue;
            float k = 1 - r.left / r.time, flick = (r.thin ? .10f + .16f * k : Mathf.Clamp01(k * 9) * Mathf.Clamp01((1 - k) * 6) * (.9f + .1f * Mathf.Sin(Time.time * 70))) * r.wide; Vector3 a = r.gun != null ? Foe.Mouth(r.gun) : r.from != null ? r.from.Heart : ship.World(Vessel.Bridge + Vector3.up * 6), b; bool you = r.prey == null && r.from != null;
            if (you) { float z = r.z0 * Mathf.Lerp(-.35f, .35f, r.thin ? .5f : k) * Vessel.Half; b = Dived ? ship.Flat(0, z) : ship.World(new Vector3(0, Vessel.Side + 6, z)); } else { b = r.prey.Heart; if (r.prey.Hidden) b.y = 0; }
            for (int i = 0; i < 3; i++) { var l = r.l[i]; l.SetPosition(0, a); l.SetPosition(1, b); l.widthMultiplier = flick * (r.thin ? .4f : Thick[i]); l.startColor = l.endColor = (r.red ? Hot : Cold)[i]; } if (r.thin) continue;
            if (Duel && (you ? Dived : r.prey.Hidden)) { } else if (you) Hurt(r.d * dt / r.time, b, false); else Strike(r.prey, r.d * dt / r.time, b);
            if ((r.puff += dt * (r.wide > 40 ? 9 : 6)) > 1) { r.puff--; Vector3 toward = (a - b).normalized; if (you && Dived) effects.Splash(b, 1.2f); else { effects.Shot(b + toward * 4, Vector3.up + toward * .5f, you ? ship.Velocity : r.prey.Velocity, r.wide > 40 ? 1.7f : 1); if (you && r.wide > 40) { OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .8f); if (burns < 3) { burns++; effects.Burn(ship.Body(0), ship.transform.InverseTransformPoint(b), 6, 18, true); ship.Scorched(ship.transform.InverseTransformPoint(b), 8 * Vessel.Big); } } } }
        }
        if (ringed >= 0) { ringed += dt / 2.4f; ring.enabled = ringed < 1; float far = Vessel.Half * .5f + ringed * 900; for (int i = 0; i < 72; i++) { float q = i * Mathf.PI / 36; Vector3 p = ship.Middle + new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)) * far; p.y = 2.5f; ring.SetPosition(i, p); } ring.widthMultiplier = 9; ring.startColor = ring.endColor = new Color(.2f, .9f, .7f, .5f * (1 - ringed)); if (ringed >= 1) ringed = -1; }
    }

    // ---- what the others do
    Foe Nearest(List<Foe> l, Vector3 at, float far, System.Func<Foe, bool> ok) { Foe best = null; foreach (var f in l) { if (f.Dead || !ok(f)) continue; float d = (f.at - at).magnitude; if (d < far) { far = d; best = f; } } return best; }
    void Volley(Foe f, int n, float d, float chance)
    {
        d *= 1 + .25f * (f.level - 1); for (int i = 0; i < n; i++) { Vector3 from = f.guns.Count > 0 ? Foe.Mouth(f.guns[i % f.guns.Count]) : f.t.TransformPoint(new Vector3(0, f.high * .3f, f.half * .5f) / f.size); if (i < 3) effects.Muzzle(from, ((f.prey == null ? ship.Middle : f.prey.at) - from).normalized, f.half > 60 ? 1.2f : .6f); Throw(0, from + Random.insideUnitSphere * 2, f.prey, f.Friend, d, chance, f.kind == Foe.Kind.FastBoat ? 330 : 380, .07f, i * .13f); }
        Sounds.Play("War_Gun", f.at, f.half > 60 ? 1 : .55f, f.half > 60 ? .85f : 1.25f);
    }
    /// How easily your ship is hit: a giant more than a destroyer, and less in a turn.
    float Easy { get { return Mathf.Clamp(.4f + Vessel.Half / 350 * .35f, .4f, .75f) * (1 - .35f * Mathf.Abs(ship.rudder)); } }
    void Think(Foe f, float dt)
    {
        bool you = f.prey == null; Vector3 goal = you ? ship.Middle : f.prey.at; float far = (goal - f.at).magnitude, reach = you ? Reach : f.prey.half * .5f; foreach (var g in f.guns) Foe.Aim(g, you ? ship.World(new Vector3(0, Vessel.Side + 6, 0)) : f.prey.Heart, dt);
        if (Stage > 1 && !f.Friend) return; f.wait -= dt; bool near = far < (f.near + reach) * 1.75f;
        if (f.Friend) { if (you || f.wait > 0 || far > 900) return; f.wait = f.load * Random.Range(.85f, 1.2f); Volley(f, 2, 75, f.prey.Plane ? .3f : .55f); return; }
        switch (f.kind)
        {
            case Foe.Kind.Warship: case Foe.Kind.FastBoat:
                if (f.wait > 0 || !near) return; f.wait = f.load * Random.Range(.85f, 1.2f); if (f.kind == Foe.Kind.Warship) Volley(f, 4, 95, you ? Easy : .6f); else Volley(f, 2, 55, you ? Easy : .6f); Choose(f); break;
            case Foe.Kind.Battleship:
                if (f.charge > 0) { if ((f.charge -= dt) <= 0) { Volley(f, 6 + (f.level > 2 ? 3 : 0), 170, you ? Easy : .6f); f.wait = f.load; } return; } if (f.wait > 0 || !near) return; f.prey = null; f.charge = 2.4f; Warn("Battleship aims its big guns!", 2.4f + far / 380); break;
            case Foe.Kind.Submarine:
                if (f.wait < 4.5f && f.wait > 0 && near) f.under = false; if (f.wait > 0 || !near || f.Hidden) return; Vector3 aim = ship.Flat(0, Random.Range(-.3f, .3f) * Vessel.Half), from = f.at + (aim - f.at).normalized * 12; aim += ship.Velocity * Mathf.Min(16, (aim - from).magnitude / 48); if (!Send(from, aim, null, false, 600 * (1 + .25f * (f.level - 1)), 48)) { f.wait = 1; return; } Warn("Torpedo from the " + Side(f.at) + "! Turn or dive", 6); f.wait = f.load; f.charge = 7; break;
            case Foe.Kind.Bomber:
                Vector3 land = f.at + f.Ahead * f.speed * 3.4f, l = ship.ToFlat(land - ship.Velocity * 3.4f); if (!f.dropped && far < f.speed * 7 && f.run <= 0 && f.wait < 0) { f.wait = 9; Warn("Bombers from the " + Side(f.at) + "! Turn or dive", 6); }
                if (f.dropped || new Vector2(l.x, l.z * .5f).magnitude > 45 + Vessel.Half * .12f) return; f.dropped = true; f.run = Mathf.Max(f.run, 9); for (int i = 0; i < 2 + f.level; i++) { Vector3 o = f.at + f.Ahead * i * 34; o.y = f.up - 5; Vector3 to = o + f.Ahead * f.speed * 3.4f; to.y = 0; air.Add(new Shell { kind = 2, from = o, at = o, to = to, time = 3.4f, d = 270 * (1 + .2f * (f.level - 1)), wait = i * .22f }); } break;
            case Foe.Kind.Mini:
                if (f.charge > 0) { Charge(f, 1); if ((f.charge -= dt) <= 0) { Beam(f.guns[0], f, f.prey, 420 * (1 + .25f * (f.level - 1)), .8f, 17); f.wait = f.load * Random.Range(.9f, 1.25f); Choose(f); } return; } if (f.wait > 0 || !near) return; f.charge = 1.3f; break;
            case Foe.Kind.Bulllen:
                if (f.charge > 0) { Charge(f, 3); if ((f.charge -= dt) <= 0) { Beam(f.guns[0], f, null, 1800, 1.8f, 60); f.wait = f.load; f.dropped = false; } return; }
                if (!f.dropped && f.wait < 8 && near) { f.dropped = true; Warn("Rockets from Bulllen!", 3); for (int i = 0; i < 6; i++) Throw(1, f.t.TransformPoint(new Vector3((i % 2 * 2 - 1) * 20, f.high * .55f, -20 - i * 14)), null, false, 170, .8f, 230, .16f, i * .28f); }
                if (f.wait > 0 || !near) return; f.charge = 3.6f; Beam(f.guns[0], f, null, 0, 3.6f, 60, true); Warn("Bulllen charges his giant laser! Dive!", 3.6f + 1.8f); break;
        }
    }
    void Charge(Foe f, int n) { Vector3 m = Foe.Mouth(f.guns[0]); for (int i = 0; i < n; i++) { Vector3 o = Random.onUnitSphere * (n > 1 ? 26 : 10); effects.Star(m + o, -o * 2.2f, n > 1 ? 3.4f : 1.7f, .45f, Red); } }
    void Choose(Foe f) { f.prey = Random.value < .3f ? Nearest(friends, f.at, 900, a => true) : null; }
    string Side(Vector3 p) { Vector3 l = ship.ToFlat(p); return Mathf.Abs(l.x) * 1.4f > Mathf.Abs(l.z) ? l.x > 0 ? "right" : "left" : l.z > 0 ? "front" : "back"; }

    // ---- your weapons
    static bool Can(int w, Foe f) { return f.Plane ? w != Torpedo && w != Depth : f.Hidden ? w == Torpedo || w == Depth : w != Depth || f.Sub; }
    bool Ahead(Foe f) { Vector3 l = ship.ToFlat(f.at) - new Vector3(0, 0, cannon == null ? 0 : cannon.gun.at.z); return Mathf.Abs(Mathf.Atan2(l.x, l.z)) * Mathf.Rad2Deg < 150; }
    /// What this weapon would shoot at now: the one you tapped, else the nearest it can hit.
    public Foe Best(int w)
    {
        if (Marked != null && !Marked.Dead && Can(w, Marked) && (Marked.at - ship.Middle).magnitude < Range[w] + Marked.half && (w != Laser || Ahead(Marked))) return Marked;
        return Nearest(foes, ship.Middle, Range[w], f => Can(w, f) && (w != Laser || Ahead(f)) && (w != Minigun || f.Plane)) ?? Nearest(foes, ship.Middle, Range[w], f => Can(w, f) && (w != Laser || Ahead(f)));
    }
    public float Loading(int w) { return w == Minigun ? 0 : Mathf.Clamp01(ready[w] / Slow(w)); }
    public bool Fire(int w)
    {
        if (Duel) return DuelFire(w); if (Stage > 1 || ready[w] > 0 || dipping >= 0) return false; var f = Best(w); if (f == null) { if (!auto) Note(Why(w), 1.6f, false); ready[w] = .4f; pending = 0; return false; } Vector3 bridge = ship.World(Vessel.Bridge + Vector3.up * 5); float far = (f.at - ship.Middle).magnitude;
        switch (w)
        {
            case Laser: if (cannon != null && !Foe.Aim(cannon, f.Heart, 0)) return false; Beam(cannon, null, f, Damage[0] * (1 + .25f * up[1]), 1.1f, 20 + Vessel.Beam * .36f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .35f); break;
            case Guns: for (int i = 0; i < 6; i++) { Vector3 from = turrets.Count > 0 ? Foe.Mouth(turrets[i % turrets.Count]) : bridge; if (i < Mathf.Max(1, turrets.Count)) effects.Muzzle(from, (f.Heart - from).normalized + Vector3.up * .2f, .3f + 1.4f * grand); Throw(0, from, f, true, Damage[1] * (1 + .25f * up[3]) / 6, f.Plane ? .35f : f.half < 60 ? .6f : .85f, 420, .08f, i * .09f); } Sounds.Play("War_Gun", ship.transform.position, 1.2f, .8f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .45f); break;
            case Rockets: for (int i = 0; i < 4 + 2 * up[2]; i++) Throw(1, ship.World(new Vector3((i % 2 * 2 - 1) * Vessel.Beam * .35f, Vessel.Bridge.y + 3, Vessel.Bridge.z - 4 - i * 2)), f, true, Damage[2], .92f, 270, .13f, i * .2f); break;
            case Torpedo: { Vector3 l = ship.ToFlat(f.at); float s = l.x >= 0 ? 1 : -1, z = Mathf.Clamp(l.z, -.5f, .6f) * Vessel.Half * .8f; Vector3 from = ship.Flat(s * (ShipMap.Half(0, z) + 8), z); if (!Send(from, f.at + f.Velocity * Mathf.Min(8, far / 82), f, true, Damage[3] * (1 + .3f * up[5]), 82)) return false; break; }
            case Minigun: { Vector3 from = ship.World(new Vector3(Mathf.Sign(ship.ToFlat(f.at).x) * Vessel.Beam * .5f, Vessel.Bridge.y + 2, Vessel.Bridge.z)); float chance = Mathf.Clamp01(1.25f - far / 1100); Throw(0, from, f, true, Damage[4] * (1 + .3f * up[6]) * (f.Plane ? 2.4f : f.half < 60 ? 1.7f : 1), chance, 620, .015f); if (Time.time > rattle) { rattle = Time.time + .38f; Sounds.Play("War_Rattle", from, .6f); } break; }
            case Depth: for (int i = 0; i < 2; i++) { Vector3 to = f.at + f.Velocity * 2.6f + new Vector3(Random.Range(-14f, 14f), 0, Random.Range(-14f, 14f)); Vector3 from = ship.World(new Vector3((i * 2 - 1) * Vessel.Beam * .8f, Vessel.Side + 6, -Vessel.Half * .3f)); air.Add(new Shell { kind = 3, from = from, at = from, to = to, time = 2.6f, arc = 70, d = Damage[5] * .5f, wait = i * .3f, mine = true, prey = f }); } Sounds.Play("Rocket", .5f, .7f); break;
        }
        ready[w] = Reload[w] * Quick; return true;
    }
    string Why(int w)
    {
        bool sub = false, plane = false, back = false; foreach (var f in foes) if (!f.Dead) { sub |= f.Hidden; plane |= f.Plane; back |= Can(w, f) && !Ahead(f); }
        return w == Depth ? "Depth bombs only work on submarines close by" : w == Laser && back ? "The laser cannot shoot backwards. Turn the ship" : w == Torpedo && plane ? "Torpedoes cannot reach planes" : sub ? "Submarine under water. Use Depth bomb" : "No enemy close enough";
    }
    public bool Dive() { if (SubMine) return SubDive(); if (dive > 0 || Duel && Stage != 1) return false; if (dive > 0 || dipping >= 0 || Stage > 1) return false; dipping = 0; Sounds.Play("Horn", ship.transform.position, .6f, 1.25f); for (int i = -1; i <= 1; i++) effects.Splash(ship.Flat(0, i * Vessel.Half * .8f), 1.4f * grand); return true; }
    const float Down = 1.9f, Stay = 3.4f, Rise = 2.3f;
    void Dip(float dt)
    {
        if (SubMine) { SubDip(dt); return; } dive -= dt; Under = dipping >= 0; if (dipping < 0) return; dipping += dt; float low = -(Vessel.High + 14), k = dipping < Down ? Mathf.SmoothStep(0, 1, dipping / Down) : dipping < Down + Stay ? 1 : 1 - Mathf.SmoothStep(0, 1, (dipping - Down - Stay) / Rise); ship.dip = low * k; ship.nose = dipping < Down ? 5 * Mathf.Sin(dipping / Down * Mathf.PI) : dipping > Down + Stay ? -5 * Mathf.Sin((dipping - Down - Stay) / Rise * Mathf.PI) : 0;
        if (k > .05f && (bubble -= dt) < 0) { bubble = .07f / grand; for (int i = 0; i < 3; i++) { float z = Random.Range(-.95f, .95f) * Vessel.Half; effects.Bubbles(ship.Flat(Random.Range(-1f, 1f) * ShipMap.Half(0, z), z)); } if (Random.value < .25f) effects.Boil(ship.Flat(0, Random.Range(-.8f, .8f) * Vessel.Half), Vessel.Beam * 1.3f, .9f, 6); }
        if (dipping > Down + Stay + Rise) { dipping = -1; ship.dip = ship.nose = 0; dive = DiveEvery * Quick; for (int s = -1; s <= 1; s += 2) effects.Splash(ship.Flat(s * Vessel.Beam, Vessel.Half * .5f), 1.3f * grand); }
    }
    float bubble, grand; public float Diving { get { return SubMine ? 1 - tank / AirFor : dipping >= 0 ? 1 : Mathf.Clamp01(dive / (DiveEvery * Quick)); } }

    void Tap(Vector2 p)
    {
        if (Stage > 1) return; Foe best = null; float near = 70 * Screen.height / 820f; foreach (var f in foes) { if (f.Dead) continue; Vector3 s = Camera.main.WorldToScreenPoint(f.Heart); if (s.z < 0) continue; float d = ((Vector2)s - p).magnitude; if (d < near) { near = d; best = f; } } if (best != null) { Marked = best; Sounds.Play("Tap", .5f); } else Open(false);
    }

    /// For tests, also from a web page: go to a wave (from 1) and let it play by itself.
    public void Jump(string w) { if (!enabled || Duel) return; foreach (var f in foes) { f.gone = 99; Destroy(f.t.gameObject); all.Remove(f); } foes.Clear(); air.Clear(); foreach (var b in bombs) b.gameObject.SetActive(false); foreach (var r in rays) r.left = 0; foreach (var o in torps) if (o.live) End(o); Marked = null; Wave = int.Parse(w) - 1; auto = true; Show(0); Call(); }
    public static float Careless = .5f;
    void Test(Foe f) { Strike(f, 99999, f.Heart); }
    float think; bool brave;
    /// Plays by itself, for tests: one weapon at a time, like a person, and it forgets half of the dives.
    void Auto(float dt)
    {
        if (Stage == 2 && stage > 1.2f) { Take(Random.Range(0, 3)); return; } if (Stage > 1) return; helm.Turn(Mathf.Sin(Time.time * .12f) * 60); if (danger <= 0) brave = Random.value < Careless; if (danger > 0 && danger < 2.6f && !brave) Dive(); if ((think -= dt) > 0) return; foreach (int w in new[] { Depth, Laser, Rockets, Guns, Torpedo, Minigun }) if (ready[w] <= 0 && Best(w) != null) { weapon = w; if (Fire(w)) { if (w != Minigun) think = 1.6f; break; } }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .25f); stage += dt; clock += dt; danger -= dt; for (int i = 0; i < 6; i++) ready[i] -= dt; if (Stage < 2) { if (up[7] > 0 && hp > 0) hp = Mathf.Min(most, hp + 15 * up[7] * dt); if ((regen -= dt) < 0) { regen = 7; burns = Mathf.Max(0, burns - 1); } }
        if (Duel) { DuelUpdate(dt); return; }
        var liner = Dived || ship.dip < 0 || Stage == 3 ? null : ship.bulk; bool left = false;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var f = all[i]; if (f.Dead)
            {
                f.gone += dt; f.speed *= Mathf.Exp(-dt * (f.Plane ? .1f : .5f)); f.at += f.Velocity * dt; f.at.y = 0; if (f.Plane) { bool high = f.up > 0; f.up -= dt * (12 + f.gone * 34); f.t.SetPositionAndRotation(new Vector3(f.at.x, f.up, f.at.z), Quaternion.Euler(Mathf.Min(60, f.gone * 26), f.yaw, f.gone * 95 * f.side)); if (high) for (f.spray += dt * 26; f.spray > 1; f.spray--) effects.Smoke(f.t.position, Vector3.up * 2, 9, 4); if (high && f.up <= 0) effects.Splash(f.at, 1.8f); }
                else if ((f.spray -= dt) < 0) { f.spray = f.Big ? .5f : 1.1f; effects.Boil(f.at + f.Ahead * Random.Range(-.8f, .8f) * f.half, 22 + f.half * .1f, .9f, 7); if (Random.value < .4f) effects.Shot(f.t.position + f.Ahead * Random.Range(-.6f, .6f) * f.half + Vector3.up * f.high * .2f, Vector3.up, Vector3.zero, f.Big ? 2 : 1.1f); }
                f.Place(dt); if (f.Finished) { Destroy(f.t.gameObject); all.RemoveAt(i); foes.Remove(f); friends.Remove(f); } else if (!f.Friend && f.gone < 3) left = true; continue;
            }
            if (!f.Friend) left = true; if (f.Friend) f.prey = Nearest(foes, f.at, 1300, e => !e.Hidden); else if (f.prey != null && f.prey.Dead) f.prey = null; Vector3 goal; float reach;
            if (Stage == 3 && !f.Friend) { goal = f.at + (f.at - ship.Middle).normalized * 900; reach = 0; } else if (f.Friend && f.prey == null) { Vector3 b = Berth(friends.IndexOf(f)); goal = ship.Flat(b.x, b.z); Vector3 d = goal - f.at; f.at += d * Mathf.Min(1, dt * .1f); goal += ship.FlatDir(0, 600); reach = -f.near; } else { goal = f.Plane ? ship.Middle + ship.Velocity * 4 : f.prey == null ? ship.Middle : f.prey.at; reach = f.prey == null ? Reach : f.prey.half * .5f; }
            if (f.Sub && f.charge > 0 && (f.charge -= dt) <= 0) f.under = true; f.Sail(dt, goal, reach, all, liner); f.Place(dt); Think(f, dt); if (f.Plane) { Sounds.Level("Engine", f.t.position, .8f); continue; }
            if (!f.Hidden && f.speed > 4 && (f.spray += dt * (f.kind == Foe.Kind.FastBoat ? 16 : 9)) > 1) { f.spray = 0; for (int s = -1; s <= 1; s += 2) { Vector3 side = Quaternion.Euler(0, f.yaw, 0) * Vector3.right * s; effects.Bow(f.at + f.Ahead * f.half * Random.Range(.75f, .97f) + side * 2, side * Random.Range(3f, 7f) + f.Velocity * .5f); } }
        }
        if (left && Stage == 0 && stage > 3) Stage = 1; if (!left && Stage < 2) { Won(); stage = 0; }
        var aim = Best(Laser); if (cannon != null) Foe.Aim(cannon, aim != null ? aim.Heart : ship.World(cannon.gun.at + new Vector3(0, cannon.gun.pivot, 400)), dt); aim = Best(Guns); foreach (var g in turrets) Foe.Aim(g, aim != null ? aim.Heart : ship.World(g.gun.at + new Vector3(0, 3, 400 * g.gun.dir)), dt);
        if (Stage < 2 && (ping -= dt) < 0) { ping = 4.5f; foreach (var f in foes) if (f.Hidden && !f.Dead) { f.seen = 2.8f; if (ringed < 0) { ringed = 0; Sounds.Play("War_Ping", .5f); } } } foreach (var f in foes) f.seen -= dt;
        Fly(dt); Swim(dt); Shine(dt); Dip(dt); if (auto) Auto(dt); Keys(); if (holding) Fire(weapon);
    }
    void LateUpdate() { Paint(); }
}

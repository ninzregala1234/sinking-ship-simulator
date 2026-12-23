using System.Collections.Generic;
using UnityEngine;

/// Voyage: sail from port to port over the sea chart, past ice, mines, storms and submarines. The danger zones move for every trip.
/// The screen is in VoyageScreen.cs, the islands in Isles.cs, the ports in PortIsles.cs.
[DefaultExecutionOrder(150)]     // after the ship, the wheel and the camera
public partial class Voyage : MonoBehaviour
{
    // ---- kept while the sea starts again
    public static bool On; public static int At, Target = -1; static bool pick;      // At: the port she left or lies in. pick: open the chart first
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void First() { On = false; Target = -1; pick = false; }
    /// Take this ship on a voyage, from the port you reached last.
    public static void Begin(ShipPlan p) { Story.Leave(); On = pick = true; Target = -1; At = Mathf.Clamp(PlayerPrefs.GetInt("voyage port", 0), 0, Isles.All.Length - 1); PlayerPrefs.SetString("voyage ship", p.id); PlayerPrefs.Save(); New(); Ships.Borrow(p); MainMenu.Open = false; Fleet.Again(); }
    public static void Leave() { if (!On) return; On = false; Story.Leave(); Foe.Empty(); Ships.Forget(); }
    /// From the last port, with the same island to go to, and the dangers in other places.
    public static void Retry() { New(); pick = Target < 0; Fleet.Again(); }
    /// New places for the dangers: of four throws, the one with the most dangers on the ways from this port.
    static void New() { int best = -1, seed = 1; for (int i = 0; i < 4; i++) { int k = Random.Range(1, 1000000); if (!Isles.Scatter(k, At)) continue; int n = Isles.Met(At); if (n > best) { best = n; seed = k; } } if (!Isles.Scatter(seed, At)) Debug.LogWarning("No good place for the danger zones"); }

    public Sinking ship; public Effects effects; public Game game; public Walker walker; public Harbour harbour; public OrbitCamera cam; public Helm helm; public MainMenu menu; public Storm storm; public Rescue rescue; public Crowd crowd; public Material paint;
    public GameObject mineModel; public Mesh[] bergs; public float[] wide; public Material ice;
    public Typhoon typhoon; public Rogue rogue; bool big, giant; int wave; float inside;       // this trip: the storm is a typhoon, with a rogue wave in it; a tsunami when she leaves (1) or comes near (2) a port
    void Fate() { bool s = Story.On; big = !s && Random.value < .45f; giant = !s && Random.value < .5f; wave = !s && Random.value < .12f ? Random.Range(1, 3) : 0; inside = 0; }
    /// For the tests.
    public void Tempt(bool typhoon_, bool rogue_, int tsunami) { big = typhoon_; giant = rogue_; wave = tsunami; inside = 0; }
    static readonly int[] Fast = { 1, 10, 100 }; int gear; public int Gear { get { return gear; } } public bool Danger { get; private set; } public string log = "";
    List<Vector3> way; float[] along; float done; bool left, lost; float grind; Vector3 Here { get { return ship.transform.position; } } public List<Vector3> Line { get { return way; } }

    void Start()
    {
        if (!On) { enabled = false; return; }
        game.enabled = false; walker.ready = false; Build(); Draw(); cam.yaw = ship.Heading + 208; cam.tilt = 11; cam.Jump(); if (Story.On) TaleStart(); else if (pick) { pick = false; Chart(true); } else Set(Target);
    }
    void OnDestroy() { NameShut(); if (Story.On) Shader.SetGlobalVector(Mist_, Vector4.zero); if (torps[0] != null) { System.Array.Clear(power, 0, 3); Shader.SetGlobalVectorArray(Power, power); } }

    // ---- where to
    /// The island you want to go to. The red line shows a way there.
    public void Set(int island) { Target = island; if (island < 0) { way = null; Dashes(); return; } Plot(); }
    void Plot() { way = !Story.On ? Isles.Way(Here, Target) : left ? Isles.Way(Here, Target, Rest()) : new List<Vector3>(road); along = new float[way.Count]; for (int i = 1; i < way.Count; i++) along[i] = along[i - 1] + (way[i] - way[i - 1]).magnitude; done = 0; Dashes(); }
    Vector3 On_(float s) { for (int i = 1; i < way.Count; i++) if (s <= along[i]) return Vector3.Lerp(way[i - 1], way[i], (s - along[i - 1]) / Mathf.Max(.01f, along[i] - along[i - 1])); return way[way.Count - 1]; }
    /// Where on the red line she is, and how far from it.
    float Off() { float best = 1e9f, at = done; for (float s = Mathf.Max(0, done - 200); s < Mathf.Min(along[along.Length - 1], done + 900); s += 25) { float d = (On_(s) - Here).sqrMagnitude; if (d < best) { best = d; at = s; } } done = at; return Mathf.Sqrt(best); }

    // ---- fast forward
    public bool CanRush { get { return !Danger && !lost && Target >= 0 && !ship.Moored && ship.Power > .5f && !shut_; } }
    public void Rush(int g) { if (g > 0 && !CanRush) g = 0; if (g > 0) { helm.Set(4); if (gear == 0 && (way == null || Off() > 220)) Plot(); } gear = g; if (!chartUp) Time.timeScale = Mathf.Min(10, Fast[g]); }
    /// She follows the red line by herself while time runs fast.
    void Steer(float dt)
    {
        Off(); if (gear == 1) { Vector3 d = On_(done + 240) - Here; helm.Turn(Mathf.Clamp(Mathf.DeltaAngle(ship.Heading, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * 5, -140, 140)); return; }
        helm.Turn(0); float go = ship.cruise * Fast[gear] * dt; Vector3 next = On_(done + 60 + go), way_ = next - Here; way_.y = 0; if (way_.sqrMagnitude < 1) return; Vector3 at = Here + Vector3.ClampMagnitude(way_, go); Vector3 ahead = On_(done + 420) - at; ship.Carry(at, Mathf.MoveTowardsAngle(ship.Heading, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg, dt * 70)); done += go;
    }

    void Update()
    {
        float dt = Time.deltaTime, real = Mathf.Min(Time.unscaledDeltaTime, .05f); if (shut_ || chartUp) { Paint(real); return; }
        Vector3 p = Here; int n = Isles.Nearest(p); float far = (Isles.All[n].port - p).magnitude; if (n != Port.Island && far > 1300 || n != Port.Island && far < 1300) crowd.Shift(n); if ((Isles.All[At].port - p).magnitude > 1100) left = true;
        if (!lost && ship.flood.Hit && ship.Power < .04f) { lost = true; Rush(0); log += "lost\n"; }
        if (Story.On) Tale(dt, real); if (!lost) { Look(p, n, far); if (Story.On) TaleLook(); if (gear > 0 && !CanRush) Rush(0); if (gear > 0) Steer(real); }
        Ice(dt, p); Mines(p); Weather(p); Hunt(dt, p); Ground(dt, p); Vector3 l = Port.In(p); if (!lost && left && !rogue.On && Mathf.Abs(l.x) < 460 && l.z < 780 && l.z > -230 && (!Story.On || n == Target)) StartCoroutine(Story.On ? Arrive(n) : Dock(n)); Paint(real);
    }

    // ---- what is near
    public enum Near_ { Nothing, Port, Ice, Mines, Storm, Subs, Land, Sos, Ships } public Near_ Close { get; private set; } string words;
    /// Is there something she must steer for by hand: then time goes slow again.
    void Look(Vector3 p, int n, float far)
    {
        var c = Near_.Nothing; Vector3 f = ship.FlatDir(0, 1); var z = Isles.Zones; float edge = 380 / Isles.Step; words = null;
        if (rogue.On) { c = Near_.Storm; words = Notice.Now; } else if (Reach(z[Isles.Ice], p, edge) || Block(p, 700)) { c = Near_.Ice; words = "Ice ahead. Steer between the bergs"; } else if (Reach(z[Isles.Mines], p, edge)) { c = Near_.Mines; words = "Mines! Go slow and steer round them"; } else if (Reach(z[Isles.Storm], p, 200 / Isles.Step)) { c = Near_.Storm; words = !big ? "Storm! Hold your course" : typhoon.InEye ? "The eye. The other side is coming" : "Typhoon! Keep the bow to the waves"; } else if (Reach(z[Isles.Subs], p, 200 / Isles.Step) || Incoming) { c = Near_.Subs; words = "Submarines! Watch for the white trails"; }
        else if (left && far < 1080) { c = Near_.Port; words = Isles.All[n].name + " ahead"; }
        else if (left || far > 500) for (float k = Vessel.Half + 60; k <= Vessel.Half + 420; k += 60) { Vector3 q = p + f * k; if (Isles.Height(q.x, q.z) > -Vessel.Keel - 4) { c = Near_.Land; words = "Shallow water ahead. Turn away"; break; } }
        Close = c; Danger = c != Near_.Nothing;
    }
    static bool Reach(Isles.Zone z, Vector3 p, float more) { float k = Isles.In(z, p); return k < 1 || k < 1 + more / z.ry && (k - 1) * z.ry < more; }

    // ---- ice and mines: they lie in their zones from the start
    class Berg { public Transform t; public Vector3 at; public float r, size; public Bulk.One bulk; public Renderer look; } readonly List<Berg> ices = new List<Berg>(); class Horn { public Transform t; public Vector3 at; public float seed; public bool gone; } readonly List<Horn> horns = new List<Horn>();
    Transform stuff;
    void Build()
    {
        Fate();
        if (stuff) Destroy(stuff.gameObject); foreach (var b in ices) Bulk.all.Remove(b.bulk); ices.Clear(); horns.Clear(); stuff = new GameObject("Dangers").transform;
        if (Isles.Shown(Isles.Ice)) foreach (var w in Places(Isles.Zones[Isles.Ice], Story.On ? Story.M.bergs : 26, 330))
        {
            int k = ices.Count % bergs.Length; float size = Random.Range(.55f, 1.25f) * (ices.Count % 7 == 3 ? 1.5f : 1); var g = new GameObject("Berg"); g.transform.SetParent(stuff, false); g.AddComponent<MeshFilter>().sharedMesh = bergs[k]; var look = g.AddComponent<MeshRenderer>(); look.sharedMaterial = ice; g.transform.SetPositionAndRotation(w, Quaternion.Euler(0, Random.value * 360, 0)); g.transform.localScale = Vector3.one * size;
            float r = wide[k] * size; var b = new Berg { t = g.transform, at = w, r = r, size = size, look = look, bulk = Bulk.Add("ice " + ices.Count, this, r, z => Mathf.Sqrt(Mathf.Max(0, r * r - z * z)) - 1) }; b.bulk.at = w; b.bulk.on = false; ices.Add(b);
        }
        if (Isles.Shown(Isles.Mines)) foreach (var w in Places(Isles.Zones[Isles.Mines], Story.On ? Story.M.mines : 46, Story.On ? 170 : 125)) { var t = Instantiate(mineModel, stuff).transform; t.gameObject.SetActive(false); t.localScale = Vector3.one * 1.7f; horns.Add(new Horn { t = t, at = w, seed = Random.value * 9 }); }
        subs.Clear(); for (int i = 0; i < 2; i++) { var s = new Foe(Foe.Kind.Submarine, 1, stuff, paint, null) { under = true, deep = -26, wait = 5 + i * 9, side = i == 0 ? -1 : 1 }; s.t.gameObject.SetActive(false); subs.Add(s); }
        for (int i = 0; i < 3; i++) if (torps[i] == null) { torps[i] = new Torp { t = Instantiate(game.torpedoModel, transform).transform }; torps[i].t.localScale = Vector3.one * 1.6f; torps[i].t.gameObject.SetActive(false); }
    }
    /// Places in a zone, not too near to each other.
    static List<Vector3> Places(Isles.Zone o, int many, float apart)
    {
        var l = new List<Vector3>(); for (int i = 0; i < 1600 && l.Count < many; i++) { float a = Random.value * Mathf.PI * 2, r = Mathf.Sqrt(Random.value) * .97f, u = Mathf.Cos(a) * r * o.rx, v = Mathf.Sin(a) * r * o.ry; const float cs = .98877f, sn = -.14944f; Vector3 w = Isles.World(o.x + u * cs - v * sn, o.y + u * sn + v * cs); if (Isles.V(w.x, w.z) > -.4f) continue; bool ok = true; foreach (var q in l) if ((q - w).sqrMagnitude < apart * apart) { ok = false; break; } if (ok) l.Add(w); }
        return l;
    }
    bool Block(Vector3 p, float far) { foreach (var b in ices) if ((b.at - p).sqrMagnitude < far * far) return true; return false; }

    Sinking.Hole seam; float slid; int seams; Berg rubbed;
    /// The bergs rock a little. When she touches one: scratches when slow, seams that open as she slides past, a big hole when she runs straight into it.
    void Ice(float dt, Vector3 p)
    {
        bool rub = false; foreach (var b in ices)
        {
            float d2 = (b.at - p).sqrMagnitude; bool see = d2 < 5200f * 5200f; if (b.look.enabled != see) b.look.enabled = see; b.bulk.on = d2 < 1500f * 1500f; if (!see) continue; Vector3 w = b.at; w.y = Waves.Height(w.x, w.z) * .22f; b.t.position = w;
            if (d2 > 700f * 700f * Vessel.Large) continue; Vector3 by = Bulk.Apart(ship.bulk, b.bulk, .4f); if (by == Vector3.zero) continue; rub = true; Vector3 l = ship.ToFlat(b.at); float speed = ship.Velocity.magnitude, side = Mathf.Sign(l.x), z = Mathf.Clamp(l.z, -.9f * Vessel.Half, .9f * Vessel.Half);
            if (rubbed != b) { rubbed = b; seam = null; slid = 0; seams = 0; if (speed > 1.5f) { Sounds.Play("Crash", ship.World(new Vector3(side * Vessel.Beam, 2, z)), .7f, .7f); ship.Knock(-side * 1.6f, 0); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .8f); } }
            ship.Bump(dt, -by, b.at); ship.transform.position += Vector3.ClampMagnitude(by, dt * 18); if (speed < 1.5f) continue;
            slid += speed * dt; if ((seam == null || slid > 48) && seams < 3) { slid = 0; seams++; float low = Mathf.Clamp(ship.flood.Depth(z) - Flood.Keel + 2, -5, 5); seam = ship.Scraped(new Vector3(side * ShipMap.Half(low, z), low, z), side); } if (seam != null) seam.cut = Mathf.Max(seam.cut, Mathf.Clamp01(slid / 48));
            Vector3 at = ship.Flat(side * ShipMap.Half(1, z), z); at.y = Waves.Height(at.x, at.z) + 1.5f; effects.Scrape(at, ship.FlatDir(side, 0), ship.Velocity * .4f, dt); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .42f);
        }
        if (!rub && rubbed != null && (grind += dt) > 4) { rubbed = null; grind = 0; } if (rub) grind = 0;
    }
    void Mines(Vector3 p)
    {
        foreach (var m in horns)
        {
            if (m.gone) continue; float d2 = (m.at - p).sqrMagnitude; bool see = d2 < 1500f * 1500f; if (m.t.gameObject.activeSelf != see) m.t.gameObject.SetActive(see); if (!see) continue; float a = Time.time + m.seed; m.t.position = new Vector3(m.at.x, Waves.Height(m.at.x, m.at.z) + .5f + Mathf.Sin(a * 1.9f) * .25f, m.at.z); m.t.rotation = Quaternion.Euler(9 * Mathf.Sin(a * 1.3f), 14 * a, 11 * Mathf.Sin(a * 1.1f));
            Vector3 l = ship.ToFlat(m.at); if (!ship.bulk.on || Mathf.Abs(l.z) > Vessel.Half * .985f || Mathf.Abs(l.x) > ShipMap.Half(-1, l.z) + 2.8f) continue; m.gone = true; m.t.gameObject.SetActive(false);
            float side = l.x >= 0 ? 1 : -1, z = Mathf.Clamp(l.z, -.88f * Vessel.Half, .866f * Vessel.Half), low = Mathf.Clamp(ship.flood.Depth(z) - Flood.Keel - .4f, -5, 2.6f); Vector3 hull = ship.Flat(side * (ShipMap.Half(-1, z) + 1.6f), z); hull.y = Waves.Height(hull.x, hull.z); ship.Mined(new Vector3(side * ShipMap.Half(low, z), low, z), side); effects.Explosion(hull, ship.FlatDir(side, 0), ship.Velocity, 1.55f); OrbitCamera.shake = 1.15f; log += "mine\n";
        }
    }
    /// The lightning hits only the sea, but the wind turns her, first one way and then the other.
    void Weather(Vector3 p)
    {
        if (wave > 0 && !lost && !ship.Moored && !rogue.On) { Vector3 l = Port.In(p); if (Mathf.Abs(l.x) < 900 && (wave == 1 ? !left && l.z > 430 && l.z < 1000 : left && l.z > 900 && l.z < 1250)) { wave = 0; log += "tsunami\n"; rogue.Come(Port.Landward, 22, 32, true, "Tsunami! Turn the bow or stern to it"); } }
        float in_ = Isles.In(Isles.Zones[Isles.Storm], p); if (in_ >= 1 || ship.Moored) return; if (big) typhoon.Keep(in_ < .3f); else storm.Keep();
        if (big && giant && !lost && (inside += Time.deltaTime) > 26 && !typhoon.InEye && rogue.Launch(Vector3.zero, true, 1)) { giant = false; log += "rogue wave\n"; }
        if (!lost && gear == 0) ship.Carry(p, ship.Heading + Mathf.Sin(Time.time * .13f) * .8f * Time.deltaTime);
    }

    // ---- submarines: they come up, send a torpedo to where she will be, and go under again
    class Torp { public Transform t; public Vector2 start, head, way; public float left, wake, speed; public bool live; } readonly Torp[] torps = new Torp[3]; readonly List<Foe> subs = new List<Foe>(); readonly Vector4[] line = new Vector4[3], power = new Vector4[3]; static readonly int Wake = Shader.PropertyToID("_Wake"), Power = Shader.PropertyToID("_WakePower");
    bool Incoming { get { foreach (var t in torps) if (t != null && t.live) return true; return false; } }
    public int Shots { get; private set; } public int Hits { get; private set; }
    void Hunt(float dt, Vector3 p)
    {
        var zone = Isles.Zones[Isles.Subs]; bool in_ = Isles.In(zone, p) < 1 && !lost;
        for (int i = 0; i < 2; i++)
        {
            var s = subs[i]; Vector3 post = ship.Flat(s.side * 640, 760); if (in_ && !s.t.gameObject.activeSelf) { s.at = post; s.yaw = ship.Heading - s.side * 90; s.deep = -26; s.under = true; s.wait = 4 + i * 11; s.t.gameObject.SetActive(true); }
            if (!s.t.gameObject.activeSelf) continue; Vector3 d = post - s.at; d.y = 0; float want = d.magnitude > 90 ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : ship.Heading; s.yaw = Mathf.MoveTowardsAngle(s.yaw, want, dt * 9); s.speed = Mathf.MoveTowards(s.speed, Mathf.Min(17, d.magnitude * .1f + (in_ ? 4 : 0)), dt * 1.5f); if (Isles.V(s.at.x + s.Ahead.x * 160, s.at.z + s.Ahead.z * 160) < -.35f) s.at += s.Velocity * dt; s.Place(dt);
            s.wait -= dt; if (!in_) { s.under = true; if (s.deep < -24) s.t.gameObject.SetActive(false); continue; } s.under = s.wait > 6 && s.wait < 24;      // up 6 s before it shoots, down again 3 s after
            float far = (s.at - p).magnitude; if (s.wait > 0) continue; if (far < 380 || far > 1250 || s.deep < -6 || !Fire(s)) { s.wait = 3; continue; } s.wait = 27;
        }
        for (int i = 0; i < 3; i++)
        {
            var t = torps[i]; if (!t.live) t.wake = Mathf.Max(0, t.wake - dt / 5);
            else
            {
                t.head += t.way * t.speed * dt; Vector3 w = new Vector3(t.head.x, 0, t.head.y); w.y = Waves.Height(w.x, w.z) - .1f; t.t.SetPositionAndRotation(w, Quaternion.LookRotation(new Vector3(t.way.x, 0, t.way.y))); Vector3 l = ship.ToFlat(w);
                if ((t.left -= dt) < 0 || Isles.V(w.x, w.z) > -.1f) End(t); else if (ship.bulk.on && Mathf.Abs(l.z) < Vessel.Half * .97f && Mathf.Abs(l.x) < ShipMap.Half(0, l.z) + 2)
                { End(t); Hits++; float side = l.x >= 0 ? 1 : -1, z = Mathf.Clamp(l.z, -.91f * Vessel.Half, .925f * Vessel.Half), high = Mathf.Clamp(ship.flood.Depth(z) - Flood.Keel + 1.2f, -4, 3.4f); ship.Hit(new Vector3(side * ShipMap.Half(high, z), high, z), side); effects.Explosion(w, ship.FlatDir(side, 0), ship.Velocity); OrbitCamera.shake = 1; log += "torpedo hit\n"; }
            }
            line[i] = new Vector4(t.start.x, t.start.y, t.head.x, t.head.y); power[i] = new Vector4(t.wake * 1.5f, 0, 0, 0);
        }
        Shader.SetGlobalVectorArray(Wake, line); Shader.SetGlobalVectorArray(Power, power);
    }
    void End(Torp t) { t.live = false; t.t.gameObject.SetActive(false); }
    /// Slow, one at a time, and straight to where she will be if she does not turn. So turning saves her.
    bool Fire(Foe s)
    {
        const float speed = 14; if (Incoming) return false; Torp t = null; foreach (var x in torps) if (!x.live && x.wake < .4f) { t = x; break; } if (t == null) return false; Vector3 from = s.at, to = Here; for (int i = 0; i < 40; i++) to = Here + ship.Velocity * (Mathf.Max(0, (to - from).magnitude - 30) / speed); Vector3 d = (to - from).normalized; from += d * 30;
        t.start = t.head = new Vector2(from.x, from.z); t.way = new Vector2(d.x, d.z); t.speed = speed; t.left = (to - from).magnitude / speed + 14; t.live = true; t.wake = 1; t.t.gameObject.SetActive(true); effects.Splash(from, .7f); Shots++; warnSide = ship.ToFlat(from).x >= 0 ? 1 : -1; return true;
    }
    float warnSide;

    // ---- shallow water: she sticks, but the sand opens no holes. Going back frees her
    float stuck; bool struck;
    void Ground(float dt, Vector3 p)
    {
        stuck -= dt; if (ship.Moored || Isles.Height(p.x, p.z) < -58 && !Port.Near(p)) return; float deep = 0; Vector3 at = Vector3.zero, own = Port.In(p); if (Mathf.Abs(own.x) < 260 && own.z > -250 && own.z < 900) return;
        for (int i = -4; i <= 4; i++) for (int s = -1; s <= 1; s++) { Vector3 q = ship.Flat(s * ShipMap.Half(0, i * Vessel.Half * .235f) * .7f, i * Vessel.Half * .235f); float in_ = Isles.Height(q.x, q.z) + Vessel.Keel; if (in_ > deep) { deep = in_; at = q; } } if (deep <= 0) return;
        bool hard = ship.Aground(dt, Isles.Down(at.x, at.z), deep); if (!struck || stuck < -30) { ship.Knock(0, 1.2f); if (hard) { OrbitCamera.shake = .7f; Sounds.Play("Crash", at, 1, .6f); } struck = true; log += "aground\n"; } stuck = 6;
    }

    // ---- in port
    bool shut_; float dark;
    System.Collections.IEnumerator Dock(int n)
    {
        shut_ = true; gear = 0; Time.timeScale = 1; while (dark < 1) { dark += Time.unscaledDeltaTime / .7f; Veil(dark); yield return null; }
        At = n; Target = -1; way = null; left = lost = struck = false; rubbed = null; PlayerPrefs.SetInt("voyage port", n); PlayerPrefs.Save(); Port.Stand(n); New(); foreach (var t in torps) { End(t); t.wake = 0; } game.Restart(); Build(); Dashes(); Zones_(); log += "docked " + Isles.All[n].name + "\n"; cam.yaw = ship.Heading + 208; cam.tilt = 11; cam.Jump(); Danger = false; words = null; welcome = 6; yield return null; yield return null;
        while (dark > 0) { dark -= Time.unscaledDeltaTime / .9f; Veil(dark); yield return null; } shut_ = false;
    }
    float welcome;
}

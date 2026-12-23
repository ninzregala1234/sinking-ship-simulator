using UnityEngine;
using UnityEngine.UI;

/// The buttons, choosing where to hit, and the torpedoes on their way.
/// Tap Attack, pick one from the list, tap the ship. Tap the big button again to cancel. New attacks go in the list.
[DefaultExecutionOrder(200)]    // after the ship and camera have moved
public class Game : MonoBehaviour
{
    public Sinking ship; public Effects effects; public GameObject torpedoModel, bombModel, list; public Button attackButton, restartButton, speedButton, diveButton; public Sprite[] divePictures; public Button[] picks;
    public Sprite attackPicture; public Sprite[] weaponPictures, hintPictures;       // the same order as the list
    public const int Torpedo = 0, Bomb = 1, Mine = 2, Iceberg = 3, Storm = 4, Ram = 5, Boiler = 6, Split = 7, Typhoon = 8, Rogue = 9, Tsunami = 10; int weapon; public GameObject weather; public Button[] skies; float horn; public Attack[] others;       // others: from Mine on
    public Sprite[] speedPictures;               // 1x, 2x, 5x, 10x
    public Button soundButton; public Sprite[] soundPictures;                    // on, off
    static readonly float[] Speeds = { 1, 2, 5, 10 }; int gear;
    public Image marker, hint, glow;             // cross on the ship, "Tap the ship", ring round the button while aiming
    public float speed = 42, reload = 1.5f; public Helm helm; public Crowd crowd; public Walker walker;

    class Shot { public Transform t; public Vector3 local; public float side; public Vector2 start, head; public float wake; public bool live; }
    readonly Shot[] shots = new Shot[3]; readonly Vector4[] wake = new Vector4[3], power = new Vector4[3]; float wait, miss;
    static readonly int Wake = Shader.PropertyToID("_Wake"), Power = Shader.PropertyToID("_WakePower");
    public bool Aiming { get; private set; }

    void Awake()
    {
        for (int i = 0; i < 3; i++) { bombs[i] = new Drop { t = Instantiate(bombModel, transform).transform }; bombs[i].t.gameObject.SetActive(false); shots[i] = new Shot { t = Instantiate(torpedoModel, transform).transform }; shots[i].t.gameObject.SetActive(false); }
        foreach (var b in picks) b.onClick.AddListener(Click); foreach (var b in skies) b.onClick.AddListener(Click); weather.SetActive(false); for (int i = 0; i < skies.Length; i++) { int w = i == 0 ? Storm : Typhoon + i - 1; skies[i].onClick.AddListener(() => Sky(w)); } foreach (var b in new[] { attackButton, restartButton, speedButton, soundButton, diveButton }) b.onClick.AddListener(Click);
        soundButton.onClick.AddListener(() => { Sounds.Off = !Sounds.Off; ShowSound(); });
        diveButton.onClick.AddListener(() => { OrbitCamera.Dive = !OrbitCamera.Dive; });
        torpedoModel.SetActive(false); bombModel.SetActive(false); list.SetActive(false);
        attackButton.onClick.AddListener(() => { if (Aiming) Aiming = false; else if (weather.activeSelf) weather.SetActive(false); else list.SetActive(!list.activeSelf); }); for (int i = 0; i < picks.Length; i++) { int w = i; picks[i].onClick.AddListener(() => Choose(w)); } restartButton.onClick.AddListener(Restart); speedButton.onClick.AddListener(() => SetSpeed((gear + 1) % Speeds.Length));
    }
    static void Click() { Sounds.Play("Tap", .5f); }
    void ShowSound() { soundButton.image.sprite = soundPictures[Sounds.Off ? 1 : 0]; }
    void Start() { ShowSound(); }
    void OnEnable() { OrbitCamera.Tapped += OnTap; }
    void OnDisable() { OrbitCamera.Tapped -= OnTap; Time.timeScale = 1; }

    /// Fast forward: 0 is normal, 3 is ten times.
    public void SetSpeed(int g) { gear = g; Time.timeScale = Speeds[g]; speedButton.image.sprite = speedPictures[g]; }

    /// Storm, typhoon, rogue wave, tsunami.
    void Sky(int w) { weather.SetActive(false); if (Harbour.Busy) return; if (ship.Held) { Stay(); return; } if (!others[w - Mine].Launch(Vector3.zero, true, CameraSide)) Notice.Say("Wait until this one is over", 3); }
    void Stay() { Notice.Say("Not now. The tsunami has her. Tap Restart to begin again", 4); }

    void Choose(int w)
    {
        if (w == Storm) { list.SetActive(false); weather.SetActive(true); return; } if (ship.Held) { list.SetActive(false); Stay(); return; }
        if (w == Boiler || w == Split) { list.SetActive(false); others[w - Mine].Launch(Vector3.zero, true, CameraSide); return; }       // nothing to aim
        if (Walker.On) { list.SetActive(false); weapon = w; Aiming = false; AimForYou(); return; }
        weapon = w; Aiming = true; miss = 0; list.SetActive(false); hint.sprite = hintPictures[w];
    }
    /// On board you cannot tap the ship from outside: the hit goes to a place well away from you.
    void AimForYou()
    {
        float you = walker.Feet.z; for (int i = 0; i < 12; i++) { float z = Random.Range(-.7f, .75f) * Vessel.Half; if (Mathf.Abs(z - you) < Vessel.Half * .3f) continue; Vector3 p = new Vector3(weapon == Bomb ? 0 : OpenSide * ShipMap.Half(1, z), weapon == Bomb ? 10 : 1, z); if (weapon == Bomb ? DropBomb(p) : weapon == Torpedo ? Fire(p) : others[weapon - Mine].Launch(p, true, OpenSide)) return; }
    }
    float CameraSide { get { return ship.transform.InverseTransformPoint(Camera.main.transform.position).x >= 0 ? 1 : -1; } }

    /// The side you look from, unless the pier or land is there.
    float OpenSide { get { float s = CameraSide; return Port.Solid(ship.Flat(s * (Vessel.Beam + 46), 0)) || Port.Solid(ship.Flat(s * (Vessel.Beam + 31), 60)) ? -s : s; } }

    void OnTap(Vector2 screen)
    {
        if (Harbour.Busy) return;
        Ray ray = Camera.main.ScreenPointToRay(screen); Vector3 spot; bool ok = false;
        if (!Aiming) { if (list.activeSelf || weather.activeSelf) { list.SetActive(false); weather.SetActive(false); } else if (ship.Power > .04f && Time.unscaledTime > horn && Pick(ray, out spot)) { horn = Time.unscaledTime + 5; Sounds.Play("Horn", ship.transform.position, 1.7f); effects.Whistle(ship.World(Vessel.Whistle)); } return; }       // tap her: she blows her whistle
        if (Pick(ray, out spot)) ok = weapon == Bomb ? DropBomb(spot) : weapon == Torpedo ? Fire(spot) : others[weapon - Mine].Launch(spot, true, OpenSide);
        else if ((weapon == Mine || weapon == Iceberg) && Water(ray, out spot) && !Port.Solid(ship.Flat(spot.x, spot.z))) ok = others[weapon - Mine].Launch(spot, false, spot.x >= 0 ? 1 : -1);
        if (ok) Aiming = false; else miss = .5f;
    }

    /// The place on the sea under a finger, if it is near enough to the ship.
    bool Water(Ray ray, out Vector3 spot)
    {
        spot = Vector3.zero; if (ray.direction.y > -.004f) return false; spot = ship.ToFlat(ray.origin - ray.direction * (ray.origin.y / ray.direction.y));
        return Mathf.Abs(spot.x) < Vessel.Beam + 176 && spot.z > -Vessel.Half - 16 && spot.z < Vessel.Half + 196;
    }

    /// Where a line from the eye first meets the ship, in ship space.
    public bool Pick(Ray ray, out Vector3 spot)
    {
        float best = 1e9f; Vector3 got = Vector3.zero; if (ship.Broken) for (int h = -1; h <= 1; h += 2) { float t; Vector3 p; if (Pick(ray, ship.Body(Vessel.Cut + h), h, out p, out t) && t < best) { best = t; got = p; } }
        if (ship.Broken) { spot = got; return best < 1e8f; } return Pick(ray, ship.transform, 0, out spot, out best);
    }
    static bool Pick(Ray ray, Transform body, int half, out Vector3 spot, out float t)
    {
        Vector3 o = body.InverseTransformPoint(ray.origin), d = body.InverseTransformDirection(ray.direction);
        for (t = 0; t < 1600 * Vessel.Large; t += .5f)
        {
            spot = o + d * t; if (half != 0 && (spot.z - Vessel.Cut) * half < 0) continue; if (Mathf.Abs(spot.z) > Flood.HalfLength + 2 || spot.y < -Flood.Keel || spot.y > Vessel.High) continue;
            if (Mathf.Abs(spot.x) < Flood.HalfWidth(spot.z) + 2 && spot.y < ShipMap.Deck(Mathf.Clamp(spot.x, -.79f * Vessel.Beam, .79f * Vessel.Beam), spot.z) + 1) return true;      // a little extra makes tapping easy
            if (Mathf.Abs(spot.x) < Vessel.PipeR + .5f) foreach (var f in Vessel.Funnels) if (Mathf.Abs(spot.z - f.z + (spot.y - f.y) * .2f) < Vessel.PipeR + 1) return true;
        }
        spot = Vector3.zero; return false;
    }

    /// Send a torpedo to a place along the ship, from the side you look from.
    public bool Fire(Vector3 spot)
    {
        Shot s = null; foreach (var x in shots) if (!x.live && x.wake < .5f) { s = x; break; }
        if (s == null || wait > 0) return false;
        float z = Mathf.Clamp(spot.z, -.91f * Vessel.Half, .925f * Vessel.Half), d = ship.flood.Depth(z);
        if (d < 2 || d > Flood.Height + 3) return false;                                            // that part is in the air or already under
        Transform hull = ship.Body(z); s.side = CameraSide; Vector3 aim = ship.Flat(0, z), out_ = ship.FlatDir(1, 0); if (!Bulk.Free(aim + out_ * s.side * (Vessel.Beam + 12), aim + out_ * s.side * 235, 4, ship.bulk)) { s.side = -s.side; if (!Bulk.Free(aim + out_ * s.side * (Vessel.Beam + 12), aim + out_ * s.side * 235, 4, ship.bulk)) return false; }
        float high = Mathf.Clamp(d - Flood.Keel + 1.2f, -4, 3.4f); s.local = new Vector3(s.side * ShipMap.Half(high, z), high, z);  // at the waterline of that moment
        Vector3 hit = hull.TransformPoint(s.local), away = hull.right * s.side + hull.forward * Random.Range(-.3f, .3f); away.y = 0;
        Vector3 from = hit + ship.Velocity * (230 / speed) + away.normalized * 230;       // aims ahead of a moving ship
        s.start = s.head = new Vector2(from.x, from.z); s.live = true; s.wake = 1; s.t.gameObject.SetActive(true); wait = reload; return true;
    }

    class Drop { public Transform t; public Vector3 local; public float left; public bool live; }
    readonly Drop[] bombs = new Drop[3]; const float FallTime = 3.4f;

    /// The nearest clear deck: not on a funnel or mast, and not half over the side.
    public static bool ClearDeck(ref Vector3 p)
    {
        for (int i = 0; i < 40; i++)
        {
            float z = Mathf.Clamp(p.z + (i + 1) / 2 * (i % 2 == 0 ? 1 : -1), -.88f * Vessel.Half, .866f * Vessel.Half), deck = ShipMap.Deck(0, z), room = Mathf.Max(0, ShipMap.Half(Mathf.Max(5, deck - 1.5f), z) - 4), x = Mathf.Clamp(p.x, -room, room); bool ok = true;
            foreach (var f in Vessel.Funnels) if (Mathf.Abs(z - f.z) < Vessel.PipeR + 6 && Mathf.Abs(x) < Vessel.PipeR + 5.5f) ok = false;
            for (int k = 0; k < 169 && ok; k++) if (ShipMap.Tall(x + k % 13 - 6, z + k / 13 - 6)) ok = false;
            if (ok && ShipMap.Deck(x, z) > Vessel.DeckLow) { p = new Vector3(x, ShipMap.Deck(x, z), z); return true; }
        }
        return false;
    }

    /// Drop a bomb on the deck at a place on the ship.
    public bool DropBomb(Vector3 spot)
    {
        Drop b = null; foreach (var x in bombs) if (!x.live) { b = x; break; } if (b == null || wait > 0 || !ClearDeck(ref spot)) return false;
        Vector3 w = ship.World(spot); if (w.y < Waves.Height(w.x, w.z) + 1) return false;                   // that deck is under water
        b.local = spot; b.left = FallTime; b.live = true; b.t.gameObject.SetActive(true); wait = reload; Fall(b, 0); return true;
    }
    void Fall(Drop b, float dt)
    {
        b.left -= dt; Vector3 to = ship.World(b.local); float t = FallTime - b.left, far = FallTime * FallTime * 4.9f + 60 * FallTime, up = far - (4.9f * t * t + 60 * t);
        Vector3 along = ship.FlatDir(0, .16f); b.t.position = to + (Vector3.up - along) * Mathf.Max(0, up); b.t.rotation = Quaternion.LookRotation(Vector3.down + along, ship.FlatDir(0, 1)) * Quaternion.Euler(0, 0, t * 70);
        if (b.left > 0) return;
        b.live = false; b.t.gameObject.SetActive(false); if (to.y > Waves.Height(to.x, to.z)) { ship.Bombed(b.local); effects.Bomb(to, ship.transform.up, ship.Velocity); OrbitCamera.shake = 1.1f; } else effects.Splash(to, 1.6f);
    }

    public void Restart()
    {
        if (walker) walker.Stop(); foreach (var s in shots) { s.live = false; s.wake = 0; s.t.gameObject.SetActive(false); }
        foreach (var b in bombs) { b.live = false; b.t.gameObject.SetActive(false); }
        wait = 0; Aiming = false; list.SetActive(false); weather.SetActive(false); SetSpeed(0); effects.Clear(); foreach (var a in others) a.Clear(); OrbitCamera.Surface(); ship.ResetShip(); helm.Clear(); crowd.Clear(); crowd.rescue.Clear(); Sounds.Hush(); OrbitCamera.shake = 0;
    }

    void Update()
    {
        float dt = Time.deltaTime; wait -= dt; foreach (var b in bombs) if (b.live) Fall(b, dt);
        for (int i = 0; i < 3; i++)
        {
            var s = shots[i];
            if (s.live)
            {
                Vector3 hit = ship.World(s.local); Vector2 goal = new Vector2(hit.x, hit.z), way = goal - s.head;
                float go = speed * dt;
                if (way.magnitude <= go)
                {
                    s.live = false; s.t.gameObject.SetActive(false); s.head = goal; hit.y = Waves.Height(hit.x, hit.z);
                    ship.Hit(s.local, s.side); effects.Explosion(hit, ship.transform.right * s.side, ship.Velocity); OrbitCamera.shake = 1;
                }
                else
                {
                    s.head += way.normalized * go; s.t.position = new Vector3(s.head.x, Waves.Height(s.head.x, s.head.y) - .1f, s.head.y);
                    s.t.rotation = Quaternion.LookRotation(new Vector3(way.x, 0, way.y));
                }
            }
            else s.wake = Mathf.Max(0, s.wake - dt / 7);
            wake[i] = new Vector4(s.start.x, s.start.y, s.head.x, s.head.y); power[i] = new Vector4(s.wake, 0, 0, 0);
        }
        Shader.SetGlobalVectorArray(Wake, wake); Shader.SetGlobalVectorArray(Power, power);
        bool can = ship.flood.y > -.8f * Vessel.Height; attackButton.interactable = can; if (!can) { Aiming = false; list.SetActive(false); weather.SetActive(false); } else OrbitCamera.Dive = false;
        if (attackButton.gameObject.activeSelf != (can && !Harbour.Busy)) attackButton.gameObject.SetActive(can && !Harbour.Busy); if (diveButton.gameObject.activeSelf != (!can && !Harbour.Busy)) diveButton.gameObject.SetActive(!can && !Harbour.Busy); diveButton.image.sprite = divePictures[OrbitCamera.Dive ? 1 : 0];
    }

    void LateUpdate()
    {
        hint.enabled = glow.enabled = Aiming; miss -= Time.unscaledDeltaTime; attackButton.image.sprite = Aiming ? weaponPictures[weapon] : attackPicture;
        hint.rectTransform.anchoredPosition = new Vector2(miss > 0 ? Mathf.Sin(miss * 50) * 12 * miss : 0, -20);        // shakes its head when you miss
        glow.color = new Color(1, 1, 1, .65f + .35f * Mathf.Sin(Time.unscaledTime * 5));
        bool on = false; Vector3 mark = Vector3.zero; foreach (var x in shots) if (x.live) { on = true; mark = x.local; } foreach (var x in bombs) if (x.live) { on = true; mark = x.local; }
        mark = ship.World(mark); if (!on) foreach (var a in others) if (a.Mark(out mark)) { on = true; break; }
        marker.enabled = on; if (!on) return;
        Vector3 p = Camera.main.WorldToScreenPoint(mark); marker.enabled = p.z > 0; marker.transform.position = new Vector3(p.x, p.y, 0);
        marker.transform.localScale = Vector3.one * (1 + .08f * Mathf.Sin(Time.time * 8));
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Finger = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

/// 1st person view: you are somebody on board. A button switches it on and off; the game always starts in the normal view.
/// iPad: left thumb walks, right thumb looks. PC: W A S D or the arrows walk, Shift runs, drag with the mouse to look.
/// Outside you walk on the squares of the DeckPlan, inside on the plan of the rooms (Interior). When the water reaches you, the normal view comes back.
[DefaultExecutionOrder(160)]     // after the ship and the people have moved
public class Walker : MonoBehaviour
{
    public Sinking ship; public Crowd crowd; public Game game; public OrbitCamera orbit; public Button button; public Sprite[] pictures;      // 1st person, normal view
    public Image veil, ring, knob; public Material steel, wood, brass, water;
    public static bool On { get; private set; }
    public bool ready;                   // off: no button, for a web version made before this is finished

    const float Eye = 1.62f, Slow = 1.5f, Fast = 4.6f, View = 62;
    static readonly int Lantern = Shader.PropertyToID("_Lantern"), Dark = Shader.PropertyToID("_RoomFar");

    /// A door between the open deck and the rooms.
    public class Gate { public Interior.Exit exit; public Vector3 stand, front, into; public float open; public Transform leaf, inner; public float turn; }      // stand: where you come out. into: from the deck to the door
    public readonly List<Gate> gates = new List<Gate>(); GameObject frames; readonly List<Object> made = new List<Object>();

    public bool Indoors { get { return spot.level != null; } }
    public Vector3 Feet { get { return Indoors ? spot.p : at; } }          // ship space
    public float yaw, tip;                                                 // where you look: from the bow to the right, and up or down
    public string why = "";                // what ended it, for tests
    public Vector2 push;                  // tests walk with this: x to the right, y forward, 1 is running
    Interior.Spot spot; Vector3 at; int cell; float eyeY, step, slide, lamp = 1, check; Vector2 slipping; bool dry;
    System.Action then; float shut; int settle; bool coming;               // the short dark moment between two views
    Camera cam; float near0, far0, fov0; Color back0; float shadow0; CameraClearFlags clear0; Renderer sea;
    DeckPlan Plan { get { return crowd.Plan; } }
    static UniversalRenderPipelineAsset Pipe { get { return UniversalRenderPipeline.asset; } }

    void Awake() { On = false; cam = orbit.GetComponent<Camera>(); button.onClick.AddListener(Press); veil.enabled = false; Thumb(false, Vector2.zero, Vector2.zero); Shader.SetGlobalFloat(Lantern, 0); Shader.SetGlobalFloat(Dark, 0); }
    void OnDestroy() { if (On) { On = false; if (Pipe) Pipe.shadowDistance = shadow0; } Shader.SetGlobalFloat(Lantern, 0); Shader.SetGlobalFloat(Dark, 0); foreach (var o in made) if (o) Destroy(o); if (pool) Destroy(pool); }

    // ---- switching on and off
    public void Press() { if (then != null || coming) return; Sounds.Play("Tap", .5f); if (On) { why = "button"; Blink(Leave); } else if (FindStart()) Blink(Enter); }
    void Blink(System.Action a) { then = a; }

    /// A dry place on the open deck, near the bridge.
    bool FindStart()
    {
        if (Plan == null) return false; float best = 1e9f; int got = -1; foreach (int c in Plan.cells)
        {
            if (!Plan.Free(c)) continue; Vector2 p = DeckPlan.Place(c); if (Mathf.Abs(p.x) < Vessel.Beam * .35f && Vessel.Beam > 6) continue; float d = Mathf.Abs(p.y - (Vessel.Bridge.z - 22 * Vessel.Size)) + Mathf.Abs(p.x - Vessel.Beam * .75f) - Plan.high[c] * 2; if (d >= best) continue;
            if (!Roomy(p, Plan.high[c])) continue; Vector3 w = ship.World(p.x, Plan.high[c], p.y); if (w.y < 1.6f) continue; best = d; got = c;
        }
        if (got < 0) return false; cell = got; return true;
    }
    /// Open deck all round, not the top of a boat or a roof.
    bool Roomy(Vector2 p, float h) { for (int i = 0; i < 8; i++) { float a = i * .7854f, r = Mathf.Min(1.3f, Vessel.Beam * .12f); int c = DeckPlan.At(p.x + Mathf.Cos(a) * r, p.y + Mathf.Sin(a) * r); if (!Plan.Free(c) || Mathf.Abs(Plan.high[c] - h) > .3f) return false; } return true; }
    /// Better still: a few steps from a door, looking at it, so you see at once how to get in.
    void ByDoor()
    {
        float best = 1e9f; int area = -1; foreach (var g in gates) { if (ship.World(g.stand).y < 2) continue; float s = Mathf.Abs(g.stand.z - Vessel.Bridge.z) - g.stand.y * 4 * Mathf.Max(1, Vessel.Size); if (s >= best) continue; int got = -1; float near = 1e9f; area = Plan.area[DeckPlan.At(g.stand.x, g.stand.z)];
            foreach (int c in Plan.cells) { if (Plan.area[c] != area || !Plan.Free(c)) continue; Vector2 p = DeckPlan.Place(c), d = new Vector2(g.front.x - p.x, g.front.z - p.y); float far = d.magnitude, face = Vector2.Dot(d / Mathf.Max(.1f, far), new Vector2(g.into.x, g.into.z)), e = Mathf.Abs(far - 5.5f) - face * 2; if (far < 2.5f || far > 9 || face < .35f || e >= near || !Roomy(p, Plan.high[c])) continue; near = e; got = c; }
            if (got < 0) continue; best = s; cell = got; Vector2 o = DeckPlan.Place(got); yaw = Mathf.Atan2(g.front.x - o.x, g.front.z - o.y) * Mathf.Rad2Deg; }
    }
    void Enter()
    {
        if (On) return; On = true; OrbitCamera.Surface(); orbit.enabled = false; EnhancedTouchSupport.Enable(); near0 = cam.nearClipPlane; far0 = cam.farClipPlane; fov0 = cam.fieldOfView; clear0 = cam.clearFlags; back0 = cam.backgroundColor; shadow0 = Pipe.shadowDistance; if (!sea) { var s = GameObject.Find("Sea"); if (s) sea = s.GetComponentInChildren<Renderer>(); }
        cam.fieldOfView = View; if (!frames) Doors(); yaw = 0; ByDoor(); foreach (var g in things) if (g) g.SetActive(true); climb = 0; spot = new Interior.Spot(); Vector2 f = DeckPlan.Place(cell); at = new Vector3(f.x, Plan.high[cell], f.y); tip = 0; slide = 0; slipping = Vector2.zero; eyeY = at.y; moveId = lookId = -1; push = Vector2.zero; button.image.sprite = pictures[1]; Lens();
    }
    void Leave()
    {
        if (!On) return; On = false; spot = new Interior.Spot(); ship.inner.eye = null; foreach (var g in things) if (g) g.SetActive(false); if (pool) pool.SetActive(false); if (sea) sea.enabled = true; Shader.SetGlobalFloat(Lantern, 0); Shader.SetGlobalFloat(Dark, 0);
        cam.nearClipPlane = near0; cam.farClipPlane = far0; cam.fieldOfView = fov0; cam.clearFlags = clear0; cam.backgroundColor = back0; Pipe.shadowDistance = shadow0; EnhancedTouchSupport.Disable(); orbit.enabled = true; button.image.sprite = pictures[0]; Thumb(false, Vector2.zero, Vector2.zero);
    }
    /// At once, without the dark moment. Restart and the ship screen use it.
    public void Stop() { why = "stopped"; then = null; coming = false; shut = 0; veil.enabled = false; Leave(); }

    /// Inside there is nothing to see far away, so the camera skips the sea, the port and most of the ship. Not at the break: there you look out.
    bool AtBreak { get { return ship.Cracking && Mathf.Abs(spot.p.z - Vessel.Cut) < 46; } }
    void Lens()
    {
        bool closed = Indoors && !AtBreak; cam.nearClipPlane = Indoors ? .07f : .16f; cam.farClipPlane = closed ? 60 : far0; cam.clearFlags = closed ? CameraClearFlags.SolidColor : clear0; cam.backgroundColor = closed ? new Color(.004f, .004f, .005f) : back0; Pipe.shadowDistance = closed ? 12 : 170; if (sea) sea.enabled = !closed; Shader.SetGlobalFloat(Dark, closed ? 40 : 0);
    }

    // ---- fingers, mouse and keys
    int moveId = -1, lookId = -1; Vector2 moveFrom, stick; bool dragging, thumbs;
    void Thumb(bool show, Vector2 from, Vector2 pull)
    {
        ring.enabled = knob.enabled = show; if (!show) return; float s = ring.canvas.scaleFactor; var r = ring.rectTransform; if (moveId < 0) { r.anchoredPosition = new Vector2(150, 140); from = r.position; } else r.position = from; knob.rectTransform.position = from + pull * 62 * s;
        ring.color = new Color(1, 1, 1, moveId < 0 ? .45f : .8f); knob.color = new Color(1, 1, 1, moveId < 0 ? .55f : .95f);
    }
    Vector2 Hands()
    {
        Vector2 go = push; float unit = Mathf.Min(Screen.width, Screen.height), reach = unit * .085f; stick = Vector2.zero; bool m = false, l = false;
        foreach (var f in Finger.activeTouches)
        {
            thumbs = true; if (f.phase == Phase.Began && !OrbitCamera.OnButton(f.touchId)) { if (f.screenPosition.x < Screen.width * .42f && moveId < 0) { moveId = f.touchId; moveFrom = f.screenPosition; } else if (lookId < 0 && f.touchId != moveId) lookId = f.touchId; }
            bool gone = f.phase == Phase.Ended || f.phase == Phase.Canceled; if (gone) continue;
            if (f.touchId == moveId) { m = true; stick = (f.screenPosition - moveFrom) / reach; if (stick.magnitude > 1.35f) moveFrom = f.screenPosition - stick.normalized * 1.35f * reach; stick = Vector2.ClampMagnitude(stick, 1); }
            if (f.touchId == lookId) { l = true; if (f.phase != Phase.Began) Look(f.delta, 150 / unit); }
        }
        if (!m) moveId = -1; if (!l) lookId = -1; go += stick.magnitude < .12f ? Vector2.zero : stick;
        var mouse = Mouse.current; if (mouse != null && Finger.activeTouches.Count == 0) { if (mouse.leftButton.wasPressedThisFrame) dragging = !OrbitCamera.OnButton(-1); if (!mouse.leftButton.isPressed) dragging = false; if (dragging) Look(mouse.delta.ReadValue(), 150 / unit); }
        var k = Keyboard.current; if (k != null)
        {
            Vector2 d = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
            if (d != Vector2.zero) go += d.normalized * (k.shiftKey.isPressed ? 1 : .55f); if (k.escapeKey.wasPressedThisFrame) Press();
        }
        Thumb(thumbs || Touchscreen.current != null, moveFrom, stick); return Vector2.ClampMagnitude(go, 1);
    }
    void Look(Vector2 d, float s) { yaw += d.x * s; tip = Mathf.Clamp(tip - d.y * s * .8f, -72, 72); }

    // ---- every frame
    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); bool can = ready && game.attackButton.interactable && !Harbour.Busy; if ((check -= dt) < 0) { check = 1; dry = On || can && FindStart(); }
        bool show = On || can && dry; if (Harbour.Busy) { if (On || then != null) Stop(); show = false; } if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
        if (On && then == null && !coming) Walk(Hands(), dt); else if (On) Thumb(thumbs, moveFrom, Vector2.zero);
        if (On) { ship.inner.eye = Indoors ? new Vector3(spot.p.x, Mathf.Min(spot.p.y + Eye, spot.level.y + 3.8f), spot.p.z) : (Vector3?)null; Lights(dt); }
    }
    void Veil(float dt)
    {
        if (then != null) { shut = Mathf.MoveTowards(shut, 1, dt / .16f); if (shut >= 1) { var a = then; then = null; a(); coming = true; settle = 0; } }
        else if (coming) { bool ready = ++settle > 3 && (!On || !Indoors || ship.inner.Ready || settle > 90); if (ready) { shut = Mathf.MoveTowards(shut, 0, dt / .28f); if (shut <= .6f) coming = false; } }
        else if (shut > 0) shut = Mathf.MoveTowards(shut, 0, dt / .28f);
        veil.enabled = shut > 0; veil.color = new Color(0, .01f, .02f, shut);
    }
    void Walk(Vector2 go, float dt)
    {
        Vector3 f = Feet; var body = ship.Body(f.z); Vector3 g = body.InverseTransformDirection(Vector3.down); Vector2 fall = new Vector2(g.x, g.z); float steep = fall.magnitude, a = yaw * Mathf.Deg2Rad; Vector2 way = new Vector2(go.x * Mathf.Cos(a) + go.y * Mathf.Sin(a), -go.x * Mathf.Sin(a) + go.y * Mathf.Cos(a)); float pace = go.magnitude < .01f ? 0 : Mathf.Lerp(Slow, Fast, Mathf.InverseLerp(.3f, 1, go.magnitude));
        if (pace > 0) { way = way.normalized; pace *= Mathf.Clamp(1 + Vector2.Dot(way, fall) * 1.3f, .35f, 1.25f); }                                       // uphill is slow
        slipping = Vector2.Lerp(slipping, steep > .36f ? fall / steep * Mathf.Min(6, (steep - .36f) * 13) : Vector2.zero, 1 - Mathf.Exp(-dt * 3));                // a very steep deck: you slide down
        Vector2 by = (way * pace + slipping) * dt; int n = Mathf.Max(1, Mathf.CeilToInt(by.magnitude / .08f)); Vector3 was = Feet; if (climb > 0) by = Vector2.zero; for (int i = 0; i < n; i++) Move(by / n); Climbing(way, new Vector2(Feet.x - was.x, Feet.z - was.z).magnitude, pace, dt);
        if (Indoors) Pinch(); step += new Vector2(Feet.x - was.x, Feet.z - was.z).magnitude; crowd.Aside(Indoors ? (Vector3?)null : at, dt); if (climb <= 0) eyeY = Mathf.Lerp(eyeY, Feet.y, 1 - Mathf.Exp(-dt * 11)); if (Mathf.Abs(eyeY - Feet.y) > 1.2f) eyeY = Feet.y;
        foreach (var q in gates)
        {
            float far = Near(q); q.open = Mathf.MoveTowards(q.open, far < 2.1f ? 1 : 0, dt * 2.6f); if (q.open > 0 || far < 4) Swing(q); if (then != null || far > 1.15f || q.open < .55f || pace <= 0) continue;
            if (Indoors) { Vector2 to = Out(q); if (Vector2.Dot(to, way) > .35f) { var o = q; Blink(() => GoOut(o)); } } else if (Vector2.Dot(new Vector2(q.into.x, q.into.z), way) > .35f) { var o = q; Blink(() => GoIn(o)); }
        }
        if (then == null && Wet()) { why = "water " + (Indoors ? Level(Feet.z) : 0) + " feet " + ship.World(Feet) + " ship " + Feet; Sounds.Play("Splash", .8f); Blink(Leave); }
    }
    void Move(Vector2 by)
    {
        if (Indoors) { var s = spot; Interior.Step(ref s, by); if (ship.Cracking && Edge(s.p.z) && !(Mathf.Abs(s.p.z - Vessel.Cut) > Mathf.Abs(spot.p.z - Vessel.Cut) && (s.p.z - Vessel.Cut) * (spot.p.z - Vessel.Cut) > 0)) return; spot = s; return; }
        One(by.x, 0); One(0, by.y);
    }
    static bool Edge(float z) { return Mathf.Abs(z - Vessel.Cut) < 3.4f; }
    /// She breaks where you stand: you jump back from the edge.
    void Pinch() { if (ship.Cracking && Edge(spot.p.z)) { float d = spot.p.z < Vessel.Cut ? -1 : 1; for (int i = 0; i < 60 && Edge(spot.p.z); i++) if (!Interior.Step(ref spot, new Vector2(0, d * .1f)) && !Interior.Step(ref spot, new Vector2(-Mathf.Sign(spot.p.x) * .1f, 0))) break; } }
    void One(float x, float z)
    {
        int c = DeckPlan.At(at.x + x, at.z + z); if (c == cell) { at.x += x; at.z += z; return; }
        if (!Plan.Free(cell)) { int o = Nearest(at, 14); if (o >= 0) { cell = o; Vector2 p = DeckPlan.Place(o); at = new Vector3(p.x, Plan.high[o], p.y); } return; }          // the deck was blown away under you
        if (!Plan.Free(c) || Mathf.Abs(Plan.high[c] - Plan.high[cell]) > .5f) return; at.x += x; at.z += z; at.y = Plan.high[c]; cell = c;
    }
    /// A ladder up or down, or a leg over a rail: the open deck on the other side of what stops you, or -1.
    public int Hop(Vector2 p, float h, Vector2 way)
    {
        float tallest = Interior.Kind == ShipPlan.Kind.Cargo || Interior.Kind == ShipPlan.Kind.Tanker ? 16 : 3.4f, top = -99; for (float t = .5f; t < 2.9f; t += .25f) { Vector2 q = p + way * t; int c = DeckPlan.At(q.x, q.y); float up = ShipMap.Top(q.x, q.y); if (Plan.Free(c) && Mathf.Abs(Plan.high[c] - h) < tallest && top < Mathf.Max(h, Plan.high[c]) + 1.7f && (top > h + .2f || Mathf.Abs(Plan.high[c] - h) > .5f)) return c; top = Mathf.Max(top, up); } return -1;
    }
    float against, climb, climbLong; Vector3 climbFrom, climbTo; int climbCell;
    /// Push against an edge or a rail for a moment and you climb.
    bool Climbing(Vector2 way, float moved, float pace, float dt)
    {
        if (climb > 0)
        {
            climb -= dt; float k = 1 - Mathf.Clamp01(climb / climbLong), up = climbTo.y - climbFrom.y; float over = Mathf.SmoothStep(0, 1, up >= 0 ? (k - .55f) / .45f : k / .45f), rise = Mathf.SmoothStep(0, 1, up >= 0 ? k / .7f : (k - .3f) / .7f); at = Vector3.Lerp(climbFrom, climbTo, over); at.y = Mathf.Lerp(climbFrom.y, climbTo.y, rise) + Mathf.Sin(k * Mathf.PI) * .25f; eyeY = at.y; if (climb <= 0) { at = climbTo; cell = climbCell; } return true;
        }
        if (Indoors || pace <= 0 || moved > pace * dt * .35f) { against = 0; return false; } if ((against += dt) < .3f) return false; against = 0; int c = Hop(new Vector2(at.x, at.z), at.y, way); if (c < 0) return false;
        Vector2 p = DeckPlan.Place(c); climbFrom = at; climbTo = new Vector3(p.x, Plan.high[c], p.y); climbCell = c; climbLong = climb = Mathf.Min(2.6f, .5f + Mathf.Abs(climbTo.y - at.y) * .4f); return true;
    }
    int Nearest(Vector3 p, float most)
    {
        int best = -1; float d = most * most; foreach (int c in Plan.cells) { if (!Plan.Free(c)) continue; Vector2 q = DeckPlan.Place(c); float e = (new Vector3(q.x, Plan.high[c] * 2, q.y) - new Vector3(p.x, p.y * 2, p.z)).sqrMagnitude; if (e < d) { d = e; best = c; } } return best;
    }
    float Near(Gate q) { if (!Indoors) return Vector3.Distance(at, new Vector3(q.front.x, at.y, q.front.z)) + Mathf.Abs(at.y - q.front.y) * .5f; if (q.exit.from != spot.level && (spot.flight == null || spot.flight.low != q.exit.from)) return 99; return Vector3.Distance(spot.p, q.exit.inside); }
    Vector2 Out(Gate q) { return q.exit.inside.y > q.exit.from.y + .1f ? new Vector2(0, 1) : new Vector2(0, Mathf.Sign(q.exit.outside.z - q.exit.inside.z)); }
    void GoIn(Gate q)
    {
        var e = q.exit; var s = new Interior.Spot { level = e.from, p = e.inside }; Vector2 o = Out(q); if (e.inside.y > e.from.y + .1f) { s.flight = e.from.up.Find(f => f.outside && Mathf.Abs(f.z1 - e.inside.z) < .1f); s.p.z = s.flight.z1 - .3f; s.p.y = s.flight.Y(s.p.z); }
        spot = s; yaw = o.y > 0 ? 180 : 0; tip = s.flight != null ? 14 : 0; eyeY = s.p.y; q.open = 1; slipping = Vector2.zero; Lens();
    }
    void GoOut(Gate q) { climb = 0; spot = new Interior.Spot(); at = q.stand; cell = DeckPlan.At(at.x, at.z); yaw = Mathf.Atan2(-q.into.x, -q.into.z) * Mathf.Rad2Deg; tip = 0; eyeY = at.y; q.open = 1; slipping = Vector2.zero; Lens(); }

    /// Tests: stand in front of a door, or anywhere inside.
    public void Put(Gate q) { GoOut(q); yaw += 180; }
    public void PutOutside(float x, float z, float turn) { climb = 0; spot = new Interior.Spot(); int c = DeckPlan.At(x, z); if (!Plan.Free(c)) c = Nearest(new Vector3(x, ShipMap.Deck(x, z), z), 30); if (c < 0) return; Vector2 p = DeckPlan.Place(c); at = new Vector3(p.x, Plan.high[c], p.y); cell = c; yaw = turn; tip = 0; eyeY = at.y; Lens(); }
    public void PutInside(Interior.Level l, float x, float z, float turn) { spot = new Interior.Spot { level = l, p = new Vector3(x, l.y, z) }; yaw = turn; tip = 0; eyeY = l.y; Lens(); }

    void LateUpdate()
    {
        if (On)
        {
            if (Indoors) Lens(); Vector3 f = Feet; f.y = eyeY; var body = ship.Body(f.z); float bob = Mathf.Sin(step * 4.1f) * .022f; Vector3 p = body.TransformPoint(f) + body.up * (Eye + bob);
            Quaternion q = Quaternion.Euler(0, ship.Heading + yaw, 0), lean = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, body.up), .25f);          // you stand upright, so you see the ship tilt
            if (!Indoors) { float w = Waves.Height(p.x, p.z) + .3f; if (p.y < w) p.y = w; } cam.transform.SetPositionAndRotation(p, lean * q * Quaternion.Euler(tip, 0, 0));
            if (OrbitCamera.shake > 0) { OrbitCamera.shake = Mathf.Max(0, OrbitCamera.shake - Time.unscaledDeltaTime * 1.1f); float s = OrbitCamera.shake * OrbitCamera.shake * 3.2f, t = Time.time * 23; cam.transform.Rotate((Mathf.PerlinNoise(t, 0) - .5f) * s, (Mathf.PerlinNoise(0, t) - .5f) * s, (Mathf.PerlinNoise(t, t) - .5f) * s); }
            Pool();
        }
        Veil(Mathf.Min(Time.unscaledDeltaTime, .05f));
    }

    // ---- light and water inside
    /// The lamps flicker and go out when she is badly flooded. Then you carry a lantern.
    void Lights(float dt)
    {
        float full = ship.flood.Average; if (!ship.Broken) { float k = full < .30f ? 1 : full > .44f ? 0 : Mathf.PerlinNoise(Time.time * 7, 1) > (full - .30f) / .14f ? 1 : .08f; lamp = k; ship.inner.Lamps(k); }
        Shader.SetGlobalFloat(Lantern, Indoors ? Mathf.Clamp01(1 - ship.inner.Lit) : 0);
    }
    /// Height in the world of the water inside her at this place. Very low when that part is dry.
    public float Level(float z)
    {
        if (!ship.flood.Hit) return -99; float edge = ship.World(0, Vessel.Side, z).y; if (edge < -1.5f) return 0; var b = ship.flood.Part(z); int n = b.fill.Length; float room = (b.b - b.a) / n, k = Mathf.Clamp((z - b.a) / room - .5f, 0, n - 1); int i = Mathf.Min((int)k, n - 2); return Mathf.Lerp(Mathf.Lerp(In(b, i, room), In(b, i + 1, room), k - i), 0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.5f, -1.5f, edge)));      // the lower her side lies, the closer the water inside comes to the sea outside
    }
    float In(Flood.Piece b, int i, float room) { float m = b.a + (i + .5f) * room; return Mathf.Min(0, ship.World(0, b.fill[i] * Flood.Height - Flood.Keel - (b.fill[i] < .002f ? 4 : 0), Mathf.Clamp(m, b.a + .1f, b.b - .1f)).y); }
    bool Wet() { Vector3 w = ship.World(Feet) + Vector3.up * .55f; return w.y < (Indoors ? Level(Feet.z) : Waves.Height(w.x, w.z)); }

    GameObject pool; Mesh sheet; const int Along = 34; readonly Vector3[] v = new Vector3[(Along + 1) * 3];
    void Pool()
    {
        bool need = Indoors && ship.flood.Hit; if (!need) { if (pool && pool.activeSelf) pool.SetActive(false); return; }
        if (!pool) { pool = new GameObject("Water inside"); sheet = new Mesh(); sheet.MarkDynamic(); made.Add(sheet); var t = new List<int>(); for (int i = 0; i < Along; i++) for (int k = 0; k < 2; k++) { int o = i * 3 + k; t.AddRange(new[] { o, o + 3, o + 1, o + 1, o + 3, o + 4 }); } sheet.vertices = v; sheet.SetTriangles(t, 0); pool.AddComponent<MeshFilter>().sharedMesh = sheet; var r = pool.AddComponent<MeshRenderer>(); r.sharedMaterial = water; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        if (!pool.activeSelf) pool.SetActive(true); float side = spot.p.z < Vessel.Cut ? -1 : 1;
        for (int i = 0; i <= Along; i++)
        {
            float z = spot.p.z + (i - Along / 2) * 2.6f; z = Mathf.Clamp(z, -Vessel.Half, Vessel.Half); if (ship.Broken) z = side < 0 ? Mathf.Min(z, Vessel.Cut - .05f) : Mathf.Max(z, Vessel.Cut + .05f); float y = Level(z);
            var body = ship.Body(z); for (int k = 0; k < 3; k++) { float up = Mathf.Max(.3f, body.up.y), h = (y - body.TransformPoint(0, 0, z).y) / up, w = Mathf.Max(.5f, ShipMap.Half(h, z) - .3f) * (k - 1); h = (y - body.TransformPoint(w, 0, z).y) / up; v[i * 3 + k] = body.TransformPoint(w, h, z); }
        }
        sheet.vertices = v; sheet.bounds = new Bounds(ship.World(spot.p), Vector3.one * 200);
    }

    // ---- the doors
    /// Finds a wall on the open deck for every way out of the rooms, and puts a small porch with a door there.
    void Doors()
    {
        Interior.Plan(); frames = new GameObject("Doors"); var porch = Porch(); var leaf = Leaf(); made.Add(frames); made.Add(porch); made.Add(leaf);
        foreach (var e in Interior.exits)
        {
            var q = new Gate { exit = e }; if (!Wall(e, q)) continue; bool taken = false; foreach (var o in gates) if ((o.front - q.front).magnitude < 1.6f) taken = true; if (taken && !Wall(e, q, true)) continue; gates.Add(q);
            var g = new GameObject("Porch"); g.transform.SetParent(ship.Body(q.front.z), false); g.transform.localPosition = q.front; g.transform.localRotation = Quaternion.LookRotation(q.into); g.AddComponent<MeshFilter>().sharedMesh = porch; g.AddComponent<MeshRenderer>().sharedMaterials = new[] { steel, wood, brass }; Keep(g);
            q.leaf = Hang(leaf, g.transform, new Vector3(-.45f, 0, .06f), Quaternion.identity);
            Vector2 way = Out(q); bool top = e.inside.y > e.from.y + .1f; var i = new GameObject("Inner door"); i.transform.SetParent(ship.Body(e.inside.z), false); i.transform.localPosition = new Vector3(e.inside.x, e.inside.y, top ? e.inside.z + .02f : e.inside.z + way.y * .44f); i.transform.localRotation = Quaternion.LookRotation(new Vector3(0, 0, way.y)); Keep(i);
            q.inner = Hang(leaf, i.transform, new Vector3(-.45f, 0, 0), Quaternion.identity); Swing(q);
        }
    }
    readonly List<GameObject> things = new List<GameObject>();
    void Keep(GameObject g) { things.Add(g); made.Add(g); }
    Transform Hang(Mesh m, Transform on, Vector3 p, Quaternion r) { var g = new GameObject("Door"); g.transform.SetParent(on, false); g.transform.localPosition = p; g.transform.localRotation = r; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = new[] { steel, wood, brass }; return g.transform; }
    void Swing(Gate q) { var r = Quaternion.Euler(0, -Mathf.SmoothStep(0, 1, q.open) * 88, 0); q.leaf.localRotation = r; q.inner.localRotation = r; }

    /// The nearest deck square with a wall in front of it.
    bool Wall(Interior.Exit e, Gate q, bool other = false)
    {
        float best = 1e9f; Vector3 o = e.outside; foreach (int c in Plan.cells)
        {
            Vector2 p = DeckPlan.Place(c); float h = Plan.high[c], d = Mathf.Abs(p.x - o.x) + Mathf.Abs(p.y - o.z) + Mathf.Abs(h - o.y) * 5; if (d > 24 || d >= best) continue;
            for (int k = 0; k < 4; k++)
            {
                Vector2 f = k == 0 ? Vector2.right : k == 1 ? Vector2.left : k == 2 ? Vector2.up : Vector2.down, s = new Vector2(f.y, f.x); if (!Plan.Free(DeckPlan.At(p.x + s.x * .5f, p.y + s.y * .5f)) || !Plan.Free(DeckPlan.At(p.x - s.x * .5f, p.y - s.y * .5f)) || !Plan.Free(DeckPlan.At(p.x - f.x * .5f, p.y - f.y * .5f))) continue;
                float w = 0; for (float t = .5f; t < 2.3f && w == 0; t += .1f) if (High(p + f * t, h) && High(p + f * t + s * .4f, h) && High(p + f * t - s * .4f, h)) w = t; if (w < 1.05f) continue;
                Vector3 front = new Vector3(p.x + f.x * (w - .55f), h, p.y + f.y * (w - .55f)); if (other) { bool hit = false; foreach (var g in gates) if ((g.front - front).magnitude < 1.6f) hit = true; if (hit) continue; }
                best = d; q.stand = new Vector3(p.x, h, p.y); q.front = front; q.into = new Vector3(f.x, 0, f.y); break;
            }
        }
        return best < 1e8f;
    }
    static bool High(Vector2 p, float deck) { return ShipMap.Top(p.x, p.y) > deck + 1.9f; }

    class Shape
    {
        public readonly List<Vector3> v = new List<Vector3>(); readonly List<int>[] t = { new List<int>(), new List<int>(), new List<int>() };
        public void Box(int look, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y1, z1); for (int k = 0; k < 6; k++) { int ax = k / 2, u = (ax + 1) % 3, w = (ax + 2) % 3; int o = v.Count; for (int i = 0; i < 4; i++) { Vector3 p = a; p[ax] = k % 2 == 0 ? a[ax] : b[ax]; p[u] = i == 1 || i == 2 ? b[u] : a[u]; p[w] = i > 1 ? b[w] : a[w]; v.Add(p); } t[look].AddRange(k % 2 == 0 ? new[] { o, o + 2, o + 1, o, o + 3, o + 2 } : new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
        }
        public Mesh Done(string n) { var m = new Mesh { name = n }; m.SetVertices(v); m.subMeshCount = 3; for (int i = 0; i < 3; i++) m.SetTriangles(t[i], i); m.SetUVs(0, new Vector2[v.Count]); m.RecalculateNormals(); m.RecalculateBounds(); m.UploadMeshData(true); return m; }
    }
    /// Front at z 0, the wall behind it at about .55. Dark inside.
    static Mesh Porch()
    {
        var s = new Shape(); s.Box(0, -.60f, -.46f, 0, 2.14f, 0, 1.1f); s.Box(0, .46f, .60f, 0, 2.14f, 0, 1.1f); s.Box(0, -.66f, .66f, 2.04f, 2.18f, -.10f, 1.1f); s.Box(0, -.46f, .46f, 0, .06f, 0, 1.1f); s.Box(1, -.46f, .46f, .06f, 2.04f, .50f, .54f);
        s.Box(2, -.09f, .09f, 2.24f, 2.42f, -.08f, .08f); s.Box(0, -.12f, .12f, 2.18f, 2.24f, -.10f, .10f); s.Box(0, -.12f, .12f, 2.42f, 2.46f, -.10f, .10f); return s.Done("Porch");
    }
    /// Hangs at x 0. Teak with a brass handle and a kick plate.
    static Mesh Leaf()
    {
        var s = new Shape(); s.Box(1, 0, .9f, .03f, 2.02f, 0, .05f); for (int f = -1; f <= 1; f += 2) { float z0 = f < 0 ? -.02f : .05f, z1 = z0 + .02f; s.Box(1, .10f, .80f, .32f, .92f, z0, z1); s.Box(1, .10f, .80f, 1.08f, 1.88f, z0, z1); s.Box(2, .04f, .86f, .06f, .24f, z0 + .005f, z1 - .005f); s.Box(2, .80f, .84f, .92f, 1.12f, z0 - (f < 0 ? .04f : 0), z1 + (f > 0 ? .04f : 0)); }
        return s.Done("Door");
    }
}

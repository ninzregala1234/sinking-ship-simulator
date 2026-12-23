using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phase = UnityEngine.InputSystem.TouchPhase;

/// Plays the game by itself with pretend finger taps, and saves pictures to pictures\check. Test only.
public static class GameTest
{
    static Touchscreen ts; static System.Text.StringBuilder log; static int id = 10; static float at; static double began; static IEnumerator<float> play; static string tag;
    static InputSettings.BackgroundBehavior ob; static InputSettings.EditorInputBehaviorInPlayMode oe; static Game g; static Sinking s; static OrbitCamera cam;

    /// weapon 0 torpedo, 1 bomb. all: also try the wrong taps, and play until she is gone.
    public static void Run(int weapon, float x, float z, bool all, string name) { Begin(name); play = Play(weapon, x, z, all); }
    /// Send one of the big attacks (2 mine, 3 iceberg, 4 storm, 5 ram, 6 boiler) without taps, and take a picture at each time (seconds) from a place in ship space. shots: time, x, y, z. look: where to look.
    public static void Film(string name, int weapon, Vector3 at, bool onShip, float side, Vector4[] shots, Vector3[] look) { Begin(name); play = Filming(weapon, at, onShip, side, shots, look); }
    static IEnumerator<float> Filming(int weapon, Vector3 at, bool onShip, float side, Vector4[] shots, Vector3[] look)
    {
        bool ok = g.others[weapon - 2].Launch(at, onShip, side); Say("launched " + ok); float t0 = Time.time; cam.enabled = false; var c = Camera.main.transform;
        for (int i = 0; i < shots.Length; i++)
        {
            while (Time.time - t0 < shots[i].x) { yield return 0; }
            c.position = s.Flat(shots[i].y, shots[i].w) + Vector3.up * shots[i].z; c.LookAt(s.Flat(look[i].x, look[i].z) + Vector3.up * look[i].y); yield return .02f; Pic((i + 1) + ""); Say("picture " + (i + 1)); yield return .15f;
        }
        cam.enabled = true;
    }
    /// Steer with a pretend finger: turn the wheel, pull the lever, look round with a second finger.
    public static void Steer(string name) { Begin(name); play = Steering(); }
    static Vector2 Ring(RectTransform r, float angle, float far) { float a = angle * Mathf.Deg2Rad; return (Vector2)r.position + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r.rect.width * r.lossyScale.x * far; }
    static void SayHelm(string m) { Say(m + " wheel " + g.helm.Angle.ToString("F0") + " order " + g.helm.Order + " heading " + s.Heading.ToString("F1") + " turning " + s.TurnRate.ToString("F2") + " camera " + (cam.yaw - s.Heading).ToString("F0") + " x " + s.transform.position.x.ToString("F0") + " z " + s.transform.position.z.ToString("F0")); }
    static IEnumerator<float> Steering()
    {
        var h = g.helm; SayHelm("start"); Pic("0"); Touch(Ring(h.wheel, 0, .35f), Phase.Began); yield return .05f; for (int a = 0; a <= 120; a += 10) { Touch(Ring(h.wheel, a, .35f), Phase.Moved); yield return .03f; } SayHelm("wheel turned right 120, held"); yield return .3f; Pic("1"); int wheelId = id;
        id = 90; Touch(new Vector2(Screen.width * .5f, Screen.height * .6f), Phase.Began); yield return .05f; float d0 = cam.distance; for (int i = 1; i < 8; i++) { Touch(new Vector2(Screen.width * .5f + i * 8, Screen.height * .6f), Phase.Moved); yield return .03f; } Touch(new Vector2(Screen.width * .5f + 56, Screen.height * .6f), Phase.Ended); yield return .1f; SayHelm("looked round with a second finger, zoom changed " + (cam.distance - d0).ToString("F1")); cam.yaw -= 25;
        yield return 20; SayHelm("after 20 s of turning"); Pic("2"); cam.tilt = 40; cam.distance = 700; yield return 1.5f; Pic("3"); yield return 10; Pic("4"); SayHelm("after 32 s"); id = wheelId; Touch(Ring(h.wheel, 120, .35f), Phase.Ended); yield return 4; SayHelm("let go: wheel must be back at 0");
        for (int o = 3; o >= 0; o--) { int q = o; foreach (var w in Tap(() => Ring(h.lever, (q - 2) * 48, .3f))) yield return w; SayHelm("tapped the dial at " + q); if (q == 1) { yield return 12; SayHelm("12 s after stop"); } } Pic("5"); yield return 14; SayHelm("14 s after back"); Pic("6");
        foreach (var w in Tap(() => Centre(g.restartButton))) yield return w; yield return .5f; SayHelm("Restart: straight, full"); Pic("7"); cam.tilt = 9; cam.distance = 300; yield return .5f;
    }
    /// Look at finished damage from a few places. Spots: weapon, x, z.
    public static void Look(string name, Vector3[] hits, Vector4[] views) { Begin(name); play = Views(hits, views); }

    static void Begin(string name)
    {
        Application.runInBackground = true; g = Object.FindFirstObjectByType<Game>(); s = g.ship; cam = Object.FindFirstObjectByType<OrbitCamera>(); tag = name; log = new System.Text.StringBuilder(); began = EditorApplication.timeSinceStartup;
        var i = InputSystem.settings; ob = i.backgroundBehavior; oe = i.editorInputBehaviorInPlayMode; i.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; i.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        ts = InputSystem.AddDevice<Touchscreen>("TestTouch"); at = Time.unscaledTime + .5f; SessionState.SetString("gt", "running"); EditorApplication.update += Tick;
    }
    static void Touch(Vector2 p, Phase ph) { InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, position = p, phase = ph }); if (ph == Phase.Ended) id++; }
    static Vector2 Centre(Component c) { var k = new Vector3[4]; ((RectTransform)c.transform).GetWorldCorners(k); return (k[0] + k[2]) / 2; }
    static void Say(string m) { log.AppendLine(Time.time.ToString("F1") + "s " + m + " | aim " + g.Aiming + " list " + g.list.activeSelf + " y" + s.flood.y.ToString("F1") + " pitch " + s.flood.pitch.ToString("F1") + " lean " + s.flood.list.ToString("F1") + " funnels down " + s.FunnelsDown + " speed " + s.Velocity.magnitude.ToString("F1") + " clock x" + Time.timeScale); }
    static void Pic(string n) { ScreenCapture.CaptureScreenshot(Application.dataPath + "/../../pictures/check/" + tag + "-" + n + ".png", 2); }

    static void Tick()
    {
        if (!Application.isPlaying || EditorApplication.timeSinceStartup - began > 200) { Say("STOPPED EARLY"); End(); return; }
        if (Time.unscaledTime < at) return;
        try { if (play.MoveNext()) at = Time.unscaledTime + play.Current; else End(); } catch (System.Exception e) { log.AppendLine(e.ToString()); End(); }
    }

    static IEnumerable<float> Tap(System.Func<Vector2> p) {
        Vector2 q = p(); Touch(q, Phase.Began); int f0 = Time.frameCount; yield return .08f; var es = UnityEngine.EventSystems.EventSystem.current; var hits = new List<UnityEngine.EventSystems.RaycastResult>(); es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = q }, hits); bool over = es.IsPointerOverGameObject(id);
        if (over != hits.Count > 0) { log.AppendLine("!!! TAP NOT SEEN RIGHT at " + q + ": screen says " + (hits.Count > 0 ? hits[0].gameObject.name : "sea") + ", finger over a button " + over + ", id " + id + ", frames " + (Time.frameCount - f0) + ", touches " + UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count + ", focus " + Application.isFocused); foreach (var t in ts.touches) if (t.touchId.ReadValue() != 0) log.AppendLine("    slot " + t.touchId.ReadValue() + " " + t.phase.ReadValue() + " " + t.position.ReadValue()); }
        Touch(p(), Phase.Ended); yield return .35f;
    }

    static IEnumerator<float> Play(int weapon, float x, float z, bool all)
    {
        System.Func<Vector2> spot = () => (weapon == 2 || weapon == 3) && Mathf.Abs(x) > 20 ? Camera.main.WorldToScreenPoint(s.Flat(x, z)) : Camera.main.WorldToScreenPoint(s.transform.TransformPoint(weapon == 1 ? new Vector3(x, ShipMap.Deck(x, z), z) : new Vector3(Mathf.Sign(s.transform.InverseTransformPoint(Camera.main.transform.position).x) * ShipMap.Half(4, z), 4, z)));
        System.Func<Vector2> attack = () => Centre(g.attackButton), pick = () => Centre(g.picks[weapon]), sky = () => new Vector2(Screen.width * .5f, Screen.height * .95f); bool aims = weapon != 4 && weapon != 6;
        if (all)
        {
            foreach (var w in Tap(spot)) yield return w; Say("tapped ship first: must not aim or fire");
            foreach (var w in Tap(attack)) yield return w; Say("tapped Attack: list open"); Pic("list"); yield return .3f;
            foreach (var w in Tap(attack)) yield return w; Say("tapped Attack again: list closed");
            foreach (var w in Tap(attack)) yield return w; foreach (var w in Tap(sky)) yield return w; Say("tapped the sky: list closed");
        }
        foreach (var w in Tap(attack)) yield return w; foreach (var w in Tap(pick)) yield return w; Say(aims ? "picked: must aim, list closed" : "picked: starts at once, list closed"); Pic("aim"); yield return .3f;
        if (all && aims)
        {
            foreach (var w in Tap(attack)) yield return w; Say("tapped big button: must be cancelled"); foreach (var w in Tap(attack)) yield return w; foreach (var w in Tap(pick)) yield return w;
            float yaw = cam.yaw; Vector2 p = spot(); Touch(p, Phase.Began); yield return .05f; Touch(p + new Vector2(60, 0), Phase.Moved); yield return .05f; Touch(p + new Vector2(60, 0), Phase.Ended); yield return .4f; Say("dragged: must still aim, turned " + (cam.yaw - yaw).ToString("F0")); cam.yaw = yaw; yield return 1;
            foreach (var w in Tap(sky)) yield return w; Say("tapped the sky: must still aim");
        }
        if (aims) foreach (var w in Tap(spot)) yield return w; Say("on its way"); yield return 1.6f; Pic("run"); while (!s.flood.Hit) yield return 0;
        Say("HIT"); yield return .12f; Pic("hit1"); yield return .5f; Pic("hit2"); yield return 1.6f; Pic("hit3"); yield return 5; Pic("hit4"); Say("after the hit, fps " + (1 / Time.smoothDeltaTime).ToString("F0"));
        if (!all) yield break;
        for (int i = 0; i < 3; i++) { foreach (var w in Tap(() => Centre(g.speedButton))) yield return w; Say("tapped fast forward"); }
        int down = 0; while (!s.Gone) { if (s.FunnelsDown != down) { down = s.FunnelsDown; Say("funnel down"); Pic("funnel" + down); } yield return 0; }
        Say("GONE"); foreach (var w in Tap(() => Centre(g.restartButton))) yield return w; yield return 1; Say("tapped Restart"); Pic("restart"); yield return .5f;
    }

    static IEnumerator<float> Views(Vector3[] hits, Vector4[] views)
    {
        foreach (var h in hits) { if (h.x > .5f) { s.Bombed(new Vector3(h.y, ShipMap.Deck(h.y, h.z), h.z)); } else s.Hit(new Vector3(h.y * ShipMap.Half(1.2f, h.z), 1.2f, h.z), h.y); } yield return 4;
        cam.enabled = false; int n = 0; var c = Camera.main;
        foreach (var v in views) { Vector3 look = s.transform.TransformPoint(new Vector3(hits[n % hits.Length].x > .5f ? hits[n % hits.Length].y : hits[n % hits.Length].y * 13, hits[n % hits.Length].x > .5f ? ShipMap.Deck(hits[n % hits.Length].y, hits[n % hits.Length].z) : 1.5f, hits[n % hits.Length].z)); c.transform.position = look + s.transform.TransformDirection(new Vector3(v.x, v.y, v.z)); c.transform.LookAt(look); yield return .05f; look = s.transform.TransformPoint(s.transform.InverseTransformPoint(look)); Pic("view" + n++); yield return .4f; }
        cam.enabled = true; Say("views done");
    }

    static void End()
    {
        EditorApplication.update -= Tick; Time.timeScale = 1; if (ts != null) InputSystem.RemoveDevice(ts); InputSystem.settings.backgroundBehavior = ob; InputSystem.settings.editorInputBehaviorInPlayMode = oe;
        SessionState.SetString("gt", log + "done, fps " + (1 / Time.smoothDeltaTime).ToString("F0"));
    }
}

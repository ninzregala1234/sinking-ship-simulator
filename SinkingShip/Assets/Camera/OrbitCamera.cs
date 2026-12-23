using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// iPad: one finger turns, two fingers pinch to zoom. PC: drag with the mouse, wheel to zoom.
[DefaultExecutionOrder(100)]     // after the buttons, so a tap on a button never turns the camera
public class OrbitCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 look = new Vector3(0, 14, 0);
    public float yaw = 218, tilt = 9, distance = 300;
    public float nearest = 45, farthest = 900;
    public float turnSpeed = 170;           // degrees for a drag across the short side of the screen

    float yawNow, tiltNow, distNow, pinch, heading;
    bool dragging;
    public static event System.Action<Vector2> Tapped;   // a short touch that did not turn or zoom
    Vector2 downAt, lastAt; float downTime; bool maybeTap, wasDown;
    public static float shake;             // 1 right after an explosion

    /// Dive: glide down to the wreck. Under: the eye is below the waves right now.
    public static bool Dive, Under, Ashore; static float deep; Sinking ship; static readonly int Water = Shader.PropertyToID("_Under");
    public static void Surface() { Dive = Under = false; deep = 0; Shader.SetGlobalVector(Water, Vector4.zero); }
    float Turned { get { return ship ? ship.Heading : target.eulerAngles.y; } }

    void Awake() { Surface(); } void OnDestroy() { Surface(); }
    void OnEnable() { if (target) ship = target.GetComponent<Sinking>(); EnhancedTouchSupport.Enable(); yawNow = yaw; tiltNow = tilt; distNow = distance; if (target) heading = Turned; Place(); }
    /// Be there at once, no gliding.
    public void Jump() { yawNow = yaw; tiltNow = tilt; distNow = distance = Mathf.Clamp(distance, nearest, farthest); if (target) heading = Turned; Place(); }
    void OnDisable() { EnhancedTouchSupport.Disable(); }

    readonly System.Collections.Generic.HashSet<int> onButtons = new System.Collections.Generic.HashSet<int>(); readonly System.Collections.Generic.List<Touch> free = new System.Collections.Generic.List<Touch>();
    /// Fingers on the sea. A thumb on the wheel or a button does not count, so you can steer and look round together.
    System.Collections.Generic.List<Touch> Fingers()
    {
        free.Clear(); foreach (var f in Touch.activeTouches) { if (f.phase == UnityEngine.InputSystem.TouchPhase.Began) { if (OnButton(f.touchId)) onButtons.Add(f.touchId); else onButtons.Remove(f.touchId); } if (!onButtons.Contains(f.touchId)) free.Add(f); }
        return free;
    }

    public static bool OnButton(int id) { return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(id); }

    public static bool Still;             // the main menu: fingers do not turn the view
    void Update()
    {
        if (Still) { dragging = maybeTap = wasDown = false; return; }
        var fingers = Fingers();
        if (fingers.Count >= 2)
        {
            float gap = Vector2.Distance(fingers[0].screenPosition, fingers[1].screenPosition);
            if (pinch > 1 && gap > 1) distance *= pinch / gap;
            pinch = gap; dragging = maybeTap = false;
        }
        else
        {
            pinch = 0;
            if (fingers.Count == 1)
            {
                var f = fingers[0];
                if (f.phase == UnityEngine.InputSystem.TouchPhase.Began) dragging = true;
                else if (dragging) Turn(f.delta);
            }
            else if (Mouse.current != null && Touch.activeTouches.Count == 0)
            {
                var m = Mouse.current;
                if (m.leftButton.wasPressedThisFrame) dragging = !OnButton(-1);
                if (!m.leftButton.isPressed) dragging = false;
                if (dragging) Turn(m.delta.ReadValue());
                float wheel = m.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > .01f) distance *= Mathf.Pow(.88f, Mathf.Sign(wheel));
            }
        }
        if (fingers.Count == 1) { var p = fingers[0].phase; WatchTap(p != UnityEngine.InputSystem.TouchPhase.Ended && p != UnityEngine.InputSystem.TouchPhase.Canceled, fingers[0].screenPosition, dragging); }
        else if (fingers.Count == 0) WatchTap(Mouse.current != null && Touch.activeTouches.Count == 0 && Mouse.current.leftButton.isPressed, Mouse.current != null ? Mouse.current.position.ReadValue() : lastAt, dragging);
        distance = Mathf.Clamp(distance, nearest, farthest);
    }

    /// Down, up quickly, hardly moved, one finger, not on a button: that is a tap, not a camera drag.
    void WatchTap(bool down, Vector2 at, bool free)
    {
        if (down && !wasDown) { downAt = at; downTime = Time.unscaledTime; maybeTap = free; }
        if (down) { lastAt = at; if ((at - downAt).magnitude > Mathf.Min(Screen.width, Screen.height) * .025f) maybeTap = false; }
        if (!down && wasDown && maybeTap && Time.unscaledTime - downTime < .6f && Tapped != null) Tapped(lastAt);
        wasDown = down;
    }

    void Turn(Vector2 d)
    {
        float s = turnSpeed / Mathf.Min(Screen.width, Screen.height);
        yaw += d.x * s; tilt = Mathf.Clamp(tilt - d.y * s * .6f, 1.5f, 80);
    }

    void LateUpdate()
    {
        float k = 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime);
        if (target) { float h = Turned, by = Mathf.DeltaAngle(heading, h); heading = h; yaw += by; yawNow += by; }          // turn along with the ship
        yawNow = Mathf.Lerp(yawNow, yaw, k); tiltNow = Mathf.Lerp(tiltNow, tilt, k); distNow = Mathf.Lerp(distNow, distance, k);
        deep = Mathf.MoveTowards(deep, Dive ? 1 : 0, Time.unscaledDeltaTime / 4); Place();
    }

    void Place()
    {
        Vector3 at = (target ? ship ? ship.Middle : target.position : Vector3.zero) + look; at.y = look.y;      // stay level, so you see the ship rock
        Vector3 p = at + Quaternion.Euler(tiltNow, yawNow, 0) * new Vector3(0, 0, -distNow);
        p.y = Mathf.Max(p.y, Mathf.Max(Waves.Height(p.x, p.z) + 3f, Port.Ground(p.x, p.z) + 5));                                 // never under water
        if (deep > 0 && ship)
        {
            Vector3 heart = ship.Heart, q = heart + Quaternion.Euler(tiltNow, yawNow, 0) * new Vector3(0, 0, -Mathf.Min(distNow, Vessel.Half * 2.6f)); q.y = Mathf.Min(Mathf.Max(q.y, Seabed.Ground(q.x, q.z) + 5), -7); float s = Mathf.SmoothStep(0, 1, deep); p = Vector3.Lerp(p, q, s); at = Vector3.Lerp(at, heart, s);
        }
        Ashore = deep > 0 && deep < 1 && Port.Ground(p.x, p.z) + 2 > p.y; Under = deep > 0 && p.y < Waves.Height(p.x, p.z); Shader.SetGlobalVector(Water, Under ? new Vector4(1, .8f / Mathf.Max(150, Vessel.Half * 2), p.y, 0) : Vector4.zero);
        transform.position = p; transform.LookAt(at);
        if (shake > 0) { shake = Mathf.Max(0, shake - Time.unscaledDeltaTime * 1.1f); float s = shake * shake * .9f, t = Time.time * 23; transform.Rotate((Mathf.PerlinNoise(t, 0) - .5f) * s, (Mathf.PerlinNoise(0, t) - .5f) * s, 0); }
    }
}

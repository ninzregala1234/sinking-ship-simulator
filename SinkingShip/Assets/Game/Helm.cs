using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// The ship's wheel and the engine telegraph. Turn the wheel with a finger, pull the lever to a speed.
/// PC: A and D or the arrows steer, W and S change the speed.
public class Helm : MonoBehaviour
{
    public Sinking ship; public RectTransform wheel, lever; public HelmPart wheelTouch, dialTouch; public CanvasGroup group;
    const float Most = 140, Step = 48;                                   // how far the wheel turns; degrees between the words on the dial
    static readonly float[] Orders = { -.4f, 0, .35f, .7f, 1 };          // back, stop, slow, half, full
    public static event System.Action<int> Rang;                         // the lever was moved to another word
    public int Order { get; private set; }
    public float Angle { get; private set; }                             // of the wheel, right is plus
    float lastTouch, leverNow, spring; bool held, pulling; float pull;

    void Awake()
    {
        wheelTouch.Down = p => { held = true; lastTouch = Around(wheel, p); }; wheelTouch.Up = p => held = false;
        wheelTouch.Drag = p => { float a = Around(wheel, p); Angle = Mathf.Clamp(Angle + Mathf.DeltaAngle(lastTouch, a), -Most, Most); lastTouch = a; };
        dialTouch.Down = dialTouch.Drag = p => { pulling = true; pull = Mathf.Clamp(Around(lever, p), -2 * Step, 2 * Step); Set(Mathf.RoundToInt(pull / Step) + 2); }; dialTouch.Up = p => pulling = false;
        Clear();
    }

    /// Straight ahead: stopped at the pier, full speed out at sea.
    public void Clear() { Angle = 0; held = pulling = false; Order = ship.Moored ? 1 : 4; leverNow = (Order - 2) * Step; Tell(); }

    /// 0 back, 1 stop, 2 slow, 3 half, 4 full.
    public void Set(int order) { order = Mathf.Clamp(order, 0, 4); if (order == Order) return; Order = order; if (Rang != null) Rang(order); }
    public void Turn(float angle) { Angle = Mathf.Clamp(angle, -Most, Most); }

    static float Around(RectTransform r, Vector2 p) { Vector2 d = p - (Vector2)r.position; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }     // clockwise from the top
    void Tell() { ship.rudder = Angle / Most; ship.order = Orders[Order]; wheel.localEulerAngles = new Vector3(0, 0, -Angle); lever.localEulerAngles = new Vector3(0, 0, -leverNow); }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; bool ok = ship.Power > .04f && !Walker.On; group.alpha = Mathf.MoveTowards(group.alpha, ok ? 1 : 0, dt * (ok ? 4 : .7f)); group.blocksRaycasts = ok; if (!ok) held = pulling = false;
        var k = Keyboard.current; float key = 0;     // in the 1st person view the wheel is away, and the keys walk
        if (k != null && ok)
        {
            key = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) Set(Order + 1); if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) Set(Order - 1);
        }
        if (key != 0) Angle = Mathf.Clamp(Angle + key * 150 * dt, -Most, Most); else if (!held) Angle = Mathf.MoveTowards(Angle, 0, (20 + Mathf.Abs(Angle) * 1.1f) * dt);      // let go: the wheel swings back
        leverNow = pulling ? Mathf.Lerp(leverNow, pull, 1 - Mathf.Exp(-22 * dt)) : Mathf.SmoothDamp(leverNow, (Order - 2) * Step, ref spring, .07f, 9999, dt); Tell();
    }
}

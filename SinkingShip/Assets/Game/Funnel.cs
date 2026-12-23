using UnityEngine;

/// One funnel. It stands until the water reaches its foot, then tips over, breaks off and sinks.
public class Funnel
{
    readonly Transform t, wires, ship, home; readonly Vector3 pos; readonly Quaternion rot; readonly Effects fx;
    public GameObject stump;                    // left behind when it is blown off
    int stage; float angle, spin; Vector3 axis, vel; Quaternion from; bool wet;
    public System.Func<Vector3, float> dry;      // how high a place on it is above the sea she floats in; a wave that only runs over her does not count
    public bool Down { get { return stage > 0; } }

    public Funnel(Transform funnel, Transform wire, Transform shipRoot, Effects effects)
    { t = funnel; wires = wire; ship = shipRoot; home = t.parent; pos = t.localPosition; rot = t.localRotation; fx = effects; }

    public void Reset()
    {
        t.SetParent(home, false); t.localPosition = pos; t.localRotation = rot; t.gameObject.SetActive(true); wires.gameObject.SetActive(true);
        stage = 0; angle = spin = 0; wet = false; if (stump) stump.SetActive(false);
    }

    /// Torn off by a blast below: it comes down across the deck on the given side and lies there until the sea takes it.
    public void Blow(float side)
    {
        if (stage != 0) return; stage = 4; wires.gameObject.SetActive(false); from = t.localRotation; spin = 9; if (stump) stump.SetActive(true);
        axis = home.InverseTransformDirection(ship.TransformDirection(new Vector3(.12f, 0, -side).normalized));
    }

    public void Step(float dt)
    {
        if (stage == 0)
        {
            Vector3 foot = t.position;
            if (War.Under || dry(foot) > .5f) return;
            stage = 1; wires.gameObject.SetActive(false); from = t.localRotation; spin = 6; Sounds.Play("Groan_2", foot, 1);
            // it falls the way the ship leans
            Vector3 up = ship.up, lean = new Vector3(up.x, 0, up.z) + Vector3.ProjectOnPlane(ship.forward, Vector3.up).normalized * .12f;
            axis = home.InverseTransformDirection(Vector3.Cross(Vector3.up, lean).normalized);
            fx.Splash(foot, .5f);
        }
        else if (stage == 1)
        {
            float tip = Vector3.Angle(t.up, Vector3.up);
            spin += (14 + 34 * Mathf.Sin(tip * Mathf.Deg2Rad)) * dt; angle += spin * dt;
            t.localRotation = Quaternion.AngleAxis(angle, axis) * from;
            Vector3 top = t.TransformPoint(Vessel.PipeTop); 
            if (!wet && top.y < Waves.Height(top.x, top.z)) { wet = true; fx.Splash(top, 1.1f); fx.Splash(Vector3.Lerp(t.position, top, .6f), .8f); }
            if (angle > 84 || wet) { stage = 2; t.SetParent(null, true); vel = Vector3.down * 2; }
        }
        else if (stage == 4 || stage == 5)
        {
            if (stage == 4)
            {
                spin += (8 + 46 * Mathf.Sin(Mathf.Min(angle, 90) * Mathf.Deg2Rad)) * dt; angle += spin * dt;
                if (angle >= 79)                                      // hits the deck, bounces a little, lies still
                {
                    angle = 79; if (spin > 25) fx.Crash(t.TransformPoint(Vessel.PipeTop * .54f), Vector3.up, Vector3.zero, .55f); if (spin > 25) OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .6f); spin = spin > 25 ? -spin * .16f : 0; if (spin == 0) stage = 5;
                }
                t.localRotation = Quaternion.AngleAxis(angle, axis) * from; t.localPosition = pos + Vector3.up * 2.2f * Mathf.Sin(Mathf.Clamp01(angle / 79) * Mathf.PI / 2);
            }
            Vector3 low = t.position; if (dry(low) < 0) { stage = 2; wet = true; t.SetParent(null, true); vel = Vector3.down; fx.Splash(low, 1); }
        }
        else if (stage == 2)
        {
            Vector3 mid = t.TransformPoint(Vessel.PipeTop * .5f); bool under = mid.y < Waves.Height(mid.x, mid.z);
            if (under && !wet) { wet = true; fx.Splash(mid, 1.1f); }
            vel = under ? Vector3.Lerp(vel, Vector3.down * (mid.y < -40 ? 9 : 2.6f), 1.5f * dt) : vel + Vector3.down * 9.8f * dt;
            t.position += vel * dt; float floor = Seabed.Ground(mid.x, mid.z) + Vessel.PipeR * .6f; if (mid.y < floor) { t.position += Vector3.up * (floor - mid.y); stage = 3; }        // it comes to rest on the seabed
        }
    }
}
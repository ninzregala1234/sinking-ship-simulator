using UnityEngine;

/// One lifeboat: hangs in its cranes, fills up, is let down on two ropes, then rows away and picks people out of the sea.
public class Lifeboat
{
    public enum Do { Hanging, Lowering, Afloat, Lost }
    public const int Seats = 14, Oars = 6; public const float Keel = -2.3f, Bench = -1.42f;
    public Do now; public readonly Transform station, hull; readonly LineRenderer[] ropes = new LineRenderer[2]; public readonly Crowd.Person[] seat = new Crowd.Person[Seats];
    public readonly float side; public readonly int number; public float opened, stroke, speed, yaw; float t, drop, next; bool moored, empty; public bool blocked; Vector3 at; Quaternion lie; Vector3 goal; bool goalSet;
    public Vector3 World { get { return at; } } public Quaternion Lie { get { return lie; } }

    public Lifeboat(int n, Transform st, Mesh hullMesh, Mesh cranes, Material paint, Material rope)
    {
        number = n; station = st; side = st.localPosition.x > 0 ? 1 : -1; st.GetComponent<MeshFilter>().sharedMesh = cranes;
        hull = new GameObject("Boat").transform; hull.gameObject.AddComponent<MeshFilter>().sharedMesh = hullMesh; hull.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
        for (int i = 0; i < 2; i++) { var l = new GameObject("Rope").AddComponent<LineRenderer>(); l.transform.SetParent(st, false); l.sharedMaterial = rope; l.useWorldSpace = true; l.positionCount = 2; l.startWidth = l.endWidth = .07f; l.enabled = false; ropes[i] = l; }
        Reset();
    }

    public void Reset()
    {
        now = Do.Hanging; t = drop = opened = stroke = speed = 0; goalSet = moored = empty = false; next = 0; System.Array.Clear(seat, 0, Seats); hull.SetParent(station, false); hull.localPosition = Vector3.zero; hull.localRotation = Quaternion.identity; hull.gameObject.SetActive(true); foreach (var r in ropes) r.enabled = false; Read();
    }
    bool Land(Vector3 p) { Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 4; return Port.Solid(p) || Port.Solid(p + f) || Port.Solid(p - f); }
    void Read() { at = hull.position; lie = hull.rotation; }

    public int Room { get { int n = 0; foreach (var s in seat) if (s == null) n++; return n; } }
    public int Aboard { get { return Seats - Room; } }
    public int Take(Crowd.Person p) { for (int i = 0; i < Seats; i++) { int k = (i * 5 + 3) % Seats; if (seat[k] == null) { seat[k] = p; return k; } } return -1; }
    public static Vector3 SeatAt(int i) { return new Vector3(i % 2 == 0 ? -.5f : .5f, Bench, 2.55f - i / 2 * .85f); }
    /// Where you stand to climb in, ship space.
    public Vector2 Step { get { Vector3 p = station.localPosition; return new Vector2(p.x - side * 2.3f, p.z); } }

    public void Lower() { if (now != Do.Hanging) return; now = Do.Lowering; t = drop = 0; hull.SetParent(null, true); foreach (var r in ropes) r.enabled = true; }
    void Float(Sinking ship) { now = Do.Afloat; hull.SetParent(null, true); foreach (var r in ropes) r.enabled = false; Read(); yaw = lie.eulerAngles.y; speed = 0; goalSet = false; }

    public void Move(float dt, Sinking ship, Crowd crowd)
    {
        if (now == Do.Lost) return;
        if (now == Do.Hanging)
        {
            if (!station.gameObject.activeInHierarchy) { if (Aboard > 0) { Float(ship); return; } now = Do.Lost; hull.gameObject.SetActive(false); return; }           // a blast smashes an empty boat, and knocks a boat with people in it loose into the sea
            Read(); if (Waves.Wild ? ship.Above(station.localPosition, at) + Keel + .5f < 0 : at.y + Keel + .5f < Waves.Height(at.x, at.z)) Float(ship); return;                                 // the sea lifts it off by itself
        }
        if (now == Do.Lowering)
        {
            t += dt; float swing = Mathf.SmoothStep(0, 1, t / 2.6f); if (t > 2.8f) drop += dt * Mathf.Min(2.6f, (t - 2.8f) * 1.5f);
            Vector3 head = station.position + ship.FlatDir(side, 0) * swing * 2.7f; at = head + Vector3.up * (.35f * swing - drop); lie = Quaternion.Slerp(station.rotation, Quaternion.Euler(0, ship.Heading, 0) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.2f, 0, Mathf.Sin(t * 1.4f) * 2.2f), swing);
            float wide = ShipMap.Half(Mathf.Clamp(ship.Body(station.localPosition.z).InverseTransformPoint(at).y, -4, 12), station.localPosition.z); Vector3 f = ship.ToFlat(at); if (f.x * side < wide + 1.6f) at += ship.FlatDir(side * (wide + 1.6f - f.x * side), 0) * Mathf.Min(1, swing);
            float sea = Waves.Height(at.x, at.z); if (at.y + Keel + .5f <= sea) { crowd.effects.Splash(new Vector3(at.x, sea, at.z), .3f); Float(ship); }
            else for (int i = 0; i < 2; i++) { float z = i == 0 ? 4.1f : -4.1f; ropes[i].SetPosition(0, station.TransformPoint(0, 2.2f, z) + ship.FlatDir(side * swing * 2.4f, 0)); ropes[i].SetPosition(1, at + lie * new Vector3(0, -.65f, z * .95f)); }
            hull.SetPositionAndRotation(at, lie); if (now == Do.Lowering) return;
        }
        // afloat
        Vector3 was = at;
        Vector3 me = ship.ToFlat(at); if (empty && Aboard > 0) empty = goalSet = false;       // swimmers climbed into a boat that was already emptied: row again
        bool rowers = Aboard > 0, near = ship.flood.y > -60 * Vessel.Large && Mathf.Abs(me.z) < Vessel.Half + 11 && me.x * side < Vessel.Beam + 26; Vector3 swimmer;
        if (Room > 0 && !near && crowd.NearestSwimmer(at, 260, out swimmer)) { goal = swimmer; goalSet = true; }
        else if (near) { bool pier = Port.Solid(at + ship.FlatDir(side * 9, 0)); goal = at + (pier ? ship.FlatDir(0, Port.Solid(at + ship.FlatDir(0, 200)) ? -30 : 30) : ship.FlatDir(side * 30, me.z * .12f)); goalSet = true; }       // between ship and pier: along the ship to open water
        else if (!goalSet || (goal - at).sqrMagnitude < 90) { goal = at + Quaternion.Euler(0, number * 47, 0) * Vector3.forward * 14; goalSet = true; }
        var help = crowd.rescue; float to_her = 0; if (help.Here && !near && !empty && Aboard > 0)
        {
            Vector3 s; if (moored) { goal = help.Moor(this); at = Vector3.Lerp(at, new Vector3(goal.x, at.y, goal.z), 1 - Mathf.Exp(-dt * 1.5f)); yaw = Mathf.LerpAngle(yaw, help.Heading, 1 - Mathf.Exp(-dt)); speed = 0; if ((next -= dt) < 0) { next = 1.5f; for (int i = 0; i < Seats; i++) { var p = seat[i]; if (p == null || p.now != Crowd.Do.Sit) continue; crowd.Hoist(p, at + lie * SeatAt(i) - Vector3.up * .86f * p.size); seat[i] = null; break; } if (Aboard == 0) { empty = true; moored = false; help.Leave(this); next = 14; } } }
            else if (Room == 0 || !crowd.NearestSwimmer(at, 260, out s))
            {
                bool across = me.x * help.Side < Vessel.Beam + 20 && ship.flood.y > -75 * Vessel.Large; to_her = 1.7f; if (across) { float end = me.z >= 0 ? 1 : -1; goal = Mathf.Abs(me.z) < Vessel.Half + 26 && me.x * help.Side < -10 ? ship.Flat(-help.Side * (Vessel.Beam + 38), end * (Vessel.Half + 48)) : ship.Flat(help.Side * (Vessel.Beam + 46), end * (Vessel.Half + 46)); }
                else { bool there; goal = help.Berth(this, out there); if (there) { moored = true; next = 2; } }
                goalSet = true;
            }
        }
        if (empty && next > 0) { next -= dt; at += Quaternion.Euler(0, help.Heading, 0) * new Vector3(help.Lee * 2.4f, 0, number % 2 == 0 ? .8f : -.8f) * dt; }       // left behind, drifts off to make room
        if (empty && goalSet) goal = at; if (dodge > 0 && !moored && (corner - at).sqrMagnitude < 60) dodge = 0; Vector3 to = (dodge > 0 && !moored ? corner : goal) - at; to.y = 0; float want = rowers && to.magnitude > 3 ? near ? 2.6f : 1.7f + to_her : 0; if (moored) want = 0;
        if (rowers) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, moored ? 0 : dt * (near ? 26 : 14)); speed = Mathf.MoveTowards(speed, want * Mathf.Clamp01(Vector3.Dot(Quaternion.Euler(0, yaw, 0) * Vector3.forward, to.normalized) + .35f), dt * .8f); stroke += dt * speed * 1.5f;
        at += Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed * dt * (1 + .25f * Mathf.Sin(stroke)); if (near && me.x * side < ShipMap.Half(0, Mathf.Clamp(me.z, 4 - Vessel.Half, Vessel.Half - 4)) + 2.2f && Mathf.Abs(me.z) < Vessel.Half) at += ship.FlatDir(side, 0) * 2.2f * dt;
        Clear(dt); if (!moored) at += Vector3.ClampMagnitude(Port.Push(at, yaw, 4.6f, Slim), dt * 4); if (Land(at) && !Land(was)) at = was + ship.FlatDir(0, 1) * dt; Vector3 fw = Quaternion.Euler(0, yaw, 0) * Vector3.forward, rt = new Vector3(fw.z, 0, -fw.x); float a = Waves.Height(at.x + fw.x * 4, at.z + fw.z * 4), b = Waves.Height(at.x - fw.x * 4, at.z - fw.z * 4), c = Waves.Height(at.x + rt.x * 1.4f, at.z + rt.z * 1.4f), d = Waves.Height(at.x - rt.x * 1.4f, at.z - rt.z * 1.4f);
        at.y = Mathf.Lerp(at.y, (a + b + c + d) * .25f - Keel - .5f, 1 - Mathf.Exp(-dt * 5)); lie = Quaternion.Slerp(lie, Quaternion.Euler(Mathf.Atan2(b - a, 8) * Mathf.Rad2Deg, yaw, Mathf.Atan2(c - d, 2.8f) * Mathf.Rad2Deg * .7f), 1 - Mathf.Exp(-dt * 4));
        hull.SetPositionAndRotation(at, lie);
    }
    /// Story: a boat of another ship, rowed by the story. up: metres it hangs above the sea.
    public void Carry(Vector3 p, float turn, float fast, float up, float dt)
    {
        if (now != Do.Afloat) { now = Do.Afloat; hull.SetParent(null, true); lie = Quaternion.Euler(0, turn, 0); } at = p; yaw = turn; speed = fast; stroke += dt * Mathf.Min(2.2f, fast) * 1.5f; Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 4; float a = Waves.Height(at.x + f.x, at.z + f.z), b = Waves.Height(at.x - f.x, at.z - f.z); at.y = (a + b) * .5f - Keel - .5f + up;
        lie = Quaternion.Slerp(lie, Quaternion.Euler(up > 0 ? 0 : Mathf.Atan2(b - a, 8) * Mathf.Rad2Deg, yaw, 0), 1 - Mathf.Exp(-dt * 4)); hull.SetPositionAndRotation(at, lie);
    }
    /// How far a swimmer must move to be out of this boat.
    public Vector3 Out(Vector3 p, float r) { Quaternion q = Quaternion.Euler(0, yaw, 0); Vector3 l = Quaternion.Inverse(q) * (p - at); float x = 1.25f + r - Mathf.Abs(l.x), z = 4.5f + r - Mathf.Abs(l.z); if (x <= 0 || z <= 0) return Vector3.zero; return q * (x < z ? new Vector3(l.x >= 0 ? x : -x, 0, 0) : new Vector3(0, 0, l.z >= 0 ? z : -z)); }
    /// Two boats side by side: hulls never cross.
    public void Part(Lifeboat o)
    {
        Vector3 d = at - o.at; d.y = 0; if (d.sqrMagnitude > 110) return; Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 3.1f, g = Quaternion.Euler(0, o.yaw, 0) * Vector3.forward * 3.1f, best = Vector3.zero; float deep = 0;
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { Vector3 v = d + f * i - g * j; float m = v.magnitude; if (3.1f - m > deep) { deep = 3.1f - m; best = m > .05f ? v / m : Vector3.right; } }
        if (deep <= 0) return; if (moored) o.Push(-best * deep); else if (o.moored) Push(best * deep); else { Push(best * deep * .5f); o.Push(-best * deep * .5f); }
    }
    static readonly System.Func<float, float> Slim = z => 1.2f; float dodge; Vector3 corner;
    /// Out of every hull, and then round it to where she wants to go.
    void Clear(float dt)
    {
        dodge -= dt; if (moored) return; Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 3.2f, best = Vector3.zero; Bulk.One hit = null, h; for (int i = -1; i <= 1; i++) { Vector3 v = Bulk.Out(at + f * i, 1.45f, out h); if (v.sqrMagnitude > best.sqrMagnitude) { best = v; hit = h; } } if (hit == null) return;
        at += Vector3.ClampMagnitude(best, dt * 5); if (dodge > 0) return; Quaternion q = Quaternion.Euler(0, hit.yaw, 0); Vector3 me = Quaternion.Inverse(q) * (at - hit.at), to = Quaternion.Inverse(q) * (goal - hit.at); if (me.x * to.x > 0 && Mathf.Abs(to.x) > hit.wide(0)) return;       // the goal is on this side
        float end = Mathf.Abs(me.z + to.z) > 30 ? Mathf.Sign(me.z + to.z) : Mathf.Sign(me.z); corner = hit.at + q * new Vector3(Mathf.Sign(me.x) * (hit.wide(0) + 9), 0, end * (hit.half + 14)); if (Port.Solid(corner)) corner -= q * new Vector3(0, 0, 2 * end * (hit.half + 14)); dodge = Mathf.Max(9, (corner - at).magnitude / 1.6f);
    }
    /// Keeps others apart: two boats never lie on top of each other.
    public void Push(Vector3 by) { if (!moored) at += by; }
}

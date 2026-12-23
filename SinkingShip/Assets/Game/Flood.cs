using UnityEngine;

/// The sinking sums, with no pictures: rooms along the hull fill through holes, spill over
/// their walls into the next room, and the weight pulls the ship down. When she breaks, each half gets its own sums.
public class Flood
{
    public const int Rooms = 8, Parts = 32;
    public static float HalfLength { get { return Vessel.Half; } } public static float Keel { get { return Vessel.Keel; } } public static float Height { get { return Vessel.Height; } } public static float WallTop { get { return Vessel.WallTop; } }
    const float Usable = .8f;                                   // share of a room that water can fill
    public static float speed = 1.25f, turnPull = 14f, sinkDrag = 1.8f, pour = .004f;   // tuned for a steep last plunge, about 2 minutes after one hit

    static float Shape(float z) { z = Mathf.Abs(z) / HalfLength; return Mathf.Pow(Mathf.Clamp01(1 - z * z * z), .62f); }
    public static float HalfWidth(float z) { return Vessel.Beam * Shape(z); }

    /// The whole ship, or one half of her. y is the height of its middle, so a half tips round its own middle.
    public class Piece
    {
        public readonly float a, b, mid; readonly int rooms; public readonly float[] fill, hole;      // from, to, middle, along the ship
        public float y, pitch, list, along, bury; public const float mud = 2.4f;        // metres, degrees (bow down is plus), degrees, metres it drifted along the ship, how deep it lies in the mud
        public float vy, vp, side, lean; float vl, va;          // lean: extra list, for a half that rolls off on its own
        public int touch, first;                                // seabed: 0 not there, 1 one end is down, 2 it lies flat. first: the end that hit, 1 front, -1 back
        public float hit, slam;                                 // how hard, metres a second

        public Piece(float from, float to, int n) { a = from; b = to; mid = (a + b) * .5f; rooms = n; fill = new float[n]; hole = new float[n]; }
        float RoomLong { get { return (b - a) / rooms; } }
        public int RoomAt(float z) { return Mathf.Clamp((int)((z - a) / RoomLong), 0, rooms - 1); }
        public float Average { get { float s = 0; foreach (var f in fill) s += f; return s / rooms; } }

        public float KeelAt(float z) { float r = pitch * Mathf.Deg2Rad; return y - Keel * Mathf.Cos(r) - (z - mid) * Mathf.Sin(r); }
        /// Water depth above the keel at a place along the ship.
        public float Depth(float z) { return Mathf.Max(0, -KeelAt(z) / Mathf.Max(.2f, Mathf.Cos(pitch * Mathf.Deg2Rad))); }

        public void Blast(float z, float onSide, float power)
        {
            float reach = Vessel.Half * 2 / Rooms; side = Mathf.Clamp(side + onSide * power, -2, 2);
            if (mid == 0) { int r = RoomAt(z); for (int i = 0; i < rooms; i++) { int d = Mathf.Abs(i - r); if (d < 2) hole[i] += (d == 0 ? .0085f : .0055f) * power; } return; }
            for (int i = 0; i < rooms; i++) { float d = Mathf.Abs(a + (i + .5f) * RoomLong - z); if (d < reach * 1.5f) hole[i] += (d < reach * .5f ? .0085f : .0055f) * power; }
        }

        public void Step(float dt, float apart, System.Func<float, float> bed)
        {
            float size = Mathf.Max(.7f, Vessel.Size), r = pitch * Mathf.Deg2Rad;
            for (int i = 0; i < rooms; i++)
            {
                float d = Depth(a + (i + .5f) * RoomLong), level = fill[i] * Height;
                float into = hole[i] * Mathf.Sqrt(Mathf.Max(0, Mathf.Min(d, Height * 1.5f) - level));
                if (d > Height) into += pour * Mathf.Sqrt(d - Height);                        // deck is under: water pours in from above
                fill[i] = Mathf.Min(1, fill[i] + into * dt);
            }
            for (int i = 0; i + 1 < rooms; i++)
            {
                // water stands level with the sea, so a tipped ship spills over the walls between rooms
                float tilt = Mathf.Tan(Mathf.Clamp(pitch, -60, 60) * Mathf.Deg2Rad) * RoomLong * .5f;
                float l = fill[i] * Height + tilt, q = fill[i + 1] * Height - tilt;             // both measured at the wall
                float over = Mathf.Max(0, Mathf.Max(l, q) - WallTop), flow = (.006f * Mathf.Sqrt(over) + .00045f * Mathf.Sqrt(Mathf.Abs(l - q))) * dt;
                if (l > q) { flow = Mathf.Min(flow, Mathf.Min(fill[i], 1 - fill[i + 1])); fill[i] -= flow; fill[i + 1] += flow; }
                else { flow = Mathf.Min(flow, Mathf.Min(fill[i + 1], 1 - fill[i])); fill[i + 1] -= flow; fill[i] += flow; }
            }
            float force = 0, turn = 0, mass = 0, inertia = 0;
            for (int k = 0; k < Parts; k++)
            {
                float z = Mathf.Lerp(a, b, (k + .5f) / Parts), s = Shape(z), water = fill[RoomAt(z)] * Height * Usable; z = z - mid;
                float m = s * (Keel + water), up = s * Mathf.Min(Depth(z + mid), Height) - m;
                force += up; turn -= up * z * Mathf.Cos(r); mass += m; inertia += m * z * z;
            }
            float deep = Mathf.Clamp01((-y - Height * 1.6f) / 70);                              // well under: nothing holds her back any more, and she levels out a little
            vy += 4.9f * size * force / mass * dt; vy *= Mathf.Exp(-Mathf.Lerp(sinkDrag, .16f, deep) * dt);
            vp += turnPull * size * turn / inertia * Mathf.Rad2Deg * dt; vp += (Mathf.Sign(pitch) * 17 - pitch) * .035f * deep * dt; vp *= Mathf.Exp(-.8f * dt);
            if (deep <= 0 || !Land(dt, bed)) { y += vy * dt; pitch = Mathf.Clamp(pitch + vp * dt, -72, 72); }
            float want = -Mathf.Clamp(side * 9f, -14, 14) * Vessel.Listing * Mathf.Clamp01(Average * 3.2f) + lean;
            list = Mathf.SmoothDamp(list, want, ref vl, 5, 20, dt);
            if (apart != 0 && touch < 2) { va = Mathf.Lerp(va, apart * size * (touch > 0 || Mathf.Abs(along) > Vessel.Half * .22f ? 0 : deep > 0 ? .5f : Mathf.Abs(along) > 10 * size ? .1f : 1.1f), 1 - Mathf.Exp(-dt)); along += va * dt; }
        }

        /// She meets the seabed: the first end digs in, she swings down on it, and the other end slams. Then she lies as the ground lies.
        bool Land(float dt, System.Func<float, float> bed)
        {
            float f = Mathf.Lerp(mid, b, .95f), k = Mathf.Lerp(mid, a, .95f), gf = bed(f + along), gk = bed(k + along), flat = Mathf.Asin(Mathf.Clamp((gk - gf) / (f - k), -.5f, .5f)) * Mathf.Rad2Deg;
            if (touch == 0)
            {
                bool front = KeelAt(f) < gf, back = KeelAt(k) < gk; if (!front && !back) return false; touch = 1; first = front ? 1 : -1; hit = -vy; bury = 0; vp = Mathf.Clamp(vp, -4, 4); vy = 0;
            }
            if (touch == 1)
            {
                bury = Mathf.MoveTowards(bury, mud, dt * 3); vp -= first * 6.5f * dt; pitch += vp * dt; float r = pitch * Mathf.Deg2Rad, e = first > 0 ? f : k; y = (first > 0 ? gf : gk) - bury + Keel * Mathf.Cos(r) + (e - mid) * Mathf.Sin(r);
                if ((pitch - flat) * first <= 0) { touch = 2; slam = Mathf.Abs(vp) * Mathf.Deg2Rad * (f - k); vp = 0; bury = mud; }
            }
            else { float s = 1 - Mathf.Exp(-1.6f * dt), ty = (gf + gk) * .5f - bury + Keel; vy = (ty - y) * s; vp = (flat - pitch) * s; y += vy; pitch += vp; }
            return true;
        }
    }
    public Piece[] parts = { new Piece(-Vessel.Half, Vessel.Half, Rooms) }; public float time;
    public System.Func<float, float> bed = z => -1e6f;          // height of the ground under a place along the ship
    public bool Broken { get { return parts.Length > 1; } }
    public Piece Part(float z) { return parts.Length > 1 && z < Vessel.Cut ? parts[1] : parts[0]; }          // 0 is the front half
    Piece Top { get { return parts.Length > 1 && parts[1].y > parts[0].y ? parts[1] : parts[0]; } }
    public float y { get { return Top.y; } }                    // of the half that is still highest
    public float pitch { get { return parts[0].pitch; } } public float list { get { return parts[0].list; } }
    public float Tip(float z) { return Part(z).pitch; } public float Fill(float z) { var p = Part(z); return p.fill[p.RoomAt(z)]; }
    public float Depth(float z) { return Part(z).Depth(z); }
    public bool Hit { get { return time > 0; } }
    public bool Resting { get { foreach (var p in parts) if (p.touch < 2 || Mathf.Abs(p.vy) + Mathf.Abs(p.vp) > .0004f) return false; return true; } }
    public float Average { get { float s = 0; foreach (var p in parts) s += p.Average; return s / parts.Length; } }

    /// Water that comes in from above, over the deck and through broken windows. share: of all her rooms together. The pumps can win from a little of it; a lot of it is as bad as a hole.
    public void Wash(float z, float share)
    {
        if (share <= 0) return; damp = true; var p = Part(z); int n = p.fill.Length, r = p.RoomAt(z); share *= n; for (int i = 0; i < n; i++) p.fill[i] = Mathf.Min(1, p.fill[i] + share * (i == r ? .5f : Mathf.Abs(i - r) == 1 ? r == 0 || r == n - 1 ? .5f : .25f : 0));
        if (Average > .24f) time = Mathf.Max(time, .001f);
    }
    bool damp;
    public void Reset() { damp = false; parts = new[] { new Piece(-Vessel.Half, Vessel.Half, Rooms) }; time = 0; }

    /// A hit at z, on the right side (+1) or left side (-1).
    /// Power 1 is a torpedo. A bomb is less: it only cracks the plates below.
    public void Blast(float z, float onSide, float power = 1) { time = Mathf.Max(time, .001f); Part(z).Blast(z, onSide, power); }

    /// Two halves from now on. Each keeps its water, height and speed, and the sea pours in at the broken ends.
    public void Break()
    {
        if (Broken) return; time = Mathf.Max(time, .001f); var w = parts[0]; var n = new[] { new Piece(Vessel.Cut, Vessel.Half, 5), new Piece(-Vessel.Half, Vessel.Cut, 5) }; float r = w.pitch * Mathf.Deg2Rad;
        for (int h = 0; h < 2; h++)
        {
            var p = n[h]; for (int i = 0; i < 5; i++) { float z = Mathf.Lerp(p.a, p.b, (i + .5f) / 5); p.fill[i] = w.fill[w.RoomAt(z)]; p.hole[i] = w.hole[w.RoomAt(z)]; }
            p.y = w.y - p.mid * Mathf.Sin(r); p.along = p.mid * (Mathf.Cos(r) - 1); p.pitch = w.pitch; p.list = w.list; p.side = w.side; p.vp = w.vp; p.vy = w.vy - p.mid * Mathf.Cos(r) * w.vp * Mathf.Deg2Rad; p.touch = w.touch; p.first = w.first; p.bury = w.bury;
            int e = h == 0 ? 0 : 4, d = h == 0 ? 1 : -1; p.hole[e] += .034f; p.hole[e + d] += .013f; p.hole[e + 2 * d] += .004f; if (w.touch == 0) p.vp += h == 0 ? -1.6f : 1.6f;        // both broken ends drop first
        }
        parts = n;
    }

    public void Step(float dt)
    {
        if (!Hit) { if (!damp) return; if (Average < .001f && Mathf.Abs(y) < .02f) { Reset(); return; } parts[0].Step(dt, 0, bed); foreach (var p in parts) for (int i = 0; i < p.fill.Length; i++) p.fill[i] = Mathf.Max(0, p.fill[i] - .0011f * dt); return; }        // only wet: the pumps slowly win
        dt *= speed * Vessel.Speed; time += dt;
        for (int i = 0; i < parts.Length; i++) parts[i].Step(dt, parts.Length == 1 ? 0 : i == 0 ? 1 : -1, bed);
    }
}

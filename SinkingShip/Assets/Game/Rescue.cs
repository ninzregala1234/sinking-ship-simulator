using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// SOS by radio, white rockets from the bridge, and a ship that steams up, stops near by and takes everybody on board.
[DefaultExecutionOrder(140)]     // before the people
public class Rescue : MonoBehaviour
{
    public Sinking ship; public Effects effects; public Crowd crowd; public Material paint; public Image note; public Sprite[] notes;      // notes: SOS sent, help is coming, everybody safe
    static float Aside { get { return Vessel.Beam + 151; } } const float Away = 1050; const int Slots = 8; Transform t; ShipMaker maker; int stage; float side, off, speed, sos, rocket, heave, spray, puff, noteLeft, blow; int flown; bool done; Vector3 way; readonly Lifeboat[] slot = new Lifeboat[Slots];       // stage 0 none, 1 coming, 2 stopped
    class Rocket { public Vector3 at, v; public float left; public bool live; } readonly Rocket[] sky = { new Rocket(), new Rocket(), new Rocket() };
    public bool Here { get { return stage == 2; } } public float Heading { get { return t.eulerAngles.y; } } public float Side { get { return side; } } public Transform Ship { get { return t; } } public int Stage { get { return stage; } }

    void Start()
    {
        maker = new ShipMaker(ShipPlan.Carpathia()); var g = maker.Build(paint, crowd.boatCranes, crowd.boatPaint, crowd.boatHull); t = g.transform; t.SetParent(transform, false); g.SetActive(false); note.enabled = false; bulk = Bulk.Add("rescue ship", this, maker.p.Half, z => maker.Wide(z / maker.p.Half, .5f));
    }
    public void Clear() { if (!t) return; stage = 0; done = false; speed = 0; sos = 5; rocket = 9; flown = 0; noteLeft = 0; note.enabled = false; t.gameObject.SetActive(false); System.Array.Clear(slot, 0, Slots); foreach (var r in sky) r.live = false; }
    void Awake() { sos = 5; rocket = 9; } Bulk.One bulk; void LateUpdate() { if (bulk == null) return; bulk.on = stage > 0; bulk.at = t.position; bulk.yaw = Heading; }

    public void Say(int n, float seconds)
    {
        note.sprite = notes[n]; noteLeft = seconds; var r = note.rectTransform; float wide = ((RectTransform)r.root).rect.width, clear = 505 - (wide * .5f - r.sizeDelta.x * .5f);      // iPad: the middle is taken by the buttons, so use the middle of what is free
        r.anchoredPosition = new Vector2(clear > 0 ? 127 : 0, wide < 1175 ? -130 : -20);      // between those buttons and the 1st person button, or a row lower
    }
    /// Her side that faces the liner, in her own space; dir: 1 she comes from behind, -1 from ahead.
    public float Lee { get { return -side * dir; } } float dir = 1; Transform ladders;

    // ---- places along her side, for the lifeboats
    float SlotZ(int i) { return 44 - i * 12.5f; }
    Vector3 Out(int i, float far) { float f = Lee, z = SlotZ(i); return t.position + Quaternion.Euler(0, Heading, 0) * new Vector3(f * (maker.Wide(z / maker.p.Half, .5f) + far), 0, z); }
    /// Where this boat should row to. there: it has a place at the ladders and lies in it.
    public Vector3 Berth(Lifeboat b, out bool there)
    {
        there = false; int mine = -1, free = -1; float near = 1e9f; for (int i = 0; i < Slots; i++) { if (slot[i] == b) mine = i; else if (slot[i] == null) { float d = (Out(i, 2) - b.World).sqrMagnitude; if (d < near) { near = d; free = i; } } }
        if (mine < 0 && free >= 0) { slot[free] = b; mine = free; } if (mine < 0) return Out(b.number % Slots, 38 + b.number / Slots * 14) + t.forward * 6;
        Vector3 at = Out(mine, 1.9f), d2 = at - b.World; d2.y = 0; there = d2.sqrMagnitude < 30; Vector3 before = Out(mine, 14); Vector3 rel = Quaternion.Euler(0, -Heading, 0) * (b.World - t.position); return there || Mathf.Abs(rel.z - SlotZ(mine)) < 7 ? at : before;
    }
    /// Keeps a boat out of her hull.
    public Vector3 Clear(Vector3 at)
    {
        if (stage == 0) return Vector3.zero; Vector3 l = Quaternion.Euler(0, -Heading, 0) * (at - t.position); if (Mathf.Abs(l.z) > maker.p.Half + 2) return Vector3.zero;
        float wide = maker.Wide(Mathf.Clamp(l.z / maker.p.Half, -.98f, .98f), .5f) + 1.7f, in_ = wide - l.x * Lee; return in_ > 0 && in_ < wide * 2 ? Quaternion.Euler(0, Heading, 0) * new Vector3(Lee * in_, 0, 0) : Vector3.zero;
    }
    public Vector3 Moor(Lifeboat b) { for (int i = 0; i < Slots; i++) if (slot[i] == b) return Out(i, 1.9f); return b.World; }
    public void Leave(Lifeboat b) { for (int i = 0; i < Slots; i++) if (slot[i] == b) slot[i] = null; }
    /// A place to stand on her decks, in her own space.
    public Vector3 Spot(int i)
    {
        float f = i % 5 == 4 ? -Lee : Lee, r = Mathf.Repeat(i * .618f, 1), H = maker.p.Half; float u;
        if (i % 3 == 0) { u = Mathf.Lerp(maker.p.houseFront + .06f, .84f, r); float y = maker.DeckY(u); return new Vector3(f * (maker.Wide(u, y) - .6f) * (i % 2 == 0 ? 1 : .72f), y + .1f, maker.Z(u, y)); }
        if (i % 3 == 1) { u = Mathf.Lerp(maker.p.houseBack - .05f, -.86f, r); float y = maker.DeckY(u); return new Vector3(f * (maker.Wide(u, y) - .6f) * (i % 2 == 0 ? 1 : .72f), y + .1f, maker.Z(u, y)); }
        float z = Mathf.Lerp(maker.p.houseBack * H + 4, maker.p.houseFront * H - 9, r); foreach (var b in maker.boatAt) if (Mathf.Abs(z - b.z) < 5) z = b.z + (z < b.z ? -5.1f : 5.1f); return new Vector3(f * (maker.Wide(z / H, 6) - .7f), maker.top + .08f, z);
    }
    /// Ladder beside a boat: foot and top, in the world.
    public Vector3 Ladder(Vector3 near, float up) { Vector3 l = t.InverseTransformPoint(near); float f = Lee; l.z = SlotZ(Mathf.Clamp(Mathf.RoundToInt((44 - l.z) / 12.5f), 0, Slots - 1)); float u = Mathf.Clamp(l.z / maker.p.Half, -.9f, .9f); return t.TransformPoint(new Vector3(f * (maker.Wide(u, Mathf.Lerp(1, maker.p.side, up)) + .35f), Mathf.Lerp(0, maker.p.side + .2f, up), l.z)); }

    void Update()
    {
        if (!t) return; float dt = Time.deltaTime, time = crowd.AlarmTime; if (noteLeft > 0) { noteLeft -= Time.unscaledDeltaTime; note.color = new Color(1, 1, 1, Mathf.Clamp01(noteLeft * 2)); } note.enabled = noteLeft > 0 && !Harbour.Busy && !(Walker.On && note.sprite == notes[3]);
        Fly(dt); if (time < 0) return; Vector3 bridge = ship.World(Vessel.Bridge); bool dry = bridge.y > Waves.Height(bridge.x, bridge.z) + 4;
        if (dry && time > sos && stage < 2) { if (sos < 6) Say(0, 6); Sounds.Play("Sos", .32f); sos = time + 19; }
        if (time > rocket && time < 130) { rocket = time + 11; Vector3 from = ship.World(Vector3.Scale(dry ? Vessel.RocketFore : Vessel.RocketAft, new Vector3(flown % 2 == 0 ? 1 : -1, 1, 1))); if (from.y > 6) foreach (var r in sky) if (!r.live) { r.live = true; r.at = from; r.v = new Vector3(Random.Range(-6f, 6f), 58, Random.Range(-6f, 6f)) + ship.Velocity; r.left = 3.1f; flown++; Sounds.Play("Rocket", from, .8f); break; } }
        if (stage == 0 && time > 42)
        {
            side = crowd.HitSide != 0 ? -crowd.HitSide : ship.transform.InverseTransformPoint(Camera.main.transform.position).x >= 0 ? -1 : 1; if (Open(-side) > Open(side)) side = -side; dir = ship.Flat(side * Aside, Away).z > ship.Flat(side * Aside, -Away).z && Port.Near(ship.Flat(side * Aside, -Away)) ? -1 : 1; aside = Vector3.zero;
            float worst = 1e9f, s0 = side, d0 = dir; for (int k = 0; k < 4; k++) { float s = k < 2 ? s0 : -s0, d = k % 2 == 0 ? d0 : -d0, bad = Blocked(s, d) + k * .3f; if (bad < worst) { worst = bad; side = s; dir = d; } } Ladders(); off = Away; speed = 15; stage = 1; heave = 0; t.gameObject.SetActive(true); Say(1, 7); Sounds.Play("Horn_Other", .22f, .8f); blow = 260;
        }
        if (stage == 0) return;
        if (stage == 1) { speed = Mathf.Min(15, Mathf.Sqrt(Mathf.Max(.04f, 2 * .25f * off))); off -= speed * dt; if (off < blow) { blow = -999; Sounds.Play("Horn_Other", t.position, 1.1f, .8f); effects.Whistle(t.TransformPoint(0, 38, 4)); } if (off < .5f) { stage = 2; speed = 0; } }
        way = ship.FlatDir(0, dir); Vector3 at = ship.Flat(side * Aside, 8) - way * off + aside; bulk.at = at; bulk.yaw = Quaternion.LookRotation(way).eulerAngles.y; bulk.on = true; Vector3 by = Port.Push(at, bulk.yaw, bulk.half, bulk.wide); foreach (var o in Bulk.all) if (o != bulk && o.name != "ramming ship" && o.name != "iceberg") { Vector3 v = Bulk.Apart(bulk, o, 12); if (v.sqrMagnitude > by.sqrMagnitude) by = v; } by = Vector3.ClampMagnitude(by, dt * 9); aside += by; at += by; float front = Waves.Height(at.x + way.x * 55, at.z + way.z * 55), back = Waves.Height(at.x - way.x * 55, at.z - way.z * 55), beam = Waves.Height(at.x + way.z * 9, at.z - way.x * 9) - Waves.Height(at.x - way.z * 9, at.z + way.x * 9);
        heave = Mathf.Lerp(heave, (front + back) * .4f, 1 - Mathf.Exp(-dt * 1.2f)); at.y = heave; t.position = at; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way) * Quaternion.Euler(Mathf.Atan2(back - front, 110) * Mathf.Rad2Deg * 1.2f, 0, Mathf.Clamp(beam * 1.2f, -4, 4)), speed > 14 ? 1 : 1 - Mathf.Exp(-dt * 2));
        for (puff += dt * (stage == 1 ? 9 : 3.5f); puff > 1; puff--) effects.Smoke(t.TransformPoint(0, maker.top + 30, 2), new Vector3(Random.Range(-1f, 1f) + 1.5f, Random.Range(4f, 7f), Random.Range(-1f, 1f)) + way * speed * .5f, Random.Range(3f, 5.5f), Random.Range(5f, 9f));
        if (speed > 5 && (spray += dt * 24) > 1) for (; spray > 1; spray--) for (int s = -1; s <= 1; s += 2) effects.Bow(t.TransformPoint(new Vector3(s * Random.Range(1f, 4f), 0, 84 - Random.Range(2f, 18f))), t.right * s * Random.Range(2f, 5f) + way * speed * .5f);
        if (speed > 4 && (rail -= dt) < 0) { rail = 1.6f; effects.Boil(t.TransformPoint(0, 0, -84), 17, .7f, 9); }
        if (!done && stage == 2 && crowd.AllSafe) { done = true; Say(2, 9); Sounds.Play("Horn_Other", t.position, 1.2f, .8f); effects.Whistle(t.TransformPoint(0, 38, 4)); }
    }
    float rail;
    Vector3 aside;
    /// How much of her way in is not free water: pier, land, other ships.
    float Blocked(float s, float d) { int n = 0; Vector3 f = ship.FlatDir(0, d), r = ship.FlatDir(12, 0), end = ship.Flat(s * Aside, 8); Bulk.One hit; for (float x = Vessel.Beam + 5; x < Aside; x += 8) for (int q = -60; q <= 60; q += 60) if (Port.Solid(ship.Flat(s * x, q))) n += 4; for (float k = -90; k < Away; k += 30) for (int q = -1; q <= 1; q++) { Vector3 p = end - f * k + r * q; if (Port.Solid(p)) n += 3; else { Bulk.Out(p, 14, out hit, bulk); if (hit != null) n++; } } return n; }
    /// How much free water there is on that side.
    int Open(float s) { int n = 0; for (int z = -90; z <= 90; z += 45) for (int x = (int)Vessel.Beam + 26; x <= Vessel.Beam + 176; x += 30) if (!Port.Solid(ship.Flat(s * x, z))) n++; return n; }
    /// Rope ladders down her side, one for every place.
    void Ladders()
    {
        if (ladders) Destroy(ladders.gameObject); var v = new List<Vector3>(); var q = new List<int>(); System.Action<Vector3, Vector3, float> bar = (a, b, r) => { Vector3 s = Vector3.Cross(b - a, Vector3.right).normalized * r, o = Vector3.Cross(b - a, s).normalized * r; int k = v.Count; foreach (var d in new[] { s, o, -s, -o }) { v.Add(a + d); v.Add(b + d); } for (int i = 0; i < 4; i++) { int m = k + i * 2, n = k + (i + 1) % 4 * 2; q.AddRange(new[] { m, n, m + 1, m + 1, n, n + 1 }); } };
        for (int i = 0; i < Slots; i++) { float z = SlotZ(i), u = z / maker.p.Half; System.Func<float, float, Vector3> p = (y, s) => new Vector3(Lee * (maker.Wide(u, y) + .16f), y, z + s * .28f); float top = maker.DeckY(u) + .4f; for (float y = -.6f; y < top; y += .42f) { bar(p(y, -1), p(y, 1), .045f); for (int s = -1; s <= 1; s += 2) bar(p(y, s), p(Mathf.Min(top, y + .42f), s), .03f); } }
        var mesh = new Mesh { name = "Ladders" }; mesh.SetVertices(v); mesh.SetTriangles(q, 0); mesh.SetUVs(0, new Vector2[v.Count]); mesh.RecalculateNormals(); var g = new GameObject("Ladders"); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = crowd.rope; ladders = g.transform; ladders.SetParent(t, false);
    }

    /// Rockets climb with a trail, burst and rain white stars.
    void Fly(float dt)
    {
        foreach (var r in sky)
        {
            if (!r.live) continue; r.left -= dt; r.v += Vector3.down * 13 * dt; r.at += r.v * dt; effects.Star(r.at, Vector3.down * 4, .9f, .9f, new Color32(255, 236, 190, 255), 2);
            if (r.left > 0) continue; r.live = false; Sounds.Play("Rocket_Burst", r.at, 1.1f); effects.Burst(r.at);
        }
    }
}

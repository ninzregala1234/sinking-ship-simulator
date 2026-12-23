using UnityEngine;

/// She grazes an iceberg: it slides along her side, pops the seams open one after another, and drops ice on the deck.
public class Iceberg : Attack
{
    public GameObject model, chunk; public float reach = 30;           // how far the ice sticks out to each side at the water
    Transform berg; bool live; float side, age, wait, total, z0, zEnd, x, z, startX, startZ, white, ice; int hits; Sinking.Hole[] seams = new Sinking.Hole[2];
    class Lump { public Transform t; public Vector3 at, v; public bool live, rest; public float spin; }
    readonly Lump[] lumps = new Lump[34]; int next;

    void Awake()
    {
        bulk = Bulk.Add("iceberg", this, reach, k => Mathf.Sqrt(Mathf.Max(0, reach * reach - k * k)) - 1.5f); berg = Instantiate(model, transform).transform; berg.gameObject.SetActive(false); model.SetActive(false);
        for (int i = 0; i < lumps.Length; i++) { lumps[i] = new Lump { t = Instantiate(chunk, transform).transform }; lumps[i].t.gameObject.SetActive(false); } chunk.SetActive(false);
    }
    Bulk.One bulk; void LateUpdate() { bulk.on = live && age > 1; bulk.loose = left; bulk.at = berg.position; bulk.yaw = 0; }
    bool left; Vector3 w;
    /// Free water where the ice comes down and slides along her.
    bool Way(float s, float z) { float x = s * (ShipMap.Half(0, z) + reach); return Bulk.Free(ship.Flat(x, Mathf.Min(z + 120, Vessel.Half + 60)), ship.Flat(x, Mathf.Max(z - 96, -Vessel.Half * .925f)), reach - 4, bulk, ship.bulk); }
    float Rel { get { return Mathf.Max(6, ship.Velocity.magnitude); } }        // when she lies still, the ice drifts along her
    float Contact(float at) { return side * (ShipMap.Half(1, Mathf.Clamp(at, -.97f * Vessel.Half, .97f * Vessel.Half)) + reach - 1.2f); }

    public override bool Launch(Vector3 at, bool onShip, float s)
    {
        if (live && z > zEnd) return false; if (onShip && !Way(s, at.z)) { s = -s; if (!Way(s, at.z)) return false; } left = false; side = s; float half = ShipMap.Half(0, at.z);
        if (onShip) { total = 9; z0 = Mathf.Clamp(at.z, -.46f * Vessel.Half, .836f * Vessel.Half); startZ = z0 + Rel * total; startX = side * (half + reach + 42); }
        else { startX = side * Mathf.Max(Mathf.Abs(at.x), half + reach + 8); startZ = at.z; total = Mathf.Clamp(Mathf.Max((Mathf.Abs(startX) - half - reach) / 7, (at.z - .836f * Vessel.Half) / (Rel + 4)), 3, 15); z0 = Mathf.Clamp(startZ - Rel * total, -.46f * Vessel.Half, .836f * Vessel.Half); }
        if (!AtWater(z0)) return false;
        zEnd = Mathf.Max(z0 - 96, -.925f * Vessel.Half); wait = total; age = 0; hits = 0; white = 0; seams[0] = seams[1] = null; live = true; x = startX; z = startZ; berg.gameObject.SetActive(true); berg.localRotation = Quaternion.Euler(0, ship.Heading + (side > 0 ? 180 : 0), 0); Put(); return true;
    }

    void Put()
    {
        Vector3 p = left ? w : ship.Flat(x, z); p.y = Mathf.Lerp(-58, 0, Smooth(age / 1.8f)) + Waves.Height(p.x, p.z) * .25f; berg.position = p;      // comes up out of the sea where you put it
    }

    void Update()
    {
        float dt = Time.deltaTime; Fall(dt); if (!live) return; age += dt;
        if (wait > 0)
        {
            wait -= dt; float f = 1 - Mathf.Clamp01(wait / total); z = Mathf.Lerp(startZ, z0, f); x = Mathf.Lerp(startX, Contact(z0), f);
            if (wait <= 0) { Sounds.Play("Crash", ship.transform.position, .6f, .7f); OrbitCamera.shake = .8f; ship.Knock(-side * 1.6f, 0); }
        }
        else if (z > zEnd)
        {
            float was = z; z -= Rel * dt; x = Mathf.Lerp(x, Contact(z), 1 - Mathf.Exp(-dt * 3)); float cut = z0 - z;
            for (int i = 0; i < 2; i++)
            {
                float mid = z0 - 24 - i * 48; if (cut < i * 48 || mid < -.836f * Vessel.Half) continue;
                if (seams[i] == null && hits == i) { hits++; float low = Mathf.Clamp(ship.flood.Depth(mid) - Flood.Keel + (i == 0 ? 2.3f : 1.8f), -5, 5); seams[i] = ship.Scraped(new Vector3(side * ShipMap.Half(low, mid), low, mid), side); }
                if (seams[i] != null) seams[i].cut = Mathf.Clamp01((cut - i * 48) / 48);
            }
            Vector3 at = ship.Flat(side * ShipMap.Half(1, z), z); at.y = Waves.Height(at.x, at.z) + 1.5f; Vector3 outward = ship.transform.right * side; effects.Scrape(at, outward, ship.Velocity * .4f, dt); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .42f);
            for (ice += dt * 3.6f; ice > 1; ice--) Drop();
        }
        else
        {
            if (!left) { left = true; w = ship.Flat(x, z); } Vector3 out_ = w - ship.Flat(side * ShipMap.Half(0, Mathf.Clamp(z, -Vessel.Half + 4, Vessel.Half - 4)), z); w += ship.FlatDir(side, -.6f) * dt * (out_.magnitude < reach + 26 ? 1.5f : .15f);       // she sails on, the ice stays behind
            bulk.at = w; Vector3 by = Port.Push(w, 0, reach, bulk.wide); foreach (var o in Bulk.all) if (o != bulk && o.loose) { Vector3 v = Bulk.Apart(bulk, o, .5f); if (v == Vector3.zero) continue; if (o == ship.bulk) ship.Bump(dt, v, w); if (v.sqrMagnitude > by.sqrMagnitude) by = v; } w += Vector3.ClampMagnitude(by, dt * 16);
            Vector3 l = ship.ToFlat(w); x = l.x; z = Mathf.Min(l.z, zEnd); if ((w - ship.transform.position).sqrMagnitude > 1000000 * Vessel.Large * Vessel.Large) { live = false; berg.gameObject.SetActive(false); return; } }
        Put(); berg.Rotate(0, dt * (wait > 0 ? 0 : side * .5f), 0);
        if (age > .2f && (white -= dt) < 0) { white = age < 2 ? .5f : 7; effects.Boil(berg.position, reach * 1.55f, age < 2 ? .9f : .45f, age < 2 ? 5 : 11); if (age < 2) for (int i = 0; i < 5; i++) { float a = Random.value * 6.28f; effects.Splash(berg.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * reach, .9f); } }
    }

    /// Ice breaks off above and falls on her deck, or past it into the sea.
    void Drop()
    {
        var l = lumps[next++ % lumps.Length]; float zz = z + Random.Range(-14f, 14f); l.at = new Vector3(side * (ShipMap.Half(8, zz) + Random.Range(0f, 5f)), Random.Range(20f, 32f), zz);
        l.v = new Vector3(-side * Random.Range(2f, 8.5f), Random.Range(-3f, 3f), Random.Range(-3f, 3f)); l.live = true; l.rest = false; l.spin = Random.Range(60f, 260f); l.t.localScale = Vector3.one * Random.Range(.45f, 1.7f); l.t.SetParent(ship.Body(l.at.z), false); l.t.localRotation = Random.rotation; l.t.localPosition = l.at; l.t.gameObject.SetActive(true);
        effects.Frost(ship.World(l.at), ship.Velocity * .5f);
    }

    void Fall(float dt)
    {
        foreach (var l in lumps)
        {
            if (!l.live) continue; Vector3 w = l.t.position; float sea = Waves.Height(w.x, w.z);
            if (w.y < sea) { if (!l.rest) effects.Splash(w, .3f); l.live = false; l.t.gameObject.SetActive(false); continue; }
            if (l.rest) continue;
            l.v += Vector3.down * 9.8f * dt; l.at += l.v * dt; l.t.localPosition = l.at; l.t.Rotate(l.spin * dt, l.spin * .6f * dt, 0);
            if (Mathf.Abs(l.at.x) > ShipMap.Half(8, l.at.z) - .5f && l.at.y > 8) continue;
            float deck = ShipMap.Deck(l.at.x, l.at.z); if (l.at.y > deck + l.t.localScale.x * .5f || deck < 5) continue;
            if (l.v.y < -5) { l.v = new Vector3(l.v.x * .45f + Random.Range(-1f, 1f), -l.v.y * .22f, l.v.z * .5f + Random.Range(-1f, 1f)); l.at.y = deck + l.t.localScale.x * .5f; effects.Frost(w, ship.Velocity); }
            else { l.rest = true; l.at.y = deck + l.t.localScale.x * .35f; l.t.localPosition = l.at; }
        }
    }

    public override bool Mark(out Vector3 world) { world = live && wait > 0 ? ship.World(new Vector3(side * ShipMap.Half(2, z0), 2, z0)) : Vector3.zero; return live && wait > 0; }
    public override void Clear() { live = false; berg.gameObject.SetActive(false); foreach (var l in lumps) { l.live = false; l.t.SetParent(transform, false); l.t.gameObject.SetActive(false); } }
}

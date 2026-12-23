using UnityEngine;

/// A cargo ship steams in from the side you pick, drives her bow deep into the liner, sticks, then backs away with a crushed bow.
public class Ram : Attack
{
    public GameObject model; public float length = 118, stem = 63.4f;           // stem: how far her bow is in front of her middle
    Transform t; Mesh whole; MeshFilter shape; float side, z, off, hold, speed, spray, heave; int stage; Vector3 at, way;      // stage 0 away, 1 coming, 2 cutting in, 3 stuck, 4 backing, 5 left behind
    const float Deep = 7;

    Bulk.One bulk; void LateUpdate() { bulk.on = stage > 0; bulk.loose = stage < 2 || stage > 4 || off > 1; bulk.at = t.position; bulk.yaw = t.eulerAngles.y; }
    void Awake() { t = Instantiate(model, transform).transform; float w = model.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x; bulk = Bulk.Add("ramming ship", this, stem, k => w * Mathf.Pow(Mathf.Clamp01((1 - Mathf.Abs(k) / stem) * 3), .6f)); model.SetActive(false); shape = t.GetComponent<MeshFilter>(); whole = shape.sharedMesh; t.gameObject.SetActive(false); }

    public override bool Launch(Vector3 at0, bool onShip, float s)
    {
        if (!onShip || (stage > 0 && stage < 5)) return false; float to = Mathf.Clamp(at0.z, -.776f * Vessel.Half, .73f * Vessel.Half); if (!AtWater(to)) return false; if (!Way(s, to)) { s = -s; if (!Way(s, to)) return false; }
        side = s; z = to; off = 205; speed = 19; stage = 1; if (shape.sharedMesh != whole) { Destroy(shape.sharedMesh); shape.sharedMesh = whole; } t.gameObject.SetActive(true); Put(0); Sounds.Play("Horn_Other", at, 1.2f, 1, .6f); return true;
    }

    /// Free water all the way in from that side.
    bool Way(float s, float z) { Vector3 hull = ship.Flat(s * (ShipMap.Half(6, z) + 14), z); return Bulk.Free(hull, hull + ship.FlatDir(s, -.16f).normalized * 330, 10, bulk, ship.bulk); }
    /// Her place while she belongs to the liner's frame: bow point at "off" metres outside the hull.
    void Put(float dt)
    {
        if (stage < 5)
        {
            Vector3 right = ship.FlatDir(side, 0), ahead = ship.FlatDir(0, 1); way = (-right + ahead * .16f * Mathf.Clamp01(off / 40)).normalized;      // aims a little ahead, straightens before she hits
            Vector3 hull = ship.Flat(side * ShipMap.Half(6, z), z); at = hull + right * off - way * stem;
        }
        else at += way * speed * dt;
        float front = Waves.Height(at.x + way.x * 40, at.z + way.z * 40), back = Waves.Height(at.x - way.x * 40, at.z - way.z * 40), beam = Waves.Height(at.x + way.z * 7, at.z - way.x * 7) - Waves.Height(at.x - way.z * 7, at.z + way.x * 7);
        heave = Mathf.Lerp(heave, (front + back) * .5f, dt > 0 ? 1 - Mathf.Exp(-dt * 1.4f) : 1); float dip = Mathf.Atan2(back - front, 80) * Mathf.Rad2Deg * 1.3f + (stage == 2 || stage == 3 ? -1.2f : 0);
        t.position = new Vector3(at.x, heave, at.z); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way) * Quaternion.Euler(dip, 0, Mathf.Clamp(beam * 1.6f, -5, 5)), dt > 0 ? 1 - Mathf.Exp(-dt * 2.5f) : 1);
    }

    void Update()
    {
        if (stage == 0) return; float dt = Time.deltaTime; Vector3 right = ship.FlatDir(side, 0);
        if (stage == 1) { off -= speed * dt; if (off <= 0) Strike(); }
        else if (stage == 2)
        {
            speed = Mathf.Max(1.2f, speed - 24 * dt); off -= speed * dt; Vector3 lip = ship.World(new Vector3(side * ShipMap.Half(6, z), Random.Range(-1f, 9f), z + Random.Range(-4f, 4f))); effects.Grind(lip, right, ship.Velocity, dt);
            if (off < -Deep) { stage = 3; hold = 3.2f; }
        }
        else if (stage == 3) { hold -= dt; if (hold < 1.5f) effects.Grind(ship.World(new Vector3(side * ShipMap.Half(6, z), Random.Range(-1f, 8f), z + Random.Range(-4f, 4f))), right, ship.Velocity, dt * .3f); if (hold < 0) { stage = 4; speed = 0; } }
        else if (stage == 4) { speed = Mathf.Min(5.5f, speed + 1.1f * dt); off += speed * dt; if (off > 62) { stage = 5; speed = -3; } }
        else { speed = Mathf.MoveTowards(speed, 0, .25f * dt); }
        if (stage == 4 && off > 14) { Bulk.One hit; Vector3 stern = at - way * stem; Bulk.Out(stern, 16, out hit, bulk); if (Port.Solid(stern - way * 12) || hit != null && hit != ship.bulk) { stage = 5; speed = 0; } }       // no more room behind her
        if (stage == 5) { Vector3 by = Port.Push(at, bulk.yaw, stem, bulk.wide); foreach (var o in Bulk.all) if (o != bulk && o.loose) { Vector3 v = Bulk.Apart(bulk, o, .5f); if (v == Vector3.zero) continue; if (o == ship.bulk) ship.Bump(dt, v, at); if (v.sqrMagnitude > by.sqrMagnitude) by = v; } if (by != Vector3.zero) { speed = 0; at += Vector3.ClampMagnitude(by, dt * 16); } }
        Put(dt);
        if (stage < 3 && (spray += dt * 26) > 1)                                                             // white water at her bow, wash behind her
        {
            for (; spray > 1; spray--) for (int s = -1; s <= 1; s += 2) effects.Bow(t.TransformPoint(new Vector3(s * Random.Range(1f, 4.5f), 0, stem - Random.Range(4f, 18f))), t.right * s * Random.Range(2f, 6f) + way * 9);
            if ((hold -= dt) < 0) { hold = 1.1f; Vector3 stern = t.TransformPoint(0, 0, -length * .5f); effects.Boil(stern, 15, .75f, 9); }
        }
    }

    void Strike()
    {
        stage = 2; speed = 16; Sounds.Play("Groan_3", at, 1, 1.1f, 1.2f); ship.Rammed(new Vector3(side * ShipMap.Half(8, z), Vessel.Edge, z), side); ship.Knock(-side * 6.5f, .4f); OrbitCamera.shake = 1.25f; Crush();
        Vector3 right = ship.FlatDir(side, 0), hit = ship.World(new Vector3(side * ShipMap.Half(6, z), 5, z)); effects.Crash(hit, right, ship.Velocity); Vector3 sea = hit; effects.Splash(sea + ship.FlatDir(0, 1) * 5, 1.3f); effects.Splash(sea - ship.FlatDir(0, 1) * 5, 1.3f);
    }

    /// Her own bow does not get away with it: the first metres fold up.
    void Crush()
    {
        var m = Instantiate(whole); var v = m.vertices; const float Keep = 8.5f;
        for (int i = 0; i < v.Length; i++)
        {
            float top = Mathf.Clamp01((v[i].y + 6) / 14), from = stem - Keep - 3 * (1 - top), over = v[i].z - from; if (over <= 0) continue;
            float n = Mathf.PerlinNoise(v[i].y * .55f + 9, over * .35f) - .5f, m2 = Mathf.PerlinNoise(v[i].y * 1.3f + 3, v[i].x * .4f + over) - .5f; v[i].z = from + over * .45f + n * 2.6f; v[i].x += (n * 2.4f + m2 * 1.8f) * Mathf.Clamp01(over / 3); v[i].y += m2 * .9f * Mathf.Clamp01(over / 3);
        }
        m.vertices = v; m.RecalculateNormals(); shape.sharedMesh = m;
    }

    public override bool Mark(out Vector3 world) { bool on = stage == 1; world = on ? ship.World(new Vector3(side * ShipMap.Half(5, z), 5, z)) : Vector3.zero; return on; }
    public override void Clear() { stage = 0; hold = 0; t.gameObject.SetActive(false); }
}

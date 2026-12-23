using UnityEngine;

/// One giant wave, higher than her funnels. With her bow (or stern) to it she can live through it.
/// On her side it rolls her far over, breaks her open, and can take funnels, boats and people.
public class Rogue : BigSea
{
    float left, high, blow, windward, dim; bool on, hit, tsunami; Vector2 way; Waves.Giant g; public bool Coming { get { return on && !hit; } } public bool On { get { return on; } }
    /// What happened, for the tests: how far she lay across it.
    public float Across { get; private set; }

    public override bool Launch(Vector3 at, bool onShip, float side)
    {
        if (on || !Afloat(ship) || ship.Held) return false; if (Port.Near(ship.transform.position)) { Come(Port.Landward, 24, 26, false, "Big wave! It comes in from the sea"); return true; }
        float a = Random.Range(55f, 78f) * Mathf.Deg2Rad; Vector3 from = ship.FlatDir(-side * Mathf.Sin(a), Mathf.Cos(a)); Come(new Vector2(-from.x, -from.z).normalized, Mathf.Clamp(Vessel.High * 1.5f, 36, 72), 40, false, "Rogue wave! Turn the bow into it"); return true;
    }
    /// way: where it goes. seconds: until it reaches her.
    public void Come(Vector2 way_, float tall, float seconds, bool tsunami_, string words)
    {
        way = way_; high = tall; left = seconds; tsunami = tsunami_; on = true; hit = false; blow = 0; dim = 1; Across = -1; Notice.Say(words, seconds); Sounds.Play("Horn", ship.transform.position, 1.2f);
        g = new Waves.Giant { way = way, front = tall * .73f, back = tall * (tsunami ? 3 : 1.42f), curl = tall * .22f, trough = tall * .18f, wide = tsunami ? 0 : Mathf.Max(460, Vessel.Half * 3.4f), foam = tsunami ? 1.8f : 1 }; Follow(); Waves.giant = g;
    }
    const float Speed = 19;
    void Follow() { Vector3 p = ship.Middle; g.at = p.x * way.x + p.z * way.y - Speed * left; g.middle = -p.x * way.y + p.z * way.x; g.high = high * Mathf.Lerp(.5f, 1, Smooth((38 - left) / 24)); }

    void Update()
    {
        if (!on) return; float dt = Time.deltaTime; if (dt <= 0) return; if (storm && !Typhoon.Blowing) storm.Hold(hit && g.at > 0 && left < -14 ? 0 : .42f, false);
        Watch(left > -13, dt); left -= dt; if (left > 3) Follow(); else { g.at += Speed * dt; if (left < -9) dim = Mathf.MoveTowards(dim, 0, dt / 14); g.high = high * Smooth(dim); }
        Vector3 p = ship.Middle; float gap = p.x * way.x + p.z * way.y - g.at; if (gap < 700) { CrestSpray(150, high / 60 * .8f, 420); Sounds.Level("Sea", Mathf.Clamp01(1.2f - Mathf.Abs(gap) / 600)); Sounds.Level("Flood", Mathf.Clamp01(1 - Mathf.Abs(gap) / 260)); }
        if (gap < 160 && gap > -80) OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .35f);
        if (!hit && gap < Mathf.Lerp(g.front * .9f, Vessel.Half * .9f + g.front * .5f, 1 - Beam(way))) Strike();
        if (blow > 0) { blow -= dt; if (Across > .35f) SideSpray(190, windward, way); else BowSpray(190, Vector3.Dot(ship.FlatDir(0, 1), new Vector3(way.x, 0, way.y)) < 0 ? 1 : -1, Vector3.zero); }
        if (dim <= 0) End();
    }
    void Strike()
    {
        hit = true; if (!Afloat(ship)) return; float a = Across = Beam(way); windward = From(way); blow = 2.6f; Vector3 at = ship.Flat(windward * Vessel.Beam, 0); Sounds.Play("Blast_Water", at, 1.6f, .7f); Sounds.Play("Splash", at, 1.4f, .6f); OrbitCamera.shake = 1.4f; float strong = Mathf.Clamp01(high / 40);
        if (a > .55f)
        {
            float hard = Mathf.InverseLerp(.4f, .95f, a) * strong; Sounds.Play("Crash", at, 1.3f, .75f, .3f); Sounds.Play("Groan_1", at, 1.2f, 1, 1.4f); ship.Knock(-windward * 14 * hard, 0); ship.Stove(windward, Mathf.Lerp(.5f, 1, hard), high > 30); if (ship.crowd) ship.crowd.Sweep(-windward, .14f * hard);
            Notice.Say(ship.flood.Average > .2f ? "She is going over!" : "Hit on her side! She takes water", 6);
        }
        else if (a > .35f) { ship.flood.Wash(Vessel.Half * .4f, .10f * strong); ship.Smashed(Vessel.Half * .3f, windward); ship.Smashed(-Vessel.Half * .2f, windward); Sounds.Play("Crash", at, .8f, 1, .3f); Notice.Say("Close! Some water came in", 5); }
        else { ship.flood.Wash(Vessel.Half * .7f, .025f * strong); Notice.Say("Well done! She is through it", 5); }
    }
    void End() { Rise(); on = false; if (Waves.giant == g) Waves.giant = null; g = null; }
    public override void Clear() { if (on) { Notice.Hush(); End(); } blow = 0; }
}

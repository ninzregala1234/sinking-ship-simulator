using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// Two players: War against one real person on the same home Wi-Fi, each with a ship or the submarine. The numbers to tune are at the top.
/// Each device sails its own ship and tells the other where she is. Every shot is shown on both. Only the first player's device (Role 0) counts hits and hit points.
/// Messages: H version, ship. S round, place and so on. W round, a shot. A round, wants to fight again.
public partial class War
{
    public const int Version = 1, Sub = 5;
    public static readonly string[] DuelShips = { "orlandowar", "bismarck", "yamato", "iowa", "fletcher", "submarine" };
    static readonly float[] Life = { 30000, 24000, 25000, 23000, 16000, 12000 };       // hit points, in the order of the ships
    const float Apart = 1100, Pace = 1.5f, Bends = 2, TorpFast = 74, AirFor = 45, Deep = -14, Every = .08f, Silence = 25;    // apart: how far from each other they start. pace, bends: how much faster they sail and turn than in the Sandbox. airFor: seconds under water. every: seconds between two messages. silence: seconds without a word before a player counts as gone

    public static bool Duel; public static int Mine_, His, Role, Round_;
    static bool SubMine { get { return Duel && Mine_ == Sub; } }
    static ShipPlan boat;
    /// The submarine you sail. The ship under it is a small one that is not shown; it only floats and steers.
    public static ShipPlan Boat { get { if (boat == null) { boat = JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(Ships.Get("fletcher"))); boat.id = "submarine"; boat.name = "Submarine"; boat.length = 92; boat.beam = 9.2f; boat.speed = 11; boat.about = "92 m. Few hit points, but she can hide under water."; } return boat; } }
    public static ShipPlan DuelPlan(int i) { return i == Sub ? Boat : Ships.Get(DuelShips[i]); }
    public static void BeginDuel(int mine, int his, int role) { On = Duel = true; Mine_ = mine; His = his; Role = role; Round_ = 0; Allies = 0; Wave = 0; healed = -1; Record = false; System.Array.Clear(up, 0, up.Length); Ships.Borrow(DuelPlan(mine)); MainMenu.Open = false; Fleet.Again(); }

    Foe rival; ShipMaker.Placed hisCannon; readonly List<ShipMaker.Placed> hisGuns = new List<ShipMaker.Placed>(); Vector3 net; float netYaw, netSpeed, netTurn, netDip, netNose, hisRudder, heard, tell, tank = AirFor, sunk = -1, unders; int over; bool here, wantDown, meAgain, himAgain; Text askLine;       // over: 0 fighting, 1 won, 2 lost, 3 he left, 4 no line
    static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); } static string N(float f) { return Mathf.RoundToInt(f * 10).ToString(CultureInfo.InvariantCulture); }

    void DuelStart()
    {
        Vector3 mid = Sinking.FarOut; float s = Role == 0 ? -1 : 1; Vessel.Cruise *= Pace; Sinking.Nimble = Bends; ship.Carry(mid + Vector3.right * s * Apart * .5f, Role == 0 ? 40 : 220);
        rival = new Foe(Foe.Kind.Rival, His, transform, paint, beam); rival.name = DuelPlan(His).name; rival.hp = rival.most = Life[His]; rival.at = net = mid - Vector3.right * s * Apart * .5f; rival.yaw = netYaw = Role == 0 ? 220 : 40; foes.Add(rival); all.Add(rival); rival.Place(1); foreach (var g in rival.guns) if (g.gun.laser) hisCannon = g; else hisGuns.Add(g);
        if (SubMine)
        {
            ship.crowd.enabled = false; foreach (var r in ship.GetComponentsInChildren<Renderer>(true)) r.enabled = false; var b = new GameObject("Submarine").transform; b.SetParent(ship.transform, false); b.localPosition = Vector3.down * 1.5f; b.gameObject.AddComponent<MeshFilter>().sharedMesh = Foe.Shape(Foe.Kind.Submarine, 1); b.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint; turrets.Clear(); cannon = null; cam.distance = 250; cam.tilt = 13;
        }
        cam.yaw = (Role == 0 ? 90 : 270) + (Mine_ == 0 ? 24 : 16); cam.Jump(); Stage = 0; Arrange(); Note("Waiting for the other ship", 60, false);
    }
    static bool Has(int w) { return !Duel || w != Minigun && (Mine_ != Sub || w == Torpedo || w == Guns || w == Rockets); }
    /// Only the weapons she has, side by side.
    void Arrange()
    {
        int n = 0; for (int i = 0; i < 6; i++) if (Has(i)) n++; int rows = (n + 2) / 3, k = 0; list.sizeDelta = V(364, rows * 118 + 16); list.anchoredPosition = V(-390, 150 + rows * 59 + 8); for (int i = 0; i < 6; i++) { picks[i].gameObject.SetActive(Has(i)); if (!Has(i)) continue; picks[i].rectTransform.anchoredPosition = V((k % 3 - 1) * 114, (rows - 1) * 59 - k / 3 * 118); k++; } Pick(SubMine ? Torpedo : Laser);
    }

    // ---- what the other device says
    void Listen()
    {
        for (string t = Wire.Next(); t != ""; t = Wire.Next())
        {
            try { Hear(t); } catch (System.Exception e) { if (!(e is System.FormatException || e is System.IndexOutOfRangeException || e is System.OverflowException)) throw; }       // a broken message is skipped
        }
        if (over > 2) return; if (Wire.State != Wire.Up) Gone(4); else if (heard > Silence) Gone(3);
    }
    void Hear(string t)
    {
        if (t == "L") { Gone(3); return; } if (t.Length < 2) return; var a = t.Substring(1).Split(','); if (t[0] != 'S' && t[0] != 'W' && t[0] != 'A' || int.Parse(a[0]) != Round_) return;
        if (t[0] == 'A') { himAgain = true; Ask(); return; }
        if (t[0] == 'W') { int w = int.Parse(a[1]); if (w < 0 || w > 5 || over > 0) return; Shoot(false, w, int.Parse(a[2]), new Vector4(F(a[3]), F(a[4]), F(a[5]), F(a[6])) * .1f); return; }
        net = new Vector3(F(a[1]) * .1f, 0, F(a[2]) * .1f); netYaw = F(a[3]) * .1f; netSpeed = F(a[4]) * .1f; netTurn = F(a[5]) * .1f; netDip = F(a[6]) * .1f; netNose = F(a[7]) * .1f; hisRudder = F(a[8]) * .01f; rival.under = a[9] == "1"; heard = 0;
        if (!here) { here = true; stage = 0; Snap(); Note("Get ready", 3, false); }
        if (Role == 1 && over == 0) { float own = F(a[11]); rival.hp = F(a[10]); hp = own; if (own <= 0) Finish(false); else if (rival.hp <= 0) Finish(true); }
    }
    void Snap() { rival.at = net; rival.yaw = netYaw; rival.deep = netDip; }
    void Tell(float dt)
    {
        if ((tell -= dt) > 0) return; tell = Every; string s = "S" + Round_ + "," + N(ship.transform.position.x) + "," + N(ship.transform.position.z) + "," + N(Mathf.DeltaAngle(0, ship.Heading)) + "," + N(Vector3.Dot(ship.Velocity, ship.FlatDir(0, 1))) + "," + N(ship.TurnRate) + "," + N(ship.dip) + "," + N(ship.nose) + "," + Mathf.RoundToInt(ship.rudder * 100) + "," + (Dived ? 1 : 0);
        if (Role == 0) s += "," + Mathf.CeilToInt(hp) + "," + Mathf.CeilToInt(rival.hp); Wire.Send(s);
    }

    // ---- shots. Both devices do the same sum with the same seed
    float Slow(int w) { return Reload[w] * (SubMine && w == Torpedo ? .6f : 1) * Quick; }
    static float Chance(float half, float rudder) { return Mathf.Clamp(.4f + half / 350 * .35f, .4f, .75f) * (1 - .35f * Mathf.Abs(rudder)); }
    bool DuelFire(int w)
    {
        if (Stage != 1 || ready[w] > 0 || !Has(w) || !SubMine && dipping >= 0) return false; if (SubMine && Dived && w != Torpedo) { if (!auto) Note("Only torpedoes work under water", 1.6f, false); ready[w] = .4f; pending = 0; return false; }
        var f = Best(w); if (f == null) { if (!auto) Note(DuelWhy(w), 1.6f, false); ready[w] = .4f; pending = 0; return false; } if (w == Laser && cannon != null && !Foe.Aim(cannon, f.Heart, 0)) return false;
        Vector4 q = Vector4.zero; if (w == Torpedo)
        {
            Vector3 l = ship.ToFlat(f.at); float s = l.x >= 0 ? 1 : -1, z = Mathf.Clamp(l.z / Vessel.Half, -.5f, .6f) * Vessel.Half * .8f; Vector3 from = ship.Flat(s * (ShipMap.Half(0, z) + 8), z), to = f.at; for (int i = 0; i < 3; i++) to = f.at + f.Velocity * (to - from).magnitude / TorpFast; q = new Vector4(from.x, from.z, to.x, to.z);
        }
        else if (w == Depth) { Vector3 to = f.at + f.Velocity * 2.6f; q = new Vector4(to.x, to.z, 0, 0); }
        int seed = Random.Range(1, 1000000); Shoot(true, w, seed, q); Wire.Send("W" + Round_ + "," + w + "," + seed + "," + N(q.x) + "," + N(q.y) + "," + N(q.z) + "," + N(q.w)); ready[w] = Slow(w); return true;
    }
    string DuelWhy(int w) { return w == Depth ? His == Sub ? "Depth bombs only reach " + Range[Depth].ToString("N0", Plain) + " m" : "Depth bombs only work on a submarine" : rival.Hidden ? His == Sub ? "Submarine under water. Use Torpedo or Depth bomb" : "The other ship is under water" : w == Laser && !Ahead(rival) ? "The laser cannot shoot backwards. Turn the ship" : "The other ship is too far away. Sail closer"; }
    void Shoot(bool mine, int w, int seed, Vector4 q)
    {
        var r = new System.Random(seed); var f = rival; Foe prey = mine ? f : null; float chance = mine ? Chance(f.half, hisRudder) : Chance(Vessel.Half, ship.rudder); System.Func<float> roll = () => r.NextDouble() < chance ? 2 : -1; System.Func<float, float, float, Vector3> place = (x, y, z) => mine ? ship.World(new Vector3(x, y, z)) : f.t.TransformPoint(new Vector3(x, y, z)); bool sub = mine ? SubMine : His == Sub; Vector3 to = mine ? f.Heart : ship.World(new Vector3(0, Vessel.Side + 6, 0));
        switch (w)
        {
            case Laser: Beam(mine ? cannon : hisCannon, mine ? null : f, prey, Damage[0], 1.1f, 20 + (mine ? Vessel.Beam : f.bulk.wide(0)) * .36f); if (mine) OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .35f); break;
            case Guns: { var g = mine ? turrets : hisGuns; float big = mine ? .3f + 1.4f * grand : f.half > 60 ? 1.4f : .7f; for (int i = 0; i < 6; i++) { Vector3 from = g.Count > 0 ? Foe.Mouth(g[i % g.Count]) : place(0, 8, 24); if (i < Mathf.Max(1, g.Count)) effects.Muzzle(from, (to - from).normalized + Vector3.up * .2f, big); Throw(0, from, prey, mine, Damage[1] / 6, roll(), 420, .08f, i * .09f); } Sounds.Play("War_Gun", mine ? ship.transform.position : f.at, 1.2f, .8f); if (mine) OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .45f); break; }
            case Rockets: for (int i = 0; i < 4; i++) { float d = i % 2 * 2 - 1; Vector3 from = sub ? place(d * 2, 8, 12 - i * 2) : mine ? place(d * Vessel.Beam * .35f, Vessel.Bridge.y + 3, Vessel.Bridge.z - 4 - i * 2) : place(d * f.bulk.wide(0) * .35f, f.high * .5f, f.half * .3f - i * 2); Throw(1, from, prey, mine, Damage[2], roll() > 0 || r.NextDouble() < .5 ? 2 : -1, 270, .13f, i * .2f); } if (!mine) Warn("Rockets!", 2); break;
            case Torpedo: Send(new Vector3(q.x, 0, q.y), new Vector3(q.z, 0, q.w), null, mine, Damage[3], TorpFast); if (!mine) Warn("Torpedo from the " + Side(f.at) + (SubMine ? "! Turn" : "! Turn or dive"), 5); break;
            case Depth: for (int i = 0; i < 2; i++) { Vector3 at = new Vector3(q.x + (float)r.NextDouble() * 50 - 25, 0, q.y + (float)r.NextDouble() * 50 - 25), from = mine ? place((i * 2 - 1) * Vessel.Beam * .8f, Vessel.Side + 6, -Vessel.Half * .3f) : place((i * 2 - 1) * f.bulk.wide(0) * .8f, 14, -f.half * .3f); Lob(from, at, mine, i); } Sounds.Play("Rocket", .5f, .7f); if (!mine && SubMine) Warn("Depth bombs! Turn", 2.6f); break;
        }
    }
    void Lob(Vector3 from, Vector3 to, bool mine, int i) { air.Add(new Shell { kind = 3, from = from, at = from, to = to, time = 2.6f, arc = 70, d = Damage[Depth] * .5f, wait = i * .3f, mine = mine, prey = mine ? rival : null }); }
    /// A depth bomb goes off: hurts the submarine it was meant for.
    void Boom(Shell s, Vector3 deep)
    {
        if (s.mine) { if (His == Sub && !rival.Dead) { float far = Mathf.Max(0, (rival.at - deep).magnitude - rival.half * .5f); if (far < 90) Strike(rival, s.d * (1 - far / 180), rival.at); } return; }
        if (SubMine) { float far = Mathf.Max(0, (ship.Middle - deep).magnitude - Vessel.Half * .5f); if (far < 90) Hurt(s.d * (1 - far / 180), ship.Middle, false); }
    }

    // ---- hits: shown on both, counted only by the first player's device
    void DuelHurt(float d, Vector3 where, bool fire)
    {
        flash = .35f; OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, Mathf.Min(1.1f, .2f + d / 1300)); if (fire && burns < 3 && ship.dip == 0 && !SubMine) { Vector3 l = ship.transform.InverseTransformPoint(where); burns++; effects.Burn(ship.Body(l.z), l, 3 + d / 400, 16, true); if (l.y > Vessel.Side - 2) ship.Scorched(l, 6 * Vessel.Big); }
        if (Role != 0 || over > 0) return; hp = Mathf.Max(0, hp - d); if (hp <= 0) Finish(false);
    }
    void DuelStrike(Foe f, float d)
    {
        float k = f.hp / f.most; if (!f.Sub && f.burning < (k < .3f ? 2 : k < .6f ? 1 : 0)) { effects.Burn(f.t, new Vector3(0, f.high * .4f, f.half * (f.burning == 0 ? .2f : -.25f)), Mathf.Min(7, 2.4f + f.half * .02f), 200, true); f.burning++; }
        if (Role != 0 || over > 0) return; f.hp = Mathf.Max(0, f.hp - d); if (f.hp <= 0) Finish(true);
    }
    void Finish(bool won)
    {
        if (over > 0) return; over = won ? 1 : 2; log += (won ? "won" : "lost") + " after " + clock.ToString("F0") + " s, hp " + hp.ToString("F0") + " to " + rival.hp.ToString("F0") + "\n"; Debug.Log("Two players, player " + (Role + 1) + ": " + log); tell = 0; Tell(1);
        if (!won) { if (SubMine) { Stage = 3; stage = 0; sunk = 0; Hold(false); Hush(); effects.Explosion(ship.Middle, Vector3.up, ship.Velocity); OrbitCamera.shake = 1; Sounds.Play("Groan_2", 1); } else Lost(); return; }
        Stage = 2; stage = 0; Hold(false); Hush(); var f = rival; f.hp = 0; f.gone = 0; Marked = null; effects.Bomb(f.Heart, Vector3.up, f.Velocity * .5f); if (f.half > 60) effects.Explosion(f.at + f.Ahead * f.half * .4f, Vector3.right * f.side, f.Velocity * .3f); Sounds.Play("Groan_1", f.at, 1, .9f, .6f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .5f);
    }
    /// The other player is not there any more. In a fight that ends it; after a fight only "Fight again" goes away.
    void Gone(int how) { int was = over; over = how; if (was == 0) { Stage = 2; stage = 0; Hold(false); DuelPage(how == 3 ? "The other player left" : "The connection is lost", how == 3 ? "" : "Is the PC still on, and are you on the home Wi-Fi?", false); } else if (page) DuelPage(was == 1 ? "You won" : "Your ship is lost", how == 3 ? "The other player left" : "The connection is lost", false); else ended = was; }
    int ended;

    void DuelPage(string title, string line, bool again)
    {
        if (page) Destroy(page.gameObject); Hush(); fight.gameObject.SetActive(false); names.gameObject.SetActive(false); helm.gameObject.SetActive(false); page = Sheet("Page", root); Vector2 top = V(.5f, 1); Say(page, title, 52, top, V(0, -112)); askLine = Say(page, line, 23, top, V(0, -162));
        Big("Menu", V(again ? 140 : 0, 96), Panel, Color.white, () => { foreach (var g in harbour.hide) if (g && g.name == "Menu button") g.GetComponent<Button>().onClick.Invoke(); }); if (again) Big("Fight again", V(-140, 96), new Color(.86f, .58f, .13f), Color.white, () => { if (meAgain) return; meAgain = true; Wire.Send("A" + Round_); Ask(); }); Ask();
    }
    void Ask()
    {
        if (over > 2) return; if (meAgain && himAgain) { Round_++; Fleet.Again(); return; } if (askLine) askLine.text = meAgain ? "Waiting for the other player" : himAgain ? "The other player wants to fight again" : askLine.text;
    }

    // ---- diving with the submarine: down as long as there is air
    bool SubDive() { if (Stage > 1 || !wantDown && tank < AirFor * .25f) return false; wantDown = !wantDown; Sounds.Play("Horn", ship.transform.position, .4f, 1.4f); return true; }
    void SubDip(float dt)
    {
        if (sunk >= 0) { sunk += dt; ship.dip -= dt * Mathf.Min(9, sunk * 2.2f); ship.nose = Mathf.MoveTowards(ship.nose, 28, dt * 5); if (sunk < 9 && (bubble -= dt) < 0) { bubble = .12f; effects.Bubbles(ship.Flat(Random.Range(-4f, 4f), Random.Range(-40f, 40f))); if (Random.value < .2f) effects.Boil(ship.Flat(0, Random.Range(-30f, 30f)), 20, .9f, 6); } return; }
        if (wantDown) { tank -= dt; if (tank <= 0) { tank = 0; wantDown = false; Note("Out of air. Coming up", 2.5f, false); } } else if (ship.dip > -3) tank = Mathf.Min(AirFor, tank + dt * 2);
        float was = ship.dip; ship.dip = Mathf.MoveTowards(ship.dip, wantDown ? Deep : 0, dt * 5); ship.nose = Mathf.Lerp(ship.nose, Mathf.Clamp((was - ship.dip) / Mathf.Max(.001f, dt), -5, 5) * 1.4f, 1 - Mathf.Exp(-dt * 3)); Under = true; if (Dived) Shader.SetGlobalFloat("_ShipWash", 0);
        if (Mathf.Abs(was - ship.dip) > .0001f && (bubble -= dt) < 0) { bubble = .1f; effects.Bubbles(ship.Flat(Random.Range(-5f, 5f), Random.Range(-44f, 44f))); }
        var word = diving.transform.parent.Find("Word").GetComponent<Text>(); string s = wantDown ? "Come up" : "Dive"; if (word.text != s) word.text = s;
    }

    // ---- every frame
    void DuelUpdate(float dt)
    {
        heard += Time.unscaledDeltaTime; Listen(); if (!Duel || meAgain && himAgain) return; var f = rival;
        if (here && Stage == 0 && stage > 3) { Stage = 1; clock = 0; Note("Fight", 1.5f, false); Sounds.Play("Horn_Other", .5f, .7f); }
        if (f.Dead)
        {
            f.gone += dt; f.speed *= Mathf.Exp(-dt * .5f); f.at += f.Velocity * dt; if (!f.Finished && (f.spray -= dt) < 0) { f.spray = 1.1f; effects.Boil(f.at + f.Ahead * Random.Range(-.8f, .8f) * f.half, 22 + f.half * .1f, .9f, 7); } if (f.Finished) f.t.gameObject.SetActive(false); else f.Place(dt);
        }
        else if (here)
        {
            // between two messages she goes on the way she went; small mistakes are smoothed out
            float k = 1 - Mathf.Exp(-dt * 6); if (heard < 1.5f) { netYaw += netTurn * dt; net += Quaternion.Euler(0, netYaw, 0) * Vector3.forward * netSpeed * dt; } if ((net - f.at).sqrMagnitude > 200 * 200) Snap(); f.at = Vector3.Lerp(f.at, net, k); f.at.y = 0; f.yaw = Mathf.LerpAngle(f.yaw, netYaw, k); f.speed = netSpeed; f.spin = netTurn; f.deep = Mathf.Lerp(f.deep, netDip, k); f.nose = Mathf.Lerp(f.nose, netNose, k); f.bulk.at = f.at; f.bulk.yaw = f.yaw; f.Place(dt);
            Vector3 me = ship.World(new Vector3(0, Vessel.Side + 6, 0)); foreach (var g in f.guns) Foe.Aim(g, me, dt);
            if (Stage < 2 && !f.Hidden && !Dived) { Vector3 v = Bulk.Apart(ship.bulk, f.bulk, 4); if (v != Vector3.zero) { ship.Carry(ship.transform.position + Vector3.ClampMagnitude(v * .5f, dt * 25), ship.Heading); Sounds.Level("Grind", ship.transform.position, .8f); } }
            if (!f.Hidden && f.speed > 4 && (f.spray += dt * 9) > 1) { f.spray = 0; for (int s = -1; s <= 1; s += 2) { Vector3 side = Quaternion.Euler(0, f.yaw, 0) * Vector3.right * s; effects.Bow(f.at + f.Ahead * f.half * Random.Range(.75f, .97f) + side * 2, side * Random.Range(3f, 7f) + f.Velocity * .5f); } }
        }
        var aim = Best(Laser); if (cannon != null) Foe.Aim(cannon, aim != null ? aim.Heart : ship.World(cannon.gun.at + new Vector3(0, cannon.gun.pivot, 400)), dt); aim = Best(Guns); foreach (var g in turrets) Foe.Aim(g, aim != null ? aim.Heart : ship.World(g.gun.at + new Vector3(0, 3, 400 * g.gun.dir)), dt);
        if (Stage == 1 && (ping -= dt) < 0) { ping = 4.5f; if (f.Hidden) { f.seen = 2.8f; if (ringed < 0) { ringed = 0; Sounds.Play("War_Ping", .5f); } } } f.seen -= dt;
        Fly(dt); Swim(dt); Shine(dt); Dip(dt); if (auto) DuelPlay(dt); Keys(); if (holding) Fire(weapon); Tell(dt);
        if (!page && (over == 1 || over == 2 || ended > 0) && stage > 5.5f) DuelPage((over > 2 ? ended : over) == 1 ? "You won" : "Your ship is lost", over == 3 ? "The other player left" : over == 4 ? "The connection is lost" : over == 1 ? Mathf.CeilToInt(hp).ToString("N0", Plain) + " hit points left" : "The other ship had " + Mathf.CeilToInt(rival.hp).ToString("N0", Plain) + " hit points left", over < 3);
    }

    /// For tests, also from a web page: this side plays by itself.
    public void DuelAuto(string on) { auto = on == "1"; }
    void DuelPlay(float dt)
    {
        if (Stage != 1) return; helm.Turn(Mathf.Sin(Time.time * .2f + Role * 2) * 90); if (SubMine) { if ((unders -= dt) < 0) { unders = Random.Range(9f, 16f); SubDive(); } } else if (danger > 0 && danger < 2.6f && dive <= 0 && Random.value < dt) Dive(); if ((think -= dt) > 0) return; for (int w = 0; w < 6; w++) if (Has(w) && ready[w] <= 0 && Best(w) != null && !(SubMine && Dived && w != Torpedo)) { Pick(w); if (Fire(w)) { think = 1.2f; break; } }
    }
}

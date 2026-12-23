using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Plays Story mode on the sea of Voyage: talk, checkpoints, fog, the SOS, the warships, Bulllen, and the card with points. The words are in Story.cs.
public partial class Voyage
{
    public static void Tell(Story.Mission m, ShipPlan p, bool chart) { On = true; pick = chart; At = m.from; Target = m.to; Story.Layout(Story.Now); Ships.Borrow(p); MainMenu.Open = false; Fleet.Again(); }

    // ---- how far the story is
    List<Vector3> road; float[] roadTo; float roadAt; int beat; bool begun; float flashed; readonly List<float> stopAt = new List<float>(); Material glow;
    public float Part { get { return roadAt / roadTo[roadTo.Length - 1]; } } public int Beat { get { return beat; } } public bool Talking { get { return talking; } } public bool Carded { get { return card; } }
    Vector3 Road(float s) { for (int i = 1; i < road.Count; i++) if (s <= roadTo[i]) return Vector3.Lerp(road[i - 1], road[i], (s - roadTo[i - 1]) / Mathf.Max(.01f, roadTo[i] - roadTo[i - 1])); return road[road.Count - 1]; }
    float Near(Vector3 p, float from, float to, out float far) { float best = 1e18f, at = from; for (float s = Mathf.Max(0, from); s <= Mathf.Min(roadTo[roadTo.Length - 1], to); s += 50) { float d = (Road(s) - p).sqrMagnitude; if (d < best) { best = d; at = s; } } far = Mathf.Sqrt(best); return at; }
    /// The turning points she still has to pass.
    List<Vector3> Rest() { var l = Story.Stops(Story.Now); for (int i = l.Count - 1; i >= 0; i--) if (stopAt[i] < roadAt + 250) l.RemoveAt(i); return l; }

    void TaleStart()
    {
        road = Story.Road(Story.Now); roadTo = new float[road.Count]; for (int i = 1; i < road.Count; i++) roadTo[i] = roadTo[i - 1] + (road[i] - road[i - 1]).magnitude; float f; foreach (var s in Story.Stops(Story.Now)) stopAt.Add(Near(s, 0, 1e9f, out f)); beat = Story.Beats; TaleDraw(); var war = FindFirstObjectByType<War>(FindObjectsInactive.Include); glow = war ? war.glow : null;
        foreach (var b in Story.M.beats) { if (b.what == Story.Do.Warships) Foe.Prepare(Foe.Kind.Warship, 2); if (b.what == Story.Do.Bulllen) Foe.Prepare(Foe.Kind.Bulllen, 1); }
        if (Story.Mark > 0)      // on from a checkpoint, already at sea
        {
            begun = left = true; roadAt = Story.Mark; Vector3 at = Road(roadAt), d = Road(roadAt + 200) - at; ship.Carry(at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); helm.Set(4); Plot(); cam.yaw = ship.Heading + 22; cam.tilt = 11; cam.Jump(); flashed = 3;
            for (int i = 0; i < beat; i++) { var w = Story.M.beats[i].what; if (w == Story.Do.Fog) fogGoal = Fog; if (w == Story.Do.Warships) fogGoal = Thick; if (w == Story.Do.Clear) fogGoal = Vector2.zero; } fogNow = fogGoal; Mist(0); return;
        }
        Plot(); if (pick) { pick = false; Map(true); } else Open_();
    }
    /// The first words at the pier, then she casts off.
    void Open_() { begun = true; if (Story.Tries > 0) helm.Set(4); else Speak(Story.M.start, () => helm.Set(4)); }

    void Tale(float dt, float real)
    {
        begun = true; flashed -= real; Mist(real); if (finished) { if (talking) Talk(real); return; } float far, at = Near(Here, roadAt - 100, roadAt + 2500, out far); if (far < 1600 && at > roadAt) roadAt = at; if (lost && talking) Hush();
        if (talking) { Talk(real); if (!ship.Moored && way != null) Follow(); if (watch != null) Look_(watch.Value, real); }
        else if (!lost && !ship.Moored && beat < Story.M.beats.Length && roadAt >= Story.M.beats[beat].at * roadTo[roadTo.Length - 1]) Happen(Story.M.beats[beat++]);
        Help(dt); Raid(dt); Boss(dt);
    }
    void Happen(Story.Beat b)
    {
        Rush(0); watch = null; log += "beat " + b.what + " at " + Part.ToString("F2") + "\n"; switch (b.what)
        {
            case Story.Do.Check: Story.Keep(roadAt, beat, Story.Hurt + ship.Wounds); flashed = 4; break;
            case Story.Do.Fog: fogGoal = Fog; break;
            case Story.Do.Clear: fogGoal = Vector2.zero; break;
            case Story.Do.Sos: Wreck(); break;
            case Story.Do.Warships: Warships(); break;
            case Story.Do.Bulllen: Bulllen_(); break;
        }
        if (watch == null && b.what != Story.Do.Clear) watch = Road(roadAt + 900); if (b.talk.Length > 0) Speak(b.talk, null);
    }
    /// Words and dangers of the story, on top of what Voyage sees.
    void TaleLook()
    {
        if (raid && !talking) { Close = Near_.Ships; words = "Warships! Keep turning, into the fog"; }
        else if (sos) { Close = Near_.Sos; words = rows.Count > 0 || boatsOut > 0 ? "Hold still. " + Story.Saved + " of 140 people saved" : (wreck.position - Here).magnitude < Reach_ ? "Close enough. Pull the lever to stop" : "SOS: stop close to her, or sail on"; }
        else if (words == null && flashed > 0) words = "Checkpoint"; Danger = Close != Near_.Nothing || talking;
    }
    void Follow() { if (Off() > 500) return; Vector3 d = On_(done + 240) - Here; helm.Turn(Mathf.Clamp(Mathf.DeltaAngle(ship.Heading, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * 5, -140, 140)); }

    // ---- talk: a dark strip at the bottom. Tap to go on
    GameObject strip; Text who, what; readonly Queue<Story.Line> lines = new Queue<Story.Line>(); bool talking, finished; float lineLeft, lineOld; System.Action after; Vector3? watch;
    void Speak(Story.Line[] l, System.Action then) { lines.Clear(); foreach (var x in l) lines.Enqueue(x); after = then; talking = true; Rush(0); strip.SetActive(true); play.gameObject.SetActive(false); helm.transform.localScale = Vector3.zero; Next(); }
    void Next() { if (lines.Count == 0) { Hush(); return; } var l = lines.Dequeue(); who.text = Story.Say(l.who); what.text = Story.Say(l.say); lineOld = 0; lineLeft = 2.4f + l.say.Length * .055f; if (l.who == "Radio") Sounds.Play(l.say.StartsWith("SOS") ? "Sos" : "War_Ping", .4f); }
    void Hush() { talking = false; watch = null; strip.SetActive(false); play.gameObject.SetActive(!card); if (!card) helm.transform.localScale = Vector3.one; var a = after; after = null; if (a != null && !lost) a(); }
    void Talk(float real) { lineOld += real; if ((lineLeft -= real) < 0) Next(); }
    public void Tapped_() { if (talking && lineOld > .35f) Next(); }
    /// The eye turns to what they talk about.
    void Look_(Vector3 to, float real, float side = 7, float tilt = 8) { Vector3 d = to - Here; float k = 1 - Mathf.Exp(-real * 1.4f); cam.yaw = Mathf.LerpAngle(cam.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + side, k); cam.tilt = Mathf.Lerp(cam.tilt, tilt, k); }

    // ---- fog: how much, and how far you see
    static readonly int Mist_ = Shader.PropertyToID("_Mist"); static readonly Vector2 Fog = new Vector2(.75f, 1000), Thick = new Vector2(.93f, 520), Dim = new Vector2(.85f, 1500); Vector2 fogGoal, fogNow;
    void Mist(float real) { if (fogNow == fogGoal && fogNow.x == 0) return; if (fogNow.x < .01f && fogGoal.x > 0) fogNow.y = 2600; fogNow.x = Mathf.MoveTowards(fogNow.x, fogGoal.x, real * .11f); if (fogGoal.x > 0) fogNow.y = Mathf.Lerp(fogNow.y, fogGoal.y, 1 - Mathf.Exp(-real * .35f)); Shader.SetGlobalVector(Mist_, new Vector4(fogNow.x, fogNow.y, 0, Time.time * .035f % 1000)); }

    // ---- the ship that struck ice: stop close to her, and her people row over to you
    class Row { public Lifeboat boat; public Vector3 at; public float yaw, up, wait, z; } readonly List<Row> rows = new List<Row>(); Transform wreck; Bulk.One wreckBulk; float wreckAt, wreckDown, nextBoat, nextStar; int boatsOut; float glance; bool beside, sos; const float Reach_ = 330; const int PerBoat = 35;
    void Wreck()
    {
        var m = new ShipMaker(ShipPlan.Carpathia()); wreck = m.Build(rescue.paint, crowd.boatCranes, crowd.boatPaint, crowd.boatHull).transform; wreck.name = "Wreck"; wreck.SetParent(transform, false); wreckAt = Mathf.Min(roadAt + 640, roadTo[roadTo.Length - 1] - 1300); Vector3 p = Road(wreckAt), f = (Road(wreckAt + 40) - p).normalized, r = new Vector3(f.z, 0, -f.x); Vector3 at = p - r * 175; if (Isles.V(at.x, at.z) > -.5f) at = p + r * 175;
        wreck.SetPositionAndRotation(at + Vector3.down * 7, Quaternion.Euler(8, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + 118, 14)); wreckBulk = Bulk.Add("wreck", this, m.p.Half, z => m.Wide(Mathf.Clamp(z / m.p.Half, -1, 1), .5f)); wreckBulk.at = at; wreckBulk.yaw = wreck.eulerAngles.y; wreckBulk.on = true; sos = true; boatsOut = 0; nextStar = 1; watch = at;
    }
    void Help(float dt)
    {
        if (!wreck) return; Vector3 p = wreck.position; p.y = 0; float far = (p - Here).magnitude; Vector3 by = Bulk.Apart(ship.bulk, wreckBulk, .4f); if (by != Vector3.zero) { ship.Bump(dt, -by, p); ship.transform.position += Vector3.ClampMagnitude(by, dt * 18); }
        if (glance > 0) { glance -= dt; if (beside) Look_(p, dt, 105, 15); else Look_(p, dt, 26, 21); } if (!beside && rows.Count > 0 && (rows[0].at - Here).magnitude < 95) { beside = true; glance = 6; }
        if (sos)
        {
            if ((nextStar -= dt) < 0) { nextStar = 8; Vector3 up = p + new Vector3(Random.Range(-12f, 12f), 105, Random.Range(-12f, 12f)); effects.Burst(up); Sounds.Play("Rocket_Burst", up, .9f); }
            if (boatsOut < 4 && !lost && far < Reach_ && ship.Velocity.magnitude < 2.5f && (nextBoat -= dt) < 0)
            { nextBoat = 3; if (boatsOut == 0) { glance = 7; beside = false; } Vector3 to = (Here - p).normalized; var b = crowd.Guest(transform, 11); rows.Add(new Row { boat = b, at = p + to * 34 + new Vector3(to.z, 0, -to.x) * (boatsOut - 1.5f) * 13, yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, z = (boatsOut - 1.5f) * 14 }); boatsOut++; }
            if (boatsOut == 0 && roadAt > wreckAt + 380 || lost) { sos = false; if (!lost) { log += "sailed on\n"; Speak(new[] { new Story.Line(Story.You, "We cannot stop now. Radio the next ship to help them.") }, null); } }
            else if (boatsOut == 4 && rows.Count == 0) { sos = false; wreckDown = .01f; log += "saved " + Story.Saved + "\n"; helm.Set(4); watch = p; Speak(new[] { new Story.Line("Her captain", "All 140 are safe with you. We will never forget this, Captain *.") }, null); }
        }
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            var o = rows[i]; Vector3 mine = ship.ToFlat(o.at); float s = mine.x >= 0 ? 1 : -1; Vector3 to = ship.Flat(s * (ShipMap.Half(0, o.z) + 2.6f), o.z), d = to - o.at; d.y = 0; float go = 0;
            if (o.up == 0 && d.magnitude > 1.5f) { go = Mathf.Min(Mathf.Max(7, ship.Velocity.magnitude + 3), d.magnitude); o.at += d.normalized * go * dt; float want = d.magnitude > 25 ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : ship.Heading; o.yaw = Mathf.MoveTowardsAngle(o.yaw, want, dt * 60); }
            else { o.up += dt / 3.5f; o.at = to; o.yaw = Mathf.MoveTowardsAngle(o.yaw, ship.Heading, dt * 60); if (o.up > 1) { crowd.Away(o.boat); rows.RemoveAt(i); Story.Saved += PerBoat; Sounds.Play("Bell", .5f); continue; } }
            o.boat.Carry(o.at, o.yaw, go, o.up * (Vessel.Side + 3), dt);
        }
        if (wreckDown > 0) { wreckDown += dt / 34; float k = wreckDown * wreckDown; wreck.position = p + Vector3.down * (7 + k * 75); wreck.rotation = Quaternion.Euler(8 + k * 38, wreckBulk.yaw, 14 + k * 16); wreckBulk.on = wreckDown < .7f; if (wreckDown < 1 && Random.value < dt * 2) effects.Boil(p + wreck.forward * Random.Range(-40f, 40f), 22, .8f, 6); if (wreckDown > 1.1f) NoWreck(); }
        else if (!sos && far > 2600) NoWreck();
    }
    void NoWreck() { if (wreck) Destroy(wreck.gameObject); wreck = null; sos = false; if (wreckBulk != null) Bulk.all.Remove(wreckBulk); wreckBulk = null; foreach (var o in rows) crowd.Away(o.boat); rows.Clear(); }

    // ---- two warships chase her into the fog. Turning makes them miss
    class Shell { public Vector3 from, to, local; public float t, time, arc, wait; public bool hits; } readonly List<Shell> air = new List<Shell>(); readonly List<Foe> raiders = new List<Foe>(); bool raid; float raidOld, raidEnd; public int Struck { get; private set; } static readonly Color32 Red_ = new Color32(255, 90, 50, 255);
    void Warships()
    {
        raid = true; raidOld = 0; raidEnd = beat < Story.M.beats.Length ? Story.M.beats[beat].at * roadTo[roadTo.Length - 1] : roadAt + 900; for (int i = 0; i < 2; i++) { var f = new Foe(Foe.Kind.Warship, 2, transform, paint, glow); f.at = ship.Flat(i == 0 ? -420 : 620, i == 0 ? 880 : 1050); f.yaw = ship.Heading + (i == 0 ? 130 : -125); f.side = i == 0 ? 1 : -1; f.speed = f.top * .7f; f.wait = 2 + i * 2.5f; raiders.Add(f); f.Place(1); } watch = raiders[0].at; Sounds.Play("War_Alert", .6f);
    }
    void Raid(float dt)
    {
        if (raiders.Count > 0)
        {
            raidOld += dt; if (raid && (roadAt > raidEnd - 420 || raidOld > 80)) fogGoal = Thick; if (raid && (roadAt >= raidEnd || raidOld > 110 || lost)) { raid = false; raidOld = 0; log += "raid over, struck " + Struck + "\n"; }
            for (int i = raiders.Count - 1; i >= 0; i--)
            {
                var f = raiders[i]; Vector3 goal = raid ? ship.Middle : f.at + (f.at - ship.Middle).normalized * 900; f.Sail(dt, goal, raid ? Vessel.Half * .6f : 0, raiders, ship.bulk); f.Place(dt); if (watch != null && i == 0) watch = f.at; float far = (f.at - ship.Middle).magnitude; if (!raid && (far > 1500 || raidOld > 45)) { Destroy(f.t.gameObject); raiders.RemoveAt(i); continue; }
                foreach (var g in f.guns) Foe.Aim(g, ship.World(new Vector3(0, Vessel.Side + 6, 0)), dt); if (!raid || talking || (f.wait -= dt) > 0 || far > 1100) continue; f.wait = 7 * Random.Range(.85f, 1.2f); Volley(f);
            }
        }
        for (int i = air.Count - 1; i >= 0; i--)
        {
            var s = air[i]; if ((s.wait -= dt) > 0) continue; s.t += dt / s.time; if (s.hits) s.to = ship.World(s.local); float k = Mathf.Min(1, s.t); Vector3 at = Vector3.Lerp(s.from, s.to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * s.arc; effects.Tracer(at, (s.to - s.from) / s.time, 3, Red_); if (s.t < 1) continue; air.RemoveAt(i); if (!s.hits) { effects.Splash(s.to, .55f); continue; }
            Struck++; effects.Shot(s.to, Vector3.up, ship.Velocity, .9f); OrbitCamera.shake = Mathf.Max(OrbitCamera.shake, .5f); if (Struck % 3 == 1) { Story.Hurt++; effects.Burn(ship.Body(s.local.z), s.local, 3.4f, 22, true); ship.Scorched(s.local, 6 * Vessel.Big); } if (Struck % 12 == 0) ship.Bombed(s.local);
        }
    }
    void Volley(Foe f)
    {
        bool turns = Mathf.Abs(ship.rudder) > .35f; for (int i = 0; i < 3; i++)
        {
            Vector3 from = f.guns.Count > 0 ? Foe.Mouth(f.guns[i % f.guns.Count]) : f.Heart; float far = (ship.Middle - from).magnitude, z = Random.Range(-.7f, .75f) * Vessel.Half, x = Random.Range(-.4f, .4f) * Vessel.Beam; var s = new Shell { from = from, time = Mathf.Max(.8f, far / 330), arc = far * .08f, wait = i * .16f, hits = Random.value < (turns ? .08f : .3f), local = new Vector3(x, Mathf.Max(Vessel.Side, ShipMap.Deck(x, z)), z) };
            if (!s.hits) s.to = ship.Flat((Random.value < .5f ? -1 : 1) * (Vessel.Beam + Random.Range(14f, 60f)), z) + ship.Velocity * s.time; effects.Muzzle(from, (ship.Middle - from).normalized, 1.2f); air.Add(s);
        }
        Sounds.Play("War_Gun", f.at, 1, .85f);
    }

    // ---- Bulllen crosses ahead in the fog, and is gone
    Foe boss; float bossOld;
    void Bulllen_() { boss = new Foe(Foe.Kind.Bulllen, 1, transform, paint, glow); boss.at = ship.Flat(-560, 1250); boss.yaw = ship.Heading + 62; boss.speed = 15; boss.Place(1); boss.t.gameObject.SetActive(false); bossOld = 0; fogGoal = Thick; watch = ship.Flat(-120, 1250); Sounds.Play("Horn_Other", .9f, .45f); }
    void Boss(float dt) { if (boss == null) return; if (!boss.t.gameObject.activeSelf) { fogNow.x = Mathf.MoveTowards(fogNow.x, Thick.x, dt * .2f); fogNow.y = Mathf.Lerp(fogNow.y, Thick.y, 1 - Mathf.Exp(-dt)); if (talking && lines.Count > 2) return; boss.t.gameObject.SetActive(true); fogGoal = Dim; } boss.at += boss.Velocity * dt; boss.Place(dt); if (watch != null) watch = boss.at; if (talking) return; bossOld += dt; fogGoal = Thick; if (bossOld > 14) { Destroy(boss.t.gameObject); boss = null; fogGoal = Vector2.zero; } }

    // ---- there
    System.Collections.IEnumerator Arrive(int n)
    {
        shut_ = true; gear = 0; Time.timeScale = 1; int hurt = Story.Hurt + ship.Wounds; while (dark < 1) { dark += Time.unscaledDeltaTime / .7f; Veil(dark); yield return null; }
        finished = true; NoWreck(); foreach (var f in raiders) Destroy(f.t.gameObject); raiders.Clear(); air.Clear(); raid = false; if (boss != null) Destroy(boss.t.gameObject); boss = null; if (talking) { after = null; Hush(); } fogGoal = fogNow = Vector2.zero; Shader.SetGlobalVector(Mist_, Vector4.zero);
        points = Story.Finish(hurt); safe = Story.Safe(hurt); At = n; Target = -1; way = null; left = lost = struck = false; rubbed = null; Port.Stand(n); Sinking.AtSea = false; foreach (var t in torps) { End(t); t.wake = 0; } game.Restart(); Build(); Dashes(); log += "arrived " + Isles.All[n].name + ", points " + points + "\n"; cam.yaw = ship.Heading + 208; cam.tilt = 11; cam.Jump(); Close = Near_.Nothing; Danger = false; words = null; welcome = 0; yield return null; yield return null;
        while (dark > 0) { dark -= Time.unscaledDeltaTime / .9f; Veil(dark); yield return null; } shut_ = false; Speak(Story.M.end, Card);
    }
    int points, safe; GameObject card;

    // ---- the screen of the story
    int chosen; readonly Text[] names = new Text[3]; readonly RectTransform[] faint = new RectTransform[3];
    void TaleDraw()
    {
        var home = sheet.parent; var s = Sheet("Talk", home); s.SetSiblingIndex(sheet.GetSiblingIndex()); strip = s.gameObject; Press(Pic(s, null, Color.clear, true), Tapped_); var bar = Box("Strip", s, V(.5f, 0), Vector2.zero, V(0, 128)); bar.anchorMin = Vector2.zero; bar.anchorMax = V(1, 0); Pic(bar, null, new Color(.04f, .06f, .08f, .78f)); Vector2 lt = V(0, 1);
        who = Say(Box("Who", bar, lt, V(58, -14), V(600, 36)), "", 26, new Color(.93f, .72f, .40f), TextAnchor.MiddleLeft, title); what = Say(Box("Words", bar, lt, V(58, -50), V(0, 70)), "", 27, Color.white, TextAnchor.UpperLeft, bold); what.rectTransform.anchorMax = V(1, 1); what.rectTransform.sizeDelta = V(-190, 70); what.horizontalOverflow = HorizontalWrapMode.Wrap; Say(Box("Tap", bar, V(1, 0), V(-40, 16), V(90, 30)), "Tap", 19, new Color(1, 1, 1, .6f), TextAnchor.MiddleRight, bold); who.supportRichText = what.supportRichText = false; strip.SetActive(false); NameWords();
        for (int i = 0; i < 3; i++)
        {
            int m = i; bool open = Story.Open(m); Text t; var b = Word(m + 1 + "  " + Story.All[m].name, 25, open ? Ink : new Color(Ink.r, Ink.g, Ink.b, .4f), lt, V(58, -100 - m * 44), V(230, 44), TextAnchor.MiddleLeft, () => Choose(m), out t); b.interactable = open; var k = b.colors; k.disabledColor = new Color(Ink.r, Ink.g, Ink.b, .4f); b.colors = k; names[m] = t;
            faint[m] = Box("Later way " + m, map, V(.5f, .5f), Vector2.zero, Vector2.zero); faint[m].SetSiblingIndex(shipBig.GetSiblingIndex()); faint[m].gameObject.AddComponent<CanvasGroup>().alpha = .38f; Lay(new List<RectTransform>(), faint[m], Story.Road(m), null);
        }
    }
    void Map(bool on)
    {
        if (on && (shut_ || talking || card)) return; chartUp = on; sheet.gameObject.SetActive(on); Time.timeScale = on ? 0 : 1; gear = 0; if (on) { Choose(Story.Now); Place(); if (!Story.Asked) AskName(); return; } if (chosen != Story.Now) { chosen = Story.Now; Story.Layout(chosen); Zones_(); } Dashes();
    }
    /// Look at a mission on the chart.
    public void Choose(int m)
    {
        if (!Story.Open(m)) return; chosen = m; Story.Layout(m); Zones_(); Lay(dashBig, map, Story.Road(m), shipBig); var t = Isles.All[Story.All[m].to]; ringBig.gameObject.SetActive(true); ringBig.anchoredPosition = Spot(Isles.World(t.x + t.dx, t.y + t.dy)); from.gameObject.SetActive(true); sail.gameObject.SetActive(true); from.text = Isles.All[Story.All[m].from].name + " to " + t.name + ", " + Story.All[m].km;
        for (int i = 0; i < 3; i++) { faint[i].gameObject.SetActive(i != m); var b = names[i].GetComponent<Button>(); var k = b.colors; k.normalColor = k.selectedColor = k.highlightedColor = i == m ? Rust : Ink; b.colors = k; } Place();
    }
    void SetSail() { if (chosen != Story.Now) { Story.Begin(chosen, false); return; } bool first = !begun; Map(false); if (first) Open_(); }
    void Back_() { if (begun) Map(false); else menu.menuButton.onClick.Invoke(); }

    void Card()
    {
        var s = Sheet("Mission done", sheet.parent); s.SetSiblingIndex(sheet.GetSiblingIndex()); card = s.gameObject; play.gameObject.SetActive(false); helm.transform.localScale = Vector3.zero; Pic(s, null, new Color(.02f, .04f, .05f, .45f), true); var p = Box("Card", s, V(.5f, .5f), Vector2.zero, V(640, 440)); var back = Pic(p, disc, Paper); back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 47 / 22f; int m = Story.Now; Vector2 top = V(.5f, 1);
        Say(Box("Head", p, top, V(0, -26), V(560, 60)), m == 2 ? "Story finished" : "Mission " + (m + 1) + " done", 46, Ink, TextAnchor.MiddleLeft, title); float y = -108; System.Action<string, int, bool> line = (a, n, big) => { var r = Box(a, p, top, V(0, y), V(560, 44)); Say(Sheet("Name", r), a, big ? 30 : 25, big ? Rust : Ink, TextAnchor.MiddleLeft, title); Say(Sheet("Points", r), n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), big ? 30 : 25, big ? Rust : Ink, TextAnchor.MiddleRight, title); y -= big ? 54 : 44; };
        line("Cargo delivered", Story.Cargo, false); line("Ship kept safe", safe, false); if (Story.Saved > 0) line(Story.Saved + " people saved", Story.Saved * Story.Each, false); y -= 6; line("Points", points, true); if (Story.Best(m) > points) line("Your best", Story.Best(m), false);
        var g = Round(m == 2 ? "Go to War" : "Next mission", p, V(1, 0), V(-40, 30), V(230, 66), Rust, true); Press(g, () => { if (m < 2) { Story.Begin(m + 1, true); return; } Leave(); War.Begin(Ships.Get("orlandowar"), PlayerPrefs.GetInt("allies", 2)); }); Say(Sheet("Text", g.transform), m == 2 ? "Go to War" : "Next mission", 24, Color.white, TextAnchor.MiddleCenter, bold);
        var q = Round("Main menu", p, V(0, 0), V(40, 30), V(190, 66), Pill, true); Press(q, () => menu.menuButton.onClick.Invoke()); Say(Sheet("Text", q.transform), "Main menu", 22, Color.white, TextAnchor.MiddleCenter, bold);
    }
}

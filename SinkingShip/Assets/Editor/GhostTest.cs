using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// Counts what passes through what: people, swimmers, lifeboats, ships. Runs by itself while the game plays.
public static class GhostTest
{
    static float next, began; static int stage, looks; static readonly Dictionary<string, Vector2> seen = new Dictionary<string, Vector2>(); static string say; static float attack; static readonly Dictionary<Bulk.One, Vector3> was = new Dictionary<Bulk.One, Vector3>();
    public static void Run(float attackSide) { attack = attackSide; stage = 0; next = 0; seen.Clear(); looks = 0; say = ""; SessionState.SetString("gt", ""); EditorApplication.update -= Tick; EditorApplication.update += Tick; }
    static void Add(string what, float n) { Vector2 v; seen.TryGetValue(what, out v); seen[what] = new Vector2(v.x + n, Mathf.Max(v.y, n)); }
    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; return; } float now = Time.realtimeSinceStartup; var g = Object.FindAnyObjectByType<Game>(); if (!g || now < next) return; next = now + .2f; var c = g.crowd; if (stage > 0) Look(g);
        if (stage == 0) { began = now; stage = 1; g.SetSpeed(1); }
        else if (stage == 1 && now > began + 12) { Out("strolling"); say += " ram " + g.others[3].Launch(new Vector3(0, 0, -20), true, attack) + " torpedo " + g.Fire(new Vector3(0, 0, 60)) + " berg " + g.others[1].Launch(new Vector3(0, 0, 60), true, attack); g.SetSpeed(1); stage = 2; began = now; }
        else if (stage == 2 && now > began + 25) { Out("running"); g.SetSpeed(2); stage = 3; began = now; }
        else if (stage == 3 && (c.AllSafe || now > began + 95)) { Out("sea and rescue, all safe " + c.AllSafe + " at " + c.AlarmTime.ToString("F0")); foreach (var b in c.boats) if (b.Aboard > 0) SessionState.SetString("gt", SessionState.GetString("gt", "") + "left: boat " + b.number + " " + b.now + " people " + b.Aboard + " at " + b.World.ToString("F0") + " in ship space " + g.ship.ToFlat(b.World).ToString("F0") + " rescue " + c.rescue.Ship.position.ToString("F0") + " side " + c.rescue.Side + "\n"); SessionState.SetString("gt", SessionState.GetString("gt", "") + "END"); g.SetSpeed(0); EditorApplication.update -= Tick; }
    }
    static void Out(string name) { string s = name + ":" + say; foreach (var k in seen) s += " | " + k.Key + " average " + (k.Value.x / Mathf.Max(1, looks)).ToString("F2") + " most " + k.Value.y.ToString("F0"); SessionState.SetString("gt", SessionState.GetString("gt", "") + s + "\n"); seen.Clear(); looks = 0; say = ""; }
    static void Look(Game g)
    {
        looks++; var c = g.crowd; var all = c.all; int deck = 0, swim = 0, saved = 0, shore = 0, inHull = 0, inBoat = 0; Bulk.One hit;
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i]; bool d = p.now == Crowd.Do.Stand || p.now == Crowd.Do.Walk || p.now == Crowd.Do.Run, w = p.now == Crowd.Do.Swim, r = p.now == Crowd.Do.Rescued, a = p.now == Crowd.Do.Ashore; if (!d && !w && !r && !a) continue;
            for (int j = 0; j < i; j++) { var q = all[j]; Vector3 v = p.at - q.at; if (Mathf.Abs(v.y) > 1.2f) continue; v.y = 0; if (v.sqrMagnitude > .42f * .42f) continue; bool d2 = q.now == Crowd.Do.Stand || q.now == Crowd.Do.Walk || q.now == Crowd.Do.Run; if (d && d2) deck++; else if (w && q.now == p.now) swim++; else if (r && q.now == p.now) saved++; else if (a && q.now == p.now) shore++; }
            if (w) { if (Bulk.Out(p.at, -.3f, out hit) != Vector3.zero) inHull++; foreach (var b in c.boats) if (b.now == Lifeboat.Do.Afloat) { Vector3 l = Quaternion.Euler(0, -b.yaw, 0) * (p.at - b.World); if (Mathf.Abs(l.x) < 1 && Mathf.Abs(l.z) < 4) { inBoat++; break; } } }
        }
        Add("people on deck in each other", deck); Add("swimmers in each other", swim); Add("saved people in each other", saved); Add("people on the pier in each other", shore); Add("swimmers in a ship", inHull); Add("swimmers in a lifeboat", inBoat);
        int bb = 0, bh = 0, bp = 0; for (int i = 0; i < c.boats.Count; i++)
        {
            var b = c.boats[i]; if (b.now != Lifeboat.Do.Afloat) continue; Quaternion q = Quaternion.Euler(0, b.yaw, 0); bool touch = false, land = false; for (int k = -1; k <= 1; k++) { Vector3 at = b.World + q * new Vector3(0, 0, k * 3.2f); if (Bulk.Out(at, .5f, out hit) != Vector3.zero) touch = true; if (Port.Solid(at)) land = true; } if (touch) bh++; if (land) bp++;
            for (int j = 0; j < i; j++) { var o = c.boats[j]; if (o.now != Lifeboat.Do.Afloat || (o.World - b.World).sqrMagnitude > 100) continue; Quaternion q2 = Quaternion.Euler(0, o.yaw, 0); bool t = false; for (int k = -1; k <= 1; k++) for (int m = -1; m <= 1; m++) { Vector3 v = b.World + q * new Vector3(0, 0, k * 3.2f) - o.World - q2 * new Vector3(0, 0, m * 3.2f); v.y = 0; if (v.sqrMagnitude < 4) t = true; } if (t) bb++; }
        }
        Add("lifeboats in each other", bb); Add("lifeboats in a ship", bh); Add("lifeboats in the pier", bp);
        for (int i = 0; i < Bulk.all.Count; i++) { var a = Bulk.all[i]; if (!a.on || a.name == "pier") continue; int land = 0; for (int k = -8; k <= 8; k++) for (int s = -1; s <= 1; s += 2) { float z = k / 8f * (a.half - 1); if (Port.Solid(a.at + Quaternion.Euler(0, a.yaw, 0) * new Vector3(s * Mathf.Max(0, a.wide(z) - 1.5f), 0, z))) land = 1; } if (land > 0) Add(a.name + " in pier or land", 1); for (int j = 0; j < i; j++) { var b = Bulk.all[j]; if (!b.on || !a.loose || !b.loose) continue; float deep = Bulk.Apart(a, b).magnitude; if (deep > 1.2f) Add(a.name + " in " + b.name, 1); } }
    }
}

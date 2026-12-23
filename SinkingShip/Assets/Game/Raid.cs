using System.Collections.Generic;
using UnityEngine;

/// The endless waves of War mode: who comes, how strong they are, and the best wave so far. Waves count from 1 here. The numbers to tune are at the top.
/// Every 10th wave Bulllen comes, every other 5th wave Mini Bulllens, and in between four kinds of raid that grow each time they return.
public static class Raid
{
    const int Even = 10;              // up to this wave enemies have their plain strength
    const float Growth = 1.06f;       // from then on each wave has this much more hit points and damage than the one before
    const int Most = 7;               // never more enemies than this at once, for the iPad

    static readonly string[] one = { "a warship", "a fast boat", "a submarine", "a bomber", "a battleship", "a Mini Bulllen" }, many = { "warships", "fast boats", "submarines", "bombers", "battleships", "Mini Bulllens" };

    public static List<Foe.Kind> Who(int wave)
    {
        var l = new List<Foe.Kind>(); int round = (wave - 1) / 5, ten = wave / 10;
        if (wave % 10 == 0) { Add(l, Foe.Kind.Bulllen, 1); Add(l, Foe.Kind.Mini, Mathf.Min(3, ten < 2 ? 0 : ten)); return l; }
        switch (wave % 5)
        {
            case 0: Add(l, Foe.Kind.Mini, Mathf.Min(5, 3 + ten)); break;
            case 1: Add(l, Foe.Kind.Warship, Mathf.Min(4, 2 + round)); if (round > 2) Add(l, Foe.Kind.FastBoat, 2); break;
            case 2: if (round > 0) Add(l, Foe.Kind.Bomber, Mathf.Min(2, round)); Add(l, Foe.Kind.FastBoat, Mathf.Min(5, 4 + round / 2)); break;
            case 3: Add(l, Foe.Kind.Submarine, 2); Add(l, Foe.Kind.FastBoat, 2); if (round > 0) Add(l, Foe.Kind.Warship, Mathf.Min(3, round)); break;
            default: Add(l, Foe.Kind.Bomber, 3); Add(l, Foe.Kind.Battleship, round < 2 ? 1 : 2); if (round > 1) Add(l, Foe.Kind.Warship, Mathf.Min(2, round - 1)); break;
        }
        return l;
    }
    static void Add(List<Foe.Kind> l, Foe.Kind k, int n) { for (int i = 0; i < n && l.Count < Most; i++) l.Add(k); }

    /// How they look and are armed: 1 to 3.
    public static int Level(int wave) { return wave < 4 ? 1 : wave < 9 ? 2 : 3; }
    /// How many times stronger than plain: hit points and damage.
    public static float Might(int wave) { return Mathf.Pow(Growth, Mathf.Max(0, wave - Even)); }

    /// "2 warships and a bomber"
    public static string Tell(int wave)
    {
        var l = Who(wave); var parts = new List<string>(); for (int i = 0; i < l.Count;) { int k = (int)l[i], n = 0; while (i < l.Count && (int)l[i] == k) { n++; i++; } parts.Add(k == (int)Foe.Kind.Bulllen ? "Bulllen, the boss" : n == 1 ? one[k] : n + " " + many[k]); }
        string s = parts[0]; for (int i = 1; i < parts.Count; i++) s += (i < parts.Count - 1 ? ", " : l[0] == Foe.Kind.Bulllen ? ", and " : " and ") + parts[i]; return s;
    }

    /// The highest wave ever reached, kept on the device.
    public static int Best { get { return PlayerPrefs.GetInt("best wave", 0); } }
    /// You are in this wave now. True: further than ever before.
    public static bool Reach(int wave) { int was = Best; if (wave <= was) return false; PlayerPrefs.SetInt("best wave", wave); PlayerPrefs.Save(); return was > 0; }
}

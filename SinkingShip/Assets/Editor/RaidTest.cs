using System.Collections.Generic;
using UnityEngine;

/// Checks the list of endless waves, without playing. RaidTest.Run() returns the mistakes, or "ok". Keeps the player's own best wave.
public static class RaidTest
{
    static readonly List<string> bad = new List<string>();
    static void Want(bool ok, string s) { if (!ok && bad.Count < 20) bad.Add(s); }
    static int Count(List<Foe.Kind> l, Foe.Kind k) { return l.FindAll(x => x == k).Count; }
    public static string Run()
    {
        bad.Clear(); int kept = PlayerPrefs.GetInt("best wave", 0);
        for (int w = 1; w <= 200; w++)
        {
            var l = Raid.Who(w); int mini = Count(l, Foe.Kind.Mini), boss = Count(l, Foe.Kind.Bulllen);
            Want(l.Count > 0, "wave " + w + " is empty"); Want(l.Count <= 7, "wave " + w + " has " + l.Count + " enemies, too many for an iPad"); Want(!l.Contains(Foe.Kind.Ally), "an ally attacks in wave " + w);
            Want(boss == (w % 10 == 0 ? 1 : 0), "wave " + w + " has " + boss + " Bulllens"); if (w % 10 == 5) Want(mini >= 3 && mini == l.Count, "wave " + w + " should be Mini Bulllens"); if (w % 5 != 0) Want(mini == 0, "wave " + w + " has Mini Bulllens");
            Want(Count(l, Foe.Kind.Bomber) <= 3, "too many bombers in wave " + w); Want(Count(l, Foe.Kind.Submarine) <= 2, "too many submarines in wave " + w);
            Want(Raid.Level(w) >= 1 && Raid.Level(w) <= 3, "level in wave " + w); Want(Raid.Level(w + 1) >= Raid.Level(w), "level drops after wave " + w); Want(Raid.Might(w + 1) >= Raid.Might(w), "weaker after wave " + w); if (w >= 10) Want(Raid.Might(w + 1) > Raid.Might(w), "not stronger after wave " + w);
        }
        Want(Raid.Might(1) == 1, "wave 1 should be as before"); Want(Raid.Might(100) < 1e6f, "wave 100 out of hand");
        Same(1, "2 warships"); Same(2, "4 fast boats"); Same(3, "2 submarines and 2 fast boats"); Same(4, "3 bombers and a battleship"); Same(5, "3 Mini Bulllens"); Same(10, "Bulllen, the boss"); Same(20, "Bulllen, the boss, and 2 Mini Bulllens");
        PlayerPrefs.DeleteKey("best wave"); Want(Raid.Best == 0, "best should start at 0"); Want(!Raid.Reach(1) && Raid.Best == 1, "first wave is kept, but is no record"); Raid.Reach(4); Want(Raid.Best == 4, "best 4"); Raid.Reach(2); Want(Raid.Best == 4, "a lower wave must not lower the best"); Want(Raid.Reach(5) && PlayerPrefs.GetInt("best wave") == 5, "wave 5 is a new best and is saved");
        if (kept > 0) PlayerPrefs.SetInt("best wave", kept); else PlayerPrefs.DeleteKey("best wave"); PlayerPrefs.Save(); return bad.Count == 0 ? "ok" : string.Join("\n", bad);
    }
    static void Same(int w, string s) { Want(Raid.Tell(w) == s, "wave " + w + " says \"" + Raid.Tell(w) + "\", not \"" + s + "\""); }
}

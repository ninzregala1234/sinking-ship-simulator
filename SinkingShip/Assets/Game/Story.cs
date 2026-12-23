using System.Collections.Generic;
using UnityEngine;

/// Story mode: three missions on the sea of Voyage. Here are only the words, the places and the points; VoyageStory.cs plays them.
/// Places are parts of the way: 0 is the port she leaves, 1 the port she sails to.
public static class Story
{
    /// In the words below, "Captain *" is the player: "Captain" and the name typed at the start of Story. Without a name just "Captain".
    public const string You = "Captain *"; public static bool Asked { get { return PlayerPrefs.HasKey("captain"); } }
    public static string Captain { get { return PlayerPrefs.GetString("captain", ""); } set { PlayerPrefs.SetString("captain", Clean(value)); PlayerPrefs.Save(); } }
    public static string Say(string s) { return s.Replace(You, Captain == "" ? "Captain" : "Captain " + Captain); }
    public const int Longest = 14;
    /// Only letters, numbers, space and - ' . can be in a name.
    public static string Clean(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (char.IsLetterOrDigit(c) || c == '-' || c == '\'' || c == '.' || c == '\u2019' || c == ' ' && b.Length > 0 && b[b.Length - 1] != ' ') b.Append(c == '\u2019' ? '\'' : c); s = b.ToString(); return (s.Length > Longest ? s.Substring(0, Longest) : s).Trim(); }

    public class Line { public string who, say; public Line(string w, string s) { who = w; say = s; } }
    public enum Do { Talk, Check, Fog, Clear, Sos, Warships, Bulllen }
    public class Beat { public float at; public Do what; public Line[] talk; public Beat(float a, Do w, params Line[] t) { at = a; what = w; talk = t; } }
    public class Mission { public string name, km; public int from, to, bergs = 26, mines = 46; public float[] via; public Vector3[] zones; public Beat[] beats; public Line[] start, end; }      // zones: ice, mines, storm, submarines: x, y on the chart and size. Size 0: not there
    static Line L(string who, string say) { return new Line(who, say); }

    static readonly Vector3 None = new Vector3(-1000, -1000, 1);
    public static readonly Mission[] All =
    {
        new Mission { name = "First Command", km = "785 km", from = 0, to = 1, via = new float[] { 170, 440, 265, 345 }, zones = new[] { new Vector3(198, 413, .6f), None, None, None },
            start = new[] { L("Harbour master", "1912. War is coming, and Farreach is cut off. They need food and medicine."), L("Harbour master", "Your first command, Captain *. Take her to Brightwater, and mind the ice.") },
            beats = new[] {
                new Beat(.30f, Do.Check), new Beat(.31f, Do.Fog, L("Lookout", "Fog, Captain. And I can smell ice."), L(You, "Slow ahead. Keep your eyes open.")), new Beat(.66f, Do.Check),
                new Beat(.70f, Do.Sos, L("Radio", "SOS! We struck ice. 140 people on board. Can anybody hear us?"), L("Lookout", "There she is! Stop close to her, or sail on. It is your choice, Captain.")), new Beat(.93f, Do.Clear) },
            end = new[] { L("Harbour master", "Brightwater is glad to see you, Captain *."), L("Doctor", "Captain, a word please. Greyhaven has a fever, and I have the medicine.") } },
        new Mission { name = "The Minefield", km = "1,000 km", from = 1, to = 2, mines = 30, via = new float[] { 315, 400, 372, 305, 470, 288, 585, 320, 630, 430 }, zones = new[] { None, new Vector3(455, 294, .85f), new Vector3(588, 345, .6f), new Vector3(624, 432, .55f) },
            start = new[] { L("Doctor", "This medicine must reach Greyhaven. Hundreds of people are waiting for it."), L(You, "Then we sail now.") },
            beats = new[] {
                new Beat(.36f, Do.Check, L("Lookout", "Mines ahead! Somebody closed this sea."), L(You, "Slow ahead. We go through them, one by one.")), new Beat(.59f, Do.Check, L("Lookout", "We are through! But look at that sky.")),
                new Beat(.78f, Do.Check, L("Radio", "Warning to all ships. A submarine was seen near Greyhaven."), L(You, "Watch for white trails. When one comes, turn hard.")) },
            end = new[] { L("Nurse", "The medicine is here! Thank you, Captain. You saved this town."), L("Clara", You + "? I am Clara. My Orlando needs somebody brave for the long run.") } },
        new Mission { name = "The Long Run", km = "5,000 km", from = 2, to = 3, via = new float[] { 640, 430, 780, 310, 840, 440 }, zones = new[] { None, None, new Vector3(800, 352, .6f), new Vector3(650, 424, .7f) },
            start = new[] { L("Clara", "My Orlando is full of food, medicine and people. Farreach is waiting for her."), L(You, "I will bring her there, Clara. Cast off!") },
            beats = new[] {
                new Beat(.12f, Do.Check, L("Radio", "To all ships. Submarines are hunting north of Greyhaven.")), new Beat(.40f, Do.Check),
                new Beat(.42f, Do.Warships, L("Lookout", "Warships! Two of them, and they aim at us!"), L(You, "We have no guns. Full ahead, into the fog! Keep turning.")), new Beat(.56f, Do.Check, L("Lookout", "They lost us in the fog. Now a storm, Captain.")), new Beat(.60f, Do.Clear),
                new Beat(.78f, Do.Bulllen, L("Lookout", "Fog again, Captain. Do you hear those engines?"), L("Lookout", "Captain, a black ship ahead. She is bigger than anything I have ever seen."), L(You, "Bulllen. So he is real. Lights out, and not a sound."), L("Lookout", "He did not see us. He is sailing for the islands.")), new Beat(.90f, Do.Clear) },
            end = new[] { L("Clara", "You did it! Farreach has food again."), L(You, "Bulllen is coming, Clara. We need guns on your next ship."), L("Clara", "She is ready. Come and see.") } },
    };

    // ---- kept while the sea starts again
    public static bool On; public static int Now; public static float Mark; public static int Beats, Tries, Hurt, Saved; static int hurtThen, savedThen;      // Mark: metres along the way of the last checkpoint. Beats: how many things have happened there
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void First() { On = false; Mark = 0; }
    public static Mission M { get { return All[Now]; } }
    /// How many missions are finished: the next one is open.
    public static int Done { get { return Mathf.Clamp(PlayerPrefs.GetInt("story done", 0), 0, All.Length); } }
    public static bool Open(int m) { return m <= Done && m < All.Length; } public static int Best(int m) { return PlayerPrefs.GetInt("story best " + m, 0); }
    /// The mission you have not done yet.
    public static void Go() { Begin(Mathf.Min(Done, All.Length - 1), true); }
    /// chart: look at the chart first.
    public static void Begin(int m, bool chart) { On = true; Now = m; Mark = 0; Beats = Tries = Hurt = Saved = hurtThen = savedThen = 0; Voyage.Tell(All[m], Ship(m), chart); }
    public static void Leave() { On = false; Mark = 0; }
    public static void Keep(float along, int beats, int hurt) { Mark = along; Beats = beats; hurtThen = hurt; savedThen = Saved; }
    /// She sank: on from the last checkpoint.
    public static void Again() { Tries++; Hurt = hurtThen; Saved = savedThen; Fleet.Again(); }

    public static void Layout(int m) { Isles.Through = true; for (int i = 0; i < 4; i++) { var z = All[m].zones[i]; Isles.Put(i, z.x, z.y, z.z); } }
    public static List<Vector3> Stops(int m) { var l = new List<Vector3>(); var v = All[m].via; for (int i = 0; i < v.Length; i += 2) l.Add(Isles.World(v[i], v[i + 1])); return l; }
    static readonly List<Vector3>[] roads = new List<Vector3>[3];
    /// The whole way of a mission, from port to port.
    public static List<Vector3> Road(int m) { if (roads[m] == null) { bool was = Isles.Through; Isles.Through = true; roads[m] = Isles.Way(Isles.All[All[m].from].port, All[m].to, Stops(m)); Isles.Through = was; } return roads[m]; }

    /// The first two missions are in a small cargo steamer, the last in Clara's Orlando.
    public static ShipPlan Ship(int m)
    {
        if (m == 2) return Ships.Get("orlando"); var p = JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(Ships.Get("liberty"))); p.id = "storycargo"; p.name = "Cargo steamer"; p.speed = 10; p.hull = ShipPlan.C(26, 28, 32); p.line = ShipPlan.C(230, 226, 214); p.bottom = ShipPlan.C(128, 38, 30); p.upper = ShipPlan.C(232, 226, 212); p.funnel = ShipPlan.C(196, 120, 50); p.top = ShipPlan.C(20, 20, 21); p.deck = ShipPlan.C(150, 112, 80); p.mast = ShipPlan.C(196, 150, 90); return p;
    }

    // ---- points
    public const int Cargo = 1000, Each = 5; public static int Safe(int hurt) { return Mathf.Max(0, 500 - 100 * hurt - 200 * Tries); }
    /// The mission is done. Gives all points together.
    public static int Finish(int hurt) { int all = Cargo + Safe(hurt) + Saved * Each; if (all > Best(Now)) PlayerPrefs.SetInt("story best " + Now, all); PlayerPrefs.SetInt("story done", Mathf.Max(Done, Now + 1)); PlayerPrefs.Save(); return all; }
}

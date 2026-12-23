using UnityEngine;

/// The sizes of the ship you play with. Everything that floods, sinks, walks, rows or shoots reads them here, so any ship works.
public static class Vessel
{
    public static float Half, Beam, Keel, Height, WallTop, Size, Side, Edge, DeckLow, DeckHigh, High, PipeR, Big, Speed, Listing, Cruise, BoilerZ, Cut;      // Beam: half her width. Size: 1 is the Titanic. Edge: side of the main deck. High: top of the funnels. Big: how much bigger holes are
    public static int People, Masts; public static Vector3[] Funnels, Tops; public static Vector3 PipeTop, Whistle, Bridge, RocketFore, RocketAft, Berth;      // Tops: what lightning hits, masts first
    public static float Large { get { return Mathf.Max(1, Size); } }
    static Vessel() { Titanic(); }

    public static void Titanic()
    {
        Half = 134; Beam = 14; Keel = 11.2f; Height = 20.2f; WallTop = 14.2f; Side = 9; Edge = 11.2f; DeckLow = 7; DeckHigh = 24; High = 38; PipeR = 3.5f; BoilerZ = 6.5f; People = 190; Masts = 2; Speed = Listing = 1; Cruise = 11;
        Funnels = new[] { new Vector3(0, 15, 64.3f), new Vector3(0, 15, 29.1f), new Vector3(0, 15, -5.5f), new Vector3(0, 15, -40) }; PipeTop = new Vector3(0, 24, -13);
        Tops = new[] { new Vector3(0, 57, 93), new Vector3(0, 57, -79), new Vector3(0, 39.5f, 54.3f), new Vector3(0, 40, 19.1f), new Vector3(0, 40, -15.5f), new Vector3(0, 40, -50) };
        Cut = -36.54f; Whistle = new Vector3(0, 38, 63); Bridge = new Vector3(0, 22, 78); RocketFore = new Vector3(11, 20, 74); RocketAft = new Vector3(11, 20, -95); Rest();
    }

    public static void Use(ShipMaker m)
    {
        var p = m.p; Half = p.Half; Beam = p.beam * .5f; Keel = p.draft; Height = p.draft + p.side; WallTop = Height * .7f; Side = p.side; Edge = Mathf.Min(11.2f, p.side + 2); DeckLow = p.side - 1.5f; DeckHigh = m.top + (p.length > 400 && p.kind == ShipPlan.Kind.Liner ? 11 : 5.7f); PipeR = m.pipeWide * 1.1f; People = Mathf.Clamp(Mathf.RoundToInt(m.boatAt.Count * 12), 26, 190); Speed = p.sinks; Listing = p.lists; Cruise = p.speed;
        Funnels = m.funnelAt.ToArray(); Masts = m.mastTop.Count; Tops = new Vector3[Masts + Funnels.Length]; PipeTop = new Vector3(0, m.pipeHigh, -m.pipeHigh * m.pipeLean); m.mastTop.CopyTo(Tops); for (int i = 0; i < Funnels.Length; i++) Tops[Masts + i] = Funnels[i] + PipeTop;
        High = m.top + 12; foreach (var f in Funnels) High = Mathf.Max(High, f.y + m.pipeHigh); int n = Funnels.Length, a = Mathf.Max(0, (n - 1) / 2); BoilerZ = n == 0 ? -Half * .3f : n == 1 ? Funnels[0].z + PipeR + 7 : (Funnels[a].z + Funnels[a + 1].z) * .5f;
        int f0 = n < 5 ? n - 2 : n / 2; Cut = n == 0 ? -Half * .12f : n == 1 ? Funnels[0].z - PipeR * 1.6f - 5 : (Funnels[f0].z + Funnels[f0 + 1].z) * .5f - PipeTop.y * m.pipeLean * .1f; Cut = Mathf.Clamp(Cut, -Half * .45f, Half * .3f);      // she breaks between two funnels
        Bridge = new Vector3(0, m.bridgeY, m.bridgeZ); Whistle = n > 0 ? Funnels[0] + new Vector3(0, m.pipeHigh * .65f, 3) : Bridge; RocketFore = Bridge + Vector3.right * Beam * .75f; RocketAft = new Vector3(Beam * .6f, p.side + 6, -Half * .7f); Rest();
    }
    static void Rest() { Size = Half / 134; Big = Mathf.Clamp(Mathf.Pow(Size, .6f), .85f, 1.8f); Berth = new Vector3(Beam - 14, 0, Mathf.Max(0, Half - 215)); }
    /// The two funnels next to the boilers, or -1.
    public static int Pair(int k) { int n = Funnels.Length, a = Mathf.Max(0, (n - 1) / 2) + k; return a < n ? a : -1; }
}

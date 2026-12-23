using UnityEngine;

/// What a ship is like. ShipMaker turns it into a ship. Every ship in the game except the Titanic, and the Shipyard, uses this.
/// Sizes in metres. Places along her: -1 is the stern, 1 is the bow.
[System.Serializable]
public class ShipPlan
{
    public enum Kind { Liner, Cargo, Tanker, Warship }
    public enum Pipe { Classic, Oval, Tall, Motor, Modern, Twin }
    public string id = "", name = "Ship", about = ""; public bool titanic; public int coat; public float speed = 11, sinks = 1, lists = 1;      // titanic: uses the big Titanic model, coat: her paint (1 hospital, 2 dazzle)
    public Kind kind = Kind.Liner;
    public float length = 200, beam = 22, draft = 9, side = 9;                    // side: how high the main deck is above the water
    public float sheer = 3.2f, rake = 2, foredeck = .72f, poop = -.80f, raised = 2.6f;       // sheer: how much the ends sweep up; raised: the higher decks at both ends
    public int tiers = 3; public float houseFront = .52f, houseBack = -.62f;      // flush white decks above the hull, and how far they reach
    public int funnels = 4, masts = 2, boats = 16, screws = 3; public Pipe pipe = Pipe.Classic; public float funnelHigh = 19, funnelWide = 3.2f, funnelLean = 9; public float funnelFrom = .42f, funnelTo = -.30f;
    public int style, fore, aft, side_, barrels = 2; public float gunSize = 1, tower = 5, tall = 1; public bool laser, evil; public bool rails;      // style of a cargo ship: 0 old freighter, 1 containers, 2 lake ship; big turrets before and behind, small ones on each side; tower: how tall
    public Color32 hull = C(16, 17, 20), line = C(226, 190, 96), bottom = C(120, 32, 26), upper = C(236, 233, 224), funnel = C(206, 134, 62), top = C(18, 18, 20), deck = C(206, 172, 124), mast = C(196, 150, 88);
    public static Color32 C(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }
    public float Half { get { return length * .5f; } }

    /// The rescue ship: a real one, the Carpathia, with her single tall funnel and four masts.
    public static ShipPlan Carpathia()
    {
        return new ShipPlan { name = "Carpathia", length = 170, beam = 19.6f, draft = 8.5f, side = 7.6f, sheer = 2.6f, rake = 1.2f, foredeck = .66f, poop = -.72f, raised = 2.5f, tiers = 2, houseFront = .40f, houseBack = -.50f, funnels = 1, funnelHigh = 27, funnelWide = 2.7f, funnelLean = 3, funnelFrom = .05f, funnelTo = .05f, masts = 4, boats = 12, screws = 2, line = C(230, 226, 214), funnel = C(196, 58, 26), top = C(16, 16, 18) };
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// The harbour strip at the bottom of the screen: all ships side by side at true size, and the Shipyard where you build your own.
[DefaultExecutionOrder(60)]
public partial class Harbour : MonoBehaviour
{
    public Font font, bold; public string[] ids; public Texture2D[] pictures; public Button open; public GameObject[] hide; public Material paint; public Crowd crowd; public OrbitCamera cam; public Sinking ship; public Waves sea;
    public static bool Busy { get; private set; }
    static readonly Color32 Haze = ShipPlan.C(190, 211, 217), Water = ShipPlan.C(27, 71, 84), Deep = ShipPlan.C(18, 48, 59), Foam = ShipPlan.C(243, 247, 246), Ink = ShipPlan.C(16, 42, 52), Flag = ShipPlan.C(244, 196, 48);
    const float High = 330, Sea = 92, Scale = 1.15f; RectTransform root, strip, body; Sprite round; ShipPlan chosen; readonly Dictionary<string, Texture2D> faces = new Dictionary<string, Texture2D>(); readonly List<Texture2D> own = new List<Texture2D>();

    void Awake() { Busy = MainMenu.Open; round = Round(); open.onClick.AddListener(Show); for (int i = 0; i < ids.Length; i++) if (pictures[i]) faces[ids[i]] = pictures[i]; }
    void OnDestroy() { Busy = false; foreach (var t in own) Destroy(t); Scrap(); }
    static void Tap() { Sounds.Play("Tap", .5f); }

    // ---- small parts
    static Sprite Round()
    {
        const int S = 96; const float R = 47; var t = new Texture2D(S, S, TextureFormat.RGBA32, true); var px = new Color32[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = x + .5f - S * .5f, dy = y + .5f - S * .5f; px[y * S + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(R - Mathf.Sqrt(dx * dx + dy * dy) + .5f))); } t.SetPixels32(px); t.Apply(true, true); return Sprite.Create(t, new Rect(0, 0, S, S), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 47);
    }
    static RectTransform Rect(string n, Transform parent, Vector2 lo, Vector2 hi, Vector2 pivot, Vector2 at, Vector2 size) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = lo; r.anchorMax = hi; r.pivot = pivot; r.anchoredPosition = at; r.sizeDelta = size; return r; }
    static RectTransform Left(string n, Transform parent, float x, float y, float w, float h) { return Rect(n, parent, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(x, y), new Vector2(w, h)); }
    static RectTransform Right(string n, Transform parent, float x, float y, float w, float h) { return Rect(n, parent, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-x, y), new Vector2(w, h)); }
    Image Fill(RectTransform r, Color c, float radius = 0, bool touch = false) { var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = touch; if (radius > 0) { i.sprite = round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 47 / radius; } return i; }
    Text Say(Transform parent, string s, int size, Color c, TextAnchor a, bool heavy = false) { var r = Rect("Text", parent, Vector2.zero, Vector2.one, Vector2.one * .5f, Vector2.zero, Vector2.zero); var t = r.gameObject.AddComponent<Text>(); t.font = heavy ? bold : font; t.fontSize = size; t.color = c; t.alignment = a; t.text = s; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t; }
    Button Press(RectTransform r, string s, Color back, Color ink, System.Action go, int size = 19)
    {
        var i = Fill(r, back, Mathf.Min(r.sizeDelta.y * .5f, 14), true); var b = r.gameObject.AddComponent<Button>(); var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; var c = b.colors; c.pressedColor = new Color(.75f, .75f, .75f); c.disabledColor = new Color(1, 1, 1, .35f); c.fadeDuration = .05f; b.colors = c; b.targetGraphic = i; b.onClick.AddListener(() => { Tap(); go(); }); if (s != null) Say(r, s, size, ink, TextAnchor.MiddleCenter, true); return b;
    }

    // ---- opening and closing
    void Curtain(bool up) { Busy = up || MainMenu.Open; foreach (var g in hide) g.SetActive(!Busy); }      // the main menu has its own words
    public bool Shown { get { return root; } } public bool Away { get { return away; } } public void Quiet() { Curtain(false); } public void NewShip() { Build(null); }
    void Wipe() { if (root) Destroy(root.gameObject); root = null; }
    bool lifted; float lift; void Lower() { if (lifted) cam.look.y += lift; lifted = false; }
    public void Close() { Hang(); Wipe(); Scrap(); if (away) Home(); Lower(); Curtain(false); }
    void Frame(float water)
    {
        Wipe(); Curtain(true); root = Rect("Harbour", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero); strip = Rect("Strip", root, Vector2.zero, new Vector2(1, 0), Vector2.zero, Vector2.zero, new Vector2(0, High)); var sky = Rect("Sky", strip, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-200, -80), new Vector2(400, 80)); Fill(sky, Haze, 0, true);
        if (water > 0) { var w = Rect("Water", strip, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(-200, -80), new Vector2(400, water + 80)); Fill(w, Water); var f = Rect("Waterline", strip, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(-200, water - 1.5f), new Vector2(400, 3)); Fill(f, new Color(1, 1, 1, .55f)); }
    }

    // ---- choosing a ship
    ScrollRect scroll; RectTransform row; readonly Dictionary<string, Text> labels = new Dictionary<string, Text>(); readonly Dictionary<string, float> places = new Dictionary<string, float>(); RectTransform card;
    static readonly string[] Groups = { "Orlando ships", "Liners", "Cargo", "Warships", "Yours", "Submarines" };
    static int GroupOf(ShipPlan p) { return p.id == "submarine" ? 5 : p.id.StartsWith("mine") ? 4 : p.id.StartsWith("orlando") ? 0 : p.kind == ShipPlan.Kind.Liner ? 1 : p.kind == ShipPlan.Kind.Warship ? 3 : 2; }
    List<ShipPlan> InOrder() { var l = new List<ShipPlan>(); for (int g = 0; g < 5; g++) { foreach (var p in Ships.All) if (GroupOf(p) == g) l.Add(p); if (g == 4) l.AddRange(Ships.Mine); } if (war) l.RemoveAll(p => !War.Fits(p)); if (duel) { l.Clear(); for (int i = 0; i < War.DuelShips.Length; i++) l.Add(War.DuelPlan(i)); } return l; }

    bool war, trip; int allies; public void Show() { war = trip = duel = false; Line_(); }
    /// Choose the ship for a Voyage.
    public void ShowVoyage() { war = duel = false; trip = true; Line_(); }
    /// Choose the ship you take to War, and how many allies sail with you.
    public void ShowWar() { war = true; trip = duel = false; allies = PlayerPrefs.GetInt("allies", 2); Line_(); }
    void Line_()
    {
        Scrap(); if (away) Home(); if (!lifted) { lifted = true; lift = cam.distance * .10f; cam.look.y -= lift; } Frame(Sea); labels.Clear(); places.Clear(); chosen = null; card = null;
        var view = Rect("Ships", strip, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, 0), new Vector2(0, -66)); Fill(view, new Color(0, 0, 0, 0), 0, true); view.gameObject.AddComponent<RectMask2D>(); row = Rect("Row", view, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero, Vector2.zero); scroll = view.gameObject.AddComponent<ScrollRect>(); scroll.content = row; scroll.viewport = view; scroll.vertical = false; scroll.inertia = true; scroll.decelerationRate = .06f; scroll.scrollSensitivity = -40;
        float x = 34; int last = -1; var starts = new float[Groups.Length]; for (int i = 0; i < starts.Length; i++) starts[i] = -1;
        foreach (var p in InOrder())
        {
            int g = GroupOf(p); if (g != last) { if (last >= 0) x += 40; starts[g] = x - 34; last = g; } var q = p; var t = Face(p); float w = p.length * 1.03f * Scale, wide = Mathf.Max(w, p.name.Length * 11 + 20); places[p.id] = x + wide * .5f;
            var b = Left(p.name, row, x, 0, wide, High - 66); Fill(b, new Color(0, 0, 0, 0), 0, true); var but = b.gameObject.AddComponent<Button>(); var nav = but.navigation; nav.mode = Navigation.Mode.None; but.navigation = nav; but.transition = Selectable.Transition.None; but.onClick.AddListener(() => { Tap(); Choose(q); });
            if (t) { var im = Left("Picture", b, (wide - w) * .5f, Sea - Portrait.Under * Scale, w, t.height / Portrait.Dots * Scale); var raw = im.gameObject.AddComponent<RawImage>(); raw.texture = t; raw.raycastTarget = false; var wash = Left("Wash", b, (wide - w) * .5f - 3, Sea - Portrait.Under * Scale - 1, w + 6, Portrait.Under * Scale + 1); Fill(wash, new Color32(27, 71, 84, 150)); }
            var name = Say(b, p.name, 20, Foam, TextAnchor.LowerCenter, true); name.rectTransform.offsetMin = new Vector2(0, 46); labels[p.id] = name; var len = Say(b, Mathf.RoundToInt(p.length) + " m", 16, new Color32(190, 214, 220, 255), TextAnchor.LowerCenter); len.rectTransform.offsetMin = new Vector2(0, 23); x += wide + 34;
        }
        row.sizeDelta = new Vector2(x, 0); float tx = 26; for (int i = 0; i < starts.Length; i++) { if (starts[i] < 0) continue; float at = starts[i]; float w = Groups[i].Length * 10 + 30; Press(Left(Groups[i], strip, tx, High - 56, w, 44), Groups[i], new Color(1, 1, 1, .38f), Ink, () => Slide(at), 17); tx += w + 8; }
        Press(Right("Close", strip, 26, High - 56, 44, 44), null, new Color(1, 1, 1, .38f), Ink, Close); Cross(strip.Find("Close")); if (!war && !trip && !duel) Press(Right("Build", strip, 80, High - 56, 158, 44), "Build a ship", Ink, Foam, () => Build(null), 18); var first = Ships.Now; if (duel) first = War.DuelPlan(Mathf.Clamp(PlayerPrefs.GetInt("duel ship", 0), 0, War.DuelShips.Length - 1)); if (trip) { string id = PlayerPrefs.GetString("voyage ship", first.id); first = InOrder().Find(p => p.id == id) ?? first; } if (war) { string id = PlayerPrefs.GetString("warship", "orlandowar"); var l = InOrder(); first = l.Find(p => p.id == id) ?? l[0]; } Choose(first, true);
    }
    void Cross(Transform b) { for (int i = -1; i <= 1; i += 2) { var r = Rect("Line", b, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(22, 3)); r.localEulerAngles = new Vector3(0, 0, i * 45); Fill(r, Ink); } }
    float goal = -1; void Slide(float x) { goal = x; scroll.velocity = Vector2.zero; }

    void Choose(ShipPlan p, bool jump = false)
    {
        chosen = p; foreach (var l in labels) l.Value.color = l.Key == p.id ? (Color)Flag : (Color)Foam; if (!places.ContainsKey(p.id)) return; if (jump) { Canvas.ForceUpdateCanvases(); float w = ((RectTransform)row.parent).rect.width, most = Mathf.Max(0, row.sizeDelta.x - w); row.anchoredPosition = new Vector2(-Mathf.Clamp(places[p.id] - w * .5f, 0, most), 0); }
        if (card) Destroy(card.gameObject); if (duel) { DuelCard(p); return; } if (war) { WarCard(p); return; } if (trip) { TripCard(p); return; } bool mine = p.id.StartsWith("mine"), now = p.id == Ships.Now.id; card = Rect("Card", root, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, High + 14), new Vector2(mine ? 860 : 780, 82)); Fill(card, new Color32(18, 48, 59, 235), 18, true);
        var a = Say(card, p.name, 25, Foam, TextAnchor.UpperLeft, true); a.rectTransform.offsetMin = new Vector2(24, 0); a.rectTransform.offsetMax = new Vector2(0, -14); var b = Say(card, p.about, 17, new Color32(200, 220, 226, 255), TextAnchor.LowerLeft); b.rectTransform.offsetMin = new Vector2(24, 15);
        Press(Right("Sail", card, 14, 14, 130, 54), now && !MainMenu.Open ? "Sail again" : "Sail her", Flag, Ink, () => { PlayerPrefs.Save(); Fleet.Sail(p); }, 20);
        if (mine) { Press(Right("Change", card, 152, 14, 104, 54), "Change", new Color(1, 1, 1, .16f), Foam, () => Build(p), 18); bool sure = false; Button z = null; z = Press(Right("Scrap", card, 264, 14, 116, 54), "Scrap", new Color(1, 1, 1, .16f), Foam, () => { if (!sure) { sure = true; z.GetComponentInChildren<Text>().text = "Sure?"; z.targetGraphic.color = new Color32(186, 52, 36, 255); return; } Ships.Remove(p); Show(); }, 18); }
    }
    void TripCard(ShipPlan p)
    {
        card = Rect("Card", root, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, High + 14), new Vector2(780, 82)); Fill(card, new Color32(18, 48, 59, 235), 18, true); var a = Say(card, p.name, 25, Foam, TextAnchor.UpperLeft, true); a.rectTransform.offsetMin = new Vector2(24, 0); a.rectTransform.offsetMax = new Vector2(0, -14); var b = Say(card, p.about, 17, new Color32(200, 220, 226, 255), TextAnchor.LowerLeft); b.rectTransform.offsetMin = new Vector2(24, 15);
        Press(Right("Sea chart", card, 14, 14, 158, 54), "To the map", Flag, Ink, () => Voyage.Begin(p), 20);
    }
    void WarCard(ShipPlan p)
    {
        card = Rect("Card", root, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, High + 14), new Vector2(780, 148)); Fill(card, new Color32(18, 48, 59, 235), 18, true); var a = Say(card, p.name, 25, Foam, TextAnchor.UpperLeft, true); a.rectTransform.offsetMin = new Vector2(24, 0); a.rectTransform.offsetMax = new Vector2(0, -14); var b = Say(card, p.about, 17, new Color32(200, 220, 226, 255), TextAnchor.UpperLeft); b.rectTransform.offsetMin = new Vector2(24, 0); b.rectTransform.offsetMax = new Vector2(0, -46);
        if (Raid.Best > 0) { var c = Say(card, "Best wave " + Raid.Best, 19, Foam, TextAnchor.UpperRight, true); c.rectTransform.offsetMin = Vector2.zero; c.rectTransform.offsetMax = new Vector2(-24, -18); }
        body = Rect("Allies", card, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(24, 10), Vector2.zero); Slide("Allies", 0, 0, 0, 8, allies, f => Mathf.RoundToInt(f).ToString(), f => allies = Mathf.RoundToInt(f), () => { }, 370, Foam); Press(Right("Start", card, 14, 14, 158, 58), "Start the war", Flag, Ink, () => War.Begin(p, allies), 20);
    }
    Texture2D Face(ShipPlan p)
    {
        Texture2D t; if (faces.TryGetValue(p.id, out t) && t) return t; if (p.titanic) return null; if (p.id == "submarine") { t = SubFace(p); faces[p.id] = t; own.Add(t); return t; } try { var m = new ShipMaker(p); var g = m.Build(paint, crowd.boatCranes, crowd.boatPaint, crowd.boatHull); g.transform.position = new Vector3(4000, 0, -3000); float high = m.top + 12; foreach (var q in m.mastTop) high = Mathf.Max(high, q.y + 2); foreach (var f in m.funnelAt) high = Mathf.Max(high, f.y + m.pipeHigh + 2); t = Portrait.Take(g.transform, p.length, high); Toss(g); faces[p.id] = t; own.Add(t); return t; } catch (System.Exception e) { Debug.LogWarning("No picture of " + p.name + ": " + e.Message); return null; }
    }
    public Texture2D Fresh(ShipPlan p) { faces.Remove(p.id); return Face(p); }
    static void Toss(GameObject g) { var done = new HashSet<Mesh>(); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) if (f.transform.parent == g.transform && !f.name.StartsWith("Lifeboat")) done.Add(f.sharedMesh); g.SetActive(false); Destroy(g); foreach (var m in done) Destroy(m); }

    // ---- the Shipyard
    ShipPlan plan; GameObject model; bool away, stale; float wait; int page, part; Vector4 eye; Vector3 look; float turn, tip; Text slideText; static readonly string[] Pages = { "Hull", "Funnels", "Paint", "Name" }, Parts = { "Hull", "Stripe", "Bottom", "Cabins", "Funnels", "Funnel tops" }, Shapes = { "Classic", "Oval", "Tall", "Motor", "Modern", "Twin" };
    static readonly Vector3 Slip = new Vector3(4000, 0, 3600);

    void Build(ShipPlan p)
    {
        Lower(); plan = p == null ? Yard.New() : JsonUtility.FromJson<ShipPlan>(JsonUtility.ToJson(p)); page = part = 0; if (!away) { away = true; eye = new Vector4(cam.distance, cam.nearest, cam.farthest, 0); look = cam.look; turn = cam.yaw; tip = cam.tilt; } Launch(); cam.target = model.transform; cam.yaw = 222; cam.tilt = 8; Frame2(); Aim(true);
    }
    void Home() { away = false; cam.target = ship.transform; cam.distance = eye.x; cam.nearest = eye.y; cam.farthest = eye.z; cam.look = look; cam.yaw = turn; cam.tilt = tip; sea.follow = ship.transform; cam.Jump(); }
    void Scrap() { if (model) Toss(model); model = null; }
    void Launch() { Vector3 at = Slip; Quaternion q = Quaternion.identity; if (model) { at = model.transform.position; q = model.transform.rotation; } Yard.Shape(plan); var old = model; model = new ShipMaker(plan).Build(paint, crowd.boatCranes, crowd.boatPaint, crowd.boatHull); model.transform.SetPositionAndRotation(at, q); cam.target = model.transform; sea.follow = model.transform; if (old) Toss(old); stale = false; wait = .12f; }
    void Aim(bool jump) { float L = plan.length; cam.nearest = 30 + L * .12f; cam.farthest = L * 3 + 200; cam.distance = L * .88f + 40; cam.look = new Vector3(0, -L * .065f - 6, 0); if (jump) cam.Jump(); }
    void Changed(bool again = false) { stale = true; if (again) Frame2(); }

    void Frame2()
    {
        if (stale) Yard.Shape(plan); Frame(0); for (int i = 0; i < 4; i++) { int k = i; Press(Left(Pages[i], strip, 26 + i * 128, High - 58, 120, 46), Pages[i], page == i ? (Color)Ink : new Color(1, 1, 1, .38f), page == i ? Foam : Ink, () => { page = k; Frame2(); }, 18); }
        Press(Right("Save", strip, 26, High - 58, 176, 46), "Save and sail", Flag, Ink, () => { Yard.Shape(plan); Ships.Save(plan); Fleet.Sail(plan); }, 19); Press(Right("Back", strip, 212, High - 58, 96, 46), "Back", new Color(1, 1, 1, .38f), Ink, Show, 18);
        body = Rect("Page", strip, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(26, 14), new Vector2(-52, -86)); float top = High - 86 - 62; int type = Yard.TypeOf(plan);
        if (page == 0)
        {
            Chips("Type", Yard.Types, type, 0, top, k => { Yard.SetType(plan, k); Changed(true); Aim(false); }, 116);
            Slide("Length", 0, top - 78, Yard.Shortest(plan), Yard.Longest(plan), plan.length, f => Mathf.RoundToInt(f) + " m", f => { plan.length = Mathf.Round(f / 5) * 5; Changed(); }, () => { Changed(true); Aim(false); });
            float x = 0, y = top - 156; if (type == 2) { Chips("Carries", new[] { "Crates", "Containers", "Iron ore" }, plan.style, 0, y, k => { plan.style = k; plan.pipe = k == 1 ? ShipPlan.Pipe.Motor : ShipPlan.Pipe.Classic; Changed(true); }, 116); x = 520; } if (type == 4) { Step("Guns ahead", plan.fore, 1, 3, 0, y, k => plan.fore = k); Step("Guns behind", plan.aft, 1, 2, 300, y, k => plan.aft = k); x = 600; } if (type != 2) Step("Propellers", plan.screws, Yard.LeastScrews(plan), Yard.MostScrews(plan), x, y, k => plan.screws = k); if (type < 2) Step("Lifeboats", plan.boats, 2, Yard.MostBoats(plan), x + 300, y, k => plan.boats = k);
        }
        else if (page == 1)
        {
            Step("Funnels", plan.funnels, 1, Yard.MostFunnels(plan), 0, top, k => plan.funnels = k); if (type == 0 && plan.length < 500) { var h = Say(Left("Tip", body, 320, top, 400, 54), "Liners from 500 m can have up to eight", 17, Ink, TextAnchor.MiddleLeft); h.color = new Color32(16, 42, 52, 190); }
            Chips("Shape", Shapes, (int)plan.pipe, 0, top - 78, k => { plan.pipe = (ShipPlan.Pipe)k; Changed(true); }, 100); Slide("Height", 0, top - 156, .6f, 1.4f, plan.tall, f => Mathf.RoundToInt(f * 100) + " %", f => { plan.tall = f; Changed(); }, () => { });
        }
        else if (page == 2)
        {
            Chips("Paint", Parts, part, 0, top, k => { part = k; Frame2(); }, 116); float size = 62, room = ((RectTransform)transform).rect.width - 52, step = Mathf.Min(80, (room - size) / (Yard.Paints.Length - 1)); if (step < size + 6) size = step - 6;
            for (int i = 0; i < Yard.Paints.Length; i++) { Color32 c = Yard.Paints[i], had = Now(); bool on = c.r == had.r && c.g == had.g && c.b == had.b; if (on) Fill(Left("Ring", body, i * step - 5, top - 115, size + 10, size + 10), Ink, size * .5f + 5); if (on) Fill(Left("Gap", body, i * step - 2, top - 112, size + 4, size + 4), Haze, size * .5f + 2); var r = Left("Paint", body, i * step, top - 110, size, size); Press(r, null, c, Ink, () => { Set(c); Changed(true); }); r.GetComponent<Image>().pixelsPerUnitMultiplier = 47 / (size * .5f); }
        }
        else
        {
            var r = Left("Name", body, 0, top - 30, 460, 66); var im = Fill(r, Foam, 12, true); var t = Say(r, "", 28, Ink, TextAnchor.MiddleLeft, true); t.rectTransform.offsetMin = new Vector2(20, 0); t.rectTransform.offsetMax = new Vector2(-14, 0); t.supportRichText = false; var f = r.gameObject.AddComponent<InputField>(); f.textComponent = t; f.targetGraphic = im; f.characterLimit = 18; f.text = plan.name; f.onValueChanged.AddListener(s => plan.name = s.Trim()); f.caretWidth = 3; f.customCaretColor = true; f.caretColor = Ink;
            Press(Left("Other", body, 476, top - 30, 170, 66), "Another name", Ink, Foam, () => { string s = plan.name; while (s == plan.name) s = Yard.Names[Random.Range(0, Yard.Names.Length)]; f.text = s; }, 19);
        }
    }
    Color32 Now() { return part == 0 ? plan.hull : part == 1 ? plan.line : part == 2 ? plan.bottom : part == 3 ? plan.upper : part == 4 ? plan.funnel : plan.top; }
    void Set(Color32 c) { if (part == 0) plan.hull = c; else if (part == 1) plan.line = c; else if (part == 2) plan.bottom = c; else if (part == 3) plan.upper = c; else if (part == 4) plan.funnel = c; else plan.top = c; }

    void Label(string s, float x, float y) { Say(Left(s, body, x, y, 120, 54), s, 19, Ink, TextAnchor.MiddleLeft, true); }
    void Chips(string s, string[] all, int on, float x, float y, System.Action<int> go, float wide) { Label(s, x, y); for (int i = 0; i < all.Length; i++) { int k = i; Press(Left(all[i], body, x + 110 + i * (wide + 8), y, wide, 54), all[i], i == on ? (Color)Ink : new Color(1, 1, 1, .5f), i == on ? Foam : Ink, () => go(k), 17); } }
    void Step(string s, int n, int lo, int hi, float x, float y, System.Action<int> go)
    {
        Label(s, x, y); for (int d = -1; d <= 1; d += 2) { int m = n + d; var b = Press(Left(d < 0 ? "Less" : "More", body, x + (d < 0 ? 124 : 226), y, 54, 54), null, Ink, Foam, () => { go(m); Changed(true); }); b.interactable = m >= lo && m <= hi; Fill(Rect("Bar", b.transform, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(20, 4)), Foam); if (d > 0) Fill(Rect("Bar", b.transform, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(4, 20)), Foam); } Say(Left("Number", body, x + 178, y, 48, 54), n.ToString(), 26, Ink, TextAnchor.MiddleCenter, true);
    }
    void Slide(string s, float x, float y, float lo, float hi, float now, System.Func<float, string> tell, System.Action<float> go, System.Action end, float long_ = 500, Color? ink = null)
    {
        Color dark = ink ?? (Color)Ink; Label(s, x, y); if (ink != null) body.Find(s).GetComponentInChildren<Text>().color = dark; var r = Left("Slider", body, x + 124, y, long_, 54); Fill(r, new Color(0, 0, 0, 0), 0, true); var bar = Rect("Bar", r, new Vector2(0, .5f), new Vector2(1, .5f), Vector2.one * .5f, Vector2.zero, new Vector2(0, 10)); Fill(bar, new Color(1, 1, 1, .6f), 5); var area = Rect("Filled", r, new Vector2(0, .5f), new Vector2(1, .5f), Vector2.one * .5f, Vector2.zero, new Vector2(0, 10)); var fill = Rect("Fill", area, Vector2.zero, Vector2.one, Vector2.one * .5f, Vector2.zero, Vector2.zero); Fill(fill, ink == null ? Ink : Flag, 5); var way = Rect("Way", r, Vector2.zero, Vector2.one, Vector2.one * .5f, Vector2.zero, new Vector2(-44, 0)); var knob = Rect("Knob", way, Vector2.zero, new Vector2(0, 1), Vector2.one * .5f, Vector2.zero, new Vector2(44, -10)); var ki = Fill(knob, Flag, 22, true); var text = Say(Left("Value", body, x + long_ + 148, y, 60, 54), tell(now), 26, dark, TextAnchor.MiddleLeft, true);
        var sl = r.gameObject.AddComponent<Slider>(); sl.fillRect = fill; sl.handleRect = knob; sl.targetGraphic = ki; var n = sl.navigation; n.mode = Navigation.Mode.None; sl.navigation = n; sl.minValue = lo; sl.maxValue = hi; sl.value = now; sl.onValueChanged.AddListener(f => { go(f); text.text = tell(f); }); r.gameObject.AddComponent<Release>().go = end;
    }
    /// Tells when the finger lets go of a slider.
    public class Release : MonoBehaviour, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerDownHandler { public System.Action go; public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { } public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { if (go != null) go(); } }

    void Update()
    {
        DuelWait(); float dt = Time.unscaledDeltaTime; if (goal >= 0 && scroll) { float w = ((RectTransform)row.parent).rect.width, to = -Mathf.Clamp(goal, 0, Mathf.Max(0, row.sizeDelta.x - w)), x = Mathf.Lerp(row.anchoredPosition.x, to, 1 - Mathf.Exp(-dt * 10)); row.anchoredPosition = new Vector2(x, 0); if (Mathf.Abs(x - to) < 1) goal = -1; }
        if (!model) return; wait -= dt; if (stale && wait < 0) Launch(); float h = plan.length * .3f; var p = model.transform.position; float a = Waves.Height(p.x, p.z + h), b = Waves.Height(p.x, p.z - h), k = 1 - Mathf.Exp(-dt * .8f), calm = Mathf.Clamp01(140 / plan.length); p.y = Mathf.Lerp(p.y, (a + b) * .3f * calm, k); model.transform.position = p; model.transform.rotation = Quaternion.Slerp(model.transform.rotation, Quaternion.Euler(Mathf.Atan2(b - a, h * 2) * Mathf.Rad2Deg * calm, 0, Mathf.Sin(Time.time * .5f) * .7f * calm), k);
    }
}

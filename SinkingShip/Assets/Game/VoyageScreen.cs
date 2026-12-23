using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// The screen of Voyage: the big sea chart, the round map in the corner, and a few words.
/// PC keys: M opens the chart, F is fast forward.
public partial class Voyage
{
    [Header("Pictures")] public Texture2D chart, parts; public Sprite disc; public Font title, bold;
    const float Wide = 1600, High = 900, Left_ = 210, Top_ = 40; static readonly Color Ink = new Color32(24, 38, 44, 255), Rust = new Color32(150, 62, 30, 255), Paper = new Color32(213, 211, 196, 255), Pill = new Color(.19f, .22f, .27f, .88f), Red = new Color(.67f, .19f, .16f, .92f);
    RectTransform sheet, map, words_, play, small, inner, shipBig, shipSmall, ringBig, ringSmall; Text from, sail, note, speed; Image noteBack, veil; CanvasGroup rushLook; GameObject again, next; Button go; readonly List<RectTransform> dashBig = new List<RectTransform>(), dashSmall = new List<RectTransform>(), dots = new List<RectTransform>(); readonly RectTransform[] zoneBig = new RectTransform[4], zoneSmall = new RectTransform[4]; bool chartUp; public bool ChartUp { get { return chartUp; } } int wish = -1;

    // ---- small parts
    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static RectTransform Box(string n, Transform home, Vector2 corner, Vector2 at, Vector2 size) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(home, false); r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = at; r.sizeDelta = size; return r; }
    static RectTransform Sheet(string n, Transform home) { var r = Box(n, home, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    static Image Pic(RectTransform r, Sprite s, Color c, bool touch = false) { var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = touch; return i; }
    Text Say(RectTransform r, string s, int size, Color c, TextAnchor a, Font f) { var t = r.gameObject.AddComponent<Text>(); t.font = f; t.fontSize = size; t.text = s; t.color = c; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t; }
    static Button Press(Graphic i, System.Action go) { var b = i.gameObject.AddComponent<Button>(); var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; var c = b.colors; c.pressedColor = new Color(.7f, .7f, .7f); c.selectedColor = c.highlightedColor = Color.white; c.fadeDuration = .05f; b.colors = c; b.targetGraphic = i; b.onClick.AddListener(() => { Sounds.Play("Tap", .5f); go(); }); return b; }
    /// A dark round button or note with white words.
    Image Round(string n, Transform home, Vector2 corner, Vector2 at, Vector2 size, Color c, bool touch) { var i = Pic(Box(n, home, corner, at, size), disc, c, touch); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 47 / (size.y * .5f); return i; }
    /// Words you can tap on the chart.
    Button Word(string s, int size, Color c, Vector2 corner, Vector2 at, Vector2 area, TextAnchor a, System.Action go, out Text t) { t = Say(Box(s, words_, corner, at, area), s, size, Color.white, a, title); t.raycastTarget = true; var b = Press(t, go); var k = b.colors; k.normalColor = k.selectedColor = k.highlightedColor = c; k.pressedColor = c == Rust ? Ink : Rust; b.colors = k; return b; }
    /// A piece of the picture with all small parts, measured from its top left.
    Sprite Cut(float x, float y, float w, float h) { return Sprite.Create(parts, new Rect(x, 1024 - y - h, w, h), V(.5f, .5f), 100, 0, SpriteMeshType.FullRect); }
    static Vector2 Spot(Vector3 w) { Vector2 c = Isles.Chart(w); return V(c.x + Left_ - Wide / 2, High / 2 - c.y - Top_); }      // on the chart picture, from its middle

    // ---- making it
    void Draw()
    {
        foreach (var b in new[] { game.restartButton.gameObject, game.speedButton.gameObject, game.attackButton.gameObject, game.diveButton.gameObject, game.soundButton.gameObject, menu.menuButton.gameObject, harbour.open.gameObject, game.list, walker.button.gameObject }) b.SetActive(false); game.hint.enabled = game.glow.enabled = game.marker.enabled = false;
        var home = harbour.transform; Vector2 lt = V(0, 1), rt = V(1, 1), rb = V(1, 0), mid = V(.5f, .5f); play = Sheet("Voyage", home); play.SetAsFirstSibling();
        var m = Round("Menu", play, lt, V(26, -26), V(118, 52), Pill, true); Press(m, () => menu.menuButton.onClick.Invoke()); Say(Sheet("Text", m.transform), "Menu", 19, Color.white, TextAnchor.MiddleCenter, bold);
        var f = Round("Fast", play, lt, V(158, -26), V(122, 52), Pill, true); go = Press(f, () => Rush((gear + 1) % 3)); rushLook = f.gameObject.AddComponent<CanvasGroup>(); Pic(Box("Arrows", f.transform, V(0, .5f), V(20, 0), V(27, 20)), Cut(780, 690, 96, 72), Color.white); speed = Say(Box("Text", f.transform, V(1, .5f), V(-18, 0), V(56, 40)), "1x", 19, Color.white, TextAnchor.MiddleRight, bold);
        noteBack = Round("Note", play, V(.5f, 1), V(0, -26), V(200, 52), Pill, false); note = Say(Sheet("Text", noteBack.transform), "", 19, Color.white, TextAnchor.MiddleCenter, bold);
        var n = Round("Next island", play, rb, V(-30, 30), V(212, 66), Rust, true); Press(n, () => Chart(true)); Say(Sheet("Text", n.transform), "Next island", 24, Color.white, TextAnchor.MiddleCenter, bold); next = n.gameObject; var a = Round("Try again", play, rb, V(-30, 30), V(212, 66), Rust, true); Press(a, () => { if (Story.On) Story.Again(); else Retry(); }); Say(Sheet("Text", a.transform), "Try again", 24, Color.white, TextAnchor.MiddleCenter, bold); again = a.gameObject; again.SetActive(false);
        // the round map
        small = Box("Small map", play, rt, V(-22, -22), V(200, 200)); var hole = Pic(Box("Hole", small, mid, Vector2.zero, V(184, 184)), disc, Paper, true); hole.gameObject.AddComponent<Mask>(); Press(hole, () => Chart(true)); inner = Box("Chart", hole.transform, mid, Vector2.zero, V(Wide, High)); inner.localScale = Vector3.one * .95f; Sea(inner);
        ringSmall = Ring(inner); for (int i = 0; i < 4; i++) zoneSmall[i] = Zone(inner, i); for (int i = 0; i < 3; i++) dots.Add(Pic(Box("Torpedo", inner, mid, Vector2.zero, V(15, 15)), Cut(880, 780, 48, 48), Color.white).rectTransform); shipSmall = Ship(hole.transform, 1.25f); Pic(Box("Brass", small, mid, Vector2.zero, V(200, 200)), Cut(270, 610, 400, 400), Color.white);
        // the big chart, over everything
        sheet = Sheet("Sea chart", home.parent); Pic(sheet, null, Paper, true); map = Box("Map", sheet, mid, Vector2.zero, V(Wide, High)); Sea(map); ringBig = Ring(map); for (int i = 0; i < 4; i++) zoneBig[i] = Zone(map, i);
        for (int i = 0; i < 8; i++) { int k = i; var o = Isles.All[i]; Vector2 c = V(o.x + Left_ - Wide / 2, High / 2 - o.y - Top_); Say(Box("Name", map, V(.5f, .5f), c + V(o.lx, -o.ly + 6), V(10, 30)), o.name, 25, Ink, TextAnchor.MiddleLeft, title).rectTransform.pivot = V(0, .5f); var t = Pic(Box(o.name, map, mid, c, V(Mathf.Max(150, o.rx * 2.1f), Mathf.Max(140, o.ry * 2.4f))), null, Color.clear, true); if (!Story.On) Press(t, () => Tap(k)); }
        shipBig = Ship(map, 1.5f); words_ = Sheet("Words", sheet); Say(Box("Title", words_, lt, V(54, -22), V(400, 76)), Story.On ? "Story" : "Voyage", 62, Ink, TextAnchor.MiddleLeft, title); Say(Box("Tip", words_, lt, V(58, -98), V(400, 32)), Story.On ? "" : "Tap an island to sail there", 23, Ink, TextAnchor.MiddleLeft, title);
        Text no; Word("Back", 25, Ink, V(0, 0), V(40, 14), V(110, 66), TextAnchor.MiddleCenter, () => { if (Story.On) Back_(); else Chart(false); }, out no); from = Say(Box("Trip", words_, rb, V(-54, 84), V(500, 32)), "", 25, Ink, TextAnchor.MiddleRight, title); Word("Set sail", 46, Rust, rb, V(-54, 18), V(210, 70), TextAnchor.MiddleRight, () => { if (Story.On) { SetSail(); return; } int w = wish; Chart(false); Set(w); if (ship.Moored) helm.Set(3); }, out sail); Pic(Box("Compass", words_, rt, V(-34, -18), V(130, 150)), Cut(0, 610, 260, 300), Color.white);
        veil = Pic(Sheet("Dark", home.parent), null, Color.clear); veil.enabled = false; sheet.gameObject.SetActive(false); Zones_();
    }
    void Sea(RectTransform r) { var i = r.gameObject.AddComponent<RawImage>(); i.texture = chart; i.raycastTarget = false; }
    RectTransform Ship(Transform home, float size) { return Pic(Box("Ship", home, V(.5f, .5f), Vector2.zero, V(48, 16) * size), Cut(680, 610, 192, 64), Color.white).rectTransform; }
    RectTransform Ring(Transform home) { var r = Pic(Box("Ring", home, V(.5f, .5f), Vector2.zero, V(28, 28)), Cut(760, 780, 112, 112), Color.white).rectTransform; r.gameObject.SetActive(false); return r; }
    RectTransform Zone(Transform home, int i) { return Pic(Box(Isles.Zones[i].name, home, V(.5f, .5f), Vector2.zero, V(200, 120)), Cut(i % 2 * 500, i / 2 * 300, 500, 300), Color.white).rectTransform; }
    void Zones_() { for (int i = 0; i < 4; i++) foreach (var z in new[] { zoneBig[i], zoneSmall[i] }) { z.gameObject.SetActive(Isles.Shown(i)); z.localScale = Vector3.one * Isles.Size(i); z.anchoredPosition = Spot(Isles.World(Isles.Zones[i].x, Isles.Zones[i].y)); } }

    // ---- the red line
    void Dashes() { if (!map) return; Lay(dashBig, map, way, shipBig); Lay(dashSmall, inner, way, null); int t = Target; ringBig.gameObject.SetActive(t >= 0); ringSmall.gameObject.SetActive(t >= 0); if (t >= 0) ringBig.anchoredPosition = ringSmall.anchoredPosition = Spot(Isles.World(Isles.All[t].x + Isles.All[t].dx, Isles.All[t].y + Isles.All[t].dy)); }
    void Lay(List<RectTransform> l, Transform home, List<Vector3> path, Transform under)
    {
        int n = 0; if (path != null) { float need = 10; for (int i = 1; i < path.Count; i++) { Vector2 a = Spot(path[i - 1]), b = Spot(path[i]), d = b - a; float len = d.magnitude; while (need < len) { if (n == l.Count) { l.Add(Pic(Box("Dash", home, V(.5f, .5f), Vector2.zero, V(12, 3.6f)), Cut(680, 690, 80, 24), Color.white).rectTransform); if (under) l[n].SetSiblingIndex(under.GetSiblingIndex()); } l[n].gameObject.SetActive(true); l[n].anchoredPosition = a + d / len * need; l[n].localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); n++; need += 15; } need -= len; } }
        for (; n < l.Count; n++) l[n].gameObject.SetActive(false);
    }

    // ---- the chart
    /// Open or close the big chart. The sea waits while you look.
    public void Chart(bool on)
    {
        if (Story.On) { Map(on); return; } if (on && shut_) return; chartUp = on; sheet.gameObject.SetActive(on); Time.timeScale = on ? 0 : 1; gear = 0; if (!on) { if (wish != Target) { wish = Target; if (Target >= 0) Plot(); else { way = null; Dashes(); } } return; } wish = Target; if (Target >= 0) Plot(); Trip(); Place();
    }
    public void Tap(int island) { if (ship.Moored && island == At) return; wish = island; int was = Target; Target = island; Plot(); Target = was; int t = island; ringBig.gameObject.SetActive(true); ringBig.anchoredPosition = Spot(Isles.World(Isles.All[t].x + Isles.All[t].dx, Isles.All[t].y + Isles.All[t].dy)); Trip(); }
    void Trip() { bool on = wish >= 0; from.gameObject.SetActive(on); sail.gameObject.SetActive(on); if (on) from.text = Isles.All[At].name + " to " + Isles.All[wish].name; }
    void Place() { float w = sheet.rect.width, h = sheet.rect.height, s = Mathf.Max(Mathf.Clamp(w / 1180, .912f, 1), Mathf.Max(w / Wide, h / High)); map.localScale = Vector3.one * s; map.anchoredPosition = V(0, 0); shipBig.anchoredPosition = Spot(Story.On && chosen != Story.Now ? Story.Road(chosen)[0] : Here); shipBig.localEulerAngles = new Vector3(0, 0, 90 - ship.Heading); }
    void Veil(float a) { veil.enabled = a > 0; veil.color = new Color(.02f, .03f, .04f, Mathf.SmoothStep(0, 1, a)); veil.raycastTarget = a > 0; }

    // ---- every frame
    void Paint(float dt)
    {
        if (Naming) { NameLook(); Place(); return; } var k = Keyboard.current; if (k != null) { if (k.mKey.wasPressedThisFrame && (begun || !Story.On)) Chart(!chartUp); if (k.fKey.wasPressedThisFrame && !chartUp) Rush((gear + 1) % 3); } if (chartUp) { Place(); return; }
        Vector2 at = Spot(Here); inner.anchoredPosition = -at * .95f; shipSmall.localEulerAngles = new Vector3(0, 0, 90 - ship.Heading); for (int i = 0; i < 3; i++) { bool on = torps[i].live; if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on); if (on) dots[i].anchoredPosition = Spot(new Vector3(torps[i].head.x, 0, torps[i].head.y)); }
        bool can = CanRush; go.interactable = can; rushLook.alpha = can ? 1 : .5f; string s = Fast[gear] + "x"; if (speed.text != s) speed.text = s; welcome -= dt; bool sunk = lost || Story.On && ship.flood.Hit; if (again.activeSelf != sunk) again.SetActive(sunk); bool dock = ship.Moored && Target < 0 && !Story.On; if (next.activeSelf != dock) next.SetActive(dock);
        bool red = Close != Near_.Nothing && Close != Near_.Port && Close != Near_.Sos; string say = words; if (lost) { say = "She is sinking. Everybody into the boats!"; red = true; } else if (Incoming) { say = warnSide > 0 ? "Torpedo from the right! Turn right" : "Torpedo from the left! Turn left"; red = true; } else if (stuck > 0) { say = "Aground! Pull the lever back"; red = true; } else if (ship.Moored) { red = false; say = welcome > 0 ? "Welcome to " + Isles.All[At].name : Target < 0 ? Story.On ? null : "Tap Next island to choose where to go" : "Pull the lever to sail to " + Isles.All[Target].name; }
        bool show = say != null && !rescue.note.enabled; if (noteBack.gameObject.activeSelf != show) noteBack.gameObject.SetActive(show); if (!show) return; if (note.text != say) { note.text = say; noteBack.rectTransform.sizeDelta = V(note.preferredWidth + 56, 52); } noteBack.color = red ? Red : Pill;
    }
}

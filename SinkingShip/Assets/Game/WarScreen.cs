using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// The screen of War mode: hit points, names above the enemies, weapons, warnings, upgrades.
/// PC keys: Space shoots, 1 to 6 pick a weapon, X dives.
public partial class War
{
    [Header("Pictures")] public Sprite disc, gold, slate, blue, chevron; public Sprite[] icons;        // disc: white round, stretched into bars and cards. icons: the weapons in order, then shield, clock, wrench, list, dive
    static readonly Color Panel = new Color(.125f, .175f, .22f, .92f), Dim = new Color(.125f, .175f, .22f, .66f), Hurting = new Color(.95f, .27f, .19f), Cream = new Color(.94f, .93f, .9f), Honey = new Color(1, .80f, .42f); static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
    RectTransform root, fight, list, page, bar, note; Text health, wave, says; Image noteBack, bigIcon, loading, diving; Text bigName; readonly Image[] picks = new Image[6], loads = new Image[6]; float flash, noted, pending, shown = 1; Font bold;
    class Tag { public RectTransform r, bar; public Text name; public Image arrow; public Image[] level; public GameObject body; public int is_ = -1; } readonly List<Tag> tags = new List<Tag>(); const float TagWide = 92;

    // ---- small parts
    static RectTransform Box(string n, Transform home, Vector2 corner, Vector2 at, Vector2 size) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(home, false); r.anchorMin = r.anchorMax = corner; r.pivot = Vector2.one * .5f; r.anchoredPosition = at; r.sizeDelta = size; return r; }
    static RectTransform Sheet(string n, Transform home) { var r = Box(n, home, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    static Image Pic(RectTransform r, Sprite s, Color c, bool touch = false) { var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = touch; return i; }
    Image Card(RectTransform r, Color c, float radius, bool touch = false) { var i = Pic(r, disc, c, touch); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 47 / radius; return i; }
    Text Say(Transform home, string s, int size, Vector2 corner, Vector2 at, bool shade = true) { var t = Box("Text", home, corner, at, new Vector2(700, 40)).gameObject.AddComponent<Text>(); t.font = bold; t.fontSize = size; t.text = s; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; if (shade) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .45f); o.effectDistance = new Vector2(1, -1.5f); } return t; }
    static Button Press(Image i, System.Action go) { var b = i.gameObject.AddComponent<Button>(); var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; var c = b.colors; c.pressedColor = new Color(.7f, .7f, .7f); c.selectedColor = Color.white; c.fadeDuration = .05f; b.colors = c; b.targetGraphic = i; b.onClick.AddListener(() => { Sounds.Play("Tap", .5f); go(); }); return b; }
    Image Round(string n, Transform home, Sprite back, Sprite icon, string word, int size, Vector2 corner, Vector2 at, float wide, out Image load)
    {
        var r = Box(n, home, corner, at, Vector2.one * wide); var i = Pic(r, back, Color.white, true); Vector2 m = Vector2.one * .5f; load = Pic(Box("Loading", r, m, Vector2.zero, Vector2.one * wide * .93f), disc, new Color(.05f, .07f, .1f, .62f)); load.type = Image.Type.Filled; load.fillMethod = Image.FillMethod.Radial360; load.fillOrigin = 2; load.fillClockwise = false; load.fillAmount = 0; Pic(Box("Icon", r, m, new Vector2(0, wide * .11f), Vector2.one * wide * .58f), icon, Color.white); Say(r, word, size, m, new Vector2(0, -wide * .23f), false).name = "Word"; return i;
    }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    void Draw()
    {
        bold = harbour.bold; foreach (var b in new[] { game.restartButton.gameObject, game.speedButton.gameObject, game.attackButton.gameObject, game.diveButton.gameObject, harbour.open.gameObject, game.list, walker.button.gameObject }) b.SetActive(false); game.hint.enabled = game.glow.enabled = game.marker.enabled = false; ((RectTransform)game.soundButton.transform).anchoredPosition = V(139, -4); foreach (var g in harbour.hide) if (g && g.name == "Menu button") ((RectTransform)g.transform).anchoredPosition = V(6, -4);
        root = Sheet("War", harbour.transform); var air = Sheet("Names", root); air.gameObject.AddComponent<Canvas>(); names = air; fight = Sheet("Fight", root); Vector2 top = V(.5f, 1), corner = V(1, 0), mid = V(.5f, .5f); air.SetAsFirstSibling(); root.SetAsFirstSibling();
        Card(Box("Wave", fight, top, V(0, -44), V(270, 52)), Dim, 26); wave = Say(fight, "", 21, top, V(0, -44), false); Card(Box("Back", fight, top, V(0, -84), V(290, 11)), new Color(.08f, .11f, .14f, .7f), 5.5f); bar = Box("Bar", fight, top, V(-143, -84), V(286, 7)); bar.pivot = V(0, .5f); Card(bar, Cream, 3.5f); Card(Box("Health", fight, top, V(0, -108), V(226, 27)), Dim, 13.5f); health = Say(fight, "", 16, top, V(0, -108), false);
        note = Box("Note", fight, top, V(0, -155), V(100, 46)); noteBack = Card(note, Dim, 23); says = Say(note, "", 19, mid, Vector2.zero, false); note.gameObject.SetActive(false);
        Image no; var fire = Round("Fire", fight, gold, icons[0], "", 24, corner, V(-112, 112), 172, out loading); bigIcon = fire.transform.Find("Icon").GetComponent<Image>(); bigName = fire.transform.Find("Word").GetComponent<Text>(); var h = fire.gameObject.AddComponent<HelmPart>(); h.Down = p => { Hold(true); Open(false); }; h.Up = p => holding = false; h.Drag = p => { };
        Press(Round("Weapons", fight, slate, icons[9], "Weapons", 16, corner, V(-268, 82), 118, out no), () => Open(!list.gameObject.activeSelf)); Press(Round("Dive", fight, blue, icons[10], "Dive", 16, corner, V(-82, 262), 118, out diving), () => { if (!Dive() && dipping < 0) Note("The dive tanks are filling", 1.2f, false); });
        list = Box("List", fight, corner, V(-390, 276), V(364, 252)); Card(list, Panel, 24, true); for (int i = 0; i < 6; i++) { int w = i; picks[i] = Round(Weapons[i], list, slate, icons[i], Weapons[i], i == Depth ? 12 : 14, mid, V((i % 3 - 1) * 114, 59 - i / 3 * 118), 108, out loads[i]); Press(picks[i], () => Pick(w)); } Open(false); Pick(0);
    }
    RectTransform names;
    void Pick(int w) { if (!Has(w)) return; weapon = w; bigIcon.sprite = icons[w]; bigName.text = Weapons[w]; bigName.fontSize = Weapons[w].Length > 8 ? 21 : 25; for (int i = 0; i < 6; i++) picks[i].sprite = i == w ? gold : slate; Open(false); }
    void Open(bool on) { list.gameObject.SetActive(on); }
    void Hold(bool on) { holding = on; pending = on ? 1.2f : 0; }

    /// A line of words under her hit points. Red ones are warnings.
    void Note(string s, float seconds, bool red) { if (!red && danger > 0) return; says.text = s; noted = seconds; noteBack.color = red ? new Color(.74f, .13f, .09f, .92f) : Dim; note.gameObject.SetActive(true); note.sizeDelta = V(says.preferredWidth + 52, 46); }
    void Warn(string s, float seconds) { if (Stage > 1) return; danger = 0; Note(s, seconds, true); danger = seconds; Sounds.Play("War_Alert", .55f); }
    void Hush() { danger = noted = 0; note.gameObject.SetActive(false); Open(false); }

    // ---- between the waves
    /// 0 the fight, 2 pick an upgrade, 3 lost.
    void Show(int what)
    {
        if (page) Destroy(page.gameObject); page = null; Hush(); Hold(false); fight.gameObject.SetActive(what == 0); names.gameObject.SetActive(what == 0); helm.gameObject.SetActive(what == 0); if (what == 0) return;
        page = Sheet("Page", root); Vector2 top = V(.5f, 1), low = V(.5f, 0); Say(page, what == 3 ? "Your ship is lost" : Boss ? "Bulllen is beaten" : "Wave " + (Wave + 1) + " won", 52, top, V(0, -112)); Say(page, what == 2 ? "Pick one upgrade for your ship" : "You reached wave " + (Wave + 1) + (Record ? ", your new best" : Raid.Best > Wave + 1 ? ". Your best is wave " + Raid.Best : ""), 23, top, V(0, -162));
        if (what > 2) { Big("Menu", V(140, 96), Panel, Color.white, () => { foreach (var g in harbour.hide) if (g && g.name == "Menu button") g.GetComponent<Button>().onClick.Invoke(); }); Big("Try again", V(-140, 96), new Color(.86f, .58f, .13f), Color.white, Retry); return; }
        var icon = new[] { 6, 0, 2, 1, 7, 3, 4, 8 }; for (int i = 0; i < 3; i++)
        {
            int k = i, u = offer[i]; var r = Box("Card " + (i + 1), page, low, V((i - 1) * 290, 226), V(270, 250)); Press(Card(r, Panel, 22, true), () => Take(k)); Vector2 m = V(.5f, .5f); Pic(Box("Ring", r, m, V(0, 55), V(108, 108)), i == 0 ? gold : slate, Color.white); Pic(Box("Icon", r, m, V(0, 55), V(72, 72)), icons[icon[u]], Color.white); Say(r, Names[u], 23, m, V(0, -34), false); Say(r, Tell(u), 17, m, V(0, -67), false).color = Honey;
        }
        string s = "Next: " + Raid.Tell(Wave + 2) + (Raid.Level(Wave + 2) > Level ? ". Enemies reach level " + Raid.Level(Wave + 2) : Raid.Might(Wave + 2) > Might ? ". Enemies get stronger" : ""); var next = Box("Next", page, low, V(0, 58), V(100, 46)); Card(next, Panel, 23); next.sizeDelta = V(Say(next, s, 18, V(.5f, .5f), Vector2.zero, false).preferredWidth + 52, 46);
    }
    void Big(string s, Vector2 at, Color c, Color ink, System.Action go) { var r = Box(s, page, V(.5f, 0), at, V(250, 74)); Press(Card(r, c, 37, true), go); Say(r, s, 26, V(.5f, .5f), Vector2.zero, false).color = ink; }

    // ---- every frame
    Tag Fresh()
    {
        var g = new Tag { r = Box("Name", names, V(0, 0), Vector2.zero, V(TagWide, 9)) }; Vector2 m = V(.5f, .5f); var body = Box("Body", g.r, m, Vector2.zero, V(TagWide, 9)); g.body = body.gameObject; Card(body, new Color(.08f, .1f, .13f, .78f), 4.5f); g.bar = Box("Bar", body, V(0, .5f), V(2, 0), V(TagWide - 4, 5)); g.bar.pivot = V(0, .5f); Card(g.bar, Hurting, 2.5f); g.name = Say(body, "", 15, m, V(0, 15));
        g.level = new Image[3]; for (int i = 0; i < 3; i++) g.level[i] = Pic(Box("Level", body, m, Vector2.zero, V(20, 13)), chevron, Hurting); g.arrow = Pic(Box("Arrow", g.r, m, Vector2.zero, V(46, 30)), chevron, Hurting); tags.Add(g); return g;
    }
    void Label(int n, Foe f, Camera c)
    {
        var g = n < tags.Count ? tags[n] : Fresh(); bool known = !f.Hidden || f.seen > 0; Vector3 s = c.WorldToScreenPoint(f.Plane ? f.t.position + Vector3.up * 24 : new Vector3(f.at.x, f.Hidden ? 4 : f.high * 1.02f + 6, f.at.z)); float w = Screen.width, h = Screen.height, k = h / 820f; bool ahead = s.z > 0, on = ahead && s.x > 20 * k && s.x < w - 20 * k && s.y > 0 && s.y < h; if (!g.r.gameObject.activeSelf) g.r.gameObject.SetActive(true); g.body.SetActive(on && known); g.arrow.enabled = !on && known && !f.Friend;
        if (!known) return; if (on) { s.y = Mathf.Min(s.y, h - (Mathf.Abs(s.x - w * .5f) < 215 * k ? 228 : 48) * k); s.z = 0; g.r.position = s; g.bar.sizeDelta = V(Mathf.Max(5, (TagWide - 4) * f.hp / f.most), 5); int is_ = (int)f.kind * 10 + f.level; if (g.is_ != is_ || g.name.text == "" && f.rival) { g.is_ = is_; g.name.text = f.Friend ? "" : f.name; g.bar.GetComponent<Image>().color = f.Friend ? new Color(.25f, .78f, .86f) : Hurting; for (int i = 0; i < 3; i++) { g.level[i].enabled = !f.Friend && !f.rival && i < f.level; g.level[i].rectTransform.anchoredPosition = V((i - (f.level - 1) * .5f) * 20, 34); } } g.name.color = f == Marked ? Honey : Color.white; return; }
        Vector2 m = V(w * .5f, h * .5f), d = (Vector2)s - m; if (!ahead) d = -d; if (d.sqrMagnitude < 1) d = Vector2.down; if (!ahead && d.y > -Mathf.Abs(d.x) * .3f) d.y = -Mathf.Abs(d.x) * .3f; float fit = Mathf.Min((w * .5f - 40 * k) / Mathf.Max(1, Mathf.Abs(d.x)), (h * .5f - 40 * k) / Mathf.Max(1, Mathf.Abs(d.y))); g.r.position = m + d * fit; g.arrow.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
    }
    void Paint()
    {
        float dt = Time.unscaledDeltaTime; if (Stage == 3 && stage > 5.5f && !page && !Duel) Show(3); if (!fight.gameObject.activeSelf) return; flash -= dt; if (noted > 0 && (noted -= Time.deltaTime) <= 0) note.gameObject.SetActive(false);
        wave.text = Duel ? "Against " + (rival.name == "Submarine" ? "a submarine" : rival.name) : "Wave " + (Wave + 1) + (Record ? ", new best" : Raid.Best > Wave + 1 ? ", best " + Raid.Best : ""); shown = Mathf.MoveTowards(shown, hp / most, dt * .5f); bar.sizeDelta = V(Mathf.Max(7, 286 * shown), 7); bar.GetComponent<Image>().color = flash > 0 || hp < most * .25f ? Hurting : Cream; health.text = "Your ship " + Mathf.CeilToInt(hp).ToString("N0", Plain) + " / " + most.ToString("N0", Plain);
        loading.fillAmount = Loading(weapon); diving.fillAmount = Diving; if (list.gameObject.activeSelf) for (int i = 0; i < 6; i++) loads[i].fillAmount = Loading(i); var c = Camera.main; int n = 0; if (Stage < 2) foreach (var f in all) if (!f.Dead) Label(n++, f, c); for (; n < tags.Count; n++) if (tags[n].r.gameObject.activeSelf) tags[n].r.gameObject.SetActive(false);
    }
    void Keys()
    {
        pending -= Time.unscaledDeltaTime; if (Stage > 1) { pending = 0; holding = false; return; } if (pending > 0 && !holding && Fire(weapon)) pending = 0; var k = Keyboard.current; if (k == null) return; if (k.spaceKey.wasPressedThisFrame) Hold(true); if (k.spaceKey.wasReleasedThisFrame) holding = false; if (k.xKey.wasPressedThisFrame) Dive(); for (int i = 0; i < 6; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) Pick(i);
    }
}

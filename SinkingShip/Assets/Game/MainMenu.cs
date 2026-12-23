using UnityEngine;
using UnityEngine.UI;

/// The start screen: your ship sails slowly through fog, with the words on the left. Sandbox opens the ship choice.
/// Going from the menu to play and back starts the scene again, so nothing of the fog can stay behind.
/// New modes: add a line in Words. Only put them in when they work.
[DefaultExecutionOrder(-600)]    // before the ship is put in the water
public class MainMenu : MonoBehaviour
{
    public static bool Open = true; static bool far;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void First() { Open = true; far = false; }

    public Font font, plain; public Harbour harbour; public OrbitCamera cam; public Sinking ship; public Waves sea; public Light sun; public Button menuButton; public TextAsset thanks;
    static readonly int Mist = Shader.PropertyToID("_Mist"); static readonly Color Ink = new Color32(24, 38, 44, 255);
    const float Aside = .18f;                    // how far right of the middle she lies, as a part of half the screen
    CanvasGroup words, page; Text sound; ScrollRect roll; float level, clear, thick, dist, high, yaw, rough, power, shade, glow; Color light, sky, side, ground; bool credits;

    void Awake()
    {
        if (Open || War.On || Story.On && Story.Mark > 0) { Sinking.AtSea = true; far = true; } else if (far) { Sinking.AtSea = false; far = false; } Port.Stand(Voyage.On && !Open ? Voyage.At : -1);
        Shader.SetGlobalVector(Mist, Vector4.zero); OrbitCamera.Still = false; menuButton.onClick.AddListener(() => { Sounds.Play("Tap", .5f); Open = true; War.Leave(); Voyage.Leave(); Fleet.Again(); });
    }
    void OnDestroy() { Shader.SetGlobalVector(Mist, Vector4.zero); OrbitCamera.Still = false; }

    void Start()
    {
        if (!Open) { enabled = false; return; }
        dist = cam.distance * 1.22f; cam.tilt = 13; high = cam.look.y; yaw = cam.yaw; rough = sea.roughness; power = sun.intensity; light = sun.color; shade = sun.shadowStrength; glow = RenderSettings.reflectionIntensity; sky = RenderSettings.ambientSkyColor; side = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
        harbour.Quiet(); level = 1; Words(); Page(); Frame(); cam.Jump(); Weather();
    }

    // ---- the words
    static RectTransform Box(string n, Transform parent, Vector2 corner, Vector2 at, Vector2 size) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = at; r.sizeDelta = size; return r; }
    static CanvasGroup Sheet(string n, Transform parent) { var r = Box(n, parent, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r.gameObject.AddComponent<CanvasGroup>(); }
    Text Say(RectTransform r, string s, int size, TextAnchor a, Font f) { var t = r.gameObject.AddComponent<Text>(); t.font = f; t.fontSize = size; t.text = s; t.color = Ink; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t; }
    /// A word you can tap. The touch area is much bigger than the letters.
    Text Word(Transform parent, string s, int size, Vector2 corner, Vector2 at, Vector2 area, TextAnchor a, System.Action go)
    {
        var t = Say(Box(s, parent, corner, at, area), s, size, a, font); t.color = Color.white; t.raycastTarget = true; var b = t.gameObject.AddComponent<Button>(); b.targetGraphic = t; var c = b.colors; c.normalColor = c.selectedColor = c.highlightedColor = Ink; c.pressedColor = new Color32(150, 62, 30, 255); c.fadeDuration = .06f; b.colors = c;
        var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n; b.onClick.AddListener(() => { Sounds.Play("Tap", .5f); go(); }); return t;
    }
    void Words()
    {
        words = Sheet("Main menu", harbour.transform); Vector2 top = new Vector2(0, 1), right = Vector2.one;
        var name = Say(Box("Title", words.transform, top, new Vector2(54, -34), new Vector2(500, 230)), "Sinking\nShip", 112, TextAnchor.UpperLeft, font); name.lineSpacing = .8f;
        var modes = new (string, System.Action)[] { ("Story", Story.Go), ("Sandbox", harbour.Show), ("War", harbour.ShowWar), ("Voyage", harbour.ShowVoyage), ("Two players", harbour.ShowDuel) };
        for (int i = 0; i < modes.Length; i++) Word(words.transform, modes[i].Item1, 46, Vector2.zero, new Vector2(58, 44 + (modes.Length - 1 - i) * 84), new Vector2(330, 84), TextAnchor.MiddleLeft, modes[i].Item2);
        Word(words.transform, "Credits", 25, right, new Vector2(-34, -22), new Vector2(108, 60), TextAnchor.MiddleCenter, () => credits = true);
        sound = Word(words.transform, "", 25, right, new Vector2(-148, -22), new Vector2(130, 60), TextAnchor.MiddleCenter, () => { Sounds.Off = !Sounds.Off; Hear(); }); Hear();
        Word(words.transform, "Shipyard", 25, right, new Vector2(-284, -22), new Vector2(124, 60), TextAnchor.MiddleCenter, harbour.NewShip);
    }
    void Hear() { sound.text = Sounds.Off ? "Sound off" : "Sound on"; }

    /// Everybody whose work is in the game.
    void Page()
    {
        page = Sheet("Credits", harbour.transform); Word(page.transform, "Back", 34, new Vector2(1, 1), new Vector2(-40, -26), new Vector2(150, 76), TextAnchor.MiddleRight, () => { credits = false; roll.verticalNormalizedPosition = 1; });
        Say(Box("Head", page.transform, new Vector2(0, 1), new Vector2(58, -30), new Vector2(500, 80)), "Credits", 62, TextAnchor.MiddleLeft, font);
        var view = Sheet("View", page.transform).GetComponent<RectTransform>(); view.offsetMin = new Vector2(58, 0); view.offsetMax = new Vector2(-58, -128); view.gameObject.AddComponent<RectMask2D>(); var touch = view.gameObject.AddComponent<Image>(); touch.color = Color.clear;
        var r = Box("Text", view, new Vector2(0, 1), Vector2.zero, new Vector2(900, 100)); var t = Say(r, thanks.text, 23, TextAnchor.UpperLeft, plain); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.lineSpacing = 1.2f; r.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        roll = view.gameObject.AddComponent<ScrollRect>(); roll.content = r; roll.viewport = view; roll.horizontal = false; roll.scrollSensitivity = 40; Show(page, 0);
    }
    static void Show(CanvasGroup g, float a) { g.alpha = a; g.blocksRaycasts = g.interactable = a > .5f; }

    // ---- the picture
    void Frame()
    {
        var c = cam.GetComponent<Camera>(); float to = dist * Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad) * c.aspect * Aside; Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        cam.yaw = yaw; cam.look = new Vector3(-right.x * to, high, -right.z * to); cam.distance = dist;
    }
    void Weather()
    {
        float k = level; Shader.SetGlobalVector(Mist, new Vector4(k, dist * Mathf.Lerp(.55f, 1.9f, Mathf.SmoothStep(0, 1, clear)), Mathf.SmoothStep(0, .94f, thick), Time.time * .035f % 1000));
        sea.roughness = Mathf.Lerp(rough, rough * .75f, k); sun.intensity = Mathf.Lerp(power, .5f, k); sun.color = Color.Lerp(light, new Color(.95f, 1, .97f), k); sun.shadowStrength = Mathf.Lerp(shade, .2f, k); RenderSettings.reflectionIntensity = Mathf.Lerp(glow, .4f, k);
        RenderSettings.ambientSkyColor = Color.Lerp(sky, new Color(.60f, .66f, .66f), k); RenderSettings.ambientEquatorColor = Color.Lerp(side, new Color(.46f, .51f, .51f), k); RenderSettings.ambientGroundColor = Color.Lerp(ground, new Color(.16f, .20f, .21f), k);
    }
    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); bool yard = harbour.Away, mine = !harbour.Shown; ship.order = .35f; ship.rudder = 0; OrbitCamera.Still = !yard;
        level = Mathf.MoveTowards(level, yard ? 0 : 1, dt / .6f); clear = Mathf.MoveTowards(clear, 1, dt / 3.5f); thick = Mathf.MoveTowards(thick, credits ? 1 : 0, dt / .7f);      // she comes out of the fog once, at the start
        if (mine) Frame(); Weather(); Show(words, mine ? 1 - thick : 0); Show(page, mine ? thick : 0);
    }
}
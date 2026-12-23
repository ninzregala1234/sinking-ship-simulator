using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// Adds the torpedo, effects and buttons to the sea scene. Safe to run again.
public static class GameBuilder
{
    const string Dir = "Assets/Game/";

    [MenuItem("Sinking Ship/4 Add torpedo and buttons")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Sea.unity");
        foreach (var n in new[] { "Game", "Screen", "EventSystem" }) { var old = GameObject.Find(n); if (old) Object.DestroyImmediate(old); }
        foreach (var n in new[] { "Puff.mat", "Button_Torpedo_old.png" }) AssetDatabase.DeleteAsset(Dir + n);
        var spark = Mat("Spark", 7, 1); spark.mainTexture = PuffPicture(); var cloud = CloudPicture();

        var root = new GameObject("Game"); var fx = root.AddComponent<Effects>(); fx.spark = spark; fx.spray = Blaze("Spray", cloud, 0, 1, 1, .22f, .6f); fx.blast = Blaze("Fireball", cloud, 1.25f, 1.5f, 3.4f, .55f, 0); fx.flame = Blaze("Flame", cloud, .9f, .8f, 1.9f, .7f, 0); fx.soot = Blaze("Soot", cloud, 0, 1, 1, .6f, 0); fx.scrap = Keep("Scrap", "Sinking Ship/Wound"); fx.scrap.SetColor("_BaseColor", new Color(1, 1, 1, 0));
        var ship = GameObject.Find("Ship"); var sink = ship.GetComponent<Sinking>(); if (!sink) sink = ship.AddComponent<Sinking>(); sink.effects = fx; ShipMapBuilder.Build(); OneFunnel.Fit(ship); sink.shape = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Ship/ShipShape.bytes"); sink.inside = Keep("Inside", "Sinking Ship/Wound");
        var steel = Mat2("Torpedo", new Color(.16f, .18f, .19f)); var brass = Mat2("Brass", new Color(.72f, .47f, .2f));
        var torp = new GameObject("Torpedo"); torp.transform.SetParent(root.transform);
        Part(PrimitiveType.Capsule, torp, steel, Vector3.zero, new Vector3(1.5f, 5, 1.5f), new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, torp, brass, new Vector3(0, 0, 3.6f), new Vector3(1.55f, .35f, 1.55f), new Vector3(90, 0, 0));
        Part(PrimitiveType.Cube, torp, steel, new Vector3(0, 0, -4.4f), new Vector3(2.8f, .12f, 1.1f), Vector3.zero);
        Part(PrimitiveType.Cube, torp, steel, new Vector3(0, 0, -4.4f), new Vector3(.12f, 2.8f, 1.1f), Vector3.zero);

        var bomb = new GameObject("Bomb"); bomb.transform.SetParent(root.transform); bomb.AddComponent<MeshFilter>().sharedMesh = BombShape(); bomb.AddComponent<MeshRenderer>().sharedMaterials = new[] { Mat2("Bomb", new Color(.19f, .21f, .16f)), Mat2("Bomb band", new Color(.62f, .46f, .1f)) };

        // the big attacks
        var noise = Models.NoisePicture(); var iron = Mat2("Mine", Color.white * 1.15f); iron.SetTexture("_BaseMap", Models.IronPicture()); iron.SetFloat("_Smoothness", .45f); var ice = Keep("Ice", "Sinking Ship/Ice"); ice.SetTexture("_Noise", noise); ice.SetFloat("_Size", 1); var chip = Keep("Ice block", "Sinking Ship/Ice"); chip.SetTexture("_Noise", noise); chip.SetFloat("_Size", 5);
        var hull = Mat2("Cargo hull", Color.white); hull.SetTexture("_BaseMap", Models.HullPicture()); hull.SetFloat("_Smoothness", .4f);
        var bergMesh = Models.Berg("Berg", 12, 240, 130, new Vector3(30, 46, 46), false);
        var mine = Add<Mine>(root, sink, fx); mine.model = Thing("Mine", root, Models.Mine(), iron, Mat2("Mine horns", new Color(.34f, .33f, .30f)));
        var berg = Add<Iceberg>(root, sink, fx); berg.model = Thing("Iceberg", root, bergMesh, ice); berg.chunk = Thing("Ice block", root, Models.Berg("Ice block", 5, 14, 9, Vector3.one, true), chip); berg.reach = Models.Reach(bergMesh, -1);
        var storm = Add<Storm>(root, sink, fx); storm.sea = GameObject.Find("Sea").GetComponent<Waves>(); storm.sun = GameObject.Find("Sun").GetComponent<Light>(); storm.bolt = Mat("Bolt", 7, 1); storm.bolt.mainTexture = Models.BoltPicture();
        var ram = Add<Ram>(root, sink, fx); ram.model = Thing("Cargo ship", root, Models.Cargo(), hull, Mat2("Cargo deck", new Color(.33f, .20f, .13f)), Mat2("Cargo white", new Color(.80f, .78f, .72f)), Mat2("Cargo dark", new Color(.05f, .055f, .06f)), Mat2("Cargo funnel", new Color(.62f, .16f, .07f)), Mat2("Cargo masts", new Color(.62f, .45f, .22f)));
        var boil = Add<Boiler>(root, sink, fx); fx.drops = Keep("Rain", "Sinking Ship/Rain");
        var split = Add<Split>(root, sink, fx); var bed = root.AddComponent<Seabed>(); bed.look = Keep("Seabed", "Sinking Ship/Seabed"); sink.seabed = bed; var ty = Add<Typhoon>(root, sink, fx); ty.storm = storm; var ro = Add<Rogue>(root, sink, fx); ro.storm = storm; var ts = Add<Tsunami>(root, sink, fx); ts.storm = storm; ts.rogue = ro; ts.mud = Keep("Harbour mud", "Sinking Ship/Seabed"); ts.mud.SetColor("_Tone", new Color(.25f, .245f, .22f)); var inr = ship.GetComponent<Inside>(); if (!inr) inr = ship.AddComponent<Inside>(); inr.look = Keep("Rooms", "Sinking Ship/Room"); inr.ship = sink; sink.inner = inr; var cr = root.AddComponent<Crowd>(); cr.ship = sink; cr.effects = fx; sink.crowd = cr; cr.look = Keep("People", "Sinking Ship/People"); PeopleModels.Boat(out cr.boatHull, out cr.boatCranes); cr.shapes = new Mesh[10]; cr.skins = new Texture2D[3];
        var folk = new[] { "Man", "Lady", "Sailor" }; for (int i = 0; i < 3; i++) { FolkModels.Read(folk[i], Crowd.Copies).CopyTo(cr.shapes, i * 3); cr.skins[i] = FolkModels.Look(folk[i]); } cr.moves = FolkModels.Moves(folk, Crowd.Moments); cr.shapes[9] = FolkModels.Oar(PeopleModels.Many("People_Oar_far", 3, false, Crowd.Copies[2]), Crowd.Copies[2]);
        cr.boatPaint = Mat2("Boat paint", Color.white); var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Ship/Ship_Paint.mat"); cr.boatPaint.SetTexture("_BaseMap", paint.GetTexture("_BaseMap")); cr.boatPaint.SetColor("_BaseColor", paint.GetColor("_BaseColor")); cr.rope = Mat2("Rope", new Color(.30f, .24f, .15f));
        var rs = root.AddComponent<Rescue>(); rs.ship = sink; rs.effects = fx; rs.crowd = cr; cr.rescue = rs; rs.paint = Keep("Other ship", "Sinking Ship/Ship paint"); rs.paint.SetFloat("_Solid", 1);
        var po = root.AddComponent<Port>(); po.ship = sink; po.rescue = rs; ts.port = po; po.rope = cr.rope; po.look = Keep("Port", "Sinking Ship/Port"); FolkModels.Harbour(po, po.look);
        var fl = ship.GetComponent<Fleet>(); if (!fl) fl = ship.AddComponent<Fleet>(); fl.paint = Keep("My ship", "Sinking Ship/Ship paint"); fl.paint.SetFloat("_Solid", 0); fl.shape = sink.shape; fl.cam = Object.FindFirstObjectByType<OrbitCamera>(); fl.crowd = cr; EditorUtility.SetDirty(fl);
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Sea/Sky.mat"); var skyPic = skyMat.GetTexture("_Tex"); skyMat.shader = Shader.Find("Sinking Ship/Sky"); skyMat.SetTexture("_Tex", skyPic); skyMat.SetTexture("_Noise", noise); skyMat.SetFloat("_Exposure", 1); EditorUtility.SetDirty(skyMat);

        var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        var canvas = new GameObject("Screen").AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.gameObject.AddComponent<GraphicRaycaster>();
        var sc = canvas.gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1180, 820); sc.matchWidthOrHeight = 1;
        var safe = new GameObject("Safe area", typeof(RectTransform)); safe.transform.SetParent(canvas.transform, false); safe.AddComponent<SafeArea>();
        var sr = (RectTransform)safe.transform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;

        var g = root.AddComponent<Game>(); g.ship = sink; g.effects = fx; g.crowd = root.GetComponent<Crowd>(); g.others = new Attack[] { mine, berg, storm, ram, boil, split, ty, ro, ts }; g.torpedoModel = torp; g.bombModel = bomb;
        g.marker = Pic("Marker", "Aim_Marker", sr, new Vector2(.5f, .5f), Vector2.zero, new Vector2(110, 110)); g.marker.raycastTarget = false; g.marker.enabled = false;
        g.hint = Pic("Hint", "Aim_Hint_Bomb", sr, new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(420, 90)); g.hint.raycastTarget = false; g.hint.enabled = false;
        rs.note = Pic("Note", "Note_Sos", sr, new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(420, 90)); rs.note.raycastTarget = false; rs.note.enabled = false; rs.notes = new[] { Get("Note_Sos"), Get("Note_Coming"), Get("Note_Safe"), Get("Note_Sail") };
        g.glow = Pic("Glow", "Aim_Glow", sr, new Vector2(1, 0), new Vector2(-4, 4), new Vector2(218, 218)); g.glow.raycastTarget = false; g.glow.enabled = false;
        var ht = Get("Aim_Hint"); var hw = Get("Aim_Hint_Water"); g.hintPictures = new[] { ht, Get("Aim_Hint_Bomb"), hw, hw, ht, Get("Aim_Hint_Side"), ht, ht }; g.attackPicture = Get("Button_Attack");
        g.attackButton = Btn("Attack button", "Button_Attack", sr, new Vector2(1, 0), new Vector2(-4, 4), new Vector2(218, 218), 28); var c0 = g.attackButton.colors; c0.fadeDuration = .05f; g.attackButton.colors = c0; g.diveButton = Btn("Dive button", "Button_Dive", sr, new Vector2(1, 0), new Vector2(-4, 4), new Vector2(218, 218), 28); g.diveButton.colors = c0; g.divePictures = new[] { Get("Button_Dive"), Get("Button_Surface") }; g.diveButton.gameObject.SetActive(false);
        var names = new[] { "Torpedo", "Bomb", "Mine", "Iceberg", "Storm", "Ram", "Boiler", "Split" }; var shown = (string[])names.Clone(); shown[4] = "Weather"; g.weaponPictures = System.Array.ConvertAll(names, n => Get("Button_" + n)); var row = Pic("Attack list", "List_Back7", sr, new Vector2(1, 0), new Vector2(-192, 32), new Vector2(524, 266)); g.list = row.gameObject; g.picks = new Button[names.Length];
        for (int i = 0; i < names.Length; i++) g.picks[i] = Btn(shown[i], "List_" + shown[i], row.rectTransform, new Vector2(0, 1), new Vector2(34 + i % 4 * 114, -34 - i / 4 * 104), new Vector2(104, 94), 0);
        var sky2 = new[] { "Storm", "Typhoon", "Rogue", "Tsunami" }; var row2 = Pic("Weather list", "List_Back4", sr, new Vector2(1, 0), new Vector2(-192, 32), new Vector2(524, 162)); g.weather = row2.gameObject; g.skies = new Button[4]; for (int i = 0; i < 4; i++) g.skies[i] = Btn(sky2[i], "List_" + sky2[i], row2.rectTransform, new Vector2(0, 1), new Vector2(34 + i * 114, -34), new Vector2(104, 94), 0);
        g.restartButton = Btn("Restart button", "Button_Restart", sr, new Vector2(0, 1), new Vector2(0, -4), new Vector2(189, 106), 14);
        var h = new GameObject("Helm", typeof(RectTransform)); h.transform.SetParent(sr, false); var hr = (RectTransform)h.transform; hr.anchorMin = hr.anchorMax = hr.pivot = Vector2.zero; hr.sizeDelta = new Vector2(440, 260); hr.anchoredPosition = Vector2.zero; h.transform.SetAsFirstSibling();
        var helm = h.AddComponent<Helm>(); helm.ship = sink; helm.group = h.AddComponent<CanvasGroup>(); g.helm = helm; Vector2 mid = new Vector2(.5f, .5f);
        var wh = Pic("Wheel", "Helm_Wheel", hr, mid, new Vector2(-92, 2), new Vector2(236, 236)); helm.wheel = wh.rectTransform; helm.wheelTouch = wh.gameObject.AddComponent<HelmPart>();
        var di = Pic("Telegraph", "Helm_Telegraph", hr, mid, new Vector2(116, -14), new Vector2(204, 204)); helm.dialTouch = di.gameObject.AddComponent<HelmPart>(); var le = Pic("Lever", "Helm_Lever", hr, mid, new Vector2(116, -14), new Vector2(204, 204)); le.raycastTarget = false; helm.lever = le.rectTransform;
        g.soundPictures = new[] { Get("Button_Sound1"), Get("Button_Sound0") }; g.soundButton = Btn("Sound button", "Button_Sound1", sr, new Vector2(0, 1), new Vector2(269, -4), new Vector2(106, 106), 14);
        var hb = sr.gameObject.AddComponent<Harbour>(); hb.open = Btn("Ships button", "Button_Ships", sr, new Vector2(0, 1), new Vector2(345, -4), new Vector2(160, 106), 14); hb.hide = new[] { g.attackButton.gameObject, g.restartButton.gameObject, null, g.soundButton.gameObject, h, hb.open.gameObject }; hb.font = AssetDatabase.LoadAssetAtPath<Font>(Dir + "Font/Aileron-SemiBold.otf"); hb.bold = AssetDatabase.LoadAssetAtPath<Font>(Dir + "Font/Aileron-Bold.otf"); hb.paint = rs.paint; hb.crowd = cr; hb.cam = fl.cam; hb.ship = sink; hb.sea = GameObject.Find("Sea").GetComponent<Waves>(); hb.ids = Ships.All.ConvertAll(p => p.id).ToArray(); hb.pictures = System.Array.ConvertAll(hb.ids, Face);
        var snd = root.AddComponent<Sounds>(); snd.ship = sink; snd.clips = Clips();
        g.speedPictures = new Sprite[4];
        for (int i = 3; i >= 0; i--) { var b = Btn("Speed button", "Button_Speed" + i, sr, new Vector2(0, 1), new Vector2(149, -4), new Vector2(160, 106), 14); g.speedPictures[i] = b.image.sprite; if (i > 0) Object.DestroyImmediate(b.gameObject); else g.speedButton = b; }
        // the main menu, and the small button that brings you back to it
        var mm = root.AddComponent<MainMenu>(); mm.harbour = hb; mm.cam = fl.cam; mm.ship = sink; mm.sea = hb.sea; mm.sun = storm.sun; mm.font = AssetDatabase.LoadAssetAtPath<Font>(Dir + "Font/Federo-Regular.ttf"); mm.plain = hb.font; mm.thanks = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Thanks.txt"); mm.menuButton = Btn("Menu button", "Button_Menu", sr, new Vector2(0, 1), new Vector2(6, -70), new Vector2(160, 106), 14); hb.hide = new System.Collections.Generic.List<GameObject>(hb.hide) { mm.menuButton.gameObject }.ToArray();
        // 1st person view
        var wk = root.AddComponent<Walker>(); g.walker = wk; wk.ready = true; wk.ship = sink; wk.crowd = cr; wk.game = g; wk.orbit = fl.cam; wk.steel = Mat2("Door steel", new Color(.80f, .79f, .75f)); wk.wood = Mat2("Door wood", new Color(.30f, .155f, .07f)); wk.brass = Mat2("Door brass", new Color(.72f, .50f, .18f)); wk.water = Keep("Indoor water", "Sinking Ship/Indoor water");
        wk.veil = new GameObject("Veil").AddComponent<Image>(); wk.veil.transform.SetParent(canvas.transform, false); wk.veil.transform.SetAsFirstSibling(); wk.veil.raycastTarget = false; var vr = wk.veil.rectTransform; vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero; wk.veil.enabled = false;
        wk.ring = Pic("Walk ring", "Walk_Ring", sr, Vector2.zero, new Vector2(150, 140), new Vector2(190, 190)); wk.knob = Pic("Walk knob", "Walk_Knob", sr, Vector2.zero, new Vector2(150, 140), new Vector2(84, 84)); foreach (var i in new[] { wk.ring, wk.knob }) { i.raycastTarget = false; i.enabled = false; i.rectTransform.pivot = new Vector2(.5f, .5f); i.transform.SetAsFirstSibling(); } wk.knob.transform.SetSiblingIndex(1);
        wk.button = Btn("Walk button", "Button_Walk", sr, new Vector2(1, 1), new Vector2(0, -4), new Vector2(250, 106), 14); wk.pictures = new[] { Get("Button_Walk"), Get("Button_Normal") };
        // War mode
        WarPictures.Make(); var wa = root.AddComponent<War>(); wa.ship = sink; wa.effects = fx; wa.game = g; wa.walker = wk; wa.harbour = hb; wa.cam = fl.cam; wa.helm = helm; wa.paint = rs.paint; wa.glow = Mat("Laser", 3, 1); wa.disc = WarPictures.Get("War_Disc", true); wa.gold = WarPictures.Get("War_Gold"); wa.slate = WarPictures.Get("War_Slate"); wa.blue = WarPictures.Get("War_Blue"); wa.chevron = WarPictures.Get("War_Level"); wa.icons = System.Array.ConvertAll(WarPictures.Icons, n => WarPictures.Get("War_" + n));
        // the words of the big weather
        var no = root.AddComponent<Notice>(); no.disc = wa.disc; no.font = hb.bold; no.other = rs.note;
        // Voyage
        var vo = root.AddComponent<Voyage>(); vo.ship = sink; vo.effects = fx; vo.game = g; vo.walker = wk; vo.harbour = hb; vo.cam = fl.cam; vo.helm = helm; vo.menu = mm; vo.storm = storm; vo.typhoon = ty; vo.rogue = ro; vo.rescue = rs; vo.crowd = cr; vo.paint = rs.paint; vo.mineModel = mine.model; vo.ice = ice; vo.disc = wa.disc; vo.title = mm.font; vo.bold = hb.bold; vo.chart = Sheet("Voyage_Chart"); vo.parts = Sheet("Voyage_Parts");
        vo.bergs = new Mesh[3]; vo.wide = new float[3]; for (int i = 0; i < 3; i++) { vo.bergs[i] = Models.Berg("Voyage berg " + i, 31 + i * 17, 96, 54, new Vector3(30, i == 1 ? 34 : 46, 46), false); vo.wide[i] = Mathf.Max(Models.Reach(vo.bergs[i], 1), Models.Reach(vo.bergs[i], -1)); }
        // Salvage
        var sv = root.AddComponent<Salvage>(); sv.ship = sink; sv.game = g; sv.orbit = fl.cam; sv.crowd = cr; sv.rescue = rs; sv.helm = helm; sv.effects = fx; sv.port = po; sv.sea = hb.sea; sv.paint = rs.paint; sv.water = Keep("Dock water", "Sinking Ship/Dock water"); sv.disc = wa.disc; sv.font = hb.bold; sv.title = mm.font; sv.buttons = sr;
        hb.hide[2] = g.speedButton.gameObject; GameObject.Find("Sea").GetComponent<Waves>().follow = ship.transform; Object.FindFirstObjectByType<OrbitCamera>().target = ship.transform;
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }

    static T Add<T>(GameObject root, Sinking ship, Effects fx) where T : Attack { var a = root.AddComponent<T>(); a.ship = ship; a.effects = fx; return a; }
    static GameObject Thing(string n, GameObject root, Mesh m, params Material[] look) { var g = new GameObject(n); g.transform.SetParent(root.transform); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = look; return g; }

    static AudioClip[] Clips()
    {
        var all = System.Array.ConvertAll(Directory.GetFiles(Dir + "Sounds", "*.wav"), p => p.Replace((char)92, (char)47));
        foreach (var p in all) { var a = (AudioImporter)AssetImporter.GetAtPath(p); var o = a.defaultSampleSettings; if (o.loadType == AudioClipLoadType.DecompressOnLoad && o.quality < .65f && o.compressionFormat == AudioCompressionFormat.Vorbis) continue; o.loadType = AudioClipLoadType.DecompressOnLoad; o.compressionFormat = AudioCompressionFormat.Vorbis; o.quality = .6f; a.defaultSampleSettings = o; a.SaveAndReimport(); }
        return System.Array.ConvertAll(all, p => AssetDatabase.LoadAssetAtPath<AudioClip>(p));
    }

    static Texture2D Face(string id)
    {
        string p = Dir + "Faces/" + id + ".png"; var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (!ti) return null; if (ti.npotScale != TextureImporterNPOTScale.None || !ti.alphaIsTransparency) { ti.npotScale = TextureImporterNPOTScale.None; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    static Texture2D Sheet(string n) { string p = Dir + n + ".png"; var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.npotScale = TextureImporterNPOTScale.ToLarger;      // other sizes cannot be made small for the iPad
        ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }

    static Sprite Get(string pic)
    {
        string p = Dir + pic + ".png"; var ti = (TextureImporter)AssetImporter.GetAtPath(p);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    static Image Pic(string n, string pic, RectTransform parent, Vector2 corner, Vector2 at, Vector2 size)
    {
        var i = new GameObject(n).AddComponent<Image>(); i.transform.SetParent(parent, false); i.sprite = Get(pic);
        var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = at; r.sizeDelta = size; return i;
    }

    static Button Btn(string n, string pic, RectTransform parent, Vector2 corner, Vector2 at, Vector2 size, float pad)
    {
        var i = Pic(n, pic, parent, corner, at, size); i.raycastPadding = Vector4.one * pad;
        var b = i.gameObject.AddComponent<Button>(); var c = b.colors; c.pressedColor = new Color(.7f, .7f, .7f); c.disabledColor = new Color(.62f, .62f, .66f, .6f); c.selectedColor = Color.white; b.colors = c;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav; return b;
    }

    static void Part(PrimitiveType t, GameObject parent, Material m, Vector3 at, Vector3 size, Vector3 turn)
    {
        var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent.transform, false);
        g.transform.localPosition = at; g.transform.localScale = size; g.transform.localEulerAngles = turn; g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Material Keep(string n, string shader)
    {
        string p = Dir + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } if (m.shader.name != shader) m.shader = Shader.Find(shader); EditorUtility.SetDirty(m); return m;
    }
    static Material Mat(string n, float bright, float dst) { var m = Keep(n, "Sinking Ship/Puff"); m.SetFloat("_Bright", bright); m.SetFloat("_Dst", dst); return m; }
    static Material Mat2(string n, Color c) { var m = Keep(n, "Sinking Ship/Ship"); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .6f); m.SetFloat("_Solid", 1); return m; }

    static Material Blaze(string n, Texture t, float hot, float cool, float bright, float shred, float flat)
    { var m = Keep(n, "Sinking Ship/Blaze"); m.mainTexture = t; m.SetFloat("_Hot", hot); m.SetFloat("_Cool", cool); m.SetFloat("_Bright", bright); m.SetFloat("_Shred", shred); m.SetFloat("_Flat", flat); return m; }

    /// An old iron bomb, 6 m long: pointed nose, two yellow bands, four fins in a ring. Nose along +Z.
    static Mesh BombShape()
    {
        var v = new System.Collections.Generic.List<Vector3>(); var a = new System.Collections.Generic.List<int>(); var b = new System.Collections.Generic.List<int>(); const int N = 28;
        var z = new[] { 3f, 2.92f, 2.6f, 2.1f, 1.5f, 1.3f, 1.05f, .2f, -.6f, -1.3f, -2.0f, -2.6f, -2.9f }; var r = new[] { .02f, .18f, .45f, .72f, .88f, .905f, .92f, .92f, .85f, .68f, .45f, .28f, .02f };
        for (int i = 0; i < z.Length; i++) for (int k = 0; k <= N; k++) { float q = k / (float)N * Mathf.PI * 2; v.Add(new Vector3(Mathf.Cos(q) * r[i], Mathf.Sin(q) * r[i], z[i])); }
        for (int i = 0; i + 1 < z.Length; i++) for (int k = 0; k < N; k++) { int o = i * (N + 1) + k; (i == 5 || i == 1 ? b : a).AddRange(new[] { o, o + 1, o + N + 1, o + 1, o + N + 2, o + N + 1 }); }
        for (int f = 0; f < 4; f++) { float q = (f + .5f) * Mathf.PI / 2; var d = new Vector3(Mathf.Cos(q), Mathf.Sin(q), 0); var t = new Vector3(-d.y, d.x, 0) * .04f; for (int s = -1; s <= 1; s += 2) { int o = v.Count; v.Add(d * .5f + Vector3.forward * -1.5f + t * s); v.Add(d * 1.05f + Vector3.forward * -2.2f + t * s); v.Add(d * 1.05f + Vector3.forward * -3.1f + t * s); v.Add(d * .2f + Vector3.forward * -3.1f + t * s); a.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); } }
        int ring = v.Count; for (int k = 0; k <= N; k++) { float q = k / (float)N * Mathf.PI * 2; for (int s = 0; s < 2; s++) v.Add(new Vector3(Mathf.Cos(q) * 1.05f, Mathf.Sin(q) * 1.05f, -2.5f - s * .6f)); }
        for (int k = 0; k < N; k++) { int o = ring + k * 2; a.AddRange(new[] { o, o + 2, o + 1, o + 2, o + 3, o + 1 }); }
        var m = new Mesh(); m.SetVertices(v); m.subMeshCount = 2; m.SetTriangles(a, 0); m.SetTriangles(b, 1); m.SetUVs(0, new Vector2[v.Count]); m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.DeleteAsset(Dir + "Bomb.asset"); AssetDatabase.CreateAsset(m, Dir + "Bomb.asset"); return m;
    }

    static float Billow(float x, float y) { float n = 0, a = .55f; for (int o = 0; o < 5; o++) { n += a * Mathf.Abs(Mathf.PerlinNoise(x, y) * 2 - 1); x = x * 2.03f + 7.1f; y = y * 2.03f + 3.7f; a *= .52f; } return 1 - Mathf.Clamp01(n * 1.25f); }

    /// Four billowing clouds. Red: thickness. Green and blue: which way the surface faces. Alpha: noise for the flames.
    static Texture2D CloudPicture()
    {
        const int S = 512, H = 256; var t = new Texture2D(S, S, TextureFormat.RGBA32, false); var d = new float[H, H]; var px = new Color[S * S];
        for (int c = 0; c < 4; c++)
        {
            float sx = 11 + c * 31.7f, sy = 5 + c * 17.3f;
            for (int y = 0; y < H; y++) for (int x = 0; x < H; x++)
            { float u = (x + .5f) / H * 2 - 1, w = (y + .5f) / H * 2 - 1, r = Mathf.Sqrt(u * u + w * w), n = Billow(sx + u * 1.9f, sy + w * 1.9f); d[x, y] = Mathf.Clamp01((1.02f - r) * 1.25f + (n - .62f) * 1.15f) * Mathf.Clamp01((1 - r) * 7); }
            for (int y = 0; y < H; y++) for (int x = 0; x < H; x++)
            {
                float gx = d[Mathf.Max(x - 2, 0), y] - d[Mathf.Min(x + 2, H - 1), y], gy = d[x, Mathf.Max(y - 2, 0)] - d[x, Mathf.Min(y + 2, H - 1)];
                px[(y + c / 2 * H) * S + x + c % 2 * H] = new Color(d[x, y], Mathf.Clamp01(.5f + gx * 2.6f), Mathf.Clamp01(.5f + gy * 2.6f), Mathf.Clamp01(Mathf.PerlinNoise(sx + x * .035f, sy + y * .035f) * .6f + Mathf.PerlinNoise(sy + x * .09f, sx + y * .09f) * .4f));
            }
        }
        t.SetPixels(px); File.WriteAllBytes(Dir + "Clouds.png", t.EncodeToPNG()); AssetDatabase.ImportAsset(Dir + "Clouds.png");
        var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "Clouds.png"); ti.sRGBTexture = false; ti.alphaIsTransparency = false; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Clouds.png");
    }

    static Texture2D PuffPicture()
    {
        const int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v), n = 0, a = .5f;
            for (int o = 0; o < 4; o++) { float f = 3 << o; n += a * Mathf.PerlinNoise(x * f / S + 9, y * f / S + 4); a *= .5f; }
            float body = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - r + (n - .47f) * 1.1f) * 1.15f)) * Mathf.Clamp01((1 - r) * 6);
            float lit = Mathf.Clamp01(.86f + v * .12f + (n - .47f) * .35f); t.SetPixel(x, y, new Color(lit, lit, lit, body));
        }
        File.WriteAllBytes(Dir + "Puff.png", t.EncodeToPNG()); AssetDatabase.ImportAsset(Dir + "Puff.png");
        var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "Puff.png"); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Puff.png");
    }
}

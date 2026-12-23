using UnityEngine;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// The captain's name in Story: asked the first time, changed on the chart. It stays on this device.
/// In the web version the box you type in is a real box of the web page, so the iPad shows its own keyboard.
public partial class Voyage
{
    GameObject ask; RectTransform box; InputField field; Text called, change; public bool Naming { get { return ask; } }
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void NameBoxOpen(string text, int longest);
    [DllImport("__Internal")] static extern void NameBoxPlace(float x, float y, float w, float h);
    [DllImport("__Internal")] static extern string NameBoxText();
    [DllImport("__Internal")] static extern int NameBoxEnter();
    [DllImport("__Internal")] static extern void NameBoxClose();
#endif
    void NameWords()
    {
        called = Say(Box("Called", words_, V(0, 1), V(232, -38), V(260, 32)), "", 25, Ink, TextAnchor.MiddleLeft, title); called.supportRichText = false;
        Word("Change name", 21, Rust, V(0, 1), V(232, -64), V(190, 44), TextAnchor.MiddleLeft, AskName, out change); NameShow();
    }
    void NameShow() { called.text = Story.Say(Story.You); change.text = Story.Captain == "" ? "Add your name" : "Change name"; }

    public void AskName()
    {
        if (Naming) return; var s = Sheet("Name", sheet.parent); s.SetSiblingIndex(sheet.GetSiblingIndex() + 1); ask = s.gameObject; Pic(s, null, new Color(.02f, .04f, .05f, .45f), true); var p = Box("Card", s, V(.5f, 1), V(0, -70), V(640, 316)); var back = Pic(p, disc, Paper); back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 47 / 22f;
        Say(Box("Head", p, V(.5f, 1), V(0, -24), V(560, 56)), "What is your name, Captain?", 38, Ink, TextAnchor.MiddleLeft, title);
        box = Box("Field", p, V(.5f, 1), V(0, -100), V(560, 72)); var white = Pic(box, disc, Color.white, true); white.type = Image.Type.Sliced; white.pixelsPerUnitMultiplier = 47 / 12f;
        Say(Box("Tip", p, V(0, 0), V(40, 34), V(330, 60)), "You can also leave it empty", 21, Ink, TextAnchor.MiddleLeft, title);
        var g = Round("Done", p, V(1, 0), V(-40, 30), V(170, 66), Rust, true); Press(g, () => Named(Typed())); Say(Sheet("Text", g.transform), "Done", 24, Color.white, TextAnchor.MiddleCenter, bold);
#if UNITY_WEBGL && !UNITY_EDITOR
        NameBoxOpen(Story.Captain, Story.Longest); NameLook();
#else
        var t = Say(Sheet("Text", box), "", 30, Ink, TextAnchor.MiddleLeft, bold); t.rectTransform.offsetMin = V(20, 0); t.rectTransform.offsetMax = V(-14, 0); t.supportRichText = false; field = box.gameObject.AddComponent<InputField>(); field.textComponent = t; field.targetGraphic = white; field.characterLimit = Story.Longest; field.text = Story.Captain; field.caretWidth = 3; field.customCaretColor = true; field.caretColor = Ink; field.ActivateInputField();
#endif
    }
    string Typed()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return NameBoxText();
#else
        return field.text;
#endif
    }
    public void Named(string s)
    {
        if (!Naming) return; Story.Captain = s; NameShut(); NameShow();
    }
    /// Also when Story is left with the box open.
    void NameShut()
    {
        if (!Naming) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        NameBoxClose();
#endif
        Destroy(ask); ask = null; field = null;
    }
    void NameLook()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        var c = new Vector3[4]; box.GetWorldCorners(c); var canvas = box.GetComponentInParent<Canvas>().rootCanvas; var eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera; Vector2 a = RectTransformUtility.WorldToScreenPoint(eye, c[0]), b = RectTransformUtility.WorldToScreenPoint(eye, c[2]);
        NameBoxPlace(a.x / Screen.width, 1 - b.y / Screen.height, (b.x - a.x) / Screen.width, (b.y - a.y) / Screen.height); if (NameBoxEnter() != 0) Named(NameBoxText());
#else
        var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Named(field.text);
#endif
    }
}
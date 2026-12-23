using UnityEngine;
using UnityEngine.UI;

/// A few words at the top of the screen, for the big weather. In Voyage the words go into its own note instead.
[DefaultExecutionOrder(400)]
public class Notice : MonoBehaviour
{
    static string words = ""; static float until; public static string Now { get { return Time.time < until ? words : null; } }
    public static void Say(string s, float seconds) { words = s; until = Time.time + seconds; }
    public static void Hush() { until = 0; }
    public Sprite disc; public Font font; public Image other; Image back; Text text;

    void Awake()
    {
        until = 0; back = new GameObject("Weather note").AddComponent<Image>(); var r = back.rectTransform; r.SetParent(other.transform.parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 1); r.anchoredPosition = new Vector2(0, -88); r.sizeDelta = new Vector2(300, 52); back.sprite = disc; back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 47 / 26f; back.color = new Color(.125f, .18f, .235f, .94f); back.raycastTarget = false;
        text = new GameObject("Text").AddComponent<Text>(); var t = text.rectTransform; t.SetParent(r, false); t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero; text.font = font; text.fontSize = 20; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow; Show(false);
    }
    void Show(bool on) { if (back.enabled != on) back.enabled = text.enabled = on; }
    void LateUpdate() { bool on = Now != null && !Voyage.On && !Harbour.Busy && !MainMenu.Open; Show(on); if (Waves.giant != null) other.enabled = false; if (!on) return; other.enabled = false; if (text.text != words) { text.text = words; back.rectTransform.sizeDelta = new Vector2(text.preferredWidth + 56, 52); } }
}

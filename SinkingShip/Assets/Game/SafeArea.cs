using UnityEngine;

/// Keeps the buttons away from the iPad's round corners and home bar.
public class SafeArea : MonoBehaviour
{
    Rect last;
    void Update()
    {
        Rect s = Screen.safeArea; if (s == last || Screen.width < 1) return; last = s; var r = (RectTransform)transform;
        r.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height); r.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height); r.offsetMin = r.offsetMax = Vector2.zero;
    }
}
using UnityEngine;
using UnityEngine.EventSystems;

/// A round thing on the screen that a finger can grab.
public class HelmPart : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler, ICanvasRaycastFilter
{
    public System.Action<Vector2> Down, Up, Drag; int finger = int.MinValue;
    public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
    public void OnPointerDown(PointerEventData e) { if (finger != int.MinValue) return; finger = e.pointerId; Down(e.position); }
    public void OnPointerUp(PointerEventData e) { if (e.pointerId != finger) return; finger = int.MinValue; Up(e.position); }
    public void OnDrag(PointerEventData e) { if (e.pointerId == finger) Drag(e.position); }
    void OnDisable() { finger = int.MinValue; }
    public bool IsRaycastLocationValid(Vector2 p, Camera c) { var r = (RectTransform)transform; return (p - (Vector2)r.position).magnitude < r.rect.width * r.lossyScale.x * .49f; }
}

using UnityEngine;
using UnityEngine.SceneManagement;

/// Puts the ship you picked in the water, before anything else starts.
[DefaultExecutionOrder(-500)]
public class Fleet : MonoBehaviour
{
    public Material paint; public TextAsset shape; public OrbitCamera cam; public Crowd crowd; Mesh[] mine; Material coat;
    /// Her guns that can turn (only in War).
    public static System.Collections.Generic.List<ShipMaker.Placed> Placed = new System.Collections.Generic.List<ShipMaker.Placed>();
    static readonly int Coat = Shader.PropertyToID("_Coat");

    void Awake()
    {
        Placed.Clear(); var p = Ships.Now; ShipMaker made = null; if (!p.titanic) try { made = new ShipMaker(War.On ? War.Arm(p) : p, War.On); } catch (System.Exception e) { Debug.LogWarning("This ship cannot be built: " + e.Message); p = Ships.All[0]; Ships.Pick(p); }
        if (p.titanic) { Vessel.Titanic(); ShipMap.Load(shape); Vessel.Listing = p.lists; Vessel.Speed = p.sinks; if (p.coat > 0) foreach (var r in GetComponentsInChildren<Renderer>(true)) { var l = r.sharedMaterials; for (int i = 0; i < l.Length; i++) { var m = new Material(l[i]); m.SetFloat(Coat, p.coat); l[i] = m; } r.sharedMaterials = l; } }
        else
        {
            for (int i = transform.childCount - 1; i >= 0; i--) { var c = transform.GetChild(i); c.gameObject.SetActive(false); c.SetParent(null, false); Destroy(c.gameObject); }
            var m = made; var g = m.Build(paint, crowd.boatCranes, crowd.boatPaint); g.transform.SetParent(transform, false); Placed = m.placed; Vessel.Use(m); ShipMap.Measure(m); mine = m.funnelMeshes.ToArray();
        }
        var f = GetComponent<ShipFloat>(); f.halfLength = Vessel.Half; f.halfWidth = Vessel.Beam; float big = Mathf.Pow(Vessel.Size, .92f); cam.distance = 300 * big; cam.nearest = 45 * Mathf.Min(1.4f, Mathf.Max(.6f, big)); cam.farthest = 900 * Mathf.Max(1, big); cam.look.y = Mathf.Max(6, 14 * big); var c0 = cam.GetComponent<Camera>(); c0.farClipPlane = Mathf.Max(c0.farClipPlane, 8000);
    }
    /// Another ship: the sea starts again with her in it.
    public static void Sail(ShipPlan p) { Ships.Pick(p); MainMenu.Open = false; Again(); }
    public static void Again() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex < 0 ? 0 : SceneManager.GetActiveScene().buildIndex); }
}

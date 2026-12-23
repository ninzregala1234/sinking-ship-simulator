using UnityEditor;
using UnityEngine;

/// Puts a ship from a plan on the sea next to ours while the game runs, and takes pictures of her.
public static class ShipLook
{
    static GameObject last;
    public static string Show(ShipPlan p, string name)
    {
        if (last) Object.Destroy(last); var watch = System.Diagnostics.Stopwatch.StartNew(); var m = new ShipMaker(p); long ms = watch.ElapsedMilliseconds; var mat = new Material(Shader.Find("Sinking Ship/Ship paint")); mat.SetFloat("_Solid", 1);
        var crowd = Object.FindAnyObjectByType<Crowd>(); var g = last = m.Build(mat, crowd.boatCranes, crowd.boatPaint, crowd.boatHull); Vector3 at = crowd.ship.Flat(-700, 0); g.transform.position = at; float L = p.length, h = p.Half;
        System.Func<float, float, float, Vector3> w = (x, y, z) => at + new Vector3(x, y, z);
        Peek.World(name, new[] { w(L * .62f, L * .13f, h * 1.25f), w(L * .30f, L * .14f, h * .95f), w(L * .33f, L * .15f, -h * 1.1f), w(L * .16f, m.top + 26, h * .30f), w(0, L * .75f, .1f), w(L * .22f, 4, -h * 1.22f) }, new[] { w(0, L * .03f, 0), w(0, p.side, h * .55f), w(0, p.side, -h * .35f), w(0, m.top, h * .05f), w(0, 0, 0), w(0, 0, -h * .8f) }, 40);
        int tri = 0, v = 0; foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { v += f.sharedMesh.vertexCount; tri += (int)f.sharedMesh.GetIndexCount(0) / 3; } return p.name + " " + ms + " ms, " + v + " points, " + tri + " triangles, boats " + m.boatAt.Count + ", boat deck " + m.top;
    }
}

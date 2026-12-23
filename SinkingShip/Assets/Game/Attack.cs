using UnityEngine;

/// One of the big attacks in the list (mine, iceberg, storm, ram, boiler). Each looks after itself from the tap until Restart.
/// Places are in flat ship space: x to her right, z to her bow, but level with the sea, so nothing tips over when she lists.
public abstract class Attack : MonoBehaviour
{
    public Sinking ship; public Effects effects;
    /// Start it. at: the place tapped, flat ship space. onShip: the ship was tapped, not the water. side: +1 right, -1 left. False: not possible there.
    public abstract bool Launch(Vector3 at, bool onShip, float side);
    public abstract void Clear();
    /// Where the cross on the screen should be, if anywhere.
    public virtual bool Mark(out Vector3 world) { world = Vector3.zero; return false; }

    /// Is the water at the hull there: not in the air, not already deep under.
    protected bool AtWater(float z) { float d = ship.flood.Depth(z); return d > 2 && d < Flood.Height + 3; }
    protected static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
}

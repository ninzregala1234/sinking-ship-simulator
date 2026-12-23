using System.IO;
using UnityEditor;
using UnityEngine;

/// Makes the side picture of every ship for the choice screen. Play as the Titanic first, tied up at the pier.
public static class ShipPictures
{
    public static string Make()
    {
        if (!Application.isPlaying || !Ships.Now.titanic || Ships.Now.coat != 0) return "Play as the Titanic first"; var ship = Object.FindAnyObjectByType<Sinking>().transform; var h = Object.FindAnyObjectByType<Harbour>(); string dir = "Assets/Game/Faces/"; var mats = new System.Collections.Generic.List<Material>(); foreach (var r in ship.GetComponentsInChildren<Renderer>()) { var l = r.materials; mats.AddRange(l); }
        foreach (var p in Ships.All)
        {
            Texture2D t; if (p.titanic) { foreach (var m in mats) m.SetFloat("_Coat", p.coat); t = Portrait.Take(ship, 269, 62); foreach (var m in mats) m.SetFloat("_Coat", 0); } else { t = h.Fresh(p); }
            File.WriteAllBytes(dir + p.id + ".png", t.EncodeToPNG());
        }
        return "ok " + Ships.All.Count;
    }
}

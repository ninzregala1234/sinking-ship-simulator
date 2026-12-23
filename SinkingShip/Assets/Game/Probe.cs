using UnityEngine;

/// For speed tests from the web page: unity.SendMessage('Probe', 'Do', 'sail titanic'). The game itself never uses it.
public class Probe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void First() { var g = new GameObject("Probe"); DontDestroyOnLoad(g); g.AddComponent<Probe>(); }
    static ShipPlan Plan(string id) { return id == "mine" && Ships.Mine.Count > 0 ? Ships.Mine[0] : Ships.All.Find(p => p.id == id) ?? Ships.Get(id); }
    /// sail id | sea id | hit n | rush n | war id allies wave | auto | voyage id | story n | press Button name | menu
    public void Do(string line)
    {
        var w = line.Split(' '); var g = FindFirstObjectByType<Game>(); int n = 0; if (w.Length > 1) int.TryParse(w[1], out n);
        switch (w[0])
        {
            case "sail": Sinking.AtSea = false; Fleet.Sail(Plan(w[1])); break;
            case "sea": Sinking.AtSea = true; Fleet.Sail(Plan(w[1])); break;
            case "hit": Vector3 at = new Vector3(0, 1, Vessel.Half * .3f); if (n == Game.Torpedo) g.Fire(at); else if (n == Game.Bomb) g.DropBomb(new Vector3(0, 10, 0)); else g.others[n - Game.Mine].Launch(n > Game.Iceberg ? Vector3.zero : at, true, 1); break;
            case "rush": g.SetSpeed(n); break;
            case "war": War.Begin(Plan(w[1]), int.Parse(w[2])); War.Wave = int.Parse(w[3]); break;
            case "auto": FindFirstObjectByType<War>().auto = true; break;
            case "voyage": Voyage.Begin(Plan(w[1])); break;
            case "story": Story.Begin(n, false); break;
            case "press": foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == line.Substring(6) && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return; } Debug.Log("Probe: no button " + line.Substring(6)); break;
            case "menu": War.Leave(); Voyage.Leave(); MainMenu.Open = true; Fleet.Again(); break;
        }
    }
}

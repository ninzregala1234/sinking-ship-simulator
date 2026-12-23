using UnityEngine;
using UnityEngine.UI;

/// Two players: choose your ship, press Ready, and wait for the other device. The battle itself is in WarDuel.cs.
public partial class Harbour
{
    bool duel, calling; int role; Text news;
    public void ShowDuel() { war = trip = false; duel = true; Hang(); Line_(); }
    void Hang() { if (calling) Wire.Close(); calling = false; }

    void DuelCard(ShipPlan p, string say = null)
    {
        if (say == null) Hang(); if (card) Destroy(card.gameObject);
        card = Rect("Card", root, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, High + 14), new Vector2(780, 82)); Fill(card, new Color32(18, 48, 59, 235), 18, true); var a = Say(card, p.name, 25, Foam, TextAnchor.UpperLeft, true); a.rectTransform.offsetMin = new Vector2(24, 0); a.rectTransform.offsetMax = new Vector2(0, -14); news = Say(card, say ?? p.about, 17, new Color32(200, 220, 226, 255), TextAnchor.LowerLeft); news.rectTransform.offsetMin = new Vector2(24, 15);
        if (calling) Press(Right("Cancel", card, 14, 14, 158, 54), "Cancel", new Color(1, 1, 1, .16f), Foam, () => { Hang(); DuelCard(p); }, 20);
        else Press(Right("Ready", card, 14, 14, 158, 54), "Ready", Flag, Ink, () => { calling = true; role = 0; PlayerPrefs.SetInt("duel ship", Number(p)); PlayerPrefs.Save(); Wire.Open(); DuelCard(p, "Calling the PC..."); }, 20);
    }
    static int Number(ShipPlan p) { return System.Array.IndexOf(War.DuelShips, p.id); }
    void Stop_(string why) { Hang(); if (card && chosen != null) DuelCard(chosen, why); }

    void DuelWait()
    {
        if (!calling) return; if (Wire.State == Wire.Lost) { Stop_("No answer. This works on the home Wi-Fi while the PC is on"); return; }
        for (string t = Wire.Next(); t != ""; t = Wire.Next())
        {
            if (t == "R0" || t == "R1") { role = t[1] - '0'; news.text = "Waiting. Tap Two players on the other device"; }
            else if (t == "F") { Stop_("Two others are fighting now. Try again later"); return; }
            else if (t == "J") Wire.Send("H" + War.Version + "," + Number(chosen));
            else if (t[0] == 'H' && t.Length > 1)
            {
                var a = t.Substring(1).Split(','); int v, his; if (a.Length < 2 || !int.TryParse(a[0], out v) || !int.TryParse(a[1], out his) || his < 0 || his >= War.DuelShips.Length || v != War.Version) { Stop_("The two games are not the same version. Load both again"); return; }
                calling = false; War.BeginDuel(Number(chosen), his, role); return;
            }
        }
    }

    Texture2D SubFace(ShipPlan p)
    {
        var g = new GameObject("Submarine"); g.transform.position = new Vector3(4000, 0, -3000); var b = new GameObject("Body"); b.transform.SetParent(g.transform, false); b.transform.localPosition = Vector3.down * 1.5f; var m = ShipMaker.Submarine(1); b.AddComponent<MeshFilter>().sharedMesh = m; b.AddComponent<MeshRenderer>().sharedMaterial = paint; var t = Portrait.Take(g.transform, p.length, 21); g.SetActive(false); Destroy(g); Destroy(m); return t;
    }
}

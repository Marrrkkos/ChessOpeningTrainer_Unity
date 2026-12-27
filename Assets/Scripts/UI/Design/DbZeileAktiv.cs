using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v66 Design: DB-Zeile, deren Pfeil gerade auf dem Brett liegt, wird hervorgehoben (blaue Fläche + Zug in Pfeilfarbe).
// Nur Anzeige: liest Uci der Zeile und die DB-Pfeile von UIArrow, ändert nichts.
public class DbZeileAktiv : MonoBehaviour
{
    public OpeningLineController zeile;
    public Image flaeche;
    public TMP_Text san;
    public Color sanNormal = Color.white;
    public float flaecheAlpha = 0.16f, dauer = 0.15f;
    private float k = -1f;
    private UIArrow pfeile;

    void LateUpdate()
    {
        if (!Application.isPlaying || zeile == null) return;
        if (pfeile == null && ChessBoardSceneManager.instance != null && ChessBoardSceneManager.instance.board != null && ChessBoardSceneManager.instance.board.drawOnBoard != null)
            pfeile = ChessBoardSceneManager.instance.board.drawOnBoard.arrow;
        bool aktiv = false;
        string u = zeile.Uci;
        if (pfeile != null && !string.IsNullOrEmpty(u) && u.Length >= 4)
        {
            string von = u.Substring(0, 2), nach = u.Substring(2, 2);
            foreach (var p in pfeile.activeOpeningBookArrows) if (p.from == von && p.to == nach) { aktiv = true; break; }
        }
        float ziel = aktiv ? 1f : 0f;
        k = k < 0f ? ziel : Mathf.MoveTowards(k, ziel, Time.deltaTime / Mathf.Max(0.01f, dauer));
        float e = k * k * (3f - 2f * k);
        var blau = UIArrow.FarbeDatenbank;
        if (flaeche != null) flaeche.color = new Color(blau.r, blau.g, blau.b, flaecheAlpha * e);
        if (san != null) san.color = Color.Lerp(sanNormal, blau, e);
    }
}

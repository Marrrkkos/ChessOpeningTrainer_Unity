using UnityEngine;
using UnityEngine.UI;

// v58 Design: Navigations-Kachel zeigt, ob in ihre Richtung etwas zu holen ist (nur Anzeige, liest nur Zustand).
// Zurück (« ‹): es gibt gespielte Züge. Vor (› »): es gibt zurückgenommene Züge im Speicher.
// Nicht verfügbar → Symbol blass, Kachel etwas dunkler. Klick-Logik bleibt unverändert.
public class NavVerfuegbar : MonoBehaviour
{
    public ControllButtons steuerung;
    public bool vorwaerts;
    public Graphic symbol;
    public Image kachel;
    public float blassSymbol = 0.28f, blassKachel = 0.6f;
    private float k = -1f;   // 1 = verfügbar

    void LateUpdate()
    {
        if (!Application.isPlaying || steuerung == null || steuerung.board == null) return;
        var spiel = steuerung.board.currentGame;
        if (spiel == null) return;
        bool frei = vorwaerts ? spiel.movesMemory != null && spiel.movesMemory.Count > 0
                              : spiel.playedMoves != null && spiel.playedMoves.Count > 0;
        float ziel = frei ? 1f : 0f;
        k = k < 0f ? ziel : Mathf.MoveTowards(k, ziel, Time.deltaTime / 0.15f);
        float e = k * k * (3f - 2f * k);
        if (symbol != null) symbol.canvasRenderer.SetAlpha(Mathf.Lerp(blassSymbol, 1f, e));
        if (kachel != null) kachel.canvasRenderer.SetAlpha(Mathf.Lerp(blassKachel, 1f, e));
    }
}

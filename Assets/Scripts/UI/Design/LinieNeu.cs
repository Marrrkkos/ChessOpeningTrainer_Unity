using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// v71 Design: „Linie hinzufügen“-Knopf (✓, OpeningController.AddToOpening) zeigt, ob es etwas hinzuzufügen gibt.
// Gespielte Linie noch nicht im Repertoire → ✓ golden, Kachel leicht goldig. Schon drin / nichts gespielt → ✓ tritt zurück.
// Nur Anzeige: geht den Baum lesend ab (wie Opening.GetMoves), der Knopf bleibt immer antippbar.
public class LinieNeu : MonoBehaviour
{
    public Image kachel;
    public Graphic symbol;
    public Color gold = new Color(1f, 0.769f, 0.42f, 1f);
    public float kachelGold = 0.22f, ruheAlpha = 0.4f, dauer = 0.2f;
    private Color kachelBasis, symbolBasis;
    private bool basis;
    private float k = -1f;
    private int letzteAnzahl = -1;
    private bool neu;

    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        if (!basis)
        {
            if (kachel != null) kachelBasis = kachel.color;
            if (symbol != null) symbolBasis = symbol.color;
            basis = true;
        }
        var m = ChessBoardSceneManager.instance;
        Board b = m != null ? m.board : null;
        if (b != null && b.currentGame != null && b.opening != null)
        {
            var zuege = b.currentGame.playedMoves;
            int n = zuege != null ? zuege.Count : 0;
            if (n != letzteAnzahl || Time.frameCount % 15 == 0) { neu = IstNeu(b.opening, zuege); letzteAnzahl = n; }
        }
        else neu = false;

        float ziel = neu ? 1f : 0f;
        k = k < 0f ? ziel : Mathf.MoveTowards(k, ziel, Time.deltaTime / Mathf.Max(0.01f, dauer));
        float e = k * k * (3f - 2f * k);
        if (kachel != null) kachel.color = Color.Lerp(kachelBasis, Color.Lerp(kachelBasis, gold, kachelGold), e);
        if (symbol != null)
        {
            var ruhe = new Color(symbolBasis.r, symbolBasis.g, symbolBasis.b, symbolBasis.a * ruheAlpha);
            symbol.color = Color.Lerp(ruhe, gold, e);
        }
    }

    static bool IstNeu(Opening o, List<Move> zuege)
    {
        if (o == null || string.IsNullOrEmpty(o.name) || o.rootNode == null || zuege == null || zuege.Count == 0) return false;
        Node node = o.rootNode;
        foreach (var z in zuege)
        {
            Node gefunden = null;
            if (node.children != null)
                foreach (var c in node.children) if (c.move != null && c.move.Equals(z)) { gefunden = c; break; }
            if (gefunden == null) return true;
            node = gefunden;
        }
        return false;
    }
}

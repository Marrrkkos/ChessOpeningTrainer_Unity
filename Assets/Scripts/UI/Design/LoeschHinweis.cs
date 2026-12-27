using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v56 Design: Löschmodus – solange noch kein Zug gewählt ist (Logik-Text leer), steht ein Hinweis da und „Remove“ ist blass.
// Nur Anzeige: liest quelle.text (setzt OpeningController), schaltet nichts an der Logik (Button bleibt wie bisher klickbar).
public class LoeschHinweis : MonoBehaviour
{
    public TMP_Text quelle, hinweis;
    [Header("v64: Hinweis passend zur Stellung")]
    public UIArrow pfeile;   // Repertoire-Pfeile (listIndex 0) = wählbare Züge
    [TextArea] public string textMitPfeil = "Tap a green arrow on the board to pick the move – it and everything after it will be removed.";
    [TextArea] public string textOhnePfeil = "No move of your line starts here – cancel and step back to the move you want to remove.";
    public Graphic[] blass;
    [Range(0, 1)] public float blassAlpha = 0.35f;
    public float dauer = 0.15f;
    private float a = -1f;

    void LateUpdate()
    {
        if (quelle == null) return;
        bool gewaehlt = !string.IsNullOrEmpty(quelle.text);
        float ziel = gewaehlt ? 1f : 0f;
        a = a < 0f ? ziel : Mathf.MoveTowards(a, ziel, Time.deltaTime / Mathf.Max(0.01f, dauer));
        if (hinweis)
        {
            hinweis.alpha = 1f - a;
            if (!gewaehlt && pfeile != null)
            {
                bool frei = false;
                foreach (var p in pfeile.activeOpeningArrows) if (p.listIndex == 0) { frei = true; break; }
                string soll = Lang.T(frei ? textMitPfeil : textOhnePfeil);
                if (hinweis.text != soll) hinweis.text = soll;
            }
        }
        quelle.alpha = a;
        if (blass != null) foreach (var g in blass) if (g) g.canvasRenderer.SetAlpha(Mathf.Lerp(blassAlpha, 1f, a));
    }
}

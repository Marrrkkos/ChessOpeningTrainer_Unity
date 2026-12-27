using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 08.12. Design: Leerzustand einer Engine-Zeile (nur Anzeige, liest nur Zustand).
// Engine an, noch keine Zeile: weich pulsierender Skelett-Balken. Engine aus: Hinweis in der ersten Zeile.
public class EngineZeileLeer : MonoBehaviour
{
    public StockFishController sf;
    public TMP_Text zuege;
    public Image skelett;
    public TMP_Text hinweis;
    public bool ersteZeile;
    public int index;   // 0..2 – Zeilen über der eingestellten Linienzahl bekommen kein Skelett (sonst pulsiert es ewig)
    [Header("Beste Zeile: Hervorhebung nur mit Ergebnis (v21)")]
    public Image flaeche;
    public Image rand;
    public Color flaecheVoll, flaecheLeer;
    public Image badge;                       // v22: Bewertungs-Plakette – leer wie die anderen Zeilen, mit Ergebnis dunkler (Goldschrift)
    public Color badgeVoll, badgeLeer;
    public float randLeerAlpha = 0.22f;
    private float k = -1f;   // 0 = leer, 1 = mit Ergebnis
    public float unbenutztAlpha = 0.35f;
    public float ausAlpha = 0.12f;   // v62   // v23: Zeilen über der eingestellten Linienzahl treten zurück
    private CanvasGroup gruppe;
    private float inhalt = 1f;
    private Transform eval, chevron;
    private float chevAus = 0f;   // v76
    private float aus = -1f;   // v57: 1 = Engine aus (Hinweis-Modus der ersten Zeile): leere Badge weg, Hinweis rückt nach links
    public float hinweisLinksVoll = 150f, hinweisLinksAus = 32f;

    void LateUpdate()
    {
        bool leer = zuege == null || string.IsNullOrEmpty(zuege.text);
        bool an = sf != null && sf.board != null && sf.board.gameController != null && sf.board.gameController.stockFishActive;
        int anzahl = GameManager.instance != null ? Mathf.Max(1, GameManager.instance.settings.engineArrowCount) : 3;   // v73: 0 rechnet Stockfish als 1 Linie
        if (Application.isPlaying)
        {
            // v29: bei Engine aus treten die leeren Zeilen 2–3 ebenfalls zurück (nur Zeile 1 trägt den Hinweis)
            float ziel = index < anzahl && (an || index == 0) ? 1f : unbenutztAlpha;
            if (!an && leer && index > 0) ziel = ausAlpha;   // v62: Engine aus → leere Zeilen 2–3 nur noch als Hauch (kein Kasten-Stapel unter dem Hinweis)
            if (!an && !leer) ziel = unbenutztAlpha;   // v60: Engine aus, alte Analyse steht noch → tritt zurück (veraltet)
            if (index >= anzahl && leer) ziel = ausAlpha;   // v73: Zeilen über der eingestellten Linienzahl werden nie gefüllt → nur ein Hauch statt halber Kasten
            if (gruppe == null && ziel < 1f) { gruppe = GetComponent<CanvasGroup>(); if (gruppe == null) gruppe = gameObject.AddComponent<CanvasGroup>(); }
            if (gruppe != null) gruppe.alpha = Mathf.MoveTowards(gruppe.alpha, ziel, Time.deltaTime / 0.3f);
            // v39: unbenutzte leere Zeile = stiller Platzhalter – ohne Badge-Klotz und Chevron, nicht antippbar
            bool hinweisModus = leer && !an && ersteZeile;
            bool ende = an && sf.PartieEnde;   // v76: Partieende – keine Variante zum Aufklappen
            bool still = (ziel < 1f && leer) || hinweisModus;
            inhalt = Mathf.MoveTowards(inhalt, still ? 0f : 1f, Time.deltaTime / 0.3f);
            if (eval == null) { eval = transform.Find("Eval"); chevron = transform.Find("Chevron"); }
            float e3 = inhalt * inhalt * (3f - 2f * inhalt);
            if (eval != null) foreach (var g in eval.GetComponentsInChildren<Graphic>()) g.canvasRenderer.SetAlpha(e3);
            chevAus = Mathf.MoveTowards(chevAus, ende ? 1f : 0f, Time.deltaTime / 0.2f);
            if (chevron != null) foreach (var g in chevron.GetComponentsInChildren<Graphic>()) g.canvasRenderer.SetAlpha(e3 * (1f - chevAus));
            if (gruppe == null && ende) { gruppe = GetComponent<CanvasGroup>(); if (gruppe == null) gruppe = gameObject.AddComponent<CanvasGroup>(); }
            if (gruppe != null) gruppe.blocksRaycasts = !still && !ende;
        }
        if (skelett != null)
        {
            int linien = GameManager.instance != null ? GameManager.instance.settings.engineArrowCount : 3;
            bool zeigen = leer && an && index < linien;
            if (skelett.gameObject.activeSelf != zeigen) skelett.gameObject.SetActive(zeigen);
            if (zeigen)
            {
                float phase = Time.time * Mathf.PI * 1.25f - transform.GetSiblingIndex() * 0.7f;
                var c = skelett.color; c.a = 0.55f + 0.3f * Mathf.Sin(phase); skelett.color = c;
            }
        }
        if (flaeche != null || rand != null || badge != null)
        {
            float ziel = leer ? 0f : 1f;
            k = k < 0f || !Application.isPlaying ? ziel : Mathf.MoveTowards(k, ziel, Time.deltaTime / 0.25f);
            float e = k * k * (3f - 2f * k);
            if (flaeche != null) flaeche.color = Color.Lerp(flaecheLeer, flaecheVoll, e);
            if (badge != null) badge.color = Color.Lerp(badgeLeer, badgeVoll, e);
            if (rand != null) { var c = rand.color; c.a = Mathf.Lerp(randLeerAlpha, 1f, e); rand.color = c; }
        }
        if (hinweis != null)
        {
            bool zeigen = leer && !an && ersteZeile;
            if (hinweis.gameObject.activeSelf != zeigen) hinweis.gameObject.SetActive(zeigen);
            // v57: im Hinweis-Modus steht der Text dort, wo sonst die Badge sitzt (keine leere Platzhalter-Kachel davor)
            float a = zeigen ? 1f : 0f;
            aus = aus < 0f || !Application.isPlaying ? a : Mathf.MoveTowards(aus, a, Time.deltaTime / 0.3f);
            float ea = aus * aus * (3f - 2f * aus);
            var hr = hinweis.rectTransform;
            hr.offsetMin = new Vector2(Mathf.Lerp(hinweisLinksVoll, hinweisLinksAus, ea), hr.offsetMin.y);
        }
    }
}

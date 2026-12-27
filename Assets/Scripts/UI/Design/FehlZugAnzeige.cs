using UnityEngine;
using UnityEngine.UI;

// v50 Design: Feedback für einen falschen Zug im Eröffnungstraining.
// Vorher sprang die Figur kommentarlos zurück. Jetzt: Zielfeld blitzt rot auf (0,7 s), die Figur schüttelt kurz den Kopf (0,32 s).
// Nur Anzeige: liest playedMoves / movesMemory / gameController.openingTrainingActive, ändert keinen Spielzustand.
// Erkennung: der eben gespielte Zug landet sofort im Rücknahme-Speicher (UndoMove des Trainers), die Zugzahl wächst dabei nicht.
public class FehlZugAnzeige : MonoBehaviour
{
    public Board board;
    public Color farbe = new Color32(0xE8, 0x4A, 0x3A, 0xFF);
    [Range(0, 1)] public float staerke = 0.55f;
    public float blitzDauer = 0.7f;
    public float schuettelDauer = 0.32f;
    public float schuettelVerzoegerung = 0.5f;   // v51: erst schütteln, wenn die Figur zurückgeglitten ist (Hin 0,26 + Zurück 0,22 s)

    private Move letzterOben, letzterSpeicher;
    private int letzteZahl = -1;
    private RectTransform ebene;
    private Image blitz;
    private int zielFeld = -1, startFeld = -1;
    private float blitzZeit = 99f, schuettelZeit = 99f;
    private Vector2 grundPos;
    private RectTransform schuettelBild;
    private readonly Vector3[] ecken = new Vector3[4];

    void LateUpdate()
    {
        if (board == null || board.currentGame == null || board.fields == null || board.fields.Length < 64) return;
        var gespielt = board.currentGame.playedMoves; var speicher = board.currentGame.movesMemory;
        Move oben = gespielt.Count > 0 ? gespielt[gespielt.Count - 1] : null;
        Move sp = speicher.Count > 0 ? speicher[speicher.Count - 1] : null;
        bool training = board.gameController != null && board.gameController.openingTrainingActive;

        if (training && letzteZahl >= 0 && sp != null && !ReferenceEquals(sp, letzterSpeicher))
        {
            int n = gespielt.Count;
            bool gleicherFrame = n == letzteZahl;                                          // Zug + Rücknahme im selben Frame
            bool naechsterFrame = n == letzteZahl - 1 && ReferenceEquals(sp, letzterOben);   // Rücknahme ein Frame später
            if (gleicherFrame || naechsterFrame) Ausloesen(sp);
        }
        letzterOben = oben; letzterSpeicher = sp; letzteZahl = gespielt.Count;

        Zeichnen();
    }

    void Ausloesen(Move m)
    {
        if (m.to < 0 || m.to >= 64 || m.from < 0 || m.from >= 64) return;
        if (ebene == null) Bauen();
        Ruecksetzen();
        zielFeld = m.to; startFeld = m.from;
        blitzZeit = 0f; schuettelZeit = -schuettelVerzoegerung;
        schuettelBild = null;
    }

    void Zeichnen()
    {
        if (ebene == null) return;
        // roter Blitz auf dem Zielfeld
        if (blitzZeit < blitzDauer && zielFeld >= 0)
        {
            blitzZeit += Time.deltaTime;
            float u = Mathf.Clamp01(blitzZeit / blitzDauer);
            float a = u < 0.15f ? u / 0.15f : 1f - (u - 0.15f) / 0.85f;   // schnell an, weich aus
            a = a * a * (3f - 2f * a);
            if (!ebene.gameObject.activeSelf) ebene.gameObject.SetActive(true);
            // v51: UNTER dem Zug-Geist bleiben – der Geist hängt als Kind am letzten Feld (AnimationHandler), also direkt davor einsortieren
            var letztes = board.fields[63].transform;
            if (zielFeld != 63 && letztes.parent == ebene.parent) { int i = letztes.GetSiblingIndex(); if (ebene.GetSiblingIndex() != i - 1) ebene.SetSiblingIndex(ebene.GetSiblingIndex() < i ? i - 1 : i); }
            else ebene.SetAsLastSibling();
            var pr = board.fields[zielFeld].pieceImage != null ? board.fields[zielFeld].pieceImage.rectTransform : (RectTransform)board.fields[zielFeld].transform;
            pr.GetWorldCorners(ecken);
            var brt = blitz.rectTransform;
            brt.position = (ecken[0] + ecken[2]) * 0.5f;
            float zelle = Mathf.Abs(ebene.InverseTransformVector(ecken[2] - ecken[0]).x);
            brt.sizeDelta = new Vector2(zelle, zelle);
            var c = farbe; c.a = staerke * a; blitz.color = c;
        }
        else if (ebene.gameObject.activeSelf) ebene.gameObject.SetActive(false);

        // Figur schüttelt (gedämpft, 3 Ausschläge), endet exakt auf der Grundposition
        if (schuettelZeit < 0f && startFeld >= 0)
        {
            schuettelZeit += Time.deltaTime;
            if (schuettelZeit >= 0f)   // Grundposition erst jetzt merken – Figur ist wieder da
            {
                var pi = board.fields[startFeld].pieceImage;
                schuettelBild = pi != null && pi.gameObject.activeInHierarchy ? pi.rectTransform : null;
                if (schuettelBild != null) grundPos = schuettelBild.anchoredPosition;
            }
        }
        else if (schuettelBild != null && schuettelZeit < schuettelDauer)
        {
            schuettelZeit += Time.deltaTime;
            float u = Mathf.Clamp01(schuettelZeit / schuettelDauer);
            float breite = schuettelBild.rect.width * 0.07f;
            float x = Mathf.Sin(u * Mathf.PI * 6f) * (1f - u) * breite;
            schuettelBild.anchoredPosition = grundPos + new Vector2(board.rotation ? -x : x, 0);
            if (u >= 1f) Ruecksetzen();
        }
    }

    void Ruecksetzen()
    {
        if (schuettelBild != null) schuettelBild.anchoredPosition = grundPos;
        schuettelBild = null;
    }

    void OnDisable() { Ruecksetzen(); if (ebene != null) ebene.gameObject.SetActive(false); }

    void Bauen()
    {
        var go = new GameObject("FehlZugEbene", typeof(RectTransform), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        ebene = (RectTransform)go.transform;
        ebene.SetParent(board.fields[0].transform.parent, false);
        ebene.anchorMin = Vector2.zero; ebene.anchorMax = Vector2.one; ebene.offsetMin = Vector2.zero; ebene.offsetMax = Vector2.zero;
        var bgo = new GameObject("Blitz", typeof(RectTransform), typeof(Image));
        bgo.transform.SetParent(ebene, false);
        blitz = bgo.GetComponent<Image>(); blitz.raycastTarget = false;
        blitz.rectTransform.anchorMin = blitz.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
    }
}

using TMPro;
using UnityEngine;

// v70 Design: Rand-Koordinate auf einem markierten Feld (Zuletzt gezogen / gewählte Figur) wird dunkelbraun,
// sonst verschwindet die helle Schrift im Gold (1,9:1). Nur Anzeige: multipliziert die CanvasRenderer-Farbe
// (nicht serialisiert), die Deckkraft (Drehen, BoardScaler) bleibt unangetastet.
[ExecuteAlways]
public class KoordinateMarke : MonoBehaviour
{
    public TMP_Text text;
    public GameObject zuletzt, gewaehlt;
    public Color dunkel = new Color(0.36f, 0.22f, 0.12f, 1f);
    public float dauer = 0.15f;
    private float k = -1f;

    void LateUpdate()
    {
        if (text == null || text.color.a <= 0f) return;
        bool markiert = (zuletzt != null && zuletzt.activeInHierarchy) || (gewaehlt != null && gewaehlt.activeInHierarchy);
        float ziel = markiert ? 1f : 0f;
        k = k < 0f || !Application.isPlaying ? ziel : Mathf.MoveTowards(k, ziel, Time.deltaTime / dauer);
        float e = k * k * (3f - 2f * k);
        Color b = text.color;
        var m = new Color(
            Mathf.Lerp(1f, dunkel.r / Mathf.Max(b.r, 0.01f), e),
            Mathf.Lerp(1f, dunkel.g / Mathf.Max(b.g, 0.01f), e),
            Mathf.Lerp(1f, dunkel.b / Mathf.Max(b.b, 0.01f), e), 1f);
        var cr = text.canvasRenderer;
        m.a = cr.GetAlpha();
        cr.SetColor(m);
    }
}

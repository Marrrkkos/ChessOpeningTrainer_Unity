using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 09.12. Design Hauptmenü: Tab-Leiste unten (Openings / Profile / Games) zeigt die offene Seite.
// Nur Anzeige: UIButtonController verbreitert den aktiven Tab (flexibleWidth 6 statt 2) – das wird hier gelesen,
// der aktive Tab bekommt die hellere Fläche und Goldschrift, die anderen treten zurück.
public class TabLeiste : MonoBehaviour
{
    public LayoutElement[] elemente;
    public Image[] flaechen;
    public TMP_Text[] texte;
    public Color flaecheAktiv = new Color(0.22f, 0.16f, 0.10f, 1f);
    public Color flaecheRuhe = new Color(0.17f, 0.13f, 0.10f, 1f);
    public Color textAktiv = Color.white, textRuhe = Color.gray;
    public float dauer = 0.15f;
    private float[] an;

    void LateUpdate()
    {
        if (elemente == null || elemente.Length == 0) return;
        if (an == null || an.Length != elemente.Length) { an = new float[elemente.Length]; for (int i = 0; i < an.Length; i++) an[i] = -1f; }
        int aktiv = 0;
        for (int i = 1; i < elemente.Length; i++)
            if (elemente[i] != null && elemente[aktiv] != null && elemente[i].flexibleWidth > elemente[aktiv].flexibleWidth) aktiv = i;
        for (int i = 0; i < elemente.Length; i++)
        {
            float ziel = i == aktiv ? 1f : 0f;
            an[i] = an[i] < 0f ? ziel : Mathf.MoveTowards(an[i], ziel, Time.deltaTime / Mathf.Max(0.01f, dauer));
            if (flaechen != null && i < flaechen.Length && flaechen[i]) flaechen[i].color = Color.Lerp(flaecheRuhe, flaecheAktiv, an[i]);
            if (texte != null && i < texte.Length && texte[i]) texte[i].color = Color.Lerp(textRuhe, textAktiv, an[i]);
        }
    }
}

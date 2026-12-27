using UnityEngine;
using UnityEngine.UI;

// v37 Design: Zielmarkierung je nach Feld – leeres Feld = Punkt, Feld mit Figur (Schlag) = Ring um die Figur,
// statt eines dunklen Punkts mitten auf der Figur. Liest nur feld.piece (Anzeige).
// Größe wird vom tatsächlich gezeichneten pieceImage abgemessen (Feld-Rect und Prefab-Anker stimmen nicht mit der Zellgröße überein).
[RequireComponent(typeof(Image))]
public class ZielForm : MonoBehaviour
{
    public Field feld;
    public Sprite punkt, ring;
    [Range(0.1f, 1f)] public float punktAnteil = 0.30f;
    [Range(0.5f, 1.2f)] public float ringAnteil = 1.0f;
    public Color punktFarbe = new Color(0.10f, 0.05f, 0.02f, 0.38f);
    public Color ringFarbe = new Color(0.10f, 0.05f, 0.02f, 0.34f);

    private Image bild;
    private int stand = -1;   // 0 Punkt, 1 Ring
    private readonly Vector3[] ecken = new Vector3[4];

    void OnEnable() { bild = GetComponent<Image>(); stand = -1; Anwenden(); }
    void LateUpdate() { Anwenden(); }

    void Anwenden()
    {
        if (bild == null || feld == null || feld.pieceImage == null) return;
        int soll = feld.piece != null ? 1 : 0;
        if (soll == stand) return;
        stand = soll;

        // Zelle = Rechteck des Figurenbilds im Raum des Eltern-Objekts
        var eltern = (RectTransform)bild.rectTransform.parent;
        feld.pieceImage.rectTransform.GetWorldCorners(ecken);
        Vector2 a = eltern.InverseTransformPoint(ecken[0]), b = eltern.InverseTransformPoint(ecken[2]);
        Vector2 mitte = (a + b) * 0.5f; float zelle = Mathf.Min(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));

        var rt = bild.rectTransform;
        var ankerMitte = new Vector2(0.5f, 0.5f);
        rt.anchorMin = ankerMitte; rt.anchorMax = ankerMitte; rt.pivot = ankerMitte;
        float groesse = zelle * (soll == 1 ? ringAnteil : punktAnteil);
        rt.sizeDelta = new Vector2(groesse, groesse);
        rt.anchoredPosition = mitte - Vector2.Scale(eltern.rect.size, ankerMitte - eltern.pivot);
        bild.sprite = soll == 1 ? ring : punkt;
        bild.preserveAspect = true;
        bild.color = soll == 1 ? ringFarbe : punktFarbe;   // Einblenden läuft über die CanvasGroup, nicht über die Farbe
    }
}

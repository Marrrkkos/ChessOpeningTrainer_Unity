using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v55 Design: Segment-Tabs (Ingame / General) zeigen, welcher Bereich offen ist.
// Nur Anzeige: liest panelA.activeSelf (schaltet weiterhin die bestehende Button-Logik), färbt die Segmente.
public class TabAnzeige : MonoBehaviour
{
    public GameObject panelA;
    public Image segmentA, segmentB;
    public TMP_Text textA, textB;
    public Color aktivFlaeche = new Color(0.29f, 0.23f, 0.17f, 1f);
    public Color aktivText = Color.white, leiseText = Color.gray;
    public float dauer = 0.15f;
    private float a = -1f;

    void LateUpdate()
    {
        if (panelA == null) return;
        float ziel = panelA.activeSelf ? 1f : 0f;
        a = a < 0f ? ziel : Mathf.MoveTowards(a, ziel, Time.deltaTime / Mathf.Max(0.01f, dauer));
        Setzen(segmentA, textA, a);
        Setzen(segmentB, textB, 1f - a);
    }

    void Setzen(Image seg, TMP_Text tx, float an)
    {
        if (seg) { var c = aktivFlaeche; c.a *= an; seg.color = c; }
        if (tx) tx.color = Color.Lerp(leiseText, aktivText, an);
    }
}

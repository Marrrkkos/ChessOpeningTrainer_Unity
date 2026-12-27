using UnityEngine;
using UnityEngine.UI;

// PC version: list with two rows next to each other. Everything that is not a button is a heading and gets the whole width.
public class ZweiSpalten : LayoutGroup
{
    public float abstand = 16f;

    public override void CalculateLayoutInputVertical() { SetLayoutInputForAxis(Anordnen(false), Anordnen(false), -1, 1); }
    public override void SetLayoutHorizontal() { Anordnen(true); }
    public override void SetLayoutVertical() { Anordnen(true); }

    private float Anordnen(bool setzen)
    {
        float breite = rectTransform.rect.width - padding.horizontal, halb = (breite - abstand) / 2f;
        float y = padding.top, zeile = 0;
        bool rechts = false;
        foreach (RectTransform kind in rectChildren)
        {
            float hoehe = LayoutUtility.GetPreferredHeight(kind);
            bool titel = kind.GetComponent<Button>() == null;
            if (titel && rechts) { y += zeile + abstand; rechts = false; }
            if (setzen)
            {
                SetChildAlongAxis(kind, 0, padding.left + (rechts ? halb + abstand : 0), titel ? breite : halb);
                SetChildAlongAxis(kind, 1, y, hoehe);
            }
            zeile = hoehe;
            if (titel || rechts) y += hoehe + abstand;
            rechts = !titel && !rechts;
        }
        if (rechts) y += zeile + abstand;
        return y - abstand + padding.bottom;
    }
}

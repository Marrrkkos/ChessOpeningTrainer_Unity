using UnityEngine;
using UnityEngine.UI;

// v28 Design: Die goldenen An-Symbole (Punkt/Buch) liegen als Kinder im Checkmark der Pille. Der Toggle blendet
// nur den CanvasRenderer des Checkmarks aus – Kinder erben das nicht, deshalb sah die Pille immer „an“ aus.
// Diese Komponente übernimmt die Checkmark-Alpha (inkl. Toggle-Überblendung) für alle Kinder. Nur Anzeige.
[RequireComponent(typeof(Graphic))]
public class PillenSymbol : MonoBehaviour
{
    private Graphic haken;
    private Graphic[] kinder;

    void OnEnable()
    {
        haken = GetComponent<Graphic>();
        var alle = GetComponentsInChildren<Graphic>(true);
        kinder = System.Array.FindAll(alle, g => g != haken);
    }

    void LateUpdate()
    {
        float a = haken.canvasRenderer.GetAlpha();
        foreach (var k in kinder) if (k) k.canvasRenderer.SetAlpha(a);
    }
}

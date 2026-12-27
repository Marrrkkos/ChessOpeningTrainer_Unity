using UnityEngine;
using UnityEngine.UI;

// v59 Design: Bewertungsbalken tritt zurück, solange die Engine aus ist (nur Anzeige, liest nur stockFishActive).
// Vorher zeigte er bei ausgeschalteter Engine 50/50 bzw. die letzte, veraltete Bewertung – als gäbe es eine Analyse.
public class EvalBalkenRuhe : MonoBehaviour
{
    public StockFishController sf;
    public Graphic[] teile;
    public float ausAlpha = 0.18f;
    private float k = -1f;   // 1 = Engine an

    void LateUpdate()
    {
        if (!Application.isPlaying || sf == null || sf.board == null || sf.board.gameController == null) return;
        float ziel = sf.board.gameController.stockFishActive ? 1f : 0f;
        k = k < 0f ? ziel : Mathf.MoveTowards(k, ziel, Time.deltaTime / 0.3f);
        float e = k * k * (3f - 2f * k);
        float a = Mathf.Lerp(ausAlpha, 1f, e);
        if (teile != null) foreach (var g in teile) if (g != null) g.canvasRenderer.SetAlpha(a);
    }
}

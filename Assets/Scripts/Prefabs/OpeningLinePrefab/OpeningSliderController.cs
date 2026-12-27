using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OpeningSliderController : MonoBehaviour
{

    public LayoutElement whiteElement;
    public LayoutElement drawElement;
    public LayoutElement blackElement;

    // 08.12. Design: Balkenanteile gleiten zum neuen Wert (wie der Bewertungsbalken) statt zu springen
    public float tempo = 10f;
    private Vector3 ziel, wert;
    private bool laeuft;

    public void UpdateSliderColor(float whiteWin, float drawRate, float blackWin)
    {
        ziel = new Vector3(whiteWin, drawRate, blackWin);
        // erste Füllung (oder außerhalb des Play Mode) sofort, danach weich
        if (!Application.isPlaying || !isActiveAndEnabled || wert == Vector3.zero) { wert = ziel; Anwenden(); laeuft = false; }
        else laeuft = true;
        // 08.12. Design: Prozentzahl in jedem Balkenteil (nur wenn breit genug)
        Prozent(whiteElement, whiteWin); Prozent(drawElement, drawRate); Prozent(blackElement, blackWin);
    }

    void Update()
    {
        if (!laeuft) return;
        wert = Vector3.Lerp(wert, ziel, 1f - Mathf.Exp(-tempo * Time.deltaTime));
        if ((wert - ziel).sqrMagnitude < 0.0004f) { wert = ziel; laeuft = false; }
        Anwenden();
    }

    void OnDisable() { if (laeuft) { wert = ziel; Anwenden(); laeuft = false; } }

    void Anwenden()
    {
        whiteElement.flexibleWidth = wert.x;
        drawElement.flexibleWidth = wert.y;
        blackElement.flexibleWidth = wert.z;
    }

    static void Prozent(LayoutElement e, float wert)
    {
        if (e == null) return;
        var t = e.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = wert >= 12f ? Mathf.RoundToInt(wert) + "%" : "";
    }


}

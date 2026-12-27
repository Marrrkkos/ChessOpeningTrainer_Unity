using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 08.12. Design: blendet einen Text kurz ein, wenn sich sein Anfang ändert (z. B. Engine-Zeile mit neuer Hauptvariante).
// Kleine Änderungen weiter hinten (Engine rechnet tiefer) lösen nichts aus – so flackert nichts.
// v74: Vergleich nur noch über den ersten Zug („2. Nc3“, „1... e5“) statt 10 Zeichen – vorher löste schon ein
// wechselnder Antwortzug in den ersten Tiefen alle 1–2 Frames die volle Blende aus (Flackern hell/dunkel).
// Folgt ein Wechsel kurz auf den vorigen, nur sanft ab 70 % und ohne Rutschen.
[RequireComponent(typeof(TMP_Text))]
public class TextWechselBlende : MonoBehaviour
{
    public int vergleichsLaenge = 10;      // Rückfall, falls der Text keine Leerzeichen hat
    public int vergleichsTeile = 2;        // v74: Zugnummer + erster Zug
    public float dauer = 0.25f;
    public float versatz = 10f;
    public float ruheFenster = 0.6f, sanftStart = 0.7f;
    private TMP_Text text;
    private string alt = "";
    private float t0 = -1f, grundAlpha = 1f, letzterWechsel = -10f, start = 0.15f, weg = 1f;
    private Vector2 grundPos;

    void Awake() { text = GetComponent<TMP_Text>(); grundAlpha = text.color.a; grundPos = text.rectTransform.anchoredPosition; }

    string Kopf(string s)
    {
        int pos = -1;
        for (int i = 0; i < vergleichsTeile; i++)
        {
            pos = s.IndexOf(' ', pos + 1);
            if (pos < 0) return s.Length > vergleichsLaenge ? s.Substring(0, vergleichsLaenge) : s;
        }
        return s.Substring(0, pos);
    }

    void LateUpdate()
    {
        string neu = text.text ?? "";
        string kopf = Kopf(neu);
        if (kopf != alt)
        {
            if (kopf.Length > 0)
            {
                bool kurz = Time.time - letzterWechsel < ruheFenster;
                start = kurz ? sanftStart : 0.15f;
                weg = kurz ? 0f : 1f;
                t0 = Time.time; letzterWechsel = Time.time;
            }
            alt = kopf;
        }
        if (t0 < 0) return;
        float u = Mathf.Clamp01((Time.time - t0) / dauer), e = 1f - Mathf.Pow(1f - u, 3f);
        var c = text.color; c.a = grundAlpha * Mathf.Lerp(start, 1f, e); text.color = c;
        text.rectTransform.anchoredPosition = grundPos + new Vector2(-versatz * weg * (1f - e), 0);
        if (u >= 1f) t0 = -1f;
    }
}

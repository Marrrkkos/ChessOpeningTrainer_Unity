using UnityEngine;
using UnityEngine.UI;

// v54 Design: Bottom-Sheets (Create training, Ergebnis) erscheinen nicht mehr hart.
// Beim Aktivieren: Abdunkeln blendet in 0,2 s ein, die Karte gleitet in 0,3 s (Ease-Out) von unterhalb des Bildschirms auf ihre Position.
// Nur Anzeige: liegt auf der Hülle (dem Objekt, das die Logik ein-/ausschaltet), ändert nur Farbe/Position während der Blende.
public class SheetEinblenden : MonoBehaviour
{
    public Image abdunkeln;
    public RectTransform karte;
    public float blendDauer = 0.2f;
    public float gleitDauer = 0.3f;

    private Color zielFarbe;
    private Vector2 zielPos;
    private bool gemerkt;
    private float t;

    void Merken()
    {
        if (gemerkt) return;
        if (abdunkeln) zielFarbe = abdunkeln.color;
        if (karte) zielPos = karte.anchoredPosition;
        gemerkt = true;
    }

    void OnEnable()
    {
        Merken();
        t = 0f;
        Anwenden(0f);
    }

    void OnDisable()
    {
        if (gemerkt) Anwenden(1f);   // Endzustand wiederherstellen, falls mitten in der Blende abgeschaltet
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, Mathf.Max(blendDauer, gleitDauer)));
        Anwenden(t);
    }

    void Anwenden(float u)
    {
        float dauer = Mathf.Max(blendDauer, gleitDauer);
        float zeit = u * dauer;
        if (abdunkeln)
        {
            float a = Mathf.Clamp01(zeit / Mathf.Max(0.01f, blendDauer));
            var c = zielFarbe; c.a *= a * a * (3f - 2f * a); abdunkeln.color = c;
        }
        if (karte)
        {
            float g = Mathf.Clamp01(zeit / Mathf.Max(0.01f, gleitDauer));
            float e = 1f - Mathf.Pow(1f - g, 3f);   // Ease-Out
            float weg = karte.rect.height + zielPos.y + 40f;   // ganz unter den unteren Rand
            karte.anchoredPosition = zielPos - new Vector2(0, weg * (1f - e));
        }
    }
}

using System;
using UnityEngine;

using UnityEngine.UI;

public class SliderControllerFillStand : MonoBehaviour
{
    public Slider slider;
    private long max = 0;
    private long min = 0;

    // 08.12. Design: Balken fährt weich zum neuen Wert (wie in den Shorts, 0.45 s Ease-Out) statt zu springen
    [Range(0.05f, 1f)] public float gleitDauer = 0.45f;
    private float von, ziel, t0 = -1f;

    public void SetMinMax(long min, long max)
    {
        this.max = max;
        this.min = min;
        slider.minValue = 0;
        slider.maxValue = 1;
        // v27 Design: vor der ersten Bewertung Gleichstand (Mitte) statt leer – leer sah aus wie „Schwarz gewinnt“
        // (gesetzt wird in Update: Tests.cs ruft SetMinMax aus einem Nebenthread auf, dort darf man die UI nicht ändern)
        if (!bewertet) { von = ziel = 0.5f; mitteSetzen = true; }
    }
    private bool bewertet;
    private volatile bool mitteSetzen;

    public void SetFillStand(long fillStand)
    {
        if (max <= 0) return;

        float progress = (float)((double)fillStand+max) / (Math.Abs(max)+Math.Abs(min));
        bewertet = true;
        if (Mathf.Abs(progress - ziel) < 0.0005f && t0 >= 0) return;
        von = mitteSetzen ? 0.5f : slider.value; mitteSetzen = false; ziel = progress; t0 = Time.time;
        if (!isActiveAndEnabled) slider.value = progress;
    }

    void Update()
    {
        if (mitteSetzen) { mitteSetzen = false; slider.value = 0.5f; }
        if (t0 < 0) return;
        float u = Mathf.Clamp01((Time.time - t0) / gleitDauer);
        slider.value = Mathf.Lerp(von, ziel, 1f - Mathf.Pow(1f - u, 3f));
        if (u >= 1f) t0 = -1f;
    }
}

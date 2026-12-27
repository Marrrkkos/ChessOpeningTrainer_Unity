using UnityEngine;

// 08.12. Design: weiches Erscheinen statt hartem Ein-Schalten (Szenenwechsel, Datenbank-Zeilen).
// Blendet beim Aktivieren über eine CanvasGroup ein und wächst leicht auf 100 %. Nur im Play Mode
// (im Editor bliebe sonst alpha 0 stehen, weil Update nicht läuft).
public class Einblenden : MonoBehaviour
{
    public float dauer = 0.22f;
    public float startSkala = 0.975f;
    [Tooltip("Zusätzliche Verzögerung pro Geschwister-Index (gestaffeltes Einblenden von Listen)")]
    public float staffelung = 0f;
    [Tooltip("v37: feste Ruhe-Skala (von DesignBoost gesetzt). (0,0,0) = beim ersten Aktivieren ablesen – das konnte eine halb eingeblendete Skala erwischen (Zielpunkte blieben bei 55 % hängen).")]
    public Vector3 basisSkala = Vector3.zero;

    private CanvasGroup gruppe;
    private Vector3 basis = Vector3.one;
    private float t0 = -1f;
    private bool basisGemerkt;

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        if (!basisGemerkt) { basis = basisSkala != Vector3.zero ? basisSkala : transform.localScale; basisGemerkt = true; }
        if (gruppe == null) { gruppe = GetComponent<CanvasGroup>(); if (gruppe == null) gruppe = gameObject.AddComponent<CanvasGroup>(); }
        gruppe.alpha = 0f;
        transform.localScale = basis * startSkala;
        t0 = Time.time + staffelung * transform.GetSiblingIndex();
    }

    void OnDisable()
    {
        if (!Application.isPlaying) return;
        t0 = -1f;
        if (gruppe) gruppe.alpha = 1f;
        transform.localScale = basis;
    }

    void Update()
    {
        if (t0 < 0f) return;
        float u = Mathf.Clamp01((Time.time - t0) / dauer);
        float e = 1f - Mathf.Pow(1f - u, 3f);   // Ease-Out
        gruppe.alpha = e;
        transform.localScale = basis * Mathf.Lerp(startSkala, 1f, e);
        if (u >= 1f) t0 = -1f;
    }
}

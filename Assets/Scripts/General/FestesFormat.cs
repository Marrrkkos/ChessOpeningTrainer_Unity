// Festes Layout (08.12.): Die App hat genau ein Layout in 9:16 (1080x1920, wie die Shorts).
// Passt ein Handy nicht genau, bekommt es schwarze Ränder – links/rechts bei breiteren, oben/unten bei längeren Bildschirmen.
// Läuft automatisch beim Start, ohne Objekt in einer Szene: setzt das Viewport-Rechteck jeder Bildschirm-Kamera
// und legt eine Hintergrund-Kamera an, die die Ränder schwarz füllt.
using UnityEngine;
using UnityEngine.SceneManagement;

public class FestesFormat : MonoBehaviour
{
    public const float Breite = 1080f, Hoehe = 1920f;
    public static readonly Color RandFarbe = Color.black;

    Camera balken;
    int letzteBreite, letzteHoehe, letzteKameras;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Starten()
    {
        var go = new GameObject("FestesFormat");
        DontDestroyOnLoad(go);
        go.AddComponent<FestesFormat>();
    }

    void Awake()
    {
        balken = gameObject.AddComponent<Camera>();
        balken.depth = -100;                       // vor allen anderen gerendert
        balken.clearFlags = CameraClearFlags.SolidColor;
        balken.backgroundColor = Breitbild.Aktiv ? Breitbild.Hintergrund : RandFarbe;
        balken.cullingMask = 0;                    // zeichnet nichts, füllt nur
        balken.rect = new Rect(0, 0, 1, 1);
        // sceneLoaded kommt nach Awake/OnEnable, aber vor Start – die Layout-Skripte (BoardRootScaler) sehen schon das feste Format
        SceneManager.sceneLoaded += (s, m) => Anwenden(true);
    }

    void LateUpdate() => Anwenden(false);

    void Anwenden(bool erzwingen)
    {
        int kameras = Camera.allCamerasCount;
        if (!erzwingen && Screen.width == letzteBreite && Screen.height == letzteHoehe && kameras == letzteKameras) return;
        letzteBreite = Screen.width; letzteHoehe = Screen.height; letzteKameras = kameras;

        Rect r = Rechteck(Screen.width, Screen.height);
        foreach (var cam in Camera.allCameras)
            if (cam != balken && cam.targetTexture == null) cam.rect = r;
    }

    /// <summary>Normalisiertes Viewport-Rechteck für 9:16 mittig im Bildschirm.</summary>
    public static Rect Rechteck(float w, float h)
    {
        float ziel = Breitbild.Aktiv ? Breitbild.Breite / Breitbild.Hoehe : Breite / Hoehe, ist = w / h;
        if (Mathf.Abs(ist - ziel) < 0.001f) return new Rect(0, 0, 1, 1);
        if (ist > ziel) { float b = ziel / ist; return new Rect((1 - b) / 2, 0, b, 1); }   // zu breit → Ränder links/rechts
        float hh = ist / ziel; return new Rect(0, (1 - hh) / 2, 1, hh);                     // zu lang → Ränder oben/unten
    }
}

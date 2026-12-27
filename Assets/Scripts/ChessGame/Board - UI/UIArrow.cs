using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 08.12. Design: Pfeile im Stil der Schach-Shorts – runde Enden, Spitze im Video-Verhältnis, weicher dunkler Rand
// (Kontrast auf dem hellen Holz) plus leichter Glow in der Pfeilfarbe. Neue Pfeile wachsen in 0.2 s aus dem Startfeld.
// Größen relativ zur Feldbreite (Video: Feld 135 px, Schaft 24, Spitze 46 lang / 68 breit).
[RequireComponent(typeof(CanvasRenderer))]
public class UIArrow : MaskableGraphic, IPointerClickHandler
{
    [System.Serializable]
    public struct ArrowData
    {
        public string from;
        public string to;
        public Vector2 start;
        public Vector2 end;
        public Color color;
        public int listIndex;
        public float t0;          // Zeitpunkt des Erscheinens (für das Wachsen)
    }

    // Farben (08.12. spät, ein Akzent): Engine = Gold (wie beste Engine-Zeile), Datenbank = kühles Blau, eigenes Repertoire = Salbeigrün, ausgewählt = Gelb
    public static readonly Color FarbeEngine = new Color32(0xFF, 0xC4, 0x6B, 0xFF);
    public static readonly Color FarbeDatenbank = new Color32(0x7F, 0xC4, 0xE8, 0xFF);
    public static readonly Color FarbeRepertoire = new Color32(0x9C, 0xD6, 0x8E, 0xFF);
    public static readonly Color FarbeAuswahl = new Color32(0xFF, 0xD2, 0x3F, 0xFF);
    static readonly float[] EngineDeckkraft = { 0.92f, 0.62f, 0.42f, 0.3f };

    public List<ArrowData> activeOpeningArrows = new ();
    public List<ArrowData> activeEngineArrows = new ();
    public List<ArrowData> activeOpeningBookArrows = new();

    [Header("Form (Anteil der Feldbreite)")]
    public float schaft = 0.18f;
    public float spitzeLaenge = 0.36f;
    public float spitzeBreite = 0.52f;
    public float startAbstand = 0.22f;
    public float endAbstand = 0.2f;
    public float wachsDauer = 0.2f;

    // alte Felder (Inspector/Klick-Test) – werden aus der Feldbreite berechnet
    public float shaftWidth = 10f;
    public float headSize = 30f;

    public OpeningController openingController;
    private int lastSelectedIndex = -1;

    // Pfeile, die gerade gelöscht und sofort neu gesetzt werden (Engine aktualisiert laufend), sollen nicht neu wachsen
    private readonly Dictionary<string, float> zuletzt = new();   // Schlüssel -> t0
    private readonly Dictionary<string, float> gesehen = new();   // Schlüssel -> zuletzt sichtbar

    // v26: weggenommene Pfeile blenden kurz aus statt hart zu verschwinden (Engine löscht + setzt sofort neu → gleicher Schlüssel bleibt einfach stehen)
    public float ausblendDauer = 0.16f;
    private readonly List<(ArrowData pfeil, float tEnde)> ausblendend = new();
    void Ausblenden(List<ArrowData> liste) { if (!Application.isPlaying) return; foreach (var a in liste) if (Jetzt >= a.t0) ausblendend.Add((a, Jetzt)); }
    void AusblendenEntfernen(string key) { ausblendend.RemoveAll(x => x.pfeil.listIndex + x.pfeil.from + x.pfeil.to == key); }

    public static float zugZeit = -10f;          // v25: Zeitpunkt des letzten Zugs (DrawOnBoard.DrawLastMove)
    public float zugVerzoegerung = 0.24f;        // ≈ Dauer der Zug-Animation (AnimationHandler.duration 0,26 s) – wächst in die Landung hinein

    float Feld =>Mathf.Max(1f, rectTransform.rect.width / 8f);
    static float Jetzt => Time.time;   // Spielzeit wie die Zug-Animation (timeScale bleibt 1) – auch die Probe (captureFramerate) misst so synchron

    public void AddArrow(string f1, string f2, Vector2 from1, Vector2 to1, Color col, int index)
    {
        string key = index + f1 + f2;
        float t0 = zuletzt.TryGetValue(key, out var alt) && gesehen.TryGetValue(key, out var s) && Jetzt - s < 0.5f ? alt : Jetzt;
        if (index != 0 && t0 == Jetzt) t0 = Mathf.Max(t0, zugZeit + zugVerzoegerung);   // v25: erst nach der Landung wachsen
        zuletzt[key] = t0; gesehen[key] = Jetzt;
        AusblendenEntfernen(key);
        var data = new ArrowData { from = f1, to = f2, start = from1, end = to1, color = col, listIndex = index, t0 = t0 };
        switch (index)
        {
            case 0:
                data.color.a = 0.9f;
                activeOpeningArrows.Add(data);
                break;
            case 1:
                data.color.a = EngineDeckkraft[Mathf.Min(activeEngineArrows.Count, EngineDeckkraft.Length - 1)];
                activeEngineArrows.Add(data);
                break;
            case 2:
                data.color.a = 0.9f;
                if(activeOpeningBookArrows.Count == 1)
                    activeOpeningBookArrows[0] = data;
                else
                    activeOpeningBookArrows.Add(data);
                break;
        }

        SetVerticesDirty();
    }
    void Merken(List<ArrowData> liste) { foreach (var a in liste) gesehen[a.listIndex + a.from + a.to] = Jetzt; }
    public void ClearArrows(int index)
    {
        switch (index)
        {
            case 0:
                Merken(activeOpeningArrows); Ausblenden(activeOpeningArrows); activeOpeningArrows.Clear();
                break;
            case 1:
                Merken(activeEngineArrows); Ausblenden(activeEngineArrows); activeEngineArrows.Clear();
                break;
            case 2:
                Merken(activeOpeningBookArrows); Ausblenden(activeOpeningBookArrows); activeOpeningBookArrows.Clear();
                break;
        }
        SetVerticesDirty();
    }
    public void ClearAllArrows()
    {
        activeOpeningArrows.Clear();
        activeEngineArrows.Clear();
        activeOpeningBookArrows.Clear();
        SetVerticesDirty();
    }

    private Board brett;
    private float engineSicht = 1f;   // v60: 1 = Engine an

    void Update()
    {
        // solange ein Pfeil noch wächst, neu zeichnen
        int vorher = ausblendend.Count;
        ausblendend.RemoveAll(x => Jetzt - x.tEnde > ausblendDauer);
        // v60: letzter Ausblend-Schritt neu zeichnen – vorher blieb der Rest (~5 %) als Geisterpfeil stehen
        if (vorher > 0 && ausblendend.Count == 0) SetVerticesDirty();
        // v60: Engine aus → Engine-Pfeile blenden aus (nur Darstellung, Liste bleibt unverändert)
        if (Application.isPlaying)
        {
            if (brett == null) { var dob = GetComponentInParent<DrawOnBoard>(true); if (dob != null) brett = dob.board; }
            bool an = brett == null || brett.gameController == null || brett.gameController.stockFishActive;
            float ziel = an ? 1f : 0f;
            if (!Mathf.Approximately(engineSicht, ziel)) { engineSicht = Mathf.MoveTowards(engineSicht, ziel, Time.deltaTime / 0.2f); SetVerticesDirty(); }
        }
        if (ausblendend.Count > 0 || Wachsend(activeEngineArrows) || Wachsend(activeOpeningBookArrows) || Wachsend(activeOpeningArrows)) SetVerticesDirty();
    }
    bool Wachsend(List<ArrowData> l) { foreach (var a in l) if (Jetzt - a.t0 < wachsDauer + 0.05f) return true; return false; }   // schließt wartende Pfeile (t0 in der Zukunft) ein

    public void OnPointerClick(PointerEventData eventData)
    {
    Vector2 localPoint;
    RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out localPoint);

    List<int> hitIndices = new List<int>();
    for (int i = 0; i < activeOpeningArrows.Count; i++)
    {
        if(activeOpeningArrows[i].listIndex != 0){continue;}
        if (IsPointNearArrow(localPoint, activeOpeningArrows[i]))
        {
            hitIndices.Add(i);
        }
    }

    if (hitIndices.Count == 0) return;

    int nextIndex;

    if (hitIndices.Contains(lastSelectedIndex))
    {
        int currentHitListIndex = hitIndices.IndexOf(lastSelectedIndex);
        int nextHitListIndex = (currentHitListIndex + 1) % hitIndices.Count;
        nextIndex = hitIndices[nextHitListIndex];
    }
    else
    {
        nextIndex = hitIndices[0];
    }
    lastSelectedIndex = nextIndex;
    SelectArrow(nextIndex);
    }
    private void RepaintArrows()
    {
        for(int i = 0; i < activeOpeningArrows.Count; i++)
        {
            if(activeOpeningArrows[i].listIndex == 0)
            {
                ArrowData arrow = activeOpeningArrows[i];
                arrow.color = new Color(FarbeRepertoire.r, FarbeRepertoire.g, FarbeRepertoire.b, 0.9f);
                activeOpeningArrows[i] = arrow;
            }
        }
    }
private void SelectArrow(int index)
{
    RepaintArrows();
    ArrowData arrow = activeOpeningArrows[index];
    arrow.color = FarbeAuswahl;
    activeOpeningArrows[index] = arrow;
    openingController.UpdateSelectedArrow(arrow.from, arrow.to);
    MoveToFront(index);
}
private void MoveToFront(int index)
{
    ArrowData selected = activeOpeningArrows[index];
    activeOpeningArrows.RemoveAt(index);
    activeOpeningArrows.Add(selected);
    lastSelectedIndex = activeOpeningArrows.Count - 1;
    SetVerticesDirty();
}
private bool IsPointNearArrow(Vector2 point, ArrowData arrow)
{
    float f = Feld; float kopf = spitzeLaenge * f, breite = schaft * f;
    Vector2 lineVec = arrow.end - arrow.start;
    float lineLen = lineVec.magnitude;
    Vector2 lineDir = lineVec.normalized;

    float projection = Vector2.Dot(point - arrow.start, lineDir);

    if (projection < 0 || projection > lineLen) return false;

    Vector2 closestPointOnLine = arrow.start + lineDir * projection;
    float distanceToLine = Vector2.Distance(point, closestPointOnLine);

    if (projection > lineLen - kopf)
    {
        return distanceToLine < spitzeBreite * f / 1.5f;
    }

    return distanceToLine < breite * 1.5f;
}


    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        // Reihenfolge: schwächste Engine-Linie zuerst, damit die beste oben liegt
        foreach (var x in ausblendend) DrawSingleArrow(vh, x.pfeil, 1f - Mathf.Clamp01((Jetzt - x.tEnde) / Mathf.Max(0.01f, ausblendDauer)));
        // v65: deckt sich ein Engine-Pfeil mit einem Repertoire-Pfeil, wäre er unsichtbar (liegt exakt darunter) – dann breiter zeichnen,
        // so dass er als goldener Saum um den grünen Pfeil herausschaut: „Engine stimmt deiner Linie zu“.
        if (engineSicht > 0.001f) for (int i = activeEngineArrows.Count - 1; i >= 0; i--)
            DrawSingleArrow(vh, activeEngineArrows[i], -1f, engineSicht, Deckt(activeEngineArrows[i]) ? saumBreite * Feld : 0f);
        foreach (var arrow in activeOpeningBookArrows) DrawSingleArrow(vh, arrow);
        foreach (var arrow in activeOpeningArrows) DrawSingleArrow(vh, arrow);
    }

    public float saumBreite = 0.065f;   // v65
    bool Deckt(ArrowData e) { foreach (var o in activeOpeningArrows) if (o.from == e.from && o.to == e.to) return true; return false; }

    private void DrawSingleArrow(VertexHelper vh, ArrowData data, float aus = -1f, float faktor = 1f, float breiter = 0f)
    {
        Vector2 d = data.end - data.start;
        if (d.magnitude < 0.1f) return;
        if (Application.isPlaying && Jetzt < data.t0) return;   // v25: wartet noch auf die Landung der Figur
        float f = Feld;
        Vector2 n = d.normalized;

        // Start leicht vor der Feldmitte, Spitze kurz vor der Zielmitte (wie im Video)
        // 08.12. spät: kurze Züge (1 Feld) nicht stummelig – Abstände schrumpfen, je kürzer der Pfeil
        float k = Mathf.Clamp01(d.magnitude / f - 1f);
        Vector2 s = data.start + n * (Mathf.Lerp(0.06f, startAbstand, k) * f);
        Vector2 eVoll = data.end - n * (Mathf.Lerp(0.10f, endAbstand, k) * f);
        float wachs = aus >= 0f ? 1f : Application.isPlaying ? Mathf.Clamp01((Jetzt - data.t0) / Mathf.Max(0.01f, wachsDauer)) : 1f;
        wachs = 1f - Mathf.Pow(1f - wachs, 3f);
        float kopf = spitzeLaenge * f;
        float minLaenge = kopf + 0.02f * f;
        Vector2 e = s + n * Mathf.Max(minLaenge, Vector2.Distance(s, eVoll) * wachs);
        float a = data.color.a * Mathf.Lerp(0.4f, 1f, wachs) * (aus >= 0f ? aus * aus : 1f) * faktor;   // v26: Ausblenden (quadratisch, verschwindet schnell)

        // weicher dunkler Rand (Kontrast auf hellen Feldern), dann Glow in der Pfeilfarbe, dann der Pfeil selbst
        Form(vh, s, e, n, f, 0.075f * f + breiter, new Color(0, 0, 0, 0.10f * a));
        Form(vh, s, e, n, f, 0.045f * f + breiter, new Color(0, 0, 0, 0.14f * a));
        Form(vh, s, e, n, f, 0.022f * f + breiter, new Color(data.color.r, data.color.g, data.color.b, 0.35f * a));
        Form(vh, s, e, n, f, breiter, new Color(data.color.r, data.color.g, data.color.b, a));
    }

    /// <summary>Pfeilform (runder Anfang, Schaft, Spitze) um <paramref name="aussen"/> vergrößert – Teile überlappen sich nicht.</summary>
    void Form(VertexHelper vh, Vector2 s, Vector2 e, Vector2 n, float f, float aussen, Color c)
    {
        Vector2 p = new Vector2(-n.y, n.x);
        float r = schaft * f / 2f + aussen;
        float kopf = spitzeLaenge * f, hb = spitzeBreite * f / 2f + aussen * 1.6f;
        Vector2 basis = e - n * (kopf + aussen);   // vergrößerte Spitze reicht auch nach hinten über den Schaft

        // runder Anfang: Halbkreis hinter s
        const int seg = 10;
        int mitte = vh.currentVertCount;
        Vert(vh, s, c);
        for (int i = 0; i <= seg; i++)
        {
            float w = Mathf.PI * i / seg;                    // +p -> -n -> -p
            Vector2 q = s + (p * Mathf.Cos(w) - n * Mathf.Sin(w)) * r;
            Vert(vh, q, c);
            if (i > 0) vh.AddTriangle(mitte, mitte + i, mitte + i + 1);
        }
        // Schaft
        int k = vh.currentVertCount;
        Vert(vh, s + p * r, c); Vert(vh, s - p * r, c); Vert(vh, basis + p * r, c); Vert(vh, basis - p * r, c);
        vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k + 2, k + 1, k + 3);
        // Spitze (etwas abgerundet wirkt sie durch den weichen Rand)
        int h = vh.currentVertCount;
        Vert(vh, e + n * aussen * 1.6f, c); Vert(vh, basis + p * hb, c); Vert(vh, basis - p * hb, c);
        vh.AddTriangle(h, h + 1, h + 2);
    }

    static void Vert(VertexHelper vh, Vector2 pos, Color c)
    {
        UIVertex v = UIVertex.simpleVert; v.position = pos; v.color = c; vh.AddVert(v);
    }
}

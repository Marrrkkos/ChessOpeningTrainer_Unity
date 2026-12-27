using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BoardScaler : MonoBehaviour
{
    public RectTransform boardRect;
    public Board board;
    public GridLayoutGroup gridLayoutGroup;
    public float cellSize;
    public void ScaleBoard(float boardSize) { 
        
        boardRect.sizeDelta = new Vector2(boardSize, boardSize);
        cellSize = boardSize/8;
        gridLayoutGroup.cellSize = new Vector2(cellSize, cellSize);
    }
    public void SetRotation(bool rotation)
    {
        if (dreh != null) { StopCoroutine(dreh); dreh = null; foreach (var mt in Marken()) if (mt != null) mt.canvasRenderer.SetAlpha(1f); }
        if(rotation)
        {
            Winkel(180);
            board.rotation = true;
            RotatePieces(180);
        }
        else
        {
            Winkel(0);
            board.rotation = false;
            RotatePieces(0);
        }
        if (!markenSpaeter) Koordinaten(rotation);
        // 08.12. Design: Bewertungsbalken dreht mit – Weiß wächst immer von der Seite, auf der Weiß sitzt
        var balken = FindFirstObjectByType<SliderControllerFillStand>();
        if (balken && balken.slider) balken.slider.direction = rotation ? Slider.Direction.TopToBottom : Slider.Direction.BottomToTop;
    }
    public void Rotate()
    {
        // v41 Design: Brett dreht sich sichtbar (0,38 s, Ease-In-Out, leichtes Zurücktreten) statt zu springen.
        // Endzustand = SetRotation (unverändert); nur der Weg dorthin ist animiert.
        bool ziel = !board.rotation;
        if (!Application.isPlaying || !isActiveAndEnabled) { SetRotation(ziel); return; }
        float start = boardRect.localEulerAngles.z;
        markenSpaeter = true; SetRotation(ziel); markenSpaeter = false;   // Koordinaten wechseln erst, wenn das Brett steht
        dreh = StartCoroutine(Drehen(start));
    }

    // v41: Drehung immer um die Brettmitte – der Pivot liegt seit dem neuen Layout oben links (0,1),
    // eine reine Rotation schwenkte das Brett aus dem Rahmen. Mitte bleibt fest, Position wird nachgeführt.
    void Winkel(float a, float skala = 1f)
    {
        Vector2 groesse = boardRect.rect.size;
        Vector3 zuMitte = new Vector3((0.5f - boardRect.pivot.x) * groesse.x, (0.5f - boardRect.pivot.y) * groesse.y, 0);
        Vector3 mitte = boardRect.localPosition + Quaternion.Euler(0, 0, boardRect.localEulerAngles.z) * (zuMitte * boardRect.localScale.x);
        boardRect.localEulerAngles = new Vector3(0, 0, a);
        boardRect.localScale = Vector3.one * skala;
        boardRect.localPosition = mitte - Quaternion.Euler(0, 0, a) * (zuMitte * skala);
    }

    public float drehDauer = 0.38f;
    private Coroutine dreh;

    // v61 Design: Koordinaten blenden während der Drehung aus (vorher flogen sie kopfüber mit und sprangen am Ende
    // auf die andere Seite) und nach dem Stillstand in 0,18 s wieder ein. Nur canvasRenderer-Alpha, Text/Lage wie gehabt.
    public float markenEinDauer = 0.18f;
    System.Collections.Generic.List<TMP_Text> Marken()
    {
        var l = new System.Collections.Generic.List<TMP_Text>();
        if (board == null || board.fields == null) return l;
        foreach (var f in board.fields) if (f != null) foreach (var t in f.GetComponentsInChildren<TMP_Text>(true)) if (t.name.StartsWith("fieldName")) l.Add(t);
        return l;
    }

    System.Collections.IEnumerator Drehen(float start)
    {
        var marken = Marken();
        float t = 0f;
        while (t < drehDauer)
        {
            float u = t / drehDauer;
            float m = 1f - Mathf.Clamp01(u / 0.2f); m *= m;
            foreach (var mt in marken) if (mt != null) mt.canvasRenderer.SetAlpha(m);
            float e = u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) / 2f;
            float a = start + 180f * e;
            float rad = a * Mathf.Deg2Rad;
            Winkel(a, 1f / (Mathf.Abs(Mathf.Cos(rad)) + Mathf.Abs(Mathf.Sin(rad))));   // Diagonale passt immer in den Rahmen
            RotatePieces(-a);   // gegen das Brett gedreht = Figuren bleiben aufrecht (-180 ≙ 180 am Ende)
            t += Time.deltaTime;
            yield return null;
        }
        var ich = dreh; dreh = null;
        SetRotation(board.rotation);   // exakter Endzustand
        dreh = ich;   // Einblenden gehört noch zur Drehung: ein neuer Tipp bricht es sauber ab
        for (float z = 0f; z < markenEinDauer; z += Time.deltaTime)
        {
            float e = z / markenEinDauer; e = e * e * (3f - 2f * e);
            foreach (var mt in marken) if (mt != null) mt.canvasRenderer.SetAlpha(e);
            yield return null;
        }
        foreach (var mt in marken) if (mt != null) mt.canvasRenderer.SetAlpha(1f);
        dreh = null;
    }
    // v42 Design: Koordinaten immer aufrecht, Zahlen am linken, Buchstaben am unteren Bildschirmrand –
    // auch bei gedrehtem Brett (vorher kopfüber oben/rechts). Nur Beschriftung, keine Logik.
    private bool markenSpaeter;
    void Koordinaten(bool gedreht)
    {
        if (board == null || board.fields == null) return;
        for (int i = 0; i < board.fields.Length && i < 64; i++)
        {
            var f = board.fields[i]; if (f == null) continue;
            var texte = new System.Collections.Generic.List<TMP_Text>();
            foreach (var t in f.GetComponentsInChildren<TMP_Text>(true)) if (t.name.StartsWith("fieldName")) texte.Add(t);
            if (texte.Count == 0) continue;
            int linie = i % 8, reihe = 8 - i / 8;
            bool zahl = gedreht ? linie == 7 : linie == 0;
            bool buchstabe = gedreht ? reihe == 8 : reihe == 1;
            if (zahl && buchstabe && texte.Count < 2)
            {
                var neu = Instantiate(texte[0], texte[0].transform.parent); neu.name = "fieldName2"; texte.Add(neu);
            }
            int k = 0;
            if (zahl) Marke(texte[k++], reihe.ToString(), true, gedreht);
            if (buchstabe) Marke(texte[k++], ((char)('a' + linie)).ToString(), false, gedreht);
            for (; k < texte.Count; k++) { var c = texte[k].color; c.a = 0f; texte[k].color = c; }
        }
    }

    static void Marke(TMP_Text t, string inhalt, bool zahl, bool gedreht)
    {
        t.text = inhalt;
        var c = t.color; c.a = 1f; t.color = c;
        var r = t.rectTransform;
        bool obenLinks = zahl != gedreht;   // im Brett-Raum: Zahl oben links, Buchstabe unten rechts; gedreht gespiegelt
        Vector2 ecke = obenLinks ? new Vector2(0, 1) : new Vector2(1, 0);
        r.anchorMin = r.anchorMax = ecke;
        // gedreht: Pivot an der Gegenecke, sonst klappt das Textfeld bei 180° aus dem Feld heraus
        bool pivotObenLinks = obenLinks != gedreht;
        r.pivot = pivotObenLinks ? new Vector2(0, 1) : new Vector2(1, 0);
        r.anchoredPosition = obenLinks ? new Vector2(6, zahl ? -2 : 0) : new Vector2(-6, zahl ? 2 : 0);
        r.localEulerAngles = new Vector3(0, 0, gedreht ? 180 : 0);
        t.alignment = pivotObenLinks ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.BottomRight;
    }

    private void RotatePieces(float rotation)
    {
        Field[] fields = board.fields;
        for (int i = 0; i < 64; i++)
        {
            fields[i].pieceImage.GetComponent<RectTransform>().localEulerAngles = new Vector3(0, 0, rotation);
        }
    }



}

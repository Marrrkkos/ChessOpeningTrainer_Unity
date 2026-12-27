#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

// 08.12. Design-Nachtloop (nur Editor): spielt im Play Mode Züge auf dem Brett und speichert Einzelbilder
// der Animation (jedes Frame für ~0,5 s nach dem Zug), damit Bewegung ohne Video beurteilt werden kann.
// Gestartet von DesignBewegung (Assets/Editor), beendet den Play Mode am Ende selbst.
public class BewegungsProbe : MonoBehaviour
{
    public string name_ = "probe";
    public string[] zuege = { "e2e4" };
    public float fenster = 0.5f;
    public string ordner;
    public string eroeffnung = "Italienische Partie";
    public bool engine;   // Stockfish wie über die Pille einschalten
    public bool db;       // Opening DB wie über die Pille einschalten (braucht Netz)
    Camera kamera;

    IEnumerator Start()
    {
        Application.runInBackground = true;   // sonst steht der Play Mode, wenn der Editor nicht im Vordergrund ist
        Directory.CreateDirectory(ordner);
        Board board = null;
        float warten = Time.realtimeSinceStartup + 20f;       // Szenen laden (SceneSwitcher, additiv)
        while (board == null && Time.realtimeSinceStartup < warten)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (var b in FindObjectsByType<Board>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.gameObject.scene.name == "ChessBoardScene") { board = b; break; }
        }
        var sw = FindFirstObjectByType<SceneSwitcher>();
        if (board == null)
        {
            var namen = "";
            foreach (var b in FindObjectsByType<Board>(FindObjectsInactive.Include, FindObjectsSortMode.None)) namen += b.name + "@" + b.gameObject.scene.name + " ";
            Debug.LogError("BewegungsProbe: kein Brett in ChessBoardScene. Gefunden: " + namen); Ende(); yield break;
        }
        var lw = board.GetComponentInParent<Canvas>(true);
        if (lw != null) kamera = lw.rootCanvas.worldCamera;
        var diag = "Brett aktiv=" + board.gameObject.activeInHierarchy + " canvas=" + (lw ? lw.rootCanvas.name + " mode=" + lw.rootCanvas.renderMode + " cam=" + (kamera ? kamera.name + "@" + kamera.gameObject.scene.name + " aktiv=" + kamera.isActiveAndEnabled : "null") : "null");
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) diag += " | Kamera " + c.name + "@" + c.gameObject.scene.name + " aktiv=" + c.isActiveAndEnabled + " depth=" + c.depth + " mask=" + c.cullingMask;
        foreach (var g in FindObjectsByType<CanvasGroup>(FindObjectsSortMode.None)) if (g.alpha < 0.99f) diag += " | CG " + g.name + " a=" + g.alpha;
        File.WriteAllText(Path.Combine(ordner, "diagnose.txt"), diag.Replace(" | ", System.Environment.NewLine));
        Time.captureFramerate = 30;   // fester Takt: jedes Frame = 33 ms Spielzeit, egal wie langsam der Editor im Hintergrund läuft
        yield return new WaitForSecondsRealtime(1.5f);
        if (zuege.Length > 0 && zuege[0] == "menue")   // 09.12.: Hauptmenü-Fenster aufnehmen (ohne in die Brettansicht zu wechseln)
        {
            kamera = null;
            yield return Aufnehmen("m0_start", 0f);
            for (int z = 1; z < zuege.Length; z++)
            {
                string n = zuege[z];
                if (n.StartsWith("klick:"))
                {
                    n = n.Substring(6);
                    string eltern = null; if (n.Contains("/")) { eltern = n.Substring(0, n.LastIndexOf('/')); n = n.Substring(n.LastIndexOf('/') + 1); }
                    foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == n && b.isActiveAndEnabled && (eltern == null || (b.transform.parent && b.transform.parent.name == eltern))) { b.onClick.Invoke(); break; }
                    yield return new WaitForSecondsRealtime(1.4f);
                    yield return Aufnehmen($"m{z}_{n}", 0.6f);
                }
            }
            yield return Aufnehmen("99_ende", 0f);
            Ende(); yield break;
        }
        // wie ein Tipp auf eine Eröffnung im Hauptmenü (BoardPreview.GetOpening) – Test-Eröffnung nur im Speicher, nichts wird gespeichert
        if (!board.gameObject.activeInHierarchy && GameManager.instance != null)
        {
            GameManager.instance.selcetedOpening = new Opening(eroeffnung, true, null, new System.Collections.Generic.List<Move>());
            GameManager.instance.selectedMode = "Opening";
            GameManager.instance.sceneSwitcher.Switch();
        }
        yield return new WaitForSecondsRealtime(1.0f);
        // v25: In der ChessBoardScene gibt es mehrere Boards – Züge auf dem sichtbaren (aktiven) spielen
        foreach (var b in FindObjectsByType<Board>(FindObjectsSortMode.None))
            if (b.gameObject.scene.name == "ChessBoardScene" && b.gameObject.activeInHierarchy) { board = b; break; }
        lw = board.GetComponentInParent<Canvas>(true);
        if (lw != null && lw.rootCanvas.worldCamera != null) kamera = lw.rootCanvas.worldCamera;
        File.AppendAllText(Path.Combine(ordner, "diagnose.txt"), System.Environment.NewLine + "nach Switch: Brett " + board.name + " aktiv=" + board.gameObject.activeInHierarchy + " cam=" + (kamera ? kamera.name + " aktiv=" + kamera.isActiveAndEnabled : "null"));
        if (engine)
        {
            if (!Umschalten("StockFishToggle")) { var sf = FindFirstObjectByType<StockFishController>(); if (sf != null) sf.SetActive(true); }
            yield return Aufnehmen("00_engine_an", 0.4f);   // Skelett-Puls, bevor die erste Zeile kommt
            yield return new WaitForSecondsRealtime(2.5f);
        }
        if (db)
        {
            if (!Umschalten("OpeningControllerToggle")) { var odb = FindFirstObjectByType<OpeningDataBaseController>(); if (odb != null) odb.SetActive(true); }
            yield return Aufnehmen("00_db_an", 1.0f);
            yield return new WaitForSecondsRealtime(2.5f);
        }
        yield return Aufnehmen("00_start", 0f);

        for (int z = 0; z < zuege.Length; z++)
        {
            if (zuege[z].StartsWith("wahl:"))   // v36: Figur antippen wie ClickHandler (Auswahl + mögliche Züge), ohne zu ziehen
            {
                string feld = zuege[z].Substring(5);
                board.actionService.SetSelectedField(BoardUtil.StringToIndex(feld));
                board.GetPossible(feld, true);
                yield return Aufnehmen($"{z + 1:00}_wahl_{feld}", 0.4f);
                foreach (var f in board.fields)
                    if (f.possibleImage != null && f.possibleImage.gameObject.activeInHierarchy)
                    {
                        var pt = f.possibleImage.rectTransform; var cg = f.possibleImage.GetComponent<CanvasGroup>();
                        File.AppendAllText(Path.Combine(ordner, "diagnose.txt"), System.Environment.NewLine + "Ziel " + f.name + " obj=" + f.possibleImage.name + " scale=" + pt.lossyScale.x.ToString("0.000") + " local=" + pt.localScale.x.ToString("0.00") + " rect=" + pt.rect.size + " feldRect=" + ((RectTransform)f.transform).rect.size + " figRect=" + (f.pieceImage ? f.pieceImage.rectTransform.rect.size.ToString() : "-") + " figScale=" + (f.pieceImage ? f.pieceImage.rectTransform.localScale.x.ToString("0.00") : "-") + " cg=" + (cg ? cg.alpha.ToString("0.00") : "-") + " ein=" + string.Join(";", System.Array.ConvertAll(f.possibleImage.GetComponents<Einblenden>(), e => e.startSkala + "/" + e.basisSkala.x + "/" + e.enabled)) + " eltern=" + f.possibleImage.transform.parent.name);
                    }
                continue;
            }
            if (zuege[z] == "linie")   // v47: gespielte Züge NUR im Speicher als Linie in die Test-Eröffnung (kein SaveGame → nichts auf der Platte)
            {
                var op = GameManager.instance.selcetedOpening;
                var knoten = op.rootNode;
                foreach (var gm in board.currentGame.playedMoves)
                {
                    Node gefunden = null;
                    foreach (var k in knoten.children) if (k.move.Equals(gm)) { gefunden = k; break; }
                    if (gefunden == null) { gefunden = new Node(gm, knoten); knoten.addChild(gefunden); }
                    knoten = gefunden;
                }
                continue;
            }
            if (zuege[z].StartsWith("loeschwahl:"))   // v56: Pfeil im Löschmodus wählen (wie Tipp auf den Pfeil) – setzt nur die Auswahl, löscht nichts
            {
                string w = zuege[z].Substring(11);
                var oc = FindFirstObjectByType<OpeningController>();
                if (oc != null) oc.UpdateSelectedArrow(w.Substring(0, 2), w.Substring(2, 2));
                yield return Aufnehmen($"{z + 1:00}_loeschwahl_{w}", 0.5f);
                continue;
            }
            if (zuege[z] == "warte")   // v71: nur Bilder aufnehmen (z. B. nach "linie"), ohne etwas auszulösen
            {
                yield return Aufnehmen($"{z + 1:00}_warte", 0.5f);
                continue;
            }
            if (zuege[z] == "aktiv")   // v49: auf das gerade sichtbare Brett wechseln (z. B. Trainingsbrett nach Start)
            {
                foreach (var b in FindObjectsByType<Board>(FindObjectsSortMode.None))
                    if (b.gameObject.activeInHierarchy && b != board) { board = b; break; }
                File.AppendAllText(Path.Combine(ordner, "diagnose.txt"), System.Environment.NewLine + "aktiv: Brett " + board.name + " eltern=" + (board.transform.parent ? board.transform.parent.name : "-"));
                continue;
            }
            if (zuege[z].StartsWith("zug:"))   // v49: Zug wie der Spieler: zwei Tipps (Start, Ziel) über den ActionService
            {
                string zg = zuege[z].Substring(4);
                board.actionService.SetFieldOnMouseDown(zg.Substring(0, 2));
                yield return new WaitForSeconds(0.1f);
                board.actionService.SetFieldOnMouseDown(zg.Substring(2, 2));
                yield return Aufnehmen($"{z + 1:00}_zug_{zg}", Mathf.Max(fenster, 1.2f));
                continue;
            }
            if (zuege[z].StartsWith("tipp:"))   // v43: Feld antippen wie der Spieler (ActionService), z. B. für Umwandlung
            {
                string feld = zuege[z].Substring(5);
                board.actionService.SetFieldOnMouseDown(feld);
                yield return Aufnehmen($"{z + 1:00}_tipp_{feld}", 0.4f);
                continue;
            }
            if (zuege[z].StartsWith("klick:"))   // v41: Button wirklich auslösen (onClick), danach Bilder
            {
                string n = zuege[z].Substring(6);
                string eltern = null; if (n.Contains("/")) { eltern = n.Substring(0, n.LastIndexOf('/')); n = n.Substring(n.LastIndexOf('/') + 1); }   // v47: "Eltern/Name" bei gleichnamigen Buttons
                foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == n && b.isActiveAndEnabled && (eltern == null || (b.transform.parent && b.transform.parent.name == eltern))) { b.onClick.Invoke(); break; }
                yield return Aufnehmen($"{z + 1:00}_klick_{n}", 0.5f);
                continue;
            }
            if (zuege[z].StartsWith("dbzeile:"))   // v67: N-te DB-Zeile antippen (wie ihr Button: DrawOpeningArrow)
            {
                var odb = FindFirstObjectByType<OpeningDataBaseController>();
                int nr = int.Parse(zuege[z].Substring(8));
                if (odb != null && nr < odb.openingLineControllers.Count) { var bt = odb.openingLineControllers[nr].GetComponent<UnityEngine.UI.Button>(); if (bt != null) bt.onClick.Invoke(); }
                yield return Aufnehmen($"{z + 1:00}_dbzeile{nr}", 0.5f);
                continue;
            }
            if (zuege[z].StartsWith("umschalten:"))   // v57: Pillen-Toggle mitten in der Probe (wie ein Tipp), danach Bilder
            {
                Kippen(zuege[z].Substring(11));   // v59: echtes Umlegen (an↔aus), wie ein Tipp
                yield return Aufnehmen($"{z + 1:00}_umschalten_100ms", 0.1f);
                yield return Aufnehmen($"{z + 1:00}_umschalten_200ms", 0.1f);
                yield return Aufnehmen($"{z + 1:00}_umschalten_400ms", 0.2f);
                continue;
            }
            if (zuege[z].StartsWith("druck:")) { yield return Druecken(zuege[z].Substring(6), $"{z + 1:00}"); continue; }   // v30: Button-Feedback
            string m = zuege[z];
            int regel = (m == "e1g1" || m == "e8g8") ? 1 : (m == "e1c1" || m == "e8c8") ? 2 : 0;   // v34: Rochade (King.cs: 1 kurz, 2 lang) – nur Probe
            bool ok = board.DoMove(regel, m.Substring(0, 2), m.Substring(2, 2), true, true);
            if (!ok) Debug.LogWarning("BewegungsProbe: Zug nicht möglich " + m);
            yield return Aufnehmen($"{z + 1:00}_{m}", db ? Mathf.Max(fenster, 1.5f) : fenster);   // DB-Antwort kommt aus dem Netz
            yield return new WaitForSeconds(0.6f);
        }
        yield return Aufnehmen("99_ende", 0f);
        Debug.Log("BewegungsProbe fertig: " + ordner);
        Ende();
    }

    // v30: Button drücken (PointerDown halten, PointerUp ohne Klick – keine Aktion/Szenenwechsel), Name = GameObject-Name oder Textinhalt
    IEnumerator Druecken(string ziel, string nr)
    {
        UnityEngine.UI.Button knopf = null;
        foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
        {
            if (!b.gameObject.activeInHierarchy) continue;
            var tx = b.GetComponentInChildren<TMPro.TMP_Text>();
            if (b.name == ziel || (tx != null && tx.text.Contains(ziel))) { knopf = b; break; }
        }
        if (knopf == null) { File.AppendAllText(Path.Combine(ordner, "diagnose.txt"), System.Environment.NewLine + "kein Button " + ziel); yield break; }
        var es = UnityEngine.EventSystems.EventSystem.current;
        var ev = new UnityEngine.EventSystems.PointerEventData(es) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left, pointerPress = knopf.gameObject };
        UnityEngine.EventSystems.ExecuteEvents.Execute(knopf.gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
        UnityEngine.EventSystems.ExecuteEvents.Execute(knopf.gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        yield return Aufnehmen(nr + "_druck_" + knopf.name, 0.25f);
        UnityEngine.EventSystems.ExecuteEvents.Execute(knopf.gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
        UnityEngine.EventSystems.ExecuteEvents.Execute(knopf.gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
        yield return Aufnehmen(nr + "_los_" + knopf.name, 0.3f);
    }

    // v28: wie ein Tipp auf die Pille (Toggle.isOn → onValueChanged → SetActive), damit auch der Pillen-Zustand stimmt
    static void Kippen(string name)
    {
        foreach (var t in FindObjectsByType<UnityEngine.UI.Toggle>(FindObjectsSortMode.None))
            if (t.name == name && t.gameObject.activeInHierarchy) { t.isOn = !t.isOn; return; }
    }

    static bool Umschalten(string name)
    {
        foreach (var t in FindObjectsByType<UnityEngine.UI.Toggle>(FindObjectsSortMode.None))
            if (t.name == name && t.gameObject.activeInHierarchy) { t.isOn = true; return true; }
        return false;
    }

    IEnumerator Aufnehmen(string prefix, float dauer)
    {
        float t0 = Time.time;
        int i = 0;
        do
        {
            yield return null;   // WaitForEndOfFrame feuert nicht, wenn die Game View im Hintergrund nicht neu zeichnet
            int ms = Mathf.RoundToInt((Time.time - t0) * 1000f);
            Rendern(Path.Combine(ordner, $"{name_}_{prefix}_{i:00}_{ms:000}ms.png"), kamera);
            i++;
        } while (Time.time - t0 < dauer);
    }

    // Hauptkamera direkt in 1080x1920 rendern (wie VideoWerkzeugRender), unabhängig von der Game View
    static void Rendern(string pfad, Camera cam)
    {
        if (cam == null || !cam.isActiveAndEnabled) cam = null;
        if (cam == null) foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (c.isActiveAndEnabled && c.targetTexture == null && (cam == null || c.depth > cam.depth)) cam = c;
        if (cam == null) return;
        var rt = RenderTexture.GetTemporary(1080, 1920, 24);
        var altRect = cam.rect; cam.rect = new Rect(0, 0, 1, 1);
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null; cam.rect = altRect;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(pfad, tex.EncodeToPNG());
        Destroy(tex);
    }

    void Ende() { Time.captureFramerate = 0; UnityEditor.EditorApplication.ExitPlaymode(); }
}
#endif

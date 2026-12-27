using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using USlider = UnityEngine.UI.Slider;
using ULR = UnityEngine.UI.LayoutRebuilder;

// 08.12. Design-Nachtloop: feste Vorschau-Stellung der ChessBoardScene rendern (Standbild zum Bewerten).
// Aufruf: DesignVorschau.BrettRendern("brett_v14") -> Aufnahmen/Screenshots/brett_v14.png
public static class DesignVorschau
{
    public static string BrettRendern(string name, bool boostAnwenden = true)
    {
        if (boostAnwenden) DesignBoost.Anwenden();
        var vorher = EditorSceneManager.GetActiveScene().path;
        EditorSceneManager.OpenScene("Assets/Scenes/ChessBoardScene.unity", OpenSceneMode.Single);
        VideoWerkzeug.GameViewShorts();
        foreach (var rs in Object.FindObjectsByType<BoardRootScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None)) rs.gameObject.SendMessage("Start");
        var board = Object.FindFirstObjectByType<Board>(FindObjectsInactive.Include);
        var set = board.pieceSet;
        string fen = "rnbqkbnr" + "pppp.ppp" + "........" + "....p..." + "....P..." + ".....N.." + "PPPP.PPP" + "RNBQKB.R";
        string arten = "pbrnqk";
        for (int i = 0; i < 64; i++)
        {
            var f = board.fields[i]; char c = fen[i];
            f.lastMoveImage.gameObject.SetActive(i == 62 || i == 45);
            if (c == '.') { f.pieceImage.gameObject.SetActive(false); continue; }
            int id = arten.IndexOf(char.ToLower(c));
            f.pieceImage.sprite = char.IsUpper(c) ? set.whitePieces[id] : set.blackPieces[id];
            f.pieceImage.gameObject.SetActive(true);
        }
        var dob = board.drawOnBoard;
        dob.arrow.ClearAllArrows();
        dob.drawArrow(1, 18, 1); dob.drawArrow(6, 21, 1); dob.drawArrow(11, 19, 1); dob.drawArrow(5, 26, 2);
        var sf = Object.FindFirstObjectByType<StockFishController>(FindObjectsInactive.Include);
        string[] ev = { "+0.35", "+0.41", "+0.52" }, zl = { "2... Nc6 3. Bb5 Nf6 4. O-O Nxe4 5. Re1", "2... Nf6 3. Nxe5 d6 4. Nf3 Nxe4 5. d4", "2... d6 3. d4 Nf6 4. Nc3 Nbd7 5. Bc4" };
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("StockFishLine")) continue;
            int k = t.name == "StockFishLine" ? 0 : t.name.Contains("1") ? 1 : 2;
            t.Find("Eval/Text").GetComponent<TMP_Text>().text = ev[k];
            t.Find("Text (Legacy)").GetComponent<TMP_Text>().text = zl[k];
            t.Find("Depth").GetComponent<TMP_Text>().text = "<size=72%><cspace=0.12em>DEPTH</cspace></size>  24";
        }
        foreach (var en in Object.FindObjectsByType<EroeffnungsName>(FindObjectsInactive.Include, FindObjectsSortMode.None)) en.Setzen("Italienische Partie");
        foreach (var s in Object.FindObjectsByType<USlider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (s.name == "EngineSlider") s.value = 0.535f;
        if (sf && sf.statusLabel) sf.statusLabel.text = "Stockfish 17 · 3 Lines";
        // v31: Vorschau zeigt Engine + DB an → beide Pillen im An-Zustand (Ring + Goldsymbol), wie im Play Mode (PillenSymbol)
        foreach (var tg in Object.FindObjectsByType<UnityEngine.UI.Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tg.graphic != null && (tg.name == "StockFishToggle" || tg.name == "OpeningControllerToggle"))
                foreach (var g in tg.graphic.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) g.canvasRenderer.SetAlpha(1f);
        var db = Object.FindFirstObjectByType<OpeningDataBaseController>(FindObjectsInactive.Include);
        if (db)
        {
            db.ZeigeStatus("");
            if (db.titleText) db.titleText.text = OpeningDataBaseController.TitelFormat("King's Knight Opening", "C40");
            string[] san = { "2... Nc6", "2... Nf6", "2... d6" }; long[] g = { 412300, 98100, 41200 };
            float[,] p = { { 40f, 33f, 27f }, { 37f, 35f, 28f }, { 42f, 29f, 29f } };
            for (int i = 0; i < db.openingLineControllers.Count; i++)
            {
                db.openingLineControllers[i].gameObject.SetActive(i < 3);
                if (i < 3) db.openingLineControllers[i].SetMove("", san[i], p[i, 0], p[i, 1], p[i, 2], g[i]);
            }
        }
        for (int r = 0; r < 3; r++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if (t.name == "OpeningButtons") ULR.ForceRebuildLayoutImmediate(t);
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas) ULR.ForceRebuildLayoutImmediate((RectTransform)c.transform);
        }
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)) t.ForceMeshUpdate();
        Canvas.ForceUpdateCanvases();
        var log = VideoWerkzeugRender.Rendern(name);
        EditorSceneManager.OpenScene(string.IsNullOrEmpty(vorher) ? "Assets/Scenes/ChessBoardScene.unity" : vorher, OpenSceneMode.Single);
        return log;
    }
}

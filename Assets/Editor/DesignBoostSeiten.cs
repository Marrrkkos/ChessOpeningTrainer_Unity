// 15.12.: Seiten „Profile“ und „Endgames“ im Hauptmenü und das Endspiel-Brett in der ChessBoardScene.
// Menü: Tools/Design/Profil und Endspiele einbauen – fasst nur diese Teile an. Erneut ausführbar (baut sie neu).
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static partial class DesignBoost
{
    [MenuItem("Tools/Design/Profil und Endspiele einbauen")]
    public static void SeitenEinbauen()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Erst den Play Mode beenden."); return; }
        Vorbereiten();

        var szene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);
        foreach (var go in szene.GetRootGameObjects())
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                if (t.name == "Panel2") MenueProfil(t);
                else if (t.name == "Panel3") MenueEndspiele(t);
                else if (t.name == "UIControlButtons" && t.GetComponent<UIButtonController>()) { MenueTabs(t); TabNamen(t); }
                else if (t.name == "BoardViews") { var r = (RectTransform)t; r.offsetMin = new Vector2(0, MListeUnten); EditorUtility.SetDirty(r); }
            }
        EditorSceneManager.MarkSceneDirty(szene); EditorSceneManager.SaveScene(szene);

        szene = EditorSceneManager.OpenScene("Assets/Scenes/ChessBoardScene.unity", OpenSceneMode.Single);
        EndspielBrett();
        EditorSceneManager.MarkSceneDirty(szene); EditorSceneManager.SaveScene(szene);
    }

    static void TabNamen(Transform t)
    {
        Zeigen(t, true);
        var namen = new[] { "Openings", "Profile", "Endgames" }; var knoepfe = new[] { "LeftButton", "MiddleButton", "RightButton" };
        for (int i = 0; i < 3; i++) { var tx = t.Find(knoepfe[i]).GetComponentInChildren<TMP_Text>(true); tx.text = namen[i]; EditorUtility.SetDirty(tx); }
    }

    // ---------- Bausteine ----------

    /// <summary>Seite leeren: alter Inhalt und „Coming soon“-Vorhang weg, zurück kommt der leere „Content“.</summary>
    static Transform SeiteLeeren(Transform panel)
    {
        Zeigen(panel, true);
        var vorhang = panel.Find("GameObject"); if (vorhang) Object.DestroyImmediate(vorhang.gameObject);
        var c = panel.Find("Content");
        for (int i = c.childCount - 1; i >= 0; i--) Object.DestroyImmediate(c.GetChild(i).gameObject);
        foreach (var m in c.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(m);
        return c;
    }

    static RectTransform Kind(Transform eltern, string name, params System.Type[] teile)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(eltern, false); go.layer = eltern.gameObject.layer;
        foreach (var t in teile) go.AddComponent(t);
        return (RectTransform)go.transform;
    }

    /// <summary>Karte oben verankert: links/rechts als Anteil 0..1 der Breite, y von oben.</summary>
    static RectTransform KarteBei(Transform c, string name, float x0, float x1, float y, float hoehe)
    {
        var r = Kind(c, name, typeof(Image));
        r.anchorMin = new Vector2(x0, 1); r.anchorMax = new Vector2(x1, 1); r.pivot = new Vector2(0.5f, 1);
        r.offsetMin = new Vector2(x0 > 0 ? 10 : MRand, -y - hoehe); r.offsetMax = new Vector2(x1 < 1 ? -10 : -MRand, -y);
        var img = r.GetComponent<Image>(); FlaecheSetzen(img, 28, EbeneKarte); img.raycastTarget = false;
        return r;
    }

    static TMP_Text TextBei(Transform k, string name, string text, float y, float hoehe, float groesse, TMP_FontAsset schrift, Color farbe)
    {
        var t = TextKind(k, name);
        Setze(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(40, -y), new Vector2(-80, hoehe));
        Txt(t, schrift, groesse, farbe, TextAlignmentOptions.MidlineLeft); t.enableAutoSizing = false; t.overflowMode = TextOverflowModes.Ellipsis; t.text = text;
        return t;
    }

    static TMP_Text LabelBei(Transform k, string text, float y) { var t = TextBei(k, "Label", text, y, 28, 20, semibold, TextLeise); t.characterSpacing = 12; return t; }

    static Slider BalkenBei(Transform k, string name)
    {
        var r = Kind(k, name, typeof(Slider));
        r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0); r.offsetMin = new Vector2(40, 36); r.offsetMax = new Vector2(-40, 50);
        var spur = Kind(r, "Background", typeof(Image)); Setze(spur, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); FlaecheSetzen(spur.GetComponent<Image>(), 7, BadgeDunkel);
        var fuell = Kind(r, "Fill", typeof(Image)); Setze(fuell, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); FlaecheSetzen(fuell.GetComponent<Image>(), 7, Gold);
        var s = r.GetComponent<Slider>(); s.fillRect = fuell; s.interactable = false; s.transition = Selectable.Transition.None; s.value = 0f;
        return s;
    }

    static Button KnopfBei(RectTransform r, string text, Color flaeche, Color schrift)
    {
        var img = r.GetComponent<Image>(); if (img == null) img = r.gameObject.AddComponent<Image>();
        var b = r.GetComponent<Button>(); if (b == null) b = r.gameObject.AddComponent<Button>();
        KnopfMitText(r, text, flaeche, schrift, semibold); img.raycastTarget = true; b.targetGraphic = img;
        if (!b.GetComponent<DrueckEffekt>()) b.gameObject.AddComponent<DrueckEffekt>();
        return b;
    }

    static void Verbinden(Button b, UnityEngine.Events.UnityAction aktion)
    {
        while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0);
        UnityEventTools.AddPersistentListener(b.onClick, aktion); EditorUtility.SetDirty(b);
    }

    // ---------- Profil ----------

    static void MenueProfil(Transform p)
    {
        var c = SeiteLeeren(p);
        Seitentitel(TextKind(c, "Titel"), "Profile");
        var am = Object.FindFirstObjectByType<AppMenue>(FindObjectsInactive.Include);
        var zahnrad = Kind(c, "InfoButton", typeof(Image), typeof(Button), typeof(DrueckEffekt));
        Kachel(zahnrad, "zahnrad", 0); zahnrad.GetComponent<Button>().targetGraphic = zahnrad.GetComponent<Image>();
        if (am) Verbinden(zahnrad.GetComponent<Button>(), am.InfoOeffnen);

        var seite = c.gameObject.AddComponent<ProfilePage>();
        float y = MKopf;

        var k = KarteBei(c, "Streak", 0, 1, y, 250); y += 270;
        LabelBei(k, "TRAINING STREAK", 40);
        seite.streak = TextBei(k, "Value", "0 days", 72, 100, 80, extrabold, Gold);
        seite.streakHint = TextBei(k, "Hint", "", 176, 44, 30, regular, TextLeise);

        TMP_Text Wert(string name, string label, bool links)
        {
            var w = KarteBei(c, name, links ? 0 : 0.5f, links ? 0.5f : 1, y, 180);
            LabelBei(w, label, 38);
            return TextBei(w, "Value", "0", 72, 70, 52, semibold, TextHell);
        }
        seite.accuracy = Wert("Accuracy", "ACCURACY", true); seite.lines = Wert("Lines", "LINES PLAYED", false); y += 200;
        seite.trainings = Wert("Trainings", "TRAININGS", true); seite.time = Wert("Time", "TIME", false); y += 200;

        k = KarteBei(c, "Endgames", 0, 1, y, 200); y += 220;
        LabelBei(k, "ENDGAMES", 34);
        seite.endgames = TextBei(k, "Value", "", 66, 60, 42, semibold, TextHell);
        seite.endgameProgress = BalkenBei(k, "Progress");

        k = KarteBei(c, "Weakest", 0, 1, y, 170); y += 190;
        LabelBei(k, "NEEDS PRACTICE", 38);
        seite.weakestName = TextBei(k, "Value", "", 74, 60, 38, semibold, TextHell);
        seite.weakestName.rectTransform.sizeDelta = new Vector2(-260, 60);
        seite.weakestAccuracy = TextBei(k, "Percent", "", 74, 60, 42, semibold, Gold); seite.weakestAccuracy.alignment = TextAlignmentOptions.MidlineRight;
        seite.weakestButton = k.gameObject.AddComponent<Button>(); seite.weakestButton.targetGraphic = k.GetComponent<Image>(); k.GetComponent<Image>().raycastTarget = true;
        seite.weakestButton.transition = Selectable.Transition.None; k.gameObject.AddComponent<DrueckEffekt>();

        // Konto (nur sichtbar, wenn CloudConfig ausgefüllt ist)
        k = KarteBei(c, "Account", 0, 1, y, 250);
        var konto = c.gameObject.AddComponent<AccountCard>(); konto.card = k.gameObject; konto.profilePage = seite;
        konto.title = TextBei(k, "Title", "", 26, 54, 36, semibold, TextHell);
        konto.status = TextBei(k, "Status", "", 78, 40, 27, regular, TextLeise);
        var kb = Kind(k, "Button", typeof(Image)); kb.anchorMin = new Vector2(0, 0); kb.anchorMax = new Vector2(1, 0); kb.pivot = new Vector2(0.5f, 0); kb.offsetMin = new Vector2(30, 26); kb.offsetMax = new Vector2(-30, 116);
        konto.button = KnopfBei(kb, "Sign in with Google", Gold, TextDunkel); konto.buttonText = kb.GetComponentInChildren<TMP_Text>(true);
        k.gameObject.SetActive(false); EditorUtility.SetDirty(konto);
        EditorUtility.SetDirty(seite);
    }

    // ---------- Endspiele: Liste ----------

    static void MenueEndspiele(Transform p)
    {
        var c = SeiteLeeren(p);
        Seitentitel(TextKind(c, "Titel"), "Endgames");
        var stand = TextKind(c, "Progress");
        Setze(stand.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-MRand - 8, -36), new Vector2(400, 100));
        Txt(stand, semibold, 30, TextLeise, TextAlignmentOptions.MidlineRight); stand.text = "0 of 16 solved";

        var scroll = Kind(c, "Scroll View", typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        scroll.anchorMin = Vector2.zero; scroll.anchorMax = Vector2.one; scroll.offsetMin = new Vector2(0, MListeUnten); scroll.offsetMax = new Vector2(0, -MKopf);
        scroll.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        var inhalt = Kind(scroll, "List", typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        Setze(inhalt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        var vl = inhalt.GetComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset((int)MRand, (int)MRand, 0, 30); vl.spacing = 16; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
        inhalt.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = scroll.GetComponent<ScrollRect>(); sr.content = inhalt; sr.viewport = scroll; sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 40;
        // waagerechtes Wischen geht an die Seiten weiter (wie bei der Eröffnungsliste)
        var wischen = p.GetComponentInParent<SwipeController>(true);
        var ns = scroll.gameObject.AddComponent<NestedScrollRect>(); ns.mainScrollRect = wischen.GetComponent<ScrollRect>(); ns.swipeController = wischen;

        var gruppe = Kind(inhalt, "GroupTemplate", typeof(LayoutElement)); gruppe.GetComponent<LayoutElement>().preferredHeight = 66;
        var gt = TextBei(gruppe, "Label", "BASIC MATES", 30, 30, 22, semibold, TextLeise); gt.characterSpacing = 12; gt.rectTransform.anchoredPosition = new Vector2(8, -30);

        var zeile = Kind(inhalt, "RowTemplate", typeof(Image), typeof(Button), typeof(DrueckEffekt), typeof(LayoutElement)); zeile.GetComponent<LayoutElement>().preferredHeight = 190;
        FlaecheSetzen(zeile.GetComponent<Image>(), 28, EbeneKarte);
        var zb = zeile.GetComponent<Button>(); zb.targetGraphic = zeile.GetComponent<Image>(); zb.transition = Selectable.Transition.None;
        var brett = Kind(zeile, "Board", typeof(RawImage));
        Setze(brett, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(152, 152));
        var bi = brett.GetComponent<RawImage>(); bi.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ordner}/Brett/brett_nuss.png"); bi.raycastTarget = false;
        var nm = TextBei(zeile, "Name", "", 44, 56, 38, semibold, TextHell); nm.rectTransform.anchoredPosition = new Vector2(204, -42); nm.rectTransform.sizeDelta = new Vector2(-330, 56);
        var zi = TextBei(zeile, "Goal", "", 104, 44, 28, regular, TextLeise); zi.rectTransform.anchoredPosition = new Vector2(204, -102); zi.rectTransform.sizeDelta = new Vector2(-330, 44);
        var marke = Kind(zeile, "Solved", typeof(Image));
        Setze(marke, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-32, 0), new Vector2(64, 64));
        var mi = marke.GetComponent<Image>(); mi.sprite = kreis; mi.color = Gut; mi.raycastTarget = false;
        // Haken aus zwei Strichen (kein Zeichen in der Schrift nötig)
        void Strich(string name, Vector2 pos, float laenge, float winkel)
        { var s = Kind(marke, name, typeof(Image)); Setze(s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(laenge, 7)); s.localEulerAngles = new Vector3(0, 0, winkel); var i = s.GetComponent<Image>(); i.color = TextDunkel; i.raycastTarget = false; }
        Strich("Short", new Vector2(-9.5f, -4.5f), 18, -45); Strich("Long", new Vector2(5, 0.5f), 31, 45);

        var liste = c.gameObject.AddComponent<EndgameList>();
        liste.list = inhalt; liste.groupTemplate = gruppe.gameObject; liste.rowTemplate = zeile.gameObject; liste.progress = stand; liste.pieceSet = videoFiguren;
        gruppe.gameObject.SetActive(false); zeile.gameObject.SetActive(false);
        EditorUtility.SetDirty(liste);
    }

    // ---------- Endspiele: Brett ----------

    /// <summary>Kopie der Trainingsansicht (gleiches Brett-Prefab, gleicher Aufbau) mit eigener Kopfzeile und Statuskarte.
    /// Die Teile heißen anders als in der Vorlage, damit die Trainings-Stylings sie nicht anfassen.</summary>
    static void EndspielBrett()
    {
        var auswahl = Object.FindFirstObjectByType<RootSelecter>(FindObjectsInactive.Include);
        var vorlage = auswahl.OpeningTraining.transform.parent.gameObject;
        var alt = vorlage.transform.parent.Find("EndgamePanel"); if (alt) Object.DestroyImmediate(alt.gameObject);

        Selection.activeGameObject = vorlage;
        Unsupported.DuplicateGameObjectsUsingPasteboard();   // behält die Verbindung zum Brett-Prefab
        var panel = Selection.activeGameObject.transform;
        panel.name = "EndgamePanel"; panel.SetSiblingIndex(vorlage.transform.GetSiblingIndex() + 1);
        var ansicht = panel.GetChild(0); ansicht.name = "EndgameView"; ansicht.gameObject.SetActive(false);
        var inhalt = ansicht.Find("Content"); inhalt.name = "EndgameContent";

        var con = panel.gameObject.AddComponent<EndgameTrainingController>();
        con.board = inhalt.GetComponentInChildren<Board>(true); con.boardScaler = con.board.GetComponent<BoardScaler>();
        con.board.name = "ChessBoard (Endgame)";
        con.boardInput = con.board.gameObject.AddComponent<CanvasGroup>();
        con.engine = Object.FindFirstObjectByType<StockFishController>(FindObjectsInactive.Include);

        var kopf = inhalt.Find("Top"); kopf.name = "EndgameTop";
        var ab = kopf.Find("AbbortButton"); ab.name = "ExitButton";
        var abText = ab.GetComponentInChildren<TMP_Text>(true); abText.text = "Exit"; EditorUtility.SetDirty(abText);
        Verbinden(ab.GetComponent<Button>(), con.Exit);
        con.counter = kopf.Find("Time").GetComponent<TMP_Text>(); con.counter.name = "Counter"; con.counter.color = TextLeise;
        con.goalLabel = kopf.Find("TrainingLabel").GetComponent<TMP_Text>(); con.goalLabel.name = "GoalLabel"; con.goalLabel.color = Gold;
        con.exerciseName = kopf.Find("OpeningName").GetComponent<TMP_Text>(); con.exerciseName.name = "ExerciseName";

        var unten = inhalt.Find("Bot"); unten.name = "EndgameBot";
        for (int i = unten.childCount - 1; i >= 0; i--) if (unten.GetChild(i).name != "Flaeche") Object.DestroyImmediate(unten.GetChild(i).gameObject);
        con.status = TextBei(unten, "Status", "", 38, 64, 48, semibold, TextHell);
        con.hint = TextBei(unten, "Hint", "", 112, 46, 30, regular, TextLeise);

        Button Knopf(string name, string text, float x0, float x1, Color flaeche, Color schrift)
        {
            var r = Kind(unten, name, typeof(Image)); r.anchorMin = new Vector2(x0, 0); r.anchorMax = new Vector2(x1, 0); r.pivot = new Vector2(0.5f, 1);
            r.offsetMin = new Vector2(x0 > 0 ? 10 : 0, -134); r.offsetMax = new Vector2(x1 < 1 ? -10 : 0, -24);
            return KnopfBei(r, text, flaeche, schrift);
        }
        Verbinden(Knopf("RestartButton", "Restart", 0, 0.5f, EbeneKnopf, TextHell), con.Restart);
        con.nextButton = Knopf("NextButton", "Next", 0.5f, 1, Gold, TextDunkel); Verbinden(con.nextButton, con.Next);

        auswahl.Endgame = ansicht.gameObject; auswahl.endgameTrainingController = con;
        EditorUtility.SetDirty(con); EditorUtility.SetDirty(auswahl);
    }
}

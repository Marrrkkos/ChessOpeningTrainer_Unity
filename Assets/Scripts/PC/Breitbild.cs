using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// PC version (Windows): wide layout. The scenes are built for the phone (9:16). Here the same parts are only
// moved and resized when a scene is loaded: board on the left, everything else in a column on the right.
// On the phone Aktiv is false and nothing in here runs.
// To remove it: delete the folder Scripts/PC and the lines with "Breitbild" in FestesFormat, BoardRootScaler, AppMenue and ZurueckTaste.
public class Breitbild : MonoBehaviour
{
#if UNITY_STANDALONE
    public static bool Aktiv = true;
#else
    public static bool Aktiv = false;
#endif

    // Size of the canvas (16:9). 1200 high, so the parts made for the 1080 wide phone fit next to the board
    public const float Hoehe = 1200f, Breite = Hoehe * 16f / 9f;
    public static readonly Color Hintergrund = new Color(0.082f, 0.063f, 0.047f, 1f);

    // Board view
    private const float RandX = 40f, RandY = 32f, Luecke = 50f;
    private const float Brett = 1104f;   // can be divided by 8, so the squares stay sharp
    private const float SpalteX = Brett + BoardRootScaler.BalkenAbstand + BoardRootScaler.BalkenBreite + Luecke;
    private const float InhaltBreite = Breite - 2 * RandX, InhaltHoehe = Hoehe - 2 * RandY;
    private const float SpalteBreite = InhaltBreite - SpalteX;
    private const float BrettY = (InhaltHoehe - Brett) / 2f;

    // Main menu
    private const float Leiste = 340f, MenueRand = 25f, MenueKopf = 170f;
    private const float SeiteBreite = Breite - Leiste;

    private const float KartenBreite = 1032f, KartenHoehe = Hoehe - 80f;   // dialogs

    private CanvasScaler vorschau;   // canvas for the preview pictures

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Starten()
    {
        if (!Aktiv) return;
        var go = new GameObject("Breitbild");
        DontDestroyOnLoad(go);
        go.AddComponent<Breitbild>();
    }

    private void Awake() { SceneManager.sceneLoaded += SzeneGeladen; }
    private void OnDestroy() { SceneManager.sceneLoaded -= SzeneGeladen; }

    // Comes after Awake and before Start of the objects in the scene
    private void SzeneGeladen(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            var scaler = root.GetComponent<CanvasScaler>();
            if (scaler == null) continue;
            if (root.name == "PreviewCanvas") { vorschau = scaler; VorschauGroesse(); continue; }
            scaler.referenceResolution = new Vector2(Breite, Hoehe);

            if (scene.name == "MainScene") Hauptmenue(root.transform);
            if (scene.name == "ChessBoardScene") Trainings(root.transform);
            foreach (var sheet in root.GetComponentsInChildren<SheetEinblenden>(true)) Dialog(sheet);
            foreach (var creator in root.GetComponentsInChildren<OpeningCreator>(true)) NeueEroeffnung(creator);
            foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true)) scroll.scrollSensitivity = 20f;   // mouse wheel
        }
    }

    // ---------- Board view ----------

    // Called at the end of BoardRootScaler.Start, which has placed everything for the phone
    public static void BrettAnsicht(BoardRootScaler s)
    {
        s.content.sizeDelta = new Vector2(InhaltBreite, InhaltHoehe);
        s.content.localPosition = new Vector2(RandX, -RandY);

        bool gedreht = s.boardScaler.board != null && s.boardScaler.board.rotation;
        s.boardScaler.ScaleBoard(Brett);
        s.boardRect.localEulerAngles = Vector3.zero;
        s.boardRect.localPosition = new Vector2(0, -BrettY);
        if (gedreht) s.boardScaler.SetRotation(true);

        s.engineSliderRect.sizeDelta = new Vector2(BoardRootScaler.BalkenBreite, Brett);
        s.engineSliderRect.localPosition = new Vector2(Brett + BoardRootScaler.BalkenAbstand, -BrettY);
        var rahmen = s.content.Find("BrettRahmen") as RectTransform;
        rahmen.sizeDelta = new Vector2(Brett + BoardRootScaler.BalkenAbstand + BoardRootScaler.BalkenBreite, Brett);
        rahmen.localPosition = new Vector2(0, -BrettY);

        // Column: engine lines on top, move buttons at the bottom, the database gets the rest
        float navY = InhaltHoehe - BoardRootScaler.NavHoehe - BrettY;
        float dbY = BoardRootScaler.TopHoehe + BoardRootScaler.Abstand;
        s.top.sizeDelta = new Vector2(SpalteBreite, BoardRootScaler.TopHoehe);
        s.top.localPosition = new Vector2(SpalteX, 0);
        s.bot.sizeDelta = new Vector2(SpalteBreite, navY - BoardRootScaler.Abstand - dbY);
        s.bot.localPosition = new Vector2(SpalteX, -dbY);
        float pfeileX = BoardRootScaler.NavHoehe + BoardRootScaler.NavAbstand;
        s.rotateButton.localPosition = new Vector2(SpalteX, -navY);
        s.controlButtons.localPosition = new Vector2(SpalteX + pfeileX, -navY);
        s.controlButtons.sizeDelta = new Vector2(SpalteBreite - pfeileX, BoardRootScaler.NavHoehe);

        // "Remove moves": the board stays free, the card lies in the column
        var loeschen = s.content.Find("DeleteOverlay") as RectTransform;
        if (loeschen)
        {
            Setze(loeschen, SpalteX, BoardRootScaler.KopfZeile, SpalteBreite, InhaltHoehe - BoardRootScaler.KopfZeile);
            var karte = loeschen.Find("OpeningDelete") as RectTransform;
            float skala = SpalteBreite / KartenBreite;
            karte.localScale = Vector3.one * skala;
            // over the database card. The card itself is 692 below its parent
            float mitteDb = dbY + s.bot.sizeDelta.y / 2f, mitteOverlay = (InhaltHoehe + BoardRootScaler.KopfZeile) / 2f;
            karte.anchoredPosition = new Vector2(0, 692f * skala - (mitteDb - mitteOverlay));
            loeschen.Find("SchleierLinks").gameObject.SetActive(false);   // would lie on the evaluation bar
        }
    }

    // Training and endgame have the same structure: header, board, card
    private static void Trainings(Transform canvas)
    {
        foreach (var brett in canvas.GetComponentsInChildren<BoardScaler>(true))
        {
            var inhalt = brett.transform.parent as RectTransform;
            brett.ScaleBoard(Brett);   // also the main board: its first arrows are drawn before BrettAnsicht
            if (inhalt.name != "EndgameContent" && inhalt.parent.parent.name != "OpeningTrainingPanel") continue;
            bool endspiel = inhalt.name == "EndgameContent";

            inhalt.offsetMin = new Vector2(RandX, RandY);
            inhalt.offsetMax = new Vector2(-RandX, -RandY);
            Setze(brett.boardRect, 0, BrettY, Brett, Brett);
            Setze((RectTransform)inhalt.Find(endspiel ? "EndgameTop" : "Top"), SpalteX, BrettY, SpalteBreite, 400);
            Setze((RectTransform)inhalt.Find(endspiel ? "EndgameBot" : "Bot"), SpalteX, BrettY + 420, SpalteBreite, 200);
        }
    }

    // ---------- Main menu ----------

    private void Hauptmenue(Transform canvas)
    {
        var swipe = canvas.GetComponentInChildren<SwipeController>(true);
        var tabs = (RectTransform)swipe.uIButtonController.transform;

        // Pages on the right, no swiping with the mouse
        var fenster = (RectTransform)swipe.transform.Find("Viewport");
        fenster.offsetMin = new Vector2(Leiste, 0);
        swipe.scrollRect.viewport = fenster;
        swipe.scrollRect.enabled = false;
        swipe.UpdatePages();
        swipe.enabled = false;
        foreach (RectTransform seite in swipe.content) seite.sizeDelta = new Vector2(SeiteBreite, Hoehe);
        swipe.content.anchoredPosition = new Vector2(-SeiteBreite / 2f, swipe.content.anchoredPosition.y);

        // Tabs become a bar on the left
        var flaeche = new GameObject("Leiste", typeof(RectTransform), typeof(Image));
        flaeche.transform.SetParent(swipe.transform, false);
        tabs.SetParent(swipe.transform, false);
        flaeche.GetComponent<Image>().color = new Color(0.11f, 0.085f, 0.064f, 1f);
        var fr = (RectTransform)flaeche.transform;
        fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, 0.5f);
        fr.anchoredPosition = Vector2.zero; fr.sizeDelta = new Vector2(Leiste, 0);

        DestroyImmediate(tabs.GetComponent<HorizontalLayoutGroup>());
        var spalte = tabs.gameObject.AddComponent<VerticalLayoutGroup>();
        spalte.spacing = 14; spalte.childControlWidth = spalte.childControlHeight = true;
        spalte.childForceExpandWidth = true; spalte.childForceExpandHeight = false;
        foreach (var tab in swipe.uIButtonController.controlButtons) { tab.preferredHeight = 92; tab.flexibleHeight = 0; }
        Setze(tabs, 24, MenueKopf, Leiste - 48, 3 * 92 + 2 * 14);

        var name = Instantiate(tabs.GetComponentInChildren<TMP_Text>(true), fr);
        name.name = "Name"; name.text = Application.productName; name.fontSize = 34; name.color = Color.white;
        Setze(name.rectTransform, 24, 38, Leiste - 48, 96);

        // These dialogs belong to the first page, but should be in the middle of the window
        foreach (var sheet in swipe.content.GetComponentsInChildren<SheetEinblenden>(true)) sheet.transform.SetParent(swipe.transform, false);

        // Openings: cards in two columns
        Transform eroeffnungen = swipe.content.Find("Panel1/Content/BoardViews");
        ((RectTransform)eroeffnungen).offsetMin = new Vector2(0, MenueRand);
        var karten = eroeffnungen.GetComponentInChildren<GridLayoutGroup>(true);
        karten.constraintCount = 2;
        karten.childAlignment = TextAnchor.UpperLeft;
        karten.spacing = new Vector2(20, 20);
        karten.cellSize = new Vector2((SeiteBreite - 2 * MenueRand - 20) / 2f, karten.cellSize.y);

        // Profile: two columns
        Transform profil = swipe.content.Find("Panel2/Content");
        ProfilKarte(profil, "Streak", 0, 0.5f, 0, 250);
        ProfilKarte(profil, "Accuracy", 0, 0.25f, 270, 180);
        ProfilKarte(profil, "Lines", 0.25f, 0.5f, 270, 180);
        ProfilKarte(profil, "Trainings", 0, 0.25f, 470, 180);
        ProfilKarte(profil, "Time", 0.25f, 0.5f, 470, 180);
        ProfilKarte(profil, "Endgames", 0.5f, 1, 0, 200);
        ProfilKarte(profil, "Weakest", 0.5f, 1, 220, 170);
        ProfilKarte(profil, "Account", 0.5f, 1, 410, 240);

        var schwaechste = (RectTransform)profil.Find("Weakest/Value");
        schwaechste.sizeDelta = new Vector2(-180, schwaechste.sizeDelta.y);
        var text = schwaechste.GetComponent<TMP_Text>();
        text.fontSizeMax = text.fontSize; text.fontSizeMin = 28; text.enableAutoSizing = true;

        // Endgames: rows in two columns, headings over the whole width
        var liste = swipe.content.GetComponentInChildren<EndgameList>(true);
        var rollen = (RectTransform)liste.list.parent;
        rollen.offsetMin = new Vector2(0, MenueRand);
        RectOffset rand = liste.list.GetComponent<VerticalLayoutGroup>().padding;
        DestroyImmediate(liste.list.GetComponent<VerticalLayoutGroup>());
        var zwei = liste.list.gameObject.AddComponent<ZweiSpalten>();
        zwei.padding = rand;
    }

    private static void ProfilKarte(Transform seite, string name, float links, float rechts, float y, float hoehe)
    {
        var r = (RectTransform)seite.Find(name);
        r.anchorMin = new Vector2(links, 1);
        r.anchorMax = new Vector2(rechts, 1);
        r.offsetMin = new Vector2(links == 0 ? MenueRand : 10, -MenueKopf - y - hoehe);
        r.offsetMax = new Vector2(rechts == 1 ? -MenueRand : -10, -MenueKopf - y);
    }

    // ---------- Dialogs ----------

    // On the phone they lie at the bottom, here in the middle
    private static void Dialog(SheetEinblenden sheet)
    {
        RectTransform karte = sheet.karte;
        if (karte == null) return;
        float vorher = karte.anchoredPosition.y;
        karte.sizeDelta = new Vector2(KartenBreite, karte.sizeDelta.y);
        Mitte(karte);
        // Buttons that lie on the card but belong to its parent (settings)
        foreach (RectTransform r in karte.parent)
        {
            if (r == karte || r.anchorMin != r.anchorMax || r.anchorMin.y != 0) continue;
            float x = (r.anchorMin.x - 0.5f) * FestesFormat.Breite + r.anchoredPosition.x;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0);
            r.anchoredPosition = new Vector2(x, r.anchoredPosition.y + karte.anchoredPosition.y - vorher);
        }
    }

    // The anchor stays at the bottom, so SheetEinblenden can still slide the card in from below
    public static void Mitte(RectTransform karte)
    {
        if (!Aktiv) return;
        float hoehe = karte.sizeDelta.y, skala = Mathf.Min(1f, KartenHoehe / hoehe);
        karte.localScale = Vector3.one * skala;
        karte.anchorMin = karte.anchorMax = karte.pivot = new Vector2(0.5f, 0);
        karte.anchoredPosition = new Vector2(0, (Hoehe - hoehe * skala) / 2f);
    }

    // New opening: board on the left, name and side on the right
    private static void NeueEroeffnung(OpeningCreator creator)
    {
        const float rand = 48f, brett = 880f, x = rand + brett + rand, breite = 1770f, spalte = breite - x - rand;
        var karte = (RectTransform)creator.transform.Find("Content");
        karte.sizeDelta = new Vector2(breite, 1030);
        Mitte(karte);
        Setze((RectTransform)karte.Find("Titel"), x, 44, spalte, 60);
        Setze((RectTransform)karte.Find("1_Name"), x, 140, spalte, 88);
        Setze((RectTransform)karte.Find("2_Color"), x, 252, spalte, 88);
        Setze((RectTransform)karte.Find("4_Buttons"), x, 1030 - rand - 104, spalte, 104);

        var stellung = (RectTransform)karte.Find("3_Board_Preview");
        Setze(stellung, rand, 44, brett, 52 + brett);
        var text = stellung.Find("StartingPosText") as RectTransform;
        if (text) Setze(text, 0, 0, brett, 32);
        stellung.GetComponentInChildren<BoardScaler>(true).ScaleBoard(brett);
    }

    // ---------- Preview pictures ----------

    // The cards show a fixed part of the photo. How big the board is in the photo depends on the window size,
    // so the scale has to follow it.
    private void VorschauGroesse()
    {
        if (vorschau == null) return;
        vorschau.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        vorschau.scaleFactor = 0.374f * Screen.height / 512f;
    }

    // ---------- Keyboard ----------

    private int letzteHoehe;

    private void Update()
    {
        if (Screen.height != letzteHoehe) { letzteHoehe = Screen.height; VorschauGroesse(); }
        // Otherwise the arrow keys and the space bar would also work on the last clicked button
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;

        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (k.leftArrowKey.wasPressedThisFrame) Druecken("undoButton");
        else if (k.rightArrowKey.wasPressedThisFrame) Druecken("nextButton");
        else if (k.upArrowKey.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) Druecken("startButton");
        else if (k.downArrowKey.wasPressedThisFrame || k.endKey.wasPressedThisFrame) Druecken("endButton");
        else if (k.fKey.wasPressedThisFrame) Druecken("RotateButton");
    }

    // Same as a click on the button in the board view
    private static void Druecken(string name)
    {
        if (FindFirstObjectByType<SheetEinblenden>() != null) return;   // a dialog is open
        var leiste = FindFirstObjectByType<BoardRootScaler>();
        if (leiste == null || !leiste.controlButtons.gameObject.activeInHierarchy) return;
        foreach (var b in leiste.controlButtons.parent.GetComponentsInChildren<Button>())
            if (b.name == name && b.IsInteractable()) { b.onClick.Invoke(); return; }
    }

    // Position from the top left corner of the parent
    private static void Setze(RectTransform r, float x, float y, float breite, float hoehe)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(breite, hoehe);
    }
}

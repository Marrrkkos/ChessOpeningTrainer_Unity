using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 09.12. (Release): Zahnrad im Hauptmenü → „Info“-Sheet mit PGN-Import/-Export (Zwischenablage), Datenschutz und Lizenzen.
// Außerdem „Umbenennen“ (Stift auf der Eröffnungskarte).
// Die Sheets werden zur Laufzeit aus dem fertig gestalteten Löschen-Dialog (SureDelete) kopiert → gleicher Look,
// Einblenden und Zurück-Taste ohne eigenes Layout in der Szene.
// Texte: Resources/Info/privacy.txt und alle TextAssets in Resources/Lizenzen (alphabetisch).
public partial class AppMenue : MonoBehaviour   // Konto: Cloud/AccountMenu.cs
{
    public static AppMenue instance;
    public BoardPreviewLoader loader;

    static readonly Color Gold = new Color32(0xFF, 0xC4, 0x6B, 0xFF);
    static readonly Color TextDunkel = new Color32(0x15, 0x10, 0x0C, 0xFF);
    const float Rand = 48f;

    GameObject info, umbenennen, textAnsicht;
    TMP_Text infoStatus, textTitel;
    RectTransform textInhalt;
    ScrollRect textScroll;
    Opening umbenennenOpening;
    InputField umbenennenEingabe;

    void Awake() { instance = this; Lang.Changed += SpracheGewechselt; }
    void OnDestroy() { Lang.Changed -= SpracheGewechselt; }

    // Fertige Sheets wegwerfen, beim nächsten Öffnen entstehen sie in der neuen Sprache
    void SpracheGewechselt()
    {
        foreach (var sheet in new[] { info, umbenennen, textAnsicht, konto, kontoLoeschen }) if (sheet) Destroy(sheet);
        info = umbenennen = textAnsicht = konto = kontoLoeschen = null;
        loader.LoadPreviews();   // Namen der Eröffnungen sind keine App-Texte
    }

    // ---------- Gerüst aus dem Löschen-Dialog ----------

    class Sheet { public GameObject huelle; public RectTransform karte; public TMP_Text titel, text; public InputField eingabe; public Button links, rechts; }

    Sheet Kopieren(string name, string titel, float hoehe)
    {
        var vorlage = MainSceneManager.instance.sureDelete.transform;
        // über alle Seiten legen: die Vorlage gehört zur Openings-Seite und wäre vom Profil aus nicht zu sehen
        var go = Instantiate(vorlage.gameObject, vorlage.GetComponentInParent<SwipeController>(true).transform.parent);
        go.name = name;
        go.SetActive(false);
        DestroyImmediate(go.GetComponent<SureDelete>());
        var s = new Sheet { huelle = go, karte = (RectTransform)go.transform.Find("SureDelete") };
        s.titel = s.karte.Find("Titel").GetComponent<TMP_Text>();
        s.titel.text = Lang.T(titel);
        s.text = s.karte.Find("SureText").GetComponent<TMP_Text>();
        s.eingabe = s.karte.Find("InputField").GetComponent<InputField>();
        s.links = s.karte.Find("CancelButton").GetComponent<Button>();
        s.rechts = s.karte.Find("DeleteButton").GetComponent<Button>();
        s.links.onClick = new Button.ButtonClickedEvent();
        s.rechts.onClick = new Button.ButtonClickedEvent();
        s.karte.sizeDelta = new Vector2(s.karte.sizeDelta.x, hoehe);
        Breitbild.Mitte(s.karte);   // PC version
        return s;
    }

    static void Beschriften(Button b, string text) { var t = b.GetComponentInChildren<TMP_Text>(true); if (t) t.text = Lang.T(text); }

    static void Hauptknopf(Button b, string text)
    {
        var img = b.GetComponent<Image>(); if (img) img.color = Gold;
        var t = b.GetComponentInChildren<TMP_Text>(true); if (t) { t.text = Lang.T(text); t.color = TextDunkel; }
    }

    // Knopf über die ganze Breite (Vorlage: Cancel-Knopf), y = Oberkante von oben
    Button Zeile(Sheet s, string text, float y, UnityEngine.Events.UnityAction aktion)
    {
        var b = Instantiate(s.links, s.karte);
        var zt = b.GetComponent<ZurueckTaste>(); if (zt) DestroyImmediate(zt);   // Zurück-Taste soll nur „Close“ auslösen
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(aktion);
        var r = (RectTransform)b.transform;
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.offsetMin = new Vector2(Rand, y - 104); r.offsetMax = new Vector2(-Rand, y);
        Beschriften(b, text);
        return b;
    }

    static void GanzeBreite(Button b)
    {
        var r = (RectTransform)b.transform;
        r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0);
        r.offsetMin = new Vector2(Rand, 40); r.offsetMax = new Vector2(-Rand, 144);
    }

    // ---------- Info ----------

    public void InfoOeffnen()
    {
        if (info == null)
        {
            var s = Kopieren("InfoOverlay", "Repertoire Forge", 1370);
            s.text.text = Lang.T(CloudConfig.Enabled ? "Version {0} · Sign in on the Profile page to have your openings on every device." : "Version {0} · Your openings are saved on this device. Keep a backup in Google Drive or another folder.", Application.version);
            s.eingabe.gameObject.SetActive(false);
            s.rechts.gameObject.SetActive(false);
            GanzeBreite(s.links);
            Beschriften(s.links, "Close");
            s.links.onClick.AddListener(() => info.SetActive(false));
            Zeile(s, Lang.German ? "Sprache: <color=#FFC46B>Deutsch</color> · English" : "Language: <color=#FFC46B>English</color> · Deutsch", -236, () => { Lang.Set(!Lang.German); InfoOeffnen(); });
            Zeile(s, "Save backup (Google Drive, files)", -356, SicherungSpeichern);
            Zeile(s, "Load backup or PGN file", -476, SicherungLaden);
            Zeile(s, "Import PGN from clipboard", -596, Importieren);
            Zeile(s, "Copy all openings as PGN", -716, Exportieren);
            Zeile(s, "Privacy policy", -836, () => TextZeigen("Privacy policy", Datenschutz()));
            Zeile(s, "Licenses", -956, () => TextZeigen("Licenses", Lizenzen()));
            infoStatus = Instantiate(s.text, s.karte);
            var sr = infoStatus.rectTransform;
            sr.anchorMin = new Vector2(0, 1); sr.anchorMax = new Vector2(1, 1); sr.pivot = new Vector2(0.5f, 1);
            sr.offsetMin = new Vector2(Rand, -1180); sr.offsetMax = new Vector2(-Rand, -1076);
            infoStatus.color = Gold;
            info = s.huelle;
        }
        infoStatus.text = "";
        info.SetActive(true);
    }

    void Importieren()
    {
        string text = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(text)) { infoStatus.text = Lang.T("The clipboard is empty. Copy a PGN first."); return; }
        Einlesen(text, "clipboard");
    }

    void Einlesen(string text, string quelle)
    {
        var vergeben = new List<string>();   // Namen aus diesem Import (stehen noch nicht in GameManager.openings)
        string Eindeutig(string n)
        {
            string k = Opening.FreeName(n, GameManager.instance.openings.Select(o => o.name).Concat(vergeben));
            vergeben.Add(k);
            return k;
        }
        var neu = PgnWerkzeug.Import(text, loader.dummyBoard, Eindeutig, out int fehler);
        loader.LoadPreviews();   // Hilfsbrett wurde benutzt
        if (neu.Count == 0) { infoStatus.text = Lang.T("No moves found in the " + quelle + "."); return; }

        var daten = GameManager.instance.openingTreesData;
        foreach (var o in neu)
        {
            o.SaveGame(o.name);
            GameManager.instance.openings.Add(o);
            daten.openingNames.Add(o.name);
        }
        daten.Save();
        loader.LoadPreviews();
        infoStatus.text = (neu.Count == 1 ? Lang.T("Imported 1 opening.") : Lang.T("Imported {0} openings.", neu.Count)) + (fehler > 0 ? Lang.T(" {0} unreadable moves were skipped.", fehler) : "");
    }

    void Exportieren()
    {
        var alle = GameManager.instance.openings;
        if (alle.Count == 0) { infoStatus.text = Lang.T("There are no openings to copy yet."); return; }
        GUIUtility.systemCopyBuffer = PgnWerkzeug.Export(alle, loader.dummyBoard);
        loader.LoadPreviews();   // Hilfsbrett wurde benutzt → Vorschaubilder neu
        infoStatus.text = alle.Count == 1 ? Lang.T("Copied 1 opening to the clipboard. Paste it into a note or mail to keep a backup.") : Lang.T("Copied {0} openings to the clipboard. Paste it into a note or mail to keep a backup.", alle.Count);
    }

    // ---------- Sicherung als Datei ----------
    // Android zeigt seine eigene Dateiauswahl, dort steht auch Google Drive (Plugins/Android/FilePicker.java).

    void SicherungSpeichern()
    {
        var alle = GameManager.instance.openings;
        if (alle.Count == 0) { infoStatus.text = Lang.T("There are no openings to save yet."); return; }
        string pgn = PgnWerkzeug.Export(alle, loader.dummyBoard);
        loader.LoadPreviews();   // Hilfsbrett wurde benutzt
        string datei = "RepertoireForge_" + System.DateTime.Now.ToString("yyyy-MM-dd") + ".pgn";
        string fertig = alle.Count == 1 ? Lang.T("Saved 1 opening.") : Lang.T("Saved {0} openings.", alle.Count);
#if UNITY_EDITOR
        string pfad = UnityEditor.EditorUtility.SaveFilePanel("Save backup", "", datei, "pgn");
        if (pfad == "") return;
        System.IO.File.WriteAllText(pfad, pgn);
        infoStatus.text = fertig;
#elif UNITY_ANDROID
        StartCoroutine(Dateiauswahl(_ => infoStatus.text = fertig, "save", datei, pgn));
#elif UNITY_STANDALONE_WIN
        string pfad = DateiDialog.Speichern(Lang.T("Save backup (Google Drive, files)"), datei);
        if (pfad == null) return;
        try { System.IO.File.WriteAllText(pfad, pgn); infoStatus.text = fertig; }
        catch (System.Exception) { infoStatus.text = Lang.T("That did not work. Please try another folder or file."); }
#endif
    }

    void SicherungLaden()
    {
#if UNITY_EDITOR
        string pfad = UnityEditor.EditorUtility.OpenFilePanel("Load backup", "", "pgn,txt");
        if (pfad != "") Einlesen(System.IO.File.ReadAllText(pfad), "file");
#elif UNITY_ANDROID
        StartCoroutine(Dateiauswahl(text => Einlesen(text, "file"), "open"));
#elif UNITY_STANDALONE_WIN
        string pfad = DateiDialog.Oeffnen(Lang.T("Load backup or PGN file"));
        if (pfad == null) return;
        string inhalt;
        try { inhalt = System.IO.File.ReadAllText(pfad); }
        catch (System.Exception) { infoStatus.text = Lang.T("That did not work. Please try another folder or file."); return; }
        Einlesen(inhalt, "file");
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    bool auswahlOffen;

    IEnumerator Dateiauswahl(System.Action<string> fertig, string methode, params object[] werte)
    {
        if (auswahlOffen) yield break;
        auswahlOffen = true;
        infoStatus.text = Lang.T("Please wait …");
        using (var auswahl = new AndroidJavaClass("com.repertoireforge.files.FilePicker"))
        {
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                auswahl.CallStatic(methode, new object[] { activity }.Concat(werte).ToArray());

            string antwort;
            while (string.IsNullOrEmpty(antwort = auswahl.CallStatic<string>("takeResult"))) yield return null;

            auswahlOffen = false;
            infoStatus.text = "";
            if (antwort.StartsWith("ok")) fertig(antwort.Substring(2));
            else if (antwort != "cancel")
            {
                Debug.LogWarning("Dateiauswahl: " + antwort);
                infoStatus.text = Lang.T("That did not work. Please try another folder or file.");
            }
        }
    }
#endif

    // ---------- Text (Datenschutz, Lizenzen) ----------

    static string Text(string pfad) { var t = Resources.Load<TextAsset>(pfad); return t ? t.text : ""; }

    // Die Datei enthält erst den englischen, dann den deutschen Text
    static string Datenschutz()
    {
        string text = Text(CloudConfig.Enabled ? "Info/privacy_cloud" : "Info/privacy");
        int deutsch = text.IndexOf("Datenschutzerklärung – ");
        return deutsch < 0 ? text : Lang.German ? text.Substring(deutsch) : text.Substring(0, deutsch).TrimEnd();
    }

    static string Lizenzen()
    {
        var sb = new StringBuilder();
        foreach (var t in Resources.LoadAll<TextAsset>("Lizenzen").OrderBy(x => x.name))
            sb.Append(t.text.Trim()).Append("\n\n\n");
        return sb.ToString();
    }

    void TextZeigen(string titel, string text)
    {
        if (textAnsicht == null)
        {
            var s = Kopieren("TextOverlay", titel, Breitbild.Aktiv ? 1100 : 1700);
            s.eingabe.gameObject.SetActive(false);
            s.rechts.gameObject.SetActive(false);
            s.text.gameObject.SetActive(false);
            GanzeBreite(s.links);
            Beschriften(s.links, "Done");
            s.links.onClick.AddListener(() => textAnsicht.SetActive(false));
            var zt = s.links.GetComponent<ZurueckTaste>(); if (zt) zt.prioritaet = 3;   // liegt über dem Info-Sheet → Zurück schließt zuerst den Text
            textTitel = s.titel;

            var scroll = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scroll.transform.SetParent(s.karte, false);
            var sr = (RectTransform)scroll.transform;
            sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = new Vector2(Rand, 168); sr.offsetMax = new Vector2(-Rand, -124);
            scroll.GetComponent<Image>().color = new Color(0, 0, 0, 0);   // nur als Wischfläche

            var inhalt = new GameObject("Inhalt", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            inhalt.transform.SetParent(scroll.transform, false);
            textInhalt = (RectTransform)inhalt.transform;
            textInhalt.anchorMin = new Vector2(0, 1); textInhalt.anchorMax = new Vector2(1, 1); textInhalt.pivot = new Vector2(0.5f, 1);
            textInhalt.offsetMin = Vector2.zero; textInhalt.offsetMax = Vector2.zero;
            var vl = inhalt.GetComponent<VerticalLayoutGroup>();
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false; vl.spacing = 0;
            inhalt.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            textScroll = scroll.GetComponent<ScrollRect>();
            textScroll.content = textInhalt; textScroll.viewport = sr; textScroll.horizontal = false; textScroll.vertical = true;
            textScroll.movementType = ScrollRect.MovementType.Clamped; textScroll.scrollSensitivity = 40;
            textAnsicht = s.huelle;
            var cv = textAnsicht.GetComponent<Canvas>(); if (cv) cv.sortingOrder += 1;   // gleiche Sortierung wie das Info-Sheet → sonst lag der Text dahinter
            vorlageText = s.text;
        }
        textTitel.text = Lang.T(titel);
        foreach (Transform k in textInhalt) Destroy(k.gameObject);
        // lange Texte (GPL) in Stücke teilen – ein einzelnes TMP-Objekt hat eine Obergrenze an Zeichen
        foreach (string stueck in Stuecke(string.IsNullOrWhiteSpace(text) ? Lang.T("Not available.") : text, 4000))
        {
            var t = Instantiate(vorlageText, textInhalt);
            t.gameObject.SetActive(true);
            t.text = stueck;
            t.fontSize = 26;
            t.richText = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.alignment = TextAlignmentOptions.TopLeft;
        }
        textAnsicht.SetActive(true);
        textScroll.verticalNormalizedPosition = 1f;
    }
    TMP_Text vorlageText;

    static IEnumerable<string> Stuecke(string text, int max)
    {
        var sb = new StringBuilder();
        foreach (string absatz in text.Replace("\r\n", "\n").Split(new[] { "\n\n" }, System.StringSplitOptions.None))
        {
            if (sb.Length > 0 && sb.Length + absatz.Length > max) { yield return sb.ToString(); sb.Clear(); }
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append(absatz);
        }
        if (sb.Length > 0) yield return sb.ToString();
    }

    // ---------- Umbenennen ----------

    public void UmbenennenOeffnen(Opening opening)
    {
        if (umbenennen == null)
        {
            var s = Kopieren("RenameOverlay", "Rename opening", 580);
            s.text.text = Lang.T("Choose a new name for this opening.");
            umbenennenEingabe = s.eingabe;
            var platz = s.eingabe.placeholder as Text; if (platz) platz.text = Lang.T("Opening name");
            Beschriften(s.links, "Cancel");
            Hauptknopf(s.rechts, "Save");
            s.links.onClick.AddListener(() => umbenennen.SetActive(false));
            s.rechts.onClick.AddListener(UmbenennenSpeichern);
            umbenennen = s.huelle;
        }
        umbenennenOpening = opening;
        umbenennenEingabe.text = opening.name;
        umbenennen.SetActive(true);
    }

    void UmbenennenSpeichern()
    {
        var o = umbenennenOpening;
        string neu = umbenennenEingabe.text.Trim();
        if (o == null || neu == "") return;
        if (neu != o.name)
        {
            neu = Opening.FreeName(neu, GameManager.instance.openings.Where(x => x != o).Select(x => x.name));
            string alt = o.name;
            o.DeleteOpening(alt);   // erst löschen, dann neu speichern – klappt auch, wenn sich nur Groß/klein ändert
            o.name = neu;
            o.SaveGame(neu);
            TrainingStats.Current.RenameOpening(alt, neu);
            var namen = GameManager.instance.openingTreesData.openingNames;
            int i = namen.IndexOf(alt);
            if (i >= 0) namen[i] = neu; else namen.Add(neu);
            GameManager.instance.openingTreesData.Save();
            loader.LoadPreviews();
        }
        umbenennen.SetActive(false);
    }
}

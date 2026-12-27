// Design-Boost (08.12.): einheitliches Design „Nacht & Nuss“ für alle Szenen und Prefabs.
// Brettfarben = die der Schach-Shorts (Look „nuss“: hell #E6C594, dunkel #8A5634, Akzent #FFC46B), Schrift Inter.
// Menü: Tools/Design/Boost anwenden – ändert Szenen + Prefabs dauerhaft (im Editor sichtbar, per Git zurücknehmbar).
// Erneut ausführbar: jeder Schritt setzt Werte, statt sie zu verrechnen.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static partial class DesignBoost   // Seiten Profile und Endgames: DesignBoostSeiten.cs
{
    // ---------- Palette (08.12. abends: eigene Identität „Nacht & Nuss“ – warmes Dunkel passend zum Video-Brett statt GitHub-Grau) ----------
    public static readonly Color Hintergrund = Hex("15100C");
    public static readonly Color Karte = Hex("1F1813");
    public static readonly Color KarteHell = Hex("2A2119");
    public static readonly Color Rand = Hex("4A3A2C");          // Tönung des Rand-Sprites „karte“ (Füllung = halbe Helligkeit)
    public static readonly Color Spur = Hex("2E241C");
    public static readonly Color TextHell = Hex("F4EADC");
    public static readonly Color TextLeise = Hex("A8977F");
    public static readonly Color TextDunkel = Hex("15100C");
    // 08.12. spät: EIN Akzent (Gold aus dem Video-Look). Grün/Rot gibt es nur noch als Bewertung, nicht als Deko.
    public static readonly Color Gold = Hex("FFC46B");          // Video-Akzent (Look „nuss“)
    public static readonly Color Akzent = Gold;
    public static readonly Color AkzentHell = Hex("FFD98F");
    public static readonly Color GoldGedimmt = Hex("8C6A3A");   // Gold auf dunklem Grund für Ränder im Ruhezustand
    public static readonly Color Gut = Hex("3DBE6A");
    public static readonly Color Schlecht = Hex("D9534F");
    public static readonly Color Neutral = Hex("7A6B5B");
    // Datenbank-Balken wie Bewertungsbalken: Weiß / Remis / Schwarz (statt Ampel)
    public static readonly Color BalkenWeiss = Hex("EFE6D8");
    public static readonly Color BalkenRemis = Hex("8F806E");
    public static readonly Color BalkenSchwarz = Hex("3B2F25");
    public static readonly Color BadgeDunkel = Hex("3A2E24");
    // 08.12. spät: Flächen statt Linien – Ebenen über Helligkeit statt über Ränder
    public static readonly Color EbeneKarte = Hex("201813");    // Karten (DB, Engine-Zeilen)
    public static readonly Color EbeneKnopf = Hex("2B2119");    // Buttons, Pillen
    public static readonly Color EbeneBeste = Hex("372919");    // beste Engine-Zeile (+ Gold-Ring)
    public static readonly Color FeldHell = Hex("E6C594");      // Video-Look „nuss“
    public static readonly Color FeldDunkel = Hex("8A5634");
    public static readonly Color Abdunkeln = new Color(0.04f, 0.03f, 0.02f, 0.82f);

    const string Ordner = "Assets/Ressources/UI/Design";
    static TMP_FontAsset regular, semibold, bold, extrabold;
    static Font legacyRegular;   // nur noch für InputField-Texte (InputField braucht Legacy-Text)
    static Sprite rund, kreis, karte, ring, glanz, schattenBrett, hintergrundBild;
    static Texture2D brettTextur;
    static PieceSet videoFiguren;
    static AudioClip tonZug, tonSchlag, tonRochade;
    static AudioClip Ton(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Ressources/Sounds/{n}.wav");
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    [MenuItem("Tools/Design/Boost anwenden")]
    public static void Anwenden()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Design-Boost: erst den Play Mode beenden."); return; }
        // nur benannte, geänderte Szenen speichern – eine unbenannte Szene würde einen Speichern-Dialog öffnen und alles blockieren
        for (int i = 0; i < SceneManager.sceneCount; i++)
        { var s = SceneManager.GetSceneAt(i); if (s.isDirty && !string.IsNullOrEmpty(s.path)) EditorSceneManager.SaveScene(s); }
        Vorbereiten();
        foreach (var p in new[] { "ChessBoard", "Field", "SimpleField", "BoardPreview", "OpeningLine", "ControlButtons", "MiniGame", "Settings" })
            PrefabStylen("Assets/Prefabs/" + p + ".prefab");
        var aktiv = SceneManager.GetActiveScene().path;
        foreach (var s in new[] { "Assets/Scenes/MainScene.unity", "Assets/Scenes/ChessBoardScene.unity", "Assets/Scenes/RootScene.unity" })
        {
            var szene = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
            foreach (var go in szene.GetRootGameObjects()) Stylen(go);
            Verdrahten();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { cam.backgroundColor = Hintergrund; if (cam.clearFlags == CameraClearFlags.Skybox) cam.clearFlags = CameraClearFlags.SolidColor; EditorUtility.SetDirty(cam); }
            EditorSceneManager.MarkSceneDirty(szene);
            EditorSceneManager.SaveScene(szene);
        }
        if (!string.IsNullOrEmpty(aktiv)) EditorSceneManager.OpenScene(aktiv, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("Design-Boost angewendet.");
    }

    // ---------- Assets ----------
    static void Vorbereiten()
    {
        regular = Schrift("Inter-Regular"); semibold = Schrift("Inter-SemiBold"); bold = Schrift("Inter-Bold"); extrabold = Schrift("Inter-ExtraBold");
        legacyRegular = AssetDatabase.LoadAssetAtPath<Font>($"{Ordner}/Fonts/Inter-Regular.ttf");
        rund = SpriteErzeugen("rund", 128, 40, 48);
        kreis = SpriteErzeugen("kreis", 128, 64, 0);
        karte = SpriteErzeugen("karte", 128, 28, 40, 3f, 0.5f);
        ring = SpriteErzeugen("ring", 128, 28, 40, 3f, 0f, true);       // nur Rand, innen durchsichtig
        glanz = GlanzErzeugen();
        foreach (var n in new[] { "pfeil_zurueck", "zahnrad", "muell", "datenbank", "drehen", "chevron_l", "chevron_r", "chevron_ll", "chevron_rr", "icon_start", "icon_speichern", "icon_loeschen", "buch", "plus", "stift" })
        {
            var pfad = $"{Ordner}/Icons/{n}.png";
            if (AssetImporter.GetAtPath(pfad) != null) SpriteImport(pfad, 0);
            icons[n] = AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
        }
        VideoBrettVorbereiten();
        foreach (var n in new[] { "BackArrow", "Star", "Thrash_1", "SortArrows", "Plus", "Settings", "ProfileButton" })
        {
            var pfad = $"{Ordner}/Icons/{n}_weiss.png";
            if (AssetImporter.GetAtPath(pfad) != null) SpriteImport(pfad, 0);
            icons[n] = AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
        }
    }

    /// <summary>08.12.: Brett der Schach-Shorts 1:1 – Holztextur (Look „nuss“ + Maserung, aus Werkzeuge/brett/brett.html gebacken),
    /// Figuren (cburnett, wie im Video), Schatten, warmer Hintergrund, Zug-Geräusche.</summary>
    static void VideoBrettVorbereiten()
    {
        // Brett-Textur: Mipmaps + trilinear, damit 1968 px auf ~984 px sauber verkleinert
        var bp = $"{Ordner}/Brett/brett_nuss.png";
        var bi = (TextureImporter)AssetImporter.GetAtPath(bp);
        if (bi != null)
        {
            bi.textureType = TextureImporterType.Default; bi.mipmapEnabled = true; bi.filterMode = FilterMode.Trilinear; bi.wrapMode = TextureWrapMode.Clamp;
            bi.maxTextureSize = 2048; bi.textureCompression = TextureImporterCompression.Uncompressed; bi.sRGBTexture = true; bi.SaveAndReimport();
        }
        brettTextur = AssetDatabase.LoadAssetAtPath<Texture2D>(bp);
        var sp = $"{Ordner}/Brett/brett_schatten.png";
        if (AssetImporter.GetAtPath(sp) != null) SpriteImport(sp, 96);
        schattenBrett = AssetDatabase.LoadAssetAtPath<Sprite>(sp);
        var hp = $"{Ordner}/hintergrund.png";
        if (AssetImporter.GetAtPath(hp) != null) SpriteImport(hp, 0);
        hintergrundBild = AssetDatabase.LoadAssetAtPath<Sprite>(hp);

        // Figuren: Reihenfolge wie 00_PieceSet (P B R N Q K)
        const string fo = "Assets/Ressources/PieceSets/01_Video";
        string[] art = { "P", "B", "R", "N", "Q", "K" };
        var weiss = new Sprite[6]; var schwarz = new Sprite[6];
        for (int i = 0; i < 6; i++)
            foreach (var farbe in new[] { "w", "b" })
            {
                var pfad = $"{fo}/{farbe}{art[i]}.png";
                var imp = (TextureImporter)AssetImporter.GetAtPath(pfad);
                if (imp == null) continue;
                SpriteImport(pfad, 0);
                imp = (TextureImporter)AssetImporter.GetAtPath(pfad);
                imp.mipmapEnabled = true; imp.filterMode = FilterMode.Trilinear; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
                (farbe == "w" ? weiss : schwarz)[i] = AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
            }
        const string setPfad = "Assets/ScriptableObject/01_VideoPieceSet.asset";
        videoFiguren = AssetDatabase.LoadAssetAtPath<PieceSet>(setPfad);
        if (videoFiguren == null) { videoFiguren = ScriptableObject.CreateInstance<PieceSet>(); AssetDatabase.CreateAsset(videoFiguren, setPfad); }
        videoFiguren.whitePieces = weiss; videoFiguren.blackPieces = schwarz; EditorUtility.SetDirty(videoFiguren);
        foreach (var g in AssetDatabase.FindAssets("t:PieceSetDataBase"))
        {
            var db = AssetDatabase.LoadAssetAtPath<PieceSetDataBase>(AssetDatabase.GUIDToAssetPath(g));
            if (db.listOfSets == null) db.listOfSets = new List<PieceSet>();
            if (!db.listOfSets.Contains(videoFiguren)) { db.listOfSets.Add(videoFiguren); EditorUtility.SetDirty(db); }
        }
        tonZug = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Ressources/Sounds/move.wav");
        tonSchlag = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Ressources/Sounds/capture.wav");
        tonRochade = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Ressources/Sounds/castle.wav");
    }

    static TMP_FontAsset Schrift(string n) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Ordner}/Fonts/{n} SDF.asset");

    /// <summary>TMP-Text in einem Rutsch setzen (Schrift, Größe, Farbe, Ausrichtung, Umbruch).</summary>
    static void Txt(TMP_Text t, TMP_FontAsset f, float groesse, Color farbe, TextAlignmentOptions a, bool umbruch = false)
    {
        t.font = f; t.fontStyle = FontStyles.Normal; t.enableAutoSizing = false; t.fontSize = groesse; t.color = farbe; t.alignment = a;
        t.textWrappingMode = umbruch ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
        t.margin = Vector4.zero; t.raycastTarget = false; EditorUtility.SetDirty(t);
    }

    /// <summary>Weicher Feld-Glanz für Markierungen: innen schwach, zum Rand hin kräftiger (statt flacher Senf-Fläche).</summary>
    /// <summary>v35: weicher runder Schein (weiß, Alpha fällt nach außen ab) für die Schach-Anzeige.</summary>
    static Sprite SchachScheinErzeugen()
    {
        var pfad = $"{Ordner}/schach_schein.png";
        if (!File.Exists(pfad))
        {
            const int g = 128; var tex = new Texture2D(g, g, TextureFormat.RGBA32, false);
            for (int y = 0; y < g; y++)
                for (int x = 0; x < g; x++)
                {
                    float dx = (x + 0.5f) / g - 0.5f, dy = (y + 0.5f) / g - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;                     // 0 Mitte, 1 Feldrand
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.4f, r));   // v35c: voll bis fast zum Rand, Ecken leicht getönt
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            File.WriteAllBytes(pfad, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(pfad);
        }
        SpriteImport(pfad, 0);
        return AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
    }

    static Sprite GlanzErzeugen()
    {
        var pfad = $"{Ordner}/feld_glanz.png";
        if (!File.Exists(pfad))
        {
            const int g = 128; var tex = new Texture2D(g, g, TextureFormat.RGBA32, false);
            for (int y = 0; y < g; y++)
                for (int x = 0; x < g; x++)
                {
                    float u = (x + 0.5f) / g, v = (y + 0.5f) / g;
                    float rand = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));          // 0 am Rand, 0.5 in der Mitte
                    float a = Mathf.Lerp(1f, 0.42f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rand / 0.22f)));
                    if (rand < 0.035f) a = 1f;                                                  // feine Kante
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            File.WriteAllBytes(pfad, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(pfad);
        }
        SpriteImport(pfad, 0);
        return AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
    }

    /// <summary>Weiße Rundung als 9-Slice-Sprite (radius in px, border = Slice-Rand).</summary>
    /// <param name="ringBreite">&gt;0: heller Rand dieser Breite, Innenfläche mit Helligkeit <paramref name="innen"/> (Tönung = Randfarbe, Füllung = innen × Tönung)</param>
    static Sprite SpriteErzeugen(string name, int groesse, float radius, int rand, float ringBreite = 0f, float innen = 1f, bool hohl = false)
    {
        var pfad = $"{Ordner}/{name}.png";
        if (!File.Exists(pfad))
        {
            var tex = new Texture2D(groesse, groesse, TextureFormat.RGBA32, false);
            for (int y = 0; y < groesse; y++)
                for (int x = 0; x < groesse; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, groesse - radius), cy = Mathf.Clamp(y + 0.5f, radius, groesse - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    // Abstand zum Außenrand (für den Ring): Ecken über d, Kanten über den Pixelabstand
                    float kante = Mathf.Min(Mathf.Min(x + 0.5f, groesse - x - 0.5f), Mathf.Min(y + 0.5f, groesse - y - 0.5f));
                    float abstand = (d > 0.01f) ? radius - d : kante;
                    float hell = ringBreite > 0 ? Mathf.Lerp(1f, innen, Mathf.Clamp01(abstand - ringBreite + 0.5f)) : 1f;
                    if (hohl) { float ringA = 1f - Mathf.Clamp01(abstand - ringBreite + 0.5f); tex.SetPixel(x, y, new Color(1, 1, 1, a * ringA)); }
                    else tex.SetPixel(x, y, new Color(hell, hell, hell, a));
                }
            File.WriteAllBytes(pfad, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(pfad);
        }
        SpriteImport(pfad, rand);
        return AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
    }

    /// <summary>Einzel-Sprite (kein Sprite-Sheet), FullRect, optional 9-Slice-Rand – über TextureImporterSettings (Unity 6 ignoriert sonst den Rand).</summary>
    static void SpriteImport(string pfad, int rand)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(pfad);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.filterMode = FilterMode.Bilinear;
        var s = new TextureImporterSettings(); imp.ReadTextureSettings(s);
        s.spriteMode = (int)SpriteImportMode.Single; s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteBorder = new Vector4(rand, rand, rand, rand); s.spritePixelsPerUnit = 100;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    static void PrefabStylen(string pfad)
    {
        if (!File.Exists(pfad)) return;
        var root = PrefabUtility.LoadPrefabContents(pfad);
        Stylen(root);
        PrefabUtility.SaveAsPrefabAsset(root, pfad);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ---------- Regeln ----------
    public static void Stylen(GameObject root)
    {
        foreach (var f in root.GetComponentsInChildren<Field>(true)) FeldStylen(f);
        foreach (var img in root.GetComponentsInChildren<Image>(true)) if (!IstFeldTeil(img.transform)) BildStylen(img);
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) if (!IstFeldTeil(t.transform)) TextStylen(t);
        foreach (var t in root.GetComponentsInChildren<Text>(true)) { if (legacyRegular) t.font = legacyRegular; t.fontStyle = FontStyle.Normal; t.color = t.GetComponentInParent<InputField>(true) is InputField inf && inf.placeholder == t ? TextLeise : TextHell; EditorUtility.SetDirty(t); }
        // andere Grafiken (UISquircle aus den UI Extensions = die runden Karten/Popups)
        foreach (var g in root.GetComponentsInChildren<Graphic>(true))
        {
            if (g is Image || g is Text || g is TMP_Text || g is RawImage || IstFeldTeil(g.transform)) continue;
            var typ = g.GetType().Name;
            if (typ == "UIArrow") { g.color = Color.white; EditorUtility.SetDirty(g); continue; }   // Zug-Pfeile färben ihre Punkte selbst – Grundfarbe muss weiß sein
            if (typ != "UISquircle" || g.name == "OpeningSlider") continue;   // Balken-Maske der Datenbank nicht anfassen
            var bp = g.GetComponentInParent<BoardPreview>(true);
            if (bp != null && bp.color == g) continue;                        // Farbmarkierung der Eröffnung (Laufzeit weiß/schwarz)
            // Engine-Zeilen + Datenbank-Karte: UISquircle durch Image mit Rand-Sprite ersetzen (wie in der Referenz)
            if (g.name.StartsWith("StockFishLine") || (g.name == "Scroll View" && g.transform.parent.name == "OpeningDataBase"))
            { SquircleZuKarte(g); continue; }
            g.color = Karte;
            if (!g.GetComponent<Shadow>()) Schatten(g.gameObject, 0.45f, 10);
            EditorUtility.SetDirty(g);
        }
        foreach (var o in root.GetComponentsInChildren<Outline>(true)) { o.enabled = false; EditorUtility.SetDirty(o); }
        // Farbmarkierung der Eröffnung (weiß/schwarz, wird zur Laufzeit gesetzt): heller Rand, damit „schwarz“ auf der dunklen Karte sichtbar bleibt
        foreach (var bp in root.GetComponentsInChildren<BoardPreview>(true))
            if (bp.color != null)
            {
                foreach (var alt in bp.color.GetComponents<Shadow>()) Object.DestroyImmediate(alt, true);
                var rand = bp.color.gameObject.AddComponent<Outline>();
                rand.effectColor = new Color(TextLeise.r, TextLeise.g, TextLeise.b, 0.9f); rand.effectDistance = new Vector2(3, -3);
                EditorUtility.SetDirty(bp.color.gameObject);
            }
        foreach (var s in root.GetComponentsInChildren<Slider>(true)) ReglerStylen(s);
        BrettAnsicht(root);
        BrettTeile(root);
        TrainingsDialog(root);
        TrainingsKopf(root);
        TrainingsUnten(root);
        ErgebnisDialog(root);
        EinstellungenDialog(root);
        LoeschModus(root);
        Hauptmenue(root);
    }

    // ---------- 09.12.: Hauptmenü im Stil der Brettansicht ----------
    const float MRand = 25f, MKopf = 170f, MTabH = 128f, MTabUnten = 24f, MKachel = 96f;
    static float MListeUnten => MTabUnten + MTabH + 38f;

    /// <summary>Flache Kartenfläche als erstes Kind (UISquircle füllt sein Rect nicht sauber – wie bei den Sheets).</summary>
    static Image FlaecheKind(Transform t, string name, float radius, Color farbe)
    {
        var fl = t.Find(name); if (fl == null) { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); fl = go.transform; }
        fl.SetAsFirstSibling(); Setze((RectTransform)fl, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var img = fl.GetComponent<Image>(); FlaecheSetzen(img, radius, farbe); img.raycastTarget = false; return img;
    }

    static void SquircleLeeren(Transform t, float radius)
    {
        var g = t.GetComponent<Graphic>(); if (g == null || g is Image) return;
        g.color = new Color(0, 0, 0, 0); EditorUtility.SetDirty(g);
        var so = new SerializedObject(g); var rp = so.FindProperty("radius"); if (rp != null) { rp.floatValue = radius; so.ApplyModifiedPropertiesWithoutUndo(); }
        foreach (var sh in t.GetComponents<Shadow>()) { sh.enabled = false; EditorUtility.SetDirty(sh); }
    }

    static void Seitentitel(TMP_Text tx, string text)
    {
        Setze(tx.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(MRand + 5, -36), new Vector2(-2 * MRand - 10 - 2 * MKachel - 24, 100));
        Txt(tx, extrabold, 64, TextHell, TextAlignmentOptions.MidlineLeft); tx.characterSpacing = -1.5f; tx.text = text; EditorUtility.SetDirty(tx);
    }

    /// <summary>Icon-Kachel in der Kopfzeile (wie Zahnrad/Pillen oben in der Brettansicht). nr 0 = ganz rechts.</summary>
    static void Kachel(Transform b, string icon, int nr, bool layout = false)
    {
        if (b == null) return;
        if (!layout) Setze((RectTransform)b, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-MRand - nr * (MKachel + 12), -38), new Vector2(MKachel, MKachel));
        foreach (var f in b.GetComponents<AspectRatioFitter>()) { f.enabled = false; EditorUtility.SetDirty(f); }
        var bi = b.GetComponent<Image>(); if (bi) { FlaecheSetzen(bi, 22, EbeneKnopf); bi.preserveAspect = false; }
        foreach (var o in b.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
        foreach (var tx in b.GetComponentsInChildren<TMP_Text>(true)) { tx.text = ""; EditorUtility.SetDirty(tx); }
        Icon(IconKind(b, 26), icon, TextHell);
    }

    static void LeiseLabel(TMP_Text l, string text)
    { Txt(l, semibold, 20, TextLeise, TextAlignmentOptions.MidlineLeft); l.characterSpacing = 12; l.text = text; EditorUtility.SetDirty(l); }

    static void KnopfMitText(Transform b, string text, Color flaeche, Color schrift, TMP_FontAsset f)
    {
        if (b == null) return;
        var bi = b.GetComponent<Image>(); if (bi) { FlaecheSetzen(bi, 18, flaeche); bi.preserveAspect = false; }
        foreach (var o in b.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
        var tx = TextKind(b, "Text"); Setze(tx.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Txt(tx, f, 32, schrift, TextAlignmentOptions.Center); tx.text = text; EditorUtility.SetDirty(tx);
    }

    /// <summary>Sheet über der Tab-Leiste zeichnen (eigene Canvas mit höherer Sortierung + Raycaster, sonst liegt die Tab-Leiste darüber).</summary>
    static void UeberTabs(GameObject go)
    {
        var c = go.GetComponent<Canvas>(); if (c == null) c = go.AddComponent<Canvas>();
        // über SerializedObject: auf inaktiven Objekten gilt die Canvas als Wurzel und ignoriert overrideSorting beim direkten Setzen
        var so = new SerializedObject(c); so.FindProperty("m_OverrideSorting").boolValue = true; so.FindProperty("m_SortingOrder").intValue = 20; so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(c);
        if (go.GetComponent<GraphicRaycaster>() == null) go.AddComponent<GraphicRaycaster>();
    }

    static void Hauptmenue(GameObject root)
    {
        // Seiten-Inhalt füllt den Bildschirm (war fest 1080x2280 → oben/unten 180 px abgeschnitten)
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Content" && t.parent != null && (t.parent.name == "Panel1" || t.parent.name == "Panel2" || t.parent.name == "Panel3"))
                Setze((RectTransform)t, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // Seiten so hoch wie der Bildschirm (waren fest 2280 → unten 360 px unter dem Rand: Sheets und Listen-Ende lagen außerhalb)
            if (t.name == "Content" && t.Find("Panel1") != null)
            {
                var h = t.GetComponent<HorizontalLayoutGroup>();
                if (h) { h.childControlHeight = true; h.childForceExpandHeight = true; EditorUtility.SetDirty(h); }
                foreach (Transform seite in t) { var sr = (RectTransform)seite; sr.sizeDelta = new Vector2(sr.sizeDelta.x, 1920); EditorUtility.SetDirty(sr); }
            }
        }

        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Panel1") MenueOpenings(t);
            else if (t.name == "Panel2") MenueProfil(t);
            else if (t.name == "Panel3") MenueEndspiele(t);
            else if (t.name == "UIControlButtons" && t.GetComponent<UIButtonController>()) MenueTabs(t);
        }
        foreach (var bp in root.GetComponentsInChildren<BoardPreview>(true)) EroeffnungsKarte(bp);
        foreach (var cr in root.GetComponentsInChildren<OpeningCreator>(true)) NeueEroeffnungDialog(cr);
        foreach (var sd in root.GetComponentsInChildren<SureDelete>(true)) EroeffnungLoeschenDialog(sd);
        if (V1NurOpenings) MenueV1(root);
    }

    /// <summary>09.12. (User): Knöpfe ohne Funktion (Stern-Filter, Sortieren, Stern auf der Karte) ausgeblendet, Hinweis bei leerer Liste.
    /// 15.12.: Profile und Endgames sind jetzt fertig → Tab-Leiste und beide Seiten wieder sichtbar.</summary>
    const bool V1NurOpenings = true;

    static void Zeigen(Transform t, bool an) { if (t && t.gameObject.activeSelf != an) { t.gameObject.SetActive(an); EditorUtility.SetDirty(t.gameObject); } }

    static void MenueV1(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Panel1")
            {
                Zeigen(t.Find("FavoriteButton"), false);
                var c = t.Find("Content"); if (c == null) continue;
                var bv = c.Find("BoardViews") as RectTransform;
                if (bv == null) continue;
                // 09.12. (Release): Sortier-Kachel wird zum Zahnrad → Info-Sheet (PGN, Datenschutz, Lizenzen)
                var am = bv.GetComponent<AppMenue>(); if (am == null) am = bv.gameObject.AddComponent<AppMenue>();
                am.loader = root.GetComponentInChildren<BoardPreviewLoader>(true); EditorUtility.SetDirty(am);
                var zr = c.Find("SortButton");
                if (zr)
                {
                    Zeigen(zr, true);
                    Kachel(zr, "zahnrad", 0);
                    var zb = zr.GetComponent<Button>();
                    while (zb.onClick.GetPersistentEventCount() > 0) UnityEditor.Events.UnityEventTools.RemovePersistentListener(zb.onClick, 0);
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(zb.onClick, am.InfoOeffnen);
                    EditorUtility.SetDirty(zb);
                }
                var liste = bv.Find("Scroll View/Viewport/Content");
                var alt = bv.Find("LeerHinweis"); if (alt && alt.GetComponent<TMP_Text>()) Object.DestroyImmediate(alt.gameObject, true);
                var leer = bv.Find("LeerHinweis"); if (leer == null) { var go = new GameObject("LeerHinweis", typeof(RectTransform)); go.transform.SetParent(bv, false); leer = go.transform; }
                Setze((RectTransform)leer, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(-160, 160));
                var lt = TextKind(leer, "Titel"); Setze(lt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 60));
                Txt(lt, semibold, 44, TextHell, TextAlignmentOptions.Center); lt.text = "No openings yet";
                var lu = TextKind(leer, "Text"); Setze(lu.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(0, 50));
                // 09.12. (Release): kurze Anleitung für den ersten Start statt nur „Tap +“
                Setze(lu.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -84), new Vector2(0, 260));
                Txt(lu, regular, 32, TextLeise, TextAlignmentOptions.Top, true); lu.richText = true; lu.lineSpacing = 18;
                lu.text = "<color=#FFC46B>1</color>  Tap <color=#FFC46B>+</color>, name it and pick your side\n<color=#FFC46B>2</color>  Play your lines on the board and save them\n<color=#FFC46B>3</color>  Tap <color=#FFC46B>Start Training</color> to drill them";
                var lh = bv.GetComponent<LeerHinweis>(); if (lh == null) lh = bv.gameObject.AddComponent<LeerHinweis>();
                lh.liste = liste; lh.hinweis = leer.gameObject; EditorUtility.SetDirty(lh);
            }
        }
        foreach (var bp in root.GetComponentsInChildren<BoardPreview>(true))
        {
            var weg = bp.transform.Find("Second/DeleteButton");   // ohne Stern: Mülleimer mittig rechts
            if (weg) Setze((RectTransform)weg, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(72, 72));
            // 09.12. (Release): Stern-Knopf wird zum Stift (Umbenennen), links neben dem Mülleimer
            var stift = bp.transform.Find("Second/FavoriteButton");
            if (stift)
            {
                Zeigen(stift, true);
                Setze((RectTransform)stift, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24 - 72 - 16, 0), new Vector2(72, 72));
                var si = stift.GetComponent<Image>(); if (si) { Icon(si, "stift", TextLeise); si.preserveAspect = true; }
                var sb = stift.GetComponent<Button>();
                while (sb.onClick.GetPersistentEventCount() > 0) UnityEditor.Events.UnityEventTools.RemovePersistentListener(sb.onClick, 0);
                UnityEditor.Events.UnityEventTools.AddPersistentListener(sb.onClick, bp.ShowRename);
                EditorUtility.SetDirty(sb);
            }
            var rechts = bp.transform.Find("First/Right") as RectTransform;
            if (rechts) { rechts.offsetMax = new Vector2(-196, 0); EditorUtility.SetDirty(rechts); }   // Name endet vor Stift + Mülleimer
            var lab = bp.transform.Find("First/Right/Size/OpeningSizeText"); if (lab) { lab.GetComponent<TMP_Text>().text = "LINES"; EditorUtility.SetDirty(lab.GetComponent<TMP_Text>()); }
        }
    }

    static void MenueOpenings(Transform p)
    {
        var c = p.Find("Content"); if (c == null) return;
        var titel = c.Find("OpeningsText"); if (titel) Seitentitel(titel.GetComponent<TMP_Text>(), "Openings");
        Kachel(c.Find("SortButton"), "SortArrows", 0);
        Kachel(p.Find("FavoriteButton"), "Star", 1);
        var si = c.Find("SortImage"); if (si) { si.gameObject.SetActive(false); EditorUtility.SetDirty(si.gameObject); }

        var bv = c.Find("BoardViews") as RectTransform;
        if (bv)
        {
            bv.anchorMin = Vector2.zero; bv.anchorMax = Vector2.one; bv.offsetMin = new Vector2(0, MListeUnten); bv.offsetMax = new Vector2(0, -MKopf); EditorUtility.SetDirty(bv);
            var inhalt = bv.Find("Scroll View/Viewport/Content") as RectTransform;
            if (inhalt)
            {
                inhalt.anchorMin = new Vector2(0, 1); inhalt.anchorMax = new Vector2(1, 1); inhalt.pivot = new Vector2(0.5f, 1);
                inhalt.anchoredPosition = Vector2.zero; inhalt.sizeDelta = new Vector2(0, inhalt.sizeDelta.y); EditorUtility.SetDirty(inhalt);
                var gl = inhalt.GetComponent<GridLayoutGroup>();
                if (gl)
                {
                    gl.cellSize = new Vector2(1080 - 2 * MRand, 260); gl.spacing = new Vector2(0, 20); gl.padding = new RectOffset((int)MRand, (int)MRand, 4, 190);
                    gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 1; gl.childAlignment = TextAnchor.UpperCenter; gl.startCorner = GridLayoutGroup.Corner.UpperLeft;
                    EditorUtility.SetDirty(gl);
                }
            }
            var plus = bv.Find("AddOpeningsButton");
            if (plus)
            {
                Setze((RectTransform)plus, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-MRand - 8, 8), new Vector2(136, 136));
                var pi = plus.GetComponent<Image>(); pi.sprite = kreis; pi.type = Image.Type.Simple; pi.preserveAspect = true; pi.color = Gold; EditorUtility.SetDirty(pi);
                foreach (var o in plus.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                Schatten(plus.gameObject, 0.5f, 10);
                Icon(IconKind(plus, 42), "plus", TextDunkel);
            }
        }
    }

    static void EroeffnungsKarte(BoardPreview bp)
    {
        var r = bp.transform;
        SquircleLeeren(r, 28);
        foreach (var o in r.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
        FlaecheKind(r, "Flaeche", 28, EbeneKarte);
        var links = r.Find("First/Left");
        if (links)
        {
            Setze((RectTransform)links, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(260, 0));
            var raw = links.Find("RawImage");
            if (raw)
            {
                Setze((RectTransform)raw, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-48, -48));
                // Vorschaufoto zeigt das Brett nur im mittleren Drittel (Rest schwarz) → Ausschnitt auf das Brett (nur Anzeige)
                var ri = raw.GetComponent<RawImage>(); if (ri) { ri.uvRect = new Rect(0.312f, 0.315f, 0.376f, 0.372f); ri.color = Color.white; EditorUtility.SetDirty(ri); }
            }
        }
        var rechts = r.Find("First/Right") as RectTransform;
        if (rechts)
        {
            var vl = rechts.GetComponent<VerticalLayoutGroup>(); if (vl) { vl.enabled = false; EditorUtility.SetDirty(vl); }
            rechts.anchorMin = Vector2.zero; rechts.anchorMax = Vector2.one; rechts.pivot = new Vector2(0, 1); rechts.offsetMin = new Vector2(284, 0); rechts.offsetMax = new Vector2(-104, 0); EditorUtility.SetDirty(rechts);
            var name = rechts.Find("Name");
            if (name)
            {
                Setze((RectTransform)name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, -40), new Vector2(0, 60));
                var lab = name.Find("OpeningNameText"); if (lab) { lab.gameObject.SetActive(false); EditorUtility.SetDirty(lab.gameObject); }
                var wert = name.Find("OpeningName");
                if (wert) { var wt = wert.GetComponent<TMP_Text>(); Setze(wt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero); Txt(wt, semibold, 42, TextHell, TextAlignmentOptions.MidlineLeft); wt.overflowMode = TextOverflowModes.Ellipsis; }
            }
            var farbe = rechts.Find("Color");
            if (farbe)
            {
                Setze((RectTransform)farbe, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -136), new Vector2(180, 90));
                var lab = farbe.Find("ColorText"); if (lab) { var lt = lab.GetComponent<TMP_Text>(); Setze(lt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), Vector2.zero, new Vector2(0, 28)); LeiseLabel(lt, "SIDE"); }
                var punkt = farbe.Find("Color");
                if (punkt) { foreach (var f in punkt.GetComponents<AspectRatioFitter>()) { f.enabled = false; EditorUtility.SetDirty(f); } Setze((RectTransform)punkt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, -42), new Vector2(40, 40)); }
            }
            var groesse = rechts.Find("Size");
            if (groesse)
            {
                Setze((RectTransform)groesse, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(190, -136), new Vector2(220, 90));
                var lab = groesse.Find("OpeningSizeText"); if (lab) { var lt = lab.GetComponent<TMP_Text>(); Setze(lt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), Vector2.zero, new Vector2(0, 28)); LeiseLabel(lt, "SIZE"); }
                var wert = groesse.Find("OpeningSize");
                if (wert) { var wt = wert.GetComponent<TMP_Text>(); Setze(wt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, -34), new Vector2(0, 54)); Txt(wt, semibold, 38, TextHell, TextAlignmentOptions.MidlineLeft); }
            }
        }
        var laden = r.Find("LoadOpeningButton"); if (laden) Setze((RectTransform)laden, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var weg = r.Find("Second/DeleteButton");
        if (weg) { Setze((RectTransform)weg, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(72, 72)); Icon(weg.GetComponent<Image>(), "muell", TextLeise); }
        var stern = r.Find("Second/FavoriteButton");
        if (stern) { Setze((RectTransform)stern, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(72, 72)); var si = stern.GetComponent<Image>(); if (si) { si.preserveAspect = true; si.color = TextLeise; EditorUtility.SetDirty(si); } }
        EditorUtility.SetDirty(r.gameObject);
    }

    static void MenueTabs(Transform t)
    {
        Setze((RectTransform)t, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, MTabUnten), new Vector2(-2 * MRand, MTabH));
        var h = t.GetComponent<HorizontalLayoutGroup>();
        if (h) { h.spacing = 12; h.padding = new RectOffset(0, 0, 0, 0); h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true; h.childAlignment = TextAnchor.MiddleCenter; EditorUtility.SetDirty(h); }
        var namen = new[] { "LeftButton", "MiddleButton", "RightButton" };
        var le = new LayoutElement[3]; var fl = new Image[3]; var tx = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            var b = t.Find(namen[i]); if (b == null) continue;
            le[i] = b.GetComponent<LayoutElement>();
            if (le[i]) { le[i].flexibleWidth = i == 0 ? 6 : 2; le[i].minWidth = 0; le[i].preferredWidth = 0; EditorUtility.SetDirty(le[i]); }   // Startzustand wie UIButtonController.SetIndex(0) – sonst erster Frame mit zusammengeschobenen Tabs
            fl[i] = b.GetComponent<Image>(); if (fl[i]) FlaecheSetzen(fl[i], 22, EbeneKnopf);
            foreach (var o in b.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
            tx[i] = b.GetComponentInChildren<TMP_Text>(true);
            if (tx[i]) { Setze(tx[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); Txt(tx[i], semibold, 32, TextHell, TextAlignmentOptions.Center); }
        }
        var tl = t.GetComponent<TabLeiste>(); if (tl == null) tl = t.gameObject.AddComponent<TabLeiste>();
        tl.elemente = le; tl.flaechen = fl; tl.texte = tx;
        tl.flaecheAktiv = EbeneBeste; tl.flaecheRuhe = EbeneKnopf; tl.textAktiv = Gold; tl.textRuhe = TextLeise;
        EditorUtility.SetDirty(tl);
    }

    static void NeueEroeffnungDialog(OpeningCreator cr)
    {
        var huelle = cr.transform; var karte_ = huelle.Find("Content"); if (karte_ == null) return;
        var hg = huelle.GetComponent<Image>(); if (hg == null) hg = huelle.gameObject.AddComponent<Image>();
        hg.sprite = null; hg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f); hg.raycastTarget = true; EditorUtility.SetDirty(hg);
        UeberTabs(huelle.gameObject);
        const float rand = 48f, hoehe = 1400f;
        var vl = karte_.GetComponent<VerticalLayoutGroup>(); if (vl) { vl.enabled = false; EditorUtility.SetDirty(vl); }
        Setze((RectTransform)karte_, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-48, hoehe));
        SquircleLeeren(karte_, 36);
        var fl = FlaecheKind(karte_, "Flaeche", 36, EbeneKarte); fl.raycastTarget = true;
        SheetVerdrahten(huelle, hg, karte_);

        var titel = TextKind(karte_, "Titel");
        Setze(titel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(rand, -44), new Vector2(-2 * rand, 60));
        Txt(titel, semibold, 40, TextHell, TextAlignmentOptions.MidlineLeft); titel.text = "New opening";

        void Zeile(string n, float y, string labelName, string label)
        {
            var z = karte_.Find(n); if (z == null) return;
            Setze((RectTransform)z, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(-2 * rand, 88));
            var l = z.Find(labelName); if (l) { var lt = l.GetComponent<TMP_Text>(); Setze(lt.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 60)); Txt(lt, regular, 30, TextLeise, TextAlignmentOptions.MidlineLeft); lt.text = label; }
        }
        Zeile("1_Name", -132, "NameText", "Name");
        var ni = karte_.Find("1_Name/NameInput");
        if (ni)
        {
            var nr = (RectTransform)ni; nr.anchorMin = new Vector2(0, 0.5f); nr.anchorMax = new Vector2(1, 0.5f); nr.pivot = new Vector2(0.5f, 0.5f); nr.offsetMin = new Vector2(200, -44); nr.offsetMax = new Vector2(0, 44); EditorUtility.SetDirty(nr);
            var ii = ni.GetComponent<Image>(); if (ii) FlaecheSetzen(ii, 16, EbeneKnopf);
            var inf = ni.GetComponent<InputField>();
            foreach (var lt in ni.GetComponentsInChildren<Text>(true))
            {
                if (legacyRegular) lt.font = legacyRegular; lt.fontSize = 30; lt.alignment = TextAnchor.MiddleLeft; lt.resizeTextForBestFit = false; lt.fontStyle = FontStyle.Normal;
                bool platz = inf && inf.placeholder == lt; lt.color = platz ? TextLeise : TextHell; if (platz) lt.text = "Opening name";
                var lr = lt.rectTransform; lr.offsetMin = new Vector2(24, 0); lr.offsetMax = new Vector2(-24, 0); EditorUtility.SetDirty(lt);
            }
        }
        Zeile("2_Color", -240, "ColorText", "Side");
        var cb = karte_.Find("2_Color/ColorButton");
        if (cb)
        {
            Setze((RectTransform)cb, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(88, 88));
            var ci = cb.GetComponent<Image>(); if (ci) { FlaecheSetzen(ci, 18, Color.white); ci.preserveAspect = false; }
            foreach (var o in cb.GetComponents<Outline>()) Object.DestroyImmediate(o, true);
            var ol = cb.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(TextLeise.r, TextLeise.g, TextLeise.b, 0.9f); ol.effectDistance = new Vector2(3, -3);
            var hinweis = TextKind(cb.parent, "Hinweis");
            Setze(hinweis.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(316, 0), new Vector2(-316, 60));
            Txt(hinweis, regular, 26, TextLeise, TextAlignmentOptions.MidlineLeft); hinweis.text = "Tap to switch white / black";
        }
        var bp = karte_.Find("3_Board_Preview");
        if (bp)
        {
            Setze((RectTransform)bp, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(0, 880));
            var sp = bp.Find("StartingPosText"); if (sp) { var st = sp.GetComponent<TMP_Text>(); Setze(st.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(rand, 0), new Vector2(-2 * rand, 32)); LeiseLabel(st, "STARTING POSITION · PLAY THE MOVES"); }
            var brett = bp.Find("ChessBoard");
            if (brett)
            {
                var br = (RectTransform)brett; br.anchorMin = br.anchorMax = new Vector2(0.5f, 1); br.pivot = new Vector2(0.5f, 1); br.anchoredPosition = new Vector2(0, -52); EditorUtility.SetDirty(br);
                var bs = brett.GetComponent<BoardScaler>();
                if (bs && bs.boardRect && bs.gridLayoutGroup) { bs.ScaleBoard(816); EditorUtility.SetDirty(bs); EditorUtility.SetDirty(bs.boardRect); EditorUtility.SetDirty(bs.gridLayoutGroup); }
            }
        }
        var knoepfe = karte_.Find("4_Buttons");
        if (knoepfe)
        {
            Setze((RectTransform)knoepfe, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(-2 * rand, 104));
            var h = knoepfe.GetComponent<HorizontalLayoutGroup>();
            if (h) { h.spacing = 16; h.padding = new RectOffset(0, 0, 0, 0); h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true; EditorUtility.SetDirty(h); }
            KnopfMitText(knoepfe.Find("AbbortButton"), "Cancel", EbeneKnopf, TextHell, semibold);
            KnopfMitText(knoepfe.Find("CheckButton"), "Create opening", Gold, TextDunkel, extrabold);
        }
        EditorUtility.SetDirty(huelle.gameObject);
    }

    static void EroeffnungLoeschenDialog(SureDelete sd)
    {
        var huelle = sd.transform; var karte_ = huelle.Find("SureDelete"); if (karte_ == null) return;
        var hg = huelle.GetComponent<Image>(); if (hg) { hg.sprite = null; hg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f); hg.raycastTarget = true; EditorUtility.SetDirty(hg); }
        UeberTabs(huelle.gameObject);
        const float rand = 48f, hoehe = 580f;
        Setze((RectTransform)karte_, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-48, hoehe));
        SquircleLeeren(karte_, 36);
        var fl = FlaecheKind(karte_, "Flaeche", 36, EbeneKarte); fl.raycastTarget = true;
        if (hg) SheetVerdrahten(huelle, hg, karte_);

        var titel = TextKind(karte_, "Titel");
        Setze(titel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(rand, -44), new Vector2(-2 * rand, 60));
        Txt(titel, semibold, 40, TextHell, TextAlignmentOptions.MidlineLeft); titel.text = "Delete opening";
        var st = karte_.Find("SureText");
        if (st) { var t = st.GetComponent<TMP_Text>(); Setze(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(rand, -124), new Vector2(-2 * rand, 90)); Txt(t, regular, 30, TextLeise, TextAlignmentOptions.TopLeft, true); }
        var inp = karte_.Find("InputField");
        if (inp)
        {
            Setze((RectTransform)inp, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -236), new Vector2(-2 * rand, 96));
            var ii = inp.GetComponent<Image>(); if (ii) FlaecheSetzen(ii, 16, EbeneKnopf);
            var inf = inp.GetComponent<InputField>();
            foreach (var lt in inp.GetComponentsInChildren<Text>(true))
            {
                if (legacyRegular) lt.font = legacyRegular; lt.fontSize = 30; lt.alignment = TextAnchor.MiddleLeft; lt.resizeTextForBestFit = false; lt.fontStyle = FontStyle.Normal;
                bool platz = inf && inf.placeholder == lt; lt.color = platz ? TextLeise : TextHell; if (platz) lt.text = "Type the name to confirm";
                var lr = lt.rectTransform; lr.offsetMin = new Vector2(24, 0); lr.offsetMax = new Vector2(-24, 0); EditorUtility.SetDirty(lt);
            }
        }
        void Knopf(string n, bool haupt, string text)
        {
            var b = karte_.Find(n); if (b == null) return;
            var r = (RectTransform)b; r.anchorMin = new Vector2(haupt ? 0.5f : 0, 0); r.anchorMax = new Vector2(haupt ? 1 : 0.5f, 0); r.pivot = new Vector2(0.5f, 0);
            r.offsetMin = new Vector2(haupt ? 8 : rand, 40); r.offsetMax = new Vector2(haupt ? -rand : -8, 40 + 104); EditorUtility.SetDirty(r);
            KnopfMitText(b, text, haupt ? Hex("E84A3A") : EbeneKnopf, TextHell, haupt ? extrabold : semibold);
        }
        Knopf("CancelButton", false, "Cancel");
        Knopf("DeleteButton", true, "Delete");
        EditorUtility.SetDirty(huelle.gameObject);
    }

    static void SquircleZuKarte(Graphic g)
    {
        var go = g.gameObject; var btn = go.GetComponent<Button>();
        foreach (var sh in go.GetComponents<Shadow>()) Object.DestroyImmediate(sh, true);
        Object.DestroyImmediate(g, true);
        var img = go.AddComponent<Image>();
        img.sprite = karte; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 28f / 18f; img.color = Rand;
        if (btn) btn.targetGraphic = img;
        EditorUtility.SetDirty(go);
    }

    static Image KarteSetzen(Image img, float radius, Color rand)
    { img.sprite = karte; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 28f / radius; img.color = rand; foreach (var s in img.GetComponents<Shadow>()) if (!(s is Outline)) s.enabled = false; EditorUtility.SetDirty(img); return img; }

    /// <summary>08.12. spät: randlose, abgerundete Fläche (Ebene über Helligkeit statt über eine Linie).</summary>
    static Image FlaecheSetzen(Image img, float radius, Color farbe)
    { img.sprite = rund; img.type = Image.Type.Sliced; Radius(img, radius); img.color = farbe; foreach (var s in img.GetComponents<Shadow>()) if (!(s is Outline)) s.enabled = false; EditorUtility.SetDirty(img); return img; }

    /// <summary>Gold-Rand als eigenes Kind (Ring-Sprite, innen durchsichtig) – die Karte darunter bleibt dunkel statt schlammig getönt.</summary>
    static void AkzentRand(Image img, float radius, bool an)
    {
        var t = img.transform.Find("AkzentRand");
        if (!an) { if (t) Object.DestroyImmediate(t.gameObject, true); return; }
        if (t == null) { var go = new GameObject("AkzentRand", typeof(RectTransform), typeof(Image)); go.transform.SetParent(img.transform, false); t = go.transform; }
        Setze((RectTransform)t, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var ri = t.GetComponent<Image>(); ri.sprite = ring; ri.type = Image.Type.Sliced; ri.pixelsPerUnitMultiplier = 28f / radius; ri.color = Gold; ri.raycastTarget = false;
        t.SetAsFirstSibling(); EditorUtility.SetDirty(ri);
    }

    static void Icon(Image img, string name, Color farbe)
    { if (img && icons.TryGetValue(name, out var s) && s) { img.sprite = s; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = farbe; EditorUtility.SetDirty(img); } }

    /// <summary>Kind-Image „Icon“ (gestreckt mit Innenabstand) anlegen oder holen.</summary>
    static Image IconKind(Transform eltern, float innen)
    {
        var t = eltern.Find("Icon");
        if (t == null) { var go = new GameObject("Icon", typeof(RectTransform), typeof(Image)); go.transform.SetParent(eltern, false); t = go.transform; }
        var rt = (RectTransform)t; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(innen, innen); rt.offsetMax = new Vector2(-innen, -innen);
        var img = t.GetComponent<Image>(); img.raycastTarget = false; return img;
    }

    /// <summary>v18 (User-Wunsch): Name der eigenen Eröffnung links in der Aktionsreihe, zweizeilig (Label + Name).</summary>
    static void NamensBlock(Transform zeile)
    {
        var tx = TextKind(zeile, "EroeffnungsName");
        tx.transform.SetSiblingIndex(0);
        var le = tx.GetComponent<LayoutElement>(); if (le == null) le = tx.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 0; le.preferredWidth = 0; le.flexibleWidth = 1; EditorUtility.SetDirty(le);
        Txt(tx, semibold, 30, TextHell, TextAlignmentOptions.MidlineLeft);
        tx.richText = true; tx.enableWordWrapping = false; tx.overflowMode = TextOverflowModes.Ellipsis; tx.lineSpacing = -8f;
        tx.margin = new Vector4(10, 0, 0, 0);
        var en = tx.GetComponent<EroeffnungsName>(); if (en == null) en = tx.gameObject.AddComponent<EroeffnungsName>();
        en.text = tx;
        Board b = null;   // das Brett, in das der OpeningLoader die gewählte Eröffnung lädt
        var sz = zeile.gameObject.scene;
        if (sz.IsValid()) foreach (var r in sz.GetRootGameObjects()) { var ol = r.GetComponentInChildren<OpeningLoader>(true); if (ol && ol.board) { b = ol.board; break; } }
        en.board = b;
        en.Setzen("");
        EditorUtility.SetDirty(en); EditorUtility.SetDirty(tx);
    }

    /// <summary>v45: „Create Training“-Dialog als Bottom-Sheet: abgedunkelter Hintergrund, Karte unten,
    /// Titel, zwei Zeilen (Mode / Depth) mit Label links und Bedienelement rechts, Cancel + Start nebeneinander.</summary>
    static void TrainingsDialog(GameObject root)
    {
        foreach (var cr in root.GetComponentsInChildren<OpeningTrainingCreator>(true))
        {
            var huelle = cr.transform.Find("GameObject"); var sq = huelle ? huelle.Find("UI Squircle") : null;
            if (sq == null) continue;
            var hg = huelle.GetComponent<Image>(); if (hg == null) hg = huelle.gameObject.AddComponent<Image>();
            hg.sprite = null; hg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f); hg.raycastTarget = true; EditorUtility.SetDirty(hg);
            SheetVerdrahten(huelle, hg, sq);   // v54: weich einblenden
            const float rand = 48f, hoehe = 560f;
            Setze((RectTransform)sq, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-48, hoehe));
            var g = sq.GetComponent<Graphic>(); if (g) { g.color = new Color(0, 0, 0, 0); EditorUtility.SetDirty(g); }   // UISquircle füllt sein Rect nicht – eigene Fläche darunter
            var fl = sq.Find("Flaeche"); if (fl == null) { var fgo = new GameObject("Flaeche", typeof(RectTransform), typeof(Image)); fgo.transform.SetParent(sq, false); fl = fgo.transform; }
            fl.SetAsFirstSibling(); Setze((RectTransform)fl, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fimg = fl.GetComponent<Image>(); FlaecheSetzen(fimg, 36, EbeneKarte); fimg.raycastTarget = true;
            if (g) { var so = new SerializedObject(g); var rp = so.FindProperty("radius"); if (rp != null) { rp.floatValue = 36f; so.ApplyModifiedPropertiesWithoutUndo(); } }   // war 1000 → Karte oben stark gewölbt
            foreach (var sh in sq.GetComponents<Shadow>()) { sh.enabled = false; EditorUtility.SetDirty(sh); }

            var titel = sq.Find("TrainingText");
            if (titel) { var tt = titel.GetComponent<TMP_Text>(); Setze(tt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(rand, -44), new Vector2(-2 * rand, 60)); Txt(tt, semibold, 40, TextHell, TextAlignmentOptions.MidlineLeft); tt.enableAutoSizing = false; tt.text = "Create training"; EditorUtility.SetDirty(tt); }

            var modeLabel = sq.Find("ModeText");
            if (modeLabel) { var ml = modeLabel.GetComponent<TMP_Text>(); Setze(ml.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(rand, -190), new Vector2(220, 60)); Txt(ml, regular, 30, TextLeise, TextAlignmentOptions.MidlineLeft); ml.enableAutoSizing = false; ml.text = "Mode"; EditorUtility.SetDirty(ml); }

            var modus = sq.Find("ModeButtons");
            if (modus)
            {
                Setze((RectTransform)modus, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-rand, -190), new Vector2(520, 88));
                var h = modus.GetComponent<HorizontalLayoutGroup>();
                if (h) { h.spacing = 8; h.padding = new RectOffset(0, 0, 0, 0); h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true; h.childAlignment = TextAnchor.MiddleCenter; EditorUtility.SetDirty(h); }
                foreach (Transform k in modus)
                {
                    var le = k.GetComponent<LayoutElement>(); if (le == null) le = k.gameObject.AddComponent<LayoutElement>();
                    bool pfeil = k.name == "Left" || k.name == "Right";
                    le.preferredWidth = pfeil ? 88 : 0; le.minWidth = pfeil ? 88 : 0; le.flexibleWidth = pfeil ? 0 : 1; EditorUtility.SetDirty(le);
                    var bi = k.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 16, pfeil ? EbeneKnopf : KarteHell);
                    if (pfeil)
                    {
                        foreach (var tx in k.GetComponentsInChildren<TMP_Text>(true)) { tx.text = ""; EditorUtility.SetDirty(tx); }
                        Icon(IconKind(k, 26), k.name == "Left" ? "chevron_l" : "chevron_r", TextHell);
                    }
                    else foreach (var tx in k.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, semibold, 30, TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; EditorUtility.SetDirty(tx); }
                }
            }

            var tiefe = sq.Find("Depth");
            if (tiefe)
            {
                Setze((RectTransform)tiefe, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -310), new Vector2(-2 * rand, 88));
                var dl = tiefe.Find("DepthText");
                if (dl) { var dt = dl.GetComponent<TMP_Text>(); Setze(dt.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(220, 60)); Txt(dt, regular, 30, TextLeise, TextAlignmentOptions.MidlineLeft); dt.enableAutoSizing = false; dt.text = "Depth"; EditorUtility.SetDirty(dt); }
                var sl = tiefe.Find("DepthSlider");
                if (sl) { var srt = (RectTransform)sl; srt.anchorMin = new Vector2(0, 0.5f); srt.anchorMax = new Vector2(1, 0.5f); srt.pivot = new Vector2(0.5f, 0.5f); srt.offsetMin = new Vector2(200, -24); srt.offsetMax = new Vector2(-150, 24); EditorUtility.SetDirty(srt); TiefeReglerStylen(sl); }
                var inp = tiefe.Find("DepthInputField");
                if (inp)
                {
                    Setze((RectTransform)inp, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(120, 72));
                    var ii = inp.GetComponent<Image>(); if (ii) FlaecheSetzen(ii, 14, EbeneKnopf);
                    foreach (var lt in inp.GetComponentsInChildren<Text>(true)) { if (legacyRegular) lt.font = legacyRegular; lt.fontSize = 30; lt.color = TextHell; lt.alignment = TextAnchor.MiddleCenter; lt.resizeTextForBestFit = false; EditorUtility.SetDirty(lt); }
                    foreach (var tx in inp.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, semibold, 28, TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; EditorUtility.SetDirty(tx); }
                }
            }

            void Knopf(string name, bool haupt, string text)
            {
                var b = sq.Find(name); if (b == null) return;
                var r = (RectTransform)b; r.anchorMin = new Vector2(haupt ? 0.5f : 0, 0); r.anchorMax = new Vector2(haupt ? 1 : 0.5f, 0); r.pivot = new Vector2(0.5f, 0);
                r.offsetMin = new Vector2(haupt ? 8 : rand, 40); r.offsetMax = new Vector2(haupt ? -rand : -8, 40 + 104); EditorUtility.SetDirty(r);
                var bi = b.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 18, haupt ? Gold : EbeneKnopf);
                foreach (var o in b.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                foreach (var tx in b.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, haupt ? extrabold : semibold, 32, haupt ? TextDunkel : TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; tx.text = text; EditorUtility.SetDirty(tx); }
            }
            Knopf("CancelButton", false, "Cancel");
            Knopf("StartButton", true, "Start Training");   // v78: gleiche Schreibweise wie der Knopf in der Aktionsreihe
            {
                // v78: dasselbe ▷-Symbol wie „Start Training“ oben – beide Knöpfe sind sichtbar dieselbe Aktion
                var sb = sq.Find("StartButton");
                if (sb)
                {
                    var ic = IconKind(sb, 0);
                    var irt = (RectTransform)ic.transform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.sizeDelta = new Vector2(30, 30); irt.anchoredPosition = new Vector2(-128, 0);
                    Icon(ic, "icon_start", TextDunkel);
                    foreach (var tx in sb.GetComponentsInChildren<TMP_Text>(true))
                    {
                        var trt = tx.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(40, 0); trt.offsetMax = Vector2.zero; EditorUtility.SetDirty(trt);
                    }
                }
            }
            EditorUtility.SetDirty(sq.gameObject);
        }
    }

    static void SheetVerdrahten(Transform huelle, Image abdunkeln, Transform karte)
    {
        var se = huelle.GetComponent<SheetEinblenden>(); if (se == null) se = huelle.gameObject.AddComponent<SheetEinblenden>();
        se.abdunkeln = abdunkeln; se.karte = (RectTransform)karte; EditorUtility.SetDirty(se);
    }

    /// <summary>v55: Einstellungen als Bottom-Sheet: Titel + „Done“ (BACK lag oberhalb des Bildschirms), Segment-Tabs Ingame/General,
    /// Abschnitts-Label, Zeilen „Label links – Regler rechts“ im Stil des Tiefe-Reglers.</summary>
    static void EinstellungenDialog(GameObject root)
    {
        foreach (var sc in root.GetComponentsInChildren<SettingsController>(true))
        {
            var huelle = sc.transform.Find("GameObject"); var sq = huelle ? huelle.Find("UI Squircle") : null;
            if (sq == null) continue;
            var hg = huelle.GetComponent<Image>(); if (hg) { hg.sprite = null; hg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f); hg.raycastTarget = true; EditorUtility.SetDirty(hg); }
            const float rand = 48f, hoehe = 470f, unten = 24f;   // 09.12.: ohne Tabs, nur Arrows + Sound
            Setze((RectTransform)sq, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, unten), new Vector2(-48, hoehe));
            var g = sq.GetComponent<Graphic>(); if (g) { g.color = new Color(0, 0, 0, 0); EditorUtility.SetDirty(g); var so = new SerializedObject(g); var rp = so.FindProperty("radius"); if (rp != null) { rp.floatValue = 36f; so.ApplyModifiedPropertiesWithoutUndo(); } }
            foreach (var sh in sq.GetComponents<Shadow>()) { sh.enabled = false; EditorUtility.SetDirty(sh); }
            var fl = sq.Find("Flaeche"); if (fl == null) { var fgo = new GameObject("Flaeche", typeof(RectTransform), typeof(Image)); fgo.transform.SetParent(sq, false); fl = fgo.transform; }
            fl.SetAsFirstSibling(); Setze((RectTransform)fl, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fimg = fl.GetComponent<Image>(); FlaecheSetzen(fimg, 36, EbeneKarte); fimg.raycastTarget = true;
            if (hg) SheetVerdrahten(huelle, hg, sq);

            var kopf = sq.Find("HeaderText");
            if (kopf) { var kt = kopf.GetComponent<TMP_Text>(); Setze(kt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(rand, -44), new Vector2(-2 * rand - 180, 60)); Txt(kt, semibold, 40, TextHell, TextAlignmentOptions.MidlineLeft); kt.enableAutoSizing = false; kt.text = "Settings"; EditorUtility.SetDirty(kt); }

            // BACK → „Done“ oben rechts auf der Karte (Hülle ist bildschirmfüllend, Karte unten verankert)
            var zurueck = huelle.Find("GoBackButton");
            if (zurueck)
            {
                Setze((RectTransform)zurueck, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-(24 + rand - 8), unten + hoehe - 36), new Vector2(140, 64));
                var bi = zurueck.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 16, EbeneKnopf);
                foreach (var o in zurueck.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                foreach (var tx in zurueck.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, semibold, 28, TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; tx.text = "Done"; EditorUtility.SetDirty(tx); }
            }

            // Segment-Tabs
            var tabs = sq.Find("Buttons"); Image segA = null, segB = null; TMP_Text txA = null, txB = null;
            if (tabs)
            {
                Setze((RectTransform)tabs, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(-2 * rand, 80));
                var spur = tabs.GetComponent<Image>(); if (spur == null) spur = tabs.gameObject.AddComponent<Image>();
                FlaecheSetzen(spur, 20, EbeneKnopf); spur.raycastTarget = false;
                var h = tabs.GetComponent<HorizontalLayoutGroup>();
                if (h) { h.spacing = 0; h.padding = new RectOffset(6, 6, 6, 6); h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true; EditorUtility.SetDirty(h); }
                foreach (Transform k in tabs)
                {
                    var bi = k.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 16, KarteHell);
                    var bt = k.GetComponent<Button>(); if (bt) { bt.transition = Selectable.Transition.None; EditorUtility.SetDirty(bt); }
                    foreach (var o in k.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                    var tx = k.GetComponentInChildren<TMP_Text>(true);
                    if (tx) { Txt(tx, semibold, 28, TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; EditorUtility.SetDirty(tx); }
                    if (k.name.StartsWith("InGame")) { segA = bi; txA = tx; } else { segB = bi; txB = tx; }
                }
            }

            void Bereich(string name, string abschnitt, string[] zeilenText, string[] zeilenRegler, string[] titel, float oben)
            {
                var p = sq.Find(name); if (p == null) return;
                Zeigen(p, true);
                var prt = (RectTransform)p; prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.pivot = new Vector2(0.5f, 1f); prt.offsetMin = new Vector2(0, 40); prt.offsetMax = new Vector2(0, oben); EditorUtility.SetDirty(prt);
                var ab = p.Find("StockFishText");
                if (ab) { var at = ab.GetComponent<TMP_Text>(); Setze(at.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(rand, -10), new Vector2(400, 28)); Txt(at, semibold, 20, TextLeise, TextAlignmentOptions.MidlineLeft); at.enableAutoSizing = false; at.characterSpacing = 12; at.text = abschnitt; EditorUtility.SetDirty(at); }
                for (int i = 0; i < zeilenText.Length; i++)
                {
                    float y = -58 - i * 100;
                    var lt = p.Find(zeilenText[i]);
                    if (lt) { var t = lt.GetComponent<TMP_Text>(); Setze(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(rand, y), new Vector2(300, 64)); Txt(t, regular, 32, TextHell, TextAlignmentOptions.MidlineLeft); t.enableAutoSizing = false; t.text = titel[i]; EditorUtility.SetDirty(t); }
                    var rc = p.Find(zeilenRegler[i]);
                    if (rc)
                    {
                        Setze((RectTransform)rc, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-rand, y), new Vector2(560, 64));
                        var sl = rc.Find("Slider");
                        if (sl) { var srt = (RectTransform)sl; srt.anchorMin = new Vector2(0, 0.5f); srt.anchorMax = new Vector2(1, 0.5f); srt.pivot = new Vector2(0.5f, 0.5f); srt.anchoredPosition = Vector2.zero; srt.sizeDelta = new Vector2(0, 48); EditorUtility.SetDirty(srt); TiefeReglerStylen(sl); }
                    }
                }
            }
            // 09.12. (User): Strength (ohne Wirkung) und Music (es gibt keine Musik) entfernt. Mit je nur einer Zeile brauchen
            // ENGINE und AUDIO keine Tabs mehr → beide Bereiche untereinander, Tab-Leiste ausgeblendet.
            Bereich("InGameSettings", "ENGINE", new[] { "ArrowCountText" }, new[] { "ArrowCount" }, new[] { "Arrows" }, -128);
            Bereich("GeneralSettings", "AUDIO", new[] { "SoundText" }, new[] { "Sound" }, new[] { "Sound" }, -268);
            foreach (var weg in new[] { "InGameSettings/StrengthText", "InGameSettings/StockFishStrength", "GeneralSettings/MusicText", "GeneralSettings/Music" }) Zeigen(sq.Find(weg), false);
            Zeigen(tabs, false);

            var ig = sq.Find("InGameSettings");
            if (tabs && ig)
            {
                var ta = tabs.GetComponent<TabAnzeige>(); if (ta == null) ta = tabs.gameObject.AddComponent<TabAnzeige>();
                ta.panelA = ig.gameObject; ta.segmentA = segA; ta.segmentB = segB; ta.textA = txA; ta.textB = txB;
                ta.aktivFlaeche = Hex("4A3A2C"); ta.aktivText = TextHell; ta.leiseText = TextLeise; EditorUtility.SetDirty(ta);
            }
            EditorUtility.SetDirty(sq.gameObject);
        }
    }

    /// <summary>v56: Löschmodus als Karte unten (über Navigation + DB-Karte, Brett bleibt frei): Titel, Hinweis/Logik-Text,
    /// Cancel + Remove nebeneinander statt losem Zurück-Kasten und Comic-Mülleimer. Koordinaten: OpeningDelete-Mitte = Bildschirm (540, 1010).</summary>
    static void LoeschModus(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "DeleteOverlay" || t.Find("OpeningDelete") == null) continue;
            var od = t.Find("OpeningDelete");
            var hg = t.GetComponent<Image>(); if (hg) { hg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f); EditorUtility.SetDirty(hg); }
            // v63: Schleier reichte nur über den Inhaltsbereich – Kopfleiste (Zurück, Pillen, Zahnrad) und Seitenränder blieben hell.
            // Ränder als reine Optik ergänzen (raycastTarget aus: Tipps verhalten sich wie vorher).
            void Rand(string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
            {
                var r = t.Find(name); if (r == null) { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); r = go.transform; }
                r.SetSiblingIndex(0);
                var rt = (RectTransform)r; rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
                var ri = r.GetComponent<Image>(); ri.sprite = null; ri.color = hg ? hg.color : new Color(0.04f, 0.03f, 0.02f, 0.72f); ri.raycastTarget = false;
                EditorUtility.SetDirty(ri); EditorUtility.SetDirty(rt);
            }
            Rand("SchleierOben", new Vector2(0, 1), new Vector2(1, 1), new Vector2(-80, 0), new Vector2(80, 400));
            Rand("SchleierLinks", new Vector2(0, 0), new Vector2(0, 1), new Vector2(-80, -80), new Vector2(0, 0));
            Rand("SchleierRechts", new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, -80), new Vector2(80, 0));
            Rand("SchleierUnten", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, -80), new Vector2(0, 0));
            const float mitteY = 1010f, links = 24f + 48f - 540f, rechts = 1056f - 48f - 540f;
            float Y(float bildschirmY) => mitteY - bildschirmY;

            var karte = od.Find("Karte"); if (karte == null) { var go = new GameObject("Karte", typeof(RectTransform), typeof(Image)); go.transform.SetParent(od, false); karte = go.transform; }
            karte.SetAsFirstSibling();
            Setze((RectTransform)karte, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, Y(1524)), new Vector2(1032, 356));
            var ki = karte.GetComponent<Image>(); FlaecheSetzen(ki, 36, EbeneKarte); ki.raycastTarget = true;

            var titel = TextKind(od, "Titel");
            Setze(titel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(links, Y(1562)), new Vector2(800, 56));
            Txt(titel, semibold, 40, TextHell, TextAlignmentOptions.MidlineLeft); titel.enableAutoSizing = false; titel.text = "Remove a move"; EditorUtility.SetDirty(titel);

            var hinweis = TextKind(od, "Hinweis");
            Setze(hinweis.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(links, Y(1630)), new Vector2(rechts - links, 90));
            Txt(hinweis, regular, 30, TextLeise, TextAlignmentOptions.TopLeft, true); hinweis.enableAutoSizing = false;
            hinweis.text = "Tap a green arrow on the board to pick the move – it and everything after it will be removed."; EditorUtility.SetDirty(hinweis);

            var dt = od.Find("DeleteText"); TMP_Text logikText = null;
            if (dt) { logikText = dt.GetComponent<TMP_Text>(); Setze(logikText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(links, Y(1630)), new Vector2(rechts - links, 90)); Txt(logikText, semibold, 32, TextHell, TextAlignmentOptions.TopLeft, true); logikText.enableAutoSizing = false; EditorUtility.SetDirty(logikText); }

            TMP_Text KnopfText(Transform b, string text, Color farbe, TMP_FontAsset f)
            {
                var tx = TextKind(b, "Text"); Setze(tx.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Txt(tx, f, 32, farbe, TextAlignmentOptions.Center); tx.enableAutoSizing = false; tx.text = text; EditorUtility.SetDirty(tx); return tx;
            }
            float breite = (rechts - links - 16) / 2f;
            var cancel = od.Find("OpeningDeleteBackButton");
            if (cancel)
            {
                Setze((RectTransform)cancel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(links, Y(1840)), new Vector2(breite, 100));
                var bi = cancel.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 18, EbeneKnopf);
                foreach (var o in cancel.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                var pfeil = cancel.Find("Image"); if (pfeil) { pfeil.gameObject.SetActive(false); EditorUtility.SetDirty(pfeil.gameObject); }
                KnopfText(cancel, "Cancel", TextHell, semibold);
            }
            var weg = od.Find("FinalDeleteButton"); Graphic[] blass = null;
            if (weg)
            {
                Setze((RectTransform)weg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1, 0), new Vector2(rechts, Y(1840)), new Vector2(breite, 100));
                var bi = weg.GetComponent<Image>(); if (bi) { FlaecheSetzen(bi, 18, Hex("E84A3A")); bi.preserveAspect = false; }
                foreach (var o in weg.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                var wt = KnopfText(weg, "Remove", TextHell, extrabold);
                blass = new Graphic[] { bi, wt };
            }
            var lh = od.GetComponent<LoeschHinweis>(); if (lh == null) lh = od.gameObject.AddComponent<LoeschHinweis>();
            lh.quelle = logikText; lh.hinweis = hinweis; lh.blass = blass;
            if (t.parent) { var brett = t.parent.Find("ChessBoard (Main)"); lh.pfeile = brett ? brett.GetComponentInChildren<UIArrow>(true) : null; }   // v64
            EditorUtility.SetDirty(lh);
            EditorUtility.SetDirty(od.gameObject);
        }
    }

    /// <summary>v53: Ergebnis nach dem Training als Bottom-Sheet wie „Create training“: Titel, große Gold-Prozentzahl,
    /// Zeile LINES / CORRECT / MISSED / TIME mit leisen Labels, Restart + Continue nebeneinander.</summary>
    static void ErgebnisDialog(GameObject root)
    {
        foreach (var rc in root.GetComponentsInChildren<OpeningResultController>(true))
        {
            var huelle = rc.transform.Find("GameObject"); var sq = huelle ? huelle.Find("ShowOpeningResult") : null;
            if (sq == null) continue;
            var hg = huelle.GetComponent<Image>(); if (hg) { hg.sprite = null; hg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f); EditorUtility.SetDirty(hg); }
            SheetVerdrahten(huelle, hg, sq);   // v54: weich einblenden
            const float rand = 48f, hoehe = 600f;
            Setze((RectTransform)sq, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-48, hoehe));
            var g = sq.GetComponent<Graphic>(); if (g) { g.color = new Color(0, 0, 0, 0); EditorUtility.SetDirty(g); var so = new SerializedObject(g); var rp = so.FindProperty("radius"); if (rp != null) { rp.floatValue = 36f; so.ApplyModifiedPropertiesWithoutUndo(); } }
            foreach (var sh in sq.GetComponents<Shadow>()) { sh.enabled = false; EditorUtility.SetDirty(sh); }
            var fl = sq.Find("Flaeche"); if (fl == null) { var fgo = new GameObject("Flaeche", typeof(RectTransform), typeof(Image)); fgo.transform.SetParent(sq, false); fl = fgo.transform; }
            fl.SetAsFirstSibling(); Setze((RectTransform)fl, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fimg = fl.GetComponent<Image>(); FlaecheSetzen(fimg, 36, EbeneKarte); fimg.raycastTarget = true;

            void Text(Transform t, Vector2 pos, Vector2 size, TMP_FontAsset f, float gr, Color farbe, string text = null)
            {
                if (t == null) return; var tx = t.GetComponent<TMP_Text>();
                Setze(tx.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, size);
                Txt(tx, f, gr, farbe, TextAlignmentOptions.MidlineLeft); tx.enableAutoSizing = false; tx.textWrappingMode = TextWrappingModes.NoWrap;
                if (text != null) tx.text = text; EditorUtility.SetDirty(tx);
            }
            void Label(string name, Vector2 pos, string text)
            {
                var l = TextKind(sq, name); Setze(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(230, 28));
                Txt(l, semibold, 20, TextLeise, TextAlignmentOptions.MidlineLeft); l.enableAutoSizing = false; l.characterSpacing = 12; l.text = text; EditorUtility.SetDirty(l);
            }
            Text(sq.Find("ResultText"), new Vector2(rand, -44), new Vector2(700, 60), semibold, 40, TextHell, "Training complete");
            Label("AccuracyLabel", new Vector2(rand, -132), "ACCURACY");
            Text(sq.Find("Percentage"), new Vector2(rand - 4, -160), new Vector2(500, 110), extrabold, 96, Gold);
            float spalte = (1080f - 48f - 2 * rand) / 4f;
            string[] namen = { "AllLines", "RightLines", "WrongLines", "Time" }, labels = { "LINES", "CORRECT", "MISSED", "TIME" };
            for (int i = 0; i < 4; i++)
            {
                float x = rand + i * spalte;
                Label("Label" + namen[i], new Vector2(x, -306), labels[i]);
                Text(sq.Find(namen[i]), new Vector2(x, -338), new Vector2(spalte - 12, 60), semibold, 44, TextHell);
            }
            foreach (var bild in new[] { "RightLines/RightImage", "WrongLines/WrongImage" }) { var b = sq.Find(bild); if (b) { b.gameObject.SetActive(false); EditorUtility.SetDirty(b.gameObject); } }   // große Haken/X-Bilder → Labels sagen es leiser

            void Knopf(string name, bool haupt, string text)
            {
                var b = sq.Find(name); if (b == null) return;
                var r = (RectTransform)b; r.anchorMin = new Vector2(haupt ? 0.5f : 0, 0); r.anchorMax = new Vector2(haupt ? 1 : 0.5f, 0); r.pivot = new Vector2(0.5f, 0);
                r.offsetMin = new Vector2(haupt ? 8 : rand, 40); r.offsetMax = new Vector2(haupt ? -rand : -8, 40 + 104); EditorUtility.SetDirty(r);
                var bi = b.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 18, haupt ? Gold : EbeneKnopf);
                foreach (var o in b.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                foreach (var tx in b.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, haupt ? extrabold : semibold, 32, haupt ? TextDunkel : TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; tx.text = text; EditorUtility.SetDirty(tx); }
            }
            Knopf("RestartButton", false, "Restart");
            Knopf("ContinueButton", true, "Continue");
            EditorUtility.SetDirty(sq.gameObject);
        }
    }

    /// <summary>v47: Kopf der Trainingsansicht – Zeile 1: Abort links (Fläche), Zeit rechts; über dem Brett: leises Label + Eröffnungsname (vorher 128 pt, abgeschnitten, über dem Brett).</summary>
    static void TrainingsKopf(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Top" || t.parent == null || t.parent.name != "Content" || t.Find("OpeningName") == null) continue;
            Setze((RectTransform)t, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(27, 0), new Vector2(-54, 400));   // v80: mittig wie Brett + Karte (Kante = Felder-Kante 52 px); v52: rechte Kante bündig mit den Feldern (wie links), nicht mit dem äußeren Rahmen
            var ab = t.Find("AbbortButton");
            if (ab)
            {
                Setze((RectTransform)ab, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -8), new Vector2(170, 76));
                var bi = ab.GetComponent<Image>(); if (bi) FlaecheSetzen(bi, 16, EbeneKnopf);
                foreach (var o in ab.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                foreach (var tx in ab.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, semibold, 28, TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; EditorUtility.SetDirty(tx); }
            }
            var zeit = t.Find("Time");
            if (zeit) { var zt = zeit.GetComponent<TMP_Text>(); Setze(zt.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -8), new Vector2(220, 76)); Txt(zt, semibold, 40, TextHell, TextAlignmentOptions.MidlineRight); zt.enableAutoSizing = false; zt.text = "00:00"; EditorUtility.SetDirty(zt); }
            var label = TextKind(t, "TrainingLabel");
            Setze(label.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, -262), new Vector2(0, 30));
            Txt(label, semibold, 22, TextLeise, TextAlignmentOptions.MidlineLeft); label.characterSpacing = 12; label.text = "OPENING TRAINING"; EditorUtility.SetDirty(label);
            var name = t.Find("OpeningName");
            if (name)
            {
                var nt = name.GetComponent<TMP_Text>();
                Setze(nt.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, -294), new Vector2(0, 66));
                Txt(nt, semibold, 46, TextHell, TextAlignmentOptions.MidlineLeft);
                nt.enableAutoSizing = true; nt.fontSizeMin = 30; nt.fontSizeMax = 46; nt.textWrappingMode = TextWrappingModes.NoWrap; nt.overflowMode = TextOverflowModes.Ellipsis; EditorUtility.SetDirty(nt);
            }
            EditorUtility.SetDirty(t.gameObject);
        }
    }

    /// <summary>v48: Bereich unter dem Trainingsbrett als Statistik-Karte – LINES / ACCURACY mit leisen Labels, Hide klein oben rechts, schmaler Gold-Fortschritt an der Unterkante.</summary>
    static void TrainingsUnten(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Bot" || t.Find("ProgressBar") == null || t.Find("TotalNumber") == null) continue;
            // v79: mittig statt links angeschlagen (die 54 px rechts waren für einen Eval-Balken gedacht, den es im Training nicht gibt)
            Setze((RectTransform)t, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(27, -1430), new Vector2(-54, 200));
            var tb = t.parent ? t.parent.Find("ChessBoard (Training)") as RectTransform : null;
            if (tb) { tb.anchoredPosition = new Vector2(tb.sizeDelta.x * (tb.pivot.x - 0.5f), tb.anchoredPosition.y); EditorUtility.SetDirty(tb); }   // Brettmitte = Ankermitte
            var fl = t.Find("Flaeche"); if (fl == null) { var go = new GameObject("Flaeche", typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); fl = go.transform; }
            fl.SetAsFirstSibling(); Setze((RectTransform)fl, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fi = fl.GetComponent<Image>(); FlaecheSetzen(fi, 22, EbeneKarte); fi.raycastTarget = false;

            void Label(string name, float x, string text)
            {
                var l = TextKind(t, name); Setze(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -26), new Vector2(220, 28));
                Txt(l, semibold, 20, TextLeise, TextAlignmentOptions.MidlineLeft); l.enableAutoSizing = false; l.characterSpacing = 12; l.text = text; EditorUtility.SetDirty(l);
            }
            void Zahl(string name, float x)
            {
                var z = t.Find(name); if (z == null) return; var zt = z.GetComponent<TMP_Text>();
                Setze(zt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -58), new Vector2(220, 70));
                Txt(zt, semibold, 52, TextHell, TextAlignmentOptions.MidlineLeft); zt.enableAutoSizing = false; zt.textWrappingMode = TextWrappingModes.NoWrap; EditorUtility.SetDirty(zt);
            }
            Label("LinesLabel", 32, "LINES"); Zahl("TotalNumber", 32);
            Label("AccuracyLabel", 280, "ACCURACY"); Zahl("PercentNumber", 280);

            var hide = t.Find("HideButton");
            Zeigen(hide, !V1NurOpenings);   // 09.12.: Button hat keine Funktion → in v1 ausgeblendet
            if (hide)
            {
                Setze((RectTransform)hide, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -40), new Vector2(130, 64));
                var hi = hide.GetComponent<Image>(); if (hi) FlaecheSetzen(hi, 16, EbeneKnopf);
                foreach (var o in hide.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                foreach (var tx in hide.GetComponentsInChildren<TMP_Text>(true)) { Txt(tx, semibold, 24, TextHell, TextAlignmentOptions.Center); tx.enableAutoSizing = false; EditorUtility.SetDirty(tx); }
            }

            var pb = t.Find("ProgressBar");
            var pr = (RectTransform)pb; pr.anchorMin = new Vector2(0, 0); pr.anchorMax = new Vector2(1, 0); pr.pivot = new Vector2(0.5f, 0);
            pr.offsetMin = new Vector2(32, 30); pr.offsetMax = new Vector2(-32, 44); EditorUtility.SetDirty(pr);
            var s = pb.GetComponent<Slider>(); if (s) { s.interactable = false; s.transition = Selectable.Transition.None; EditorUtility.SetDirty(s); }   // reine Anzeige
            var bg = pb.Find("Background");
            if (bg) { Setze((RectTransform)bg, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); FlaecheSetzen(bg.GetComponent<Image>(), 7, BadgeDunkel); }
            var fa = pb.Find("Fill Area");
            if (fa)
            {
                var r = (RectTransform)fa; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; EditorUtility.SetDirty(r);
                var fill = fa.Find("Fill");
                if (fill) { var fr = (RectTransform)fill; fr.offsetMin = new Vector2(0, 0); fr.offsetMax = new Vector2(0, 0); FlaecheSetzen(fill.GetComponent<Image>(), 7, Gold); EditorUtility.SetDirty(fr); }
            }
            EditorUtility.SetDirty(t.gameObject);
        }
    }

    /// <summary>v46: Tiefe-Regler im Training-Dialog – sichtbare 12-px-Spur, Goldfüllung bis zur Knopfmitte, 44-px-Knopf mit Schatten.</summary>
    static void TiefeReglerStylen(Transform sl)
    {
        const float knopf = 44f, spur = 12f, h = knopf / 2f;
        var bg = sl.Find("Background");
        if (bg) { Setze((RectTransform)bg, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, spur)); FlaecheSetzen(bg.GetComponent<Image>(), spur / 2, BadgeDunkel); }
        var fa = sl.Find("Fill Area");
        if (fa)
        {
            var r = (RectTransform)fa; r.anchorMin = new Vector2(0, 0.5f); r.anchorMax = new Vector2(1, 0.5f); r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(h, -spur / 2); r.offsetMax = new Vector2(-h, spur / 2); EditorUtility.SetDirty(r);
            var fill = fa.Find("Fill");
            if (fill) { var fr = (RectTransform)fill; fr.offsetMin = new Vector2(-h, 0); fr.offsetMax = new Vector2(0, 0); fr.sizeDelta = new Vector2(fr.sizeDelta.x, 0); FlaecheSetzen(fill.GetComponent<Image>(), spur / 2, Gold); EditorUtility.SetDirty(fr); }
        }
        var ha = sl.Find("Handle Slide Area");
        if (ha)
        {
            var r = (RectTransform)ha; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(h, 0); r.offsetMax = new Vector2(-h, 0); EditorUtility.SetDirty(r);
            var hd = ha.Find("Handle");
            if (hd)
            {
                var hr = (RectTransform)hd; hr.sizeDelta = new Vector2(knopf, 0); hr.offsetMin = new Vector2(hr.offsetMin.x, (48 - knopf) / 2); hr.offsetMax = new Vector2(hr.offsetMax.x, -(48 - knopf) / 2); EditorUtility.SetDirty(hr);
                var hi = hd.GetComponent<Image>(); hi.sprite = kreis; hi.type = Image.Type.Simple; hi.preserveAspect = true; hi.color = TextHell; EditorUtility.SetDirty(hi);
                var sh = hd.GetComponent<Shadow>(); if (sh == null) sh = hd.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(0, -3); sh.enabled = true; EditorUtility.SetDirty(sh);
            }
        }
    }

    static TMP_Text TextKind(Transform eltern, string name)
    {
        var t = eltern.Find(name);
        if (t == null) { var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(eltern, false); t = go.transform; }
        var tx = t.GetComponent<TMP_Text>(); tx.raycastTarget = false; return tx;
    }

    /// <summary>08.12.: Figuren, Zug-Animation/Töne, Druck-Effekt der Buttons, Einblenden der Engine-Zeilen.</summary>
    static void BrettTeile(GameObject root)
    {
        foreach (var b in root.GetComponentsInChildren<Board>(true))
        {
            if (videoFiguren) { var so = new SerializedObject(b); so.FindProperty("pieceSet").objectReferenceValue = videoFiguren; so.ApplyModifiedPropertiesWithoutUndo(); }
            // v35: Schach-Anzeige (roter Schein unter dem König im Schach)
            var sa = b.GetComponent<SchachAnzeige>(); if (sa == null) sa = b.gameObject.AddComponent<SchachAnzeige>();
            sa.board = b; sa.schein = SchachScheinErzeugen(); sa.farbe = new Color32(0xE8, 0x4A, 0x3A, 0xFF); EditorUtility.SetDirty(sa);
            // v50: Feedback bei falschem Zug im Training (roter Blitz aufs Zielfeld + Kopfschütteln der Figur)
            var fz = b.GetComponent<FehlZugAnzeige>(); if (fz == null) fz = b.gameObject.AddComponent<FehlZugAnzeige>();
            fz.board = b; fz.blitzDauer = 0.9f; fz.schuettelVerzoegerung = 0.5f; EditorUtility.SetDirty(fz);   // v51: Blitz hält, bis die Figur zurückgeglitten ist
            // v43: Umwandlungs-Auswahl (Abdunkeln + helle Kacheln)
            var ua = b.GetComponent<UmwandlungsAnzeige>(); if (ua == null) ua = b.gameObject.AddComponent<UmwandlungsAnzeige>();
            ua.board = b; ua.kreis = kreis; EditorUtility.SetDirty(ua);
        }
        foreach (var a in root.GetComponentsInChildren<AnimationHandler>(true))
        { a.duration = 0.26f; a.anheben = 0.18f; a.zugTon = tonZug; a.schlagTon = tonSchlag; a.rochadeTon = tonRochade; a.lautstaerke = 0.8f;
          a.schachTon = Ton("check"); a.falschTon = Ton("wrong"); a.linieFertigTon = Ton("line_done"); a.trainingFertigTon = Ton("training_done");   // 11.12.: earshot (CC0)
          EditorUtility.SetDirty(a); }
        foreach (var b in root.GetComponentsInChildren<Selectable>(true))
        {
            if (b is Slider || b is Scrollbar || b is InputField || b is Dropdown) continue;
            if (b.GetComponent<Field>()) continue;   // Felder nicht (Brett soll ruhig bleiben)
            if (!b.GetComponent<DrueckEffekt>()) b.gameObject.AddComponent<DrueckEffekt>();
            // v30: Druckfarbe – Standard (×0,78) machte Gold matschig und dunkle Knöpfe unsichtbar. Mit Multiplikator 1,25:
            // normal 0,8×1,25 = 1; helle Flächen gedrückt ×0,9 (bleibt Gold), dunkle Flächen gedrückt ×1,25 (heller = sichtbar).
            if (b.transition == Selectable.Transition.ColorTint && b.targetGraphic != null)
            {
                Color.RGBToHSV(b.targetGraphic.color, out _, out _, out float hell);
                var cb = b.colors;
                var n = new Color(0.8f, 0.8f, 0.8f, 1f);
                cb.normalColor = n; cb.highlightedColor = n; cb.selectedColor = n;
                cb.pressedColor = hell > 0.6f ? new Color(0.72f, 0.72f, 0.72f, 1f) : Color.white;
                cb.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.45f);
                cb.colorMultiplier = 1.25f; cb.fadeDuration = 0.08f;
                b.colors = cb; EditorUtility.SetDirty(b);
            }
        }
        foreach (var z in root.GetComponentsInChildren<OpeningLineController>(true))
        {   // 08.12. spät: Datenbank-Zeilen blenden gestaffelt ein, wenn sie erscheinen
            var e = z.GetComponent<Einblenden>(); if (e == null) e = z.gameObject.AddComponent<Einblenden>();
            e.dauer = 0.22f; e.startSkala = 0.98f; e.staffelung = 0.04f; e.basisSkala = Vector3.one; EditorUtility.SetDirty(e);
        }
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("StockFishLine") && t.Find("Text (Legacy)") is Transform z && !z.GetComponent<TextWechselBlende>())
                z.gameObject.AddComponent<TextWechselBlende>();
    }

    /// <summary>Brettansicht nach der KI-Referenz (08.12.): Kopfzeile, Engine-Zeilen, Aktions-Buttons, abgerundetes Brett, Navigation, Datenbank-Karte.</summary>
    static void BrettAnsicht(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == null) continue;   // z. B. ein in dieser Schleife entfernter „AkzentRand“
            var img = t.GetComponent<Image>();
            if (t.GetComponent<OpeningLineController>()) DbZeile(t);
            switch (t.name)
            {
                case "BackButton":
                    if (t.GetComponent<Button>()) { Icon(img, "pfeil_zurueck", TextHell); ((RectTransform)t).sizeDelta = new Vector2(72, 72); }
                    else if (img)
                    {
                        img.color = new Color(0, 0, 0, 0); foreach (var s in t.GetComponents<Shadow>()) s.enabled = false; EditorUtility.SetDirty(img);
                        KopfLayoutAus(t);
                        Setze((RectTransform)t, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(BoardRootScaler.KopfZeile, BoardRootScaler.KopfZeile));
                    }
                    break;
                case "SettingsButton":
                    Icon(img, "zahnrad", TextHell);
                    if (t.parent && t.parent.name == "TopBar")
                    { KopfLayoutAus(t); Setze((RectTransform)t, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(60, 60)); }
                    break;
                case "TopBar":
                    // Kopfzeile: links Zurück, rechts Zahnrad, davor die Schalter als Pillen – feste Anker statt HLG/AspectRatioFitter
                    { var h = t.GetComponent<HorizontalLayoutGroup>(); if (h) { h.enabled = false; EditorUtility.SetDirty(h); } }
                    { var le = t.GetComponent<LayoutElement>(); if (le) { le.preferredHeight = BoardRootScaler.KopfZeile; le.flexibleHeight = 0; EditorUtility.SetDirty(le); } }
                    break;
                case "Top":
                    { var v = t.GetComponent<VerticalLayoutGroup>(); if (v && t.Find("EningeTexts")) { v.spacing = BoardRootScaler.TopAbstand; v.childForceExpandHeight = false; v.childControlHeight = true; EditorUtility.SetDirty(v); } }
                    break;
                case "EningeTexts":
                    { var le = t.GetComponent<LayoutElement>(); if (le) { le.preferredHeight = 3 * BoardRootScaler.EngineZeile + 2 * BoardRootScaler.EngineAbstand; le.flexibleHeight = 0; EditorUtility.SetDirty(le); } }
                    { var v = t.GetComponentInChildren<VerticalLayoutGroup>(true); if (v) { v.spacing = BoardRootScaler.EngineAbstand; EditorUtility.SetDirty(v); } }
                    break;
                case "OpeningButtons":
                    { var le = t.GetComponent<LayoutElement>(); if (le) { le.preferredHeight = BoardRootScaler.AktionsZeile; le.flexibleHeight = 0; EditorUtility.SetDirty(le); } }
                    { var h = t.GetComponent<HorizontalLayoutGroup>(); if (h) { h.padding = new RectOffset(0, 0, 4, 4); h.spacing = 16; EditorUtility.SetDirty(h); } }
                    break;
                case "ControllButtons":
                    if (t.parent && t.parent.name == "TopBar")
                    {
                        KopfLayoutAus(t);
                        // 08.12.: mittig in der Kopfzeile (wie im Referenzbild)
                        Setze((RectTransform)t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340 + 12 + 230, 60));
                        var inner = t.Find("GameObject"); if (inner) Setze((RectTransform)inner, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    }
                    break;
                case "StartButton":
                case "SaveButton":
                case "DeleteButton":
                    // 08.12. spät (v13): Aktionsreihe als klare Komposition – breiter Gold-Hauptbutton „Start Training“ links,
                    // Speichern und Löschen als quadratische, randlose Kacheln rechts (statt drei Icons allein am rechten Rand)
                    if (t.parent && t.parent.name == "OpeningButtons" && img)
                    {
                        bool haupt = t.name == "StartButton";
                        img.preserveAspect = false; AkzentRand(img, 16, false);
                        if (haupt) FlaecheSetzen(img, 16, Gold); else FlaecheSetzen(img, 16, EbeneKnopf);
                        var arf = t.GetComponent<AspectRatioFitter>(); if (arf) { arf.enabled = false; EditorUtility.SetDirty(arf); }
                        var le = t.GetComponent<LayoutElement>(); if (le == null) le = t.gameObject.AddComponent<LayoutElement>();
                        float kachel = BoardRootScaler.AktionsZeile - 8;
                        float startBreite = 330;   // v18: Start fest breit, links davon der Eröffnungsname (flexibel)
                        le.minWidth = haupt ? startBreite : kachel; le.preferredWidth = haupt ? startBreite : kachel; le.flexibleWidth = 0; EditorUtility.SetDirty(le);
                        t.SetSiblingIndex(haupt ? 1 : t.name == "SaveButton" ? 2 : 3);
                        if (haupt) NamensBlock(t.parent);
                        var h = t.parent.GetComponent<HorizontalLayoutGroup>();
                        if (h) { h.childAlignment = TextAnchor.MiddleLeft; h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true; h.childForceExpandHeight = true; h.spacing = 14; EditorUtility.SetDirty(h); }
                        var ic = IconKind(t, 0);
                        var irt = (RectTransform)ic.transform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                        irt.sizeDelta = haupt ? new Vector2(30, 30) : new Vector2(38, 38); irt.anchoredPosition = haupt ? new Vector2(-118, 0) : Vector2.zero;
                        Icon(ic, haupt ? "icon_start" : t.name == "SaveButton" ? "icon_speichern" : "icon_loeschen", haupt ? TextDunkel : t.name == "DeleteButton" ? TextLeise : TextHell);
                        foreach (var tx in t.GetComponentsInChildren<TMP_Text>(true)) { if (tx.name == "Label") continue; tx.text = ""; EditorUtility.SetDirty(tx); }
                        if (haupt)
                        {
                            var lb = TextKind(t, "Label");
                            Setze(lb.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(250, 60));
                            Txt(lb, extrabold, 30, TextDunkel, TextAlignmentOptions.Center); lb.characterSpacing = -0.5f; lb.text = "Start Training"; EditorUtility.SetDirty(lb);
                        }
                        foreach (var o in t.GetComponents<Shadow>()) { o.enabled = false; EditorUtility.SetDirty(o); }
                        if (t.name == "SaveButton")
                        {
                            // v71: ✓ golden, wenn die gespielte Linie neu ist (sonst tritt es zurück) – nur Anzeige
                            var ln = t.GetComponent<LinieNeu>(); if (ln == null) ln = t.gameObject.AddComponent<LinieNeu>();
                            ln.kachel = img; ln.symbol = ic; EditorUtility.SetDirty(ln);
                        }
                    }
                    break;
                case "StockFishToggle":
                case "OpeningControllerToggle":
                    // Schalter als Pille (Referenz): dunkel mit Rand; an = grüner Rand + leicht grüne Fläche.
                    // Stockfish: Punkt links (grau/grün), Text "Stockfish 17 · 3 Lines" (setzt StockFishController). Opening DB: Buch-Icon.
                    {
                        bool links = t.name == "StockFishToggle";
                        float breite = links ? 340 : 230;
                        Setze((RectTransform)t, new Vector2(links ? 0 : 1, 0), new Vector2(links ? 0 : 1, 1), new Vector2(links ? 0 : 1, 0.5f), Vector2.zero, new Vector2(breite, 0));
                        var bg = t.Find("Background");
                        if (bg)
                        {
                            Setze((RectTransform)bg, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                            FlaecheSetzen(bg.GetComponent<Image>(), 16, EbeneKnopf);
                            var ck = bg.Find("Checkmark");
                            if (ck)
                            {
                                Setze((RectTransform)ck, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                                var ci = ck.GetComponent<Image>(); ci.sprite = ring; ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = 28f / 16f; ci.color = new Color(Gold.r, Gold.g, Gold.b, 0.38f);   /* v32: An-Ring leiser – Goldschwerpunkt bleibt bei bester Engine-Zeile + Start */ ci.preserveAspect = false; ci.raycastTarget = false; EditorUtility.SetDirty(ci);
                            }
                            // Symbol links: grau im Hintergrund, grün im Checkmark (nur sichtbar wenn an)
                            Image Symbol(Transform eltern, string name, Sprite sp, Color farbe, float groesse)
                            {
                                var st = eltern.Find(name);
                                if (st == null) { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(eltern, false); st = go.transform; }
                                var si = st.GetComponent<Image>(); si.sprite = sp; si.preserveAspect = true; si.color = farbe; si.raycastTarget = false;
                                Setze((RectTransform)st, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(32, 0), new Vector2(groesse, groesse));
                                if (eltern == bg) st.SetAsFirstSibling();   // graues Symbol unter dem Checkmark, sonst verdeckt es das grüne
                                EditorUtility.SetDirty(si); return si;
                            }
                            if (links) { Symbol(bg, "Punkt", kreis, TextLeise, 14); if (ck) Symbol(ck, "PunktAn", kreis, Gold, 14); }
                            else { Symbol(bg, "Buch", icons["buch"], TextLeise, 28); if (ck) Symbol(ck, "BuchAn", icons["buch"], Gold, 28); }
                            if (ck && !ck.GetComponent<PillenSymbol>()) ck.gameObject.AddComponent<PillenSymbol>();   // v28: An-Symbol folgt der Checkmark-Blende
                        }
                        foreach (var tx in t.GetComponentsInChildren<TMP_Text>(true))
                        {
                            tx.text = links ? "Stockfish \u00B7 3 Lines" : "Opening DB";
                            var tr = tx.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 0.5f); tr.offsetMin = new Vector2(54, 0); tr.offsetMax = new Vector2(-16, 0); EditorUtility.SetDirty(tr);
                            tx.transform.SetAsLastSibling();
                            Txt(tx, semibold, 25, TextHell, TextAlignmentOptions.MidlineLeft);
                        }
                        EditorUtility.SetDirty(t.gameObject);
                    }
                    break;
                case "Fields":
                    // 08.12. abends: Brett wie im Video – eckig, Holzrahmen (6 px dunkel + 3 px hell) und weicher Schatten darunter
                    if (t.GetComponent<GridLayoutGroup>() && t.parent && t.parent.GetComponent<Board>())
                    {
                        var m = t.GetComponent<Image>(); if (m) { m.enabled = false; EditorUtility.SetDirty(m); }
                        var mask = t.GetComponent<Mask>(); if (mask) { mask.enabled = false; EditorUtility.SetDirty(mask); }
                        Image Flaeche(string name, float aussen, Color farbe, Sprite sp)
                        {
                            var f = t.parent.Find(name);
                            if (f == null) { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(t.parent, false); f = go.transform; }
                            var r = (RectTransform)f; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
                            r.offsetMin = new Vector2(-aussen, -aussen); r.offsetMax = new Vector2(aussen, aussen);
                            var fi = f.GetComponent<Image>(); fi.sprite = sp; fi.type = sp ? Image.Type.Sliced : Image.Type.Simple; fi.color = farbe; fi.raycastTarget = false;
                            EditorUtility.SetDirty(f.gameObject); return fi;
                        }
                        var sch = Flaeche("BrettSchatten", 70, new Color(0, 0, 0, 0.75f), schattenBrett);
                        var au = Flaeche("BrettRahmenAussen", 9, Hex("6B4225"), null);
                        var inn = Flaeche("BrettRahmenInnen", 6, Hex("3B2213"), null);
                        sch.transform.SetSiblingIndex(0); au.transform.SetSiblingIndex(1); inn.transform.SetSiblingIndex(2);
                        EditorUtility.SetDirty(t.gameObject);
                    }
                    break;
                case "OpeningDataBase":
                    if (t.GetComponent<LayoutElement>() && t.Find("Scroll View"))
                    {
                        var sv = (RectTransform)t.Find("Scroll View");
                        sv.offsetMin = new Vector2(20, 10); sv.offsetMax = new Vector2(-20, -70);      // Platz für die Überschrift
                        var svc = sv.Find("Viewport/Content"); var svl = svc ? svc.GetComponent<VerticalLayoutGroup>() : null;
                        if (svl) { svl.padding = new RectOffset(8, 8, 0, 4); svl.spacing = 6; EditorUtility.SetDirty(svl); }
                        var titel = TextKind(t, "Titel");
                        var trt = (RectTransform)titel.transform; trt.anchorMin = new Vector2(0, 1); trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(0.5f, 1);
                        trt.offsetMin = new Vector2(32, -70); trt.offsetMax = new Vector2(-96, -12);
                        titel.text = OpeningDataBaseController.TitelFormat(null, null); Txt(titel, semibold, 28, TextHell, TextAlignmentOptions.MidlineLeft);
                        titel.enableAutoSizing = true; titel.fontSizeMin = 20; titel.fontSizeMax = 28; titel.overflowMode = TextOverflowModes.Ellipsis;
                        var ico = t.Find("DbIcon"); if (ico == null) { var go = new GameObject("DbIcon", typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); ico = go.transform; }
                        var irt = (RectTransform)ico; irt.anchorMin = irt.anchorMax = new Vector2(1, 1); irt.pivot = new Vector2(1, 1); irt.sizeDelta = new Vector2(40, 40); irt.anchoredPosition = new Vector2(-30, -21);
                        Icon(ico.GetComponent<Image>(), "datenbank", TextLeise); ico.GetComponent<Image>().raycastTarget = false;
                        var hg = t.GetComponent<Image>() ?? t.gameObject.AddComponent<Image>(); FlaecheSetzen(hg, 22, EbeneKarte); hg.raycastTarget = false;
                        // v19: Statuszeile (Laden / offline / keine Partien) unter dem Titel; Zeilen standardmäßig aus (kein „SanText“)
                        var st = TextKind(t, "DbStatus");
                        var srt = st.rectTransform; // v40: Leerzustand mittig im Kartenkörper (vorher oben links mit totem Raum darunter)
                        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.pivot = new Vector2(0.5f, 0.5f);
                        srt.offsetMin = new Vector2(40, 28); srt.offsetMax = new Vector2(-40, -76);
                        Txt(st, regular, 26, TextLeise, TextAlignmentOptions.Center); st.text = ""; st.overflowMode = TextOverflowModes.Ellipsis; st.textWrappingMode = TextWrappingModes.Normal; st.lineSpacing = 12; st.gameObject.SetActive(false);   // nur bei echtem Laden/Fehler sichtbar (ZeigeStatus)
                        foreach (var olc in t.GetComponentsInChildren<OpeningLineController>(true)) { olc.gameObject.SetActive(false); EditorUtility.SetDirty(olc.gameObject); }
                        ico.SetAsLastSibling(); titel.transform.SetAsLastSibling(); st.transform.SetAsLastSibling();
                        EditorUtility.SetDirty(t.gameObject);
                    }
                    break;
                case "Scroll View":
                    if (t.parent && t.parent.name == "OpeningDataBase") { var si = t.GetComponent<Image>(); if (si) { si.color = new Color(0, 0, 0, 0); EditorUtility.SetDirty(si); } }
                    break;
            }
            // Engine-Zeilen (Referenz): Bewertungs-Badge links, Züge (SAN, eine Zeile), "depth: 24" und Chevron rechts
            if (t.name.StartsWith("StockFishLine"))
            {
                bool beste = t.name == "StockFishLine";
                var li = t.GetComponent<Image>(); if (li) { FlaecheSetzen(li, 16, beste ? EbeneBeste : EbeneKarte); AkzentRand(li, 16, beste); }
                var zuege = t.Find("Text (Legacy)") ? t.Find("Text (Legacy)").GetComponent<TMP_Text>() : null;
                if (zuege)
                {
                    var r = zuege.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(150, 0); r.offsetMax = new Vector2(-178, 0);
                    Txt(zuege, beste ? semibold : regular, 28, beste ? TextHell : new Color(TextHell.r, TextHell.g, TextHell.b, 0.82f), TextAlignmentOptions.MidlineLeft);
                    zuege.richText = true; zuege.overflowMode = TextOverflowModes.Ellipsis;
                    zuege.text = "";
                    EditorUtility.SetDirty(zuege);
                }
                // Badge
                var ev = t.Find("Eval");
                if (ev == null) { var go = new GameObject("Eval", typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); ev = go.transform; }
                Setze((RectTransform)ev, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(116, 46));
                var evi = ev.GetComponent<Image>(); evi.sprite = rund; evi.type = Image.Type.Sliced; Radius(evi, 10); evi.color = beste ? Hex("221910") : BadgeDunkel;   // v16: Gold nur noch als Schrift – volle Goldfläche bleibt dem Start-Button evi.raycastTarget = false; EditorUtility.SetDirty(evi);
                var evt = TextKind(ev, "Text");
                Setze(evt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Txt(evt, bold, 26, beste ? Gold : TextHell, TextAlignmentOptions.Center); evt.text = "";
                // Tiefe („DEPTH 24“ in Kapitälchen-Optik setzt der StockFishController per Rich-Text)
                var dt = TextKind(t, "Depth");
                Setze(dt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(130, 40));
                Txt(dt, semibold, 24, TextLeise, TextAlignmentOptions.MidlineRight); dt.richText = true; dt.text = "";
                // Chevron
                var ch = t.Find("Chevron");
                if (ch == null) { var go = new GameObject("Chevron", typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); ch = go.transform; }
                Setze((RectTransform)ch, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(24, 24));
                Icon(ch.GetComponent<Image>(), "chevron_r", TextLeise); ch.GetComponent<Image>().raycastTarget = false;
                // v20: Leerzustand (Skelett-Balken solange die Engine rechnet, Hinweis wenn sie aus ist)
                int nr = beste ? 0 : t.name.Contains("1") ? 1 : 2;
                var sk = t.Find("Skelett");
                if (sk == null) { var go = new GameObject("Skelett", typeof(RectTransform), typeof(Image)); go.transform.SetParent(t, false); sk = go.transform; }
                Setze((RectTransform)sk, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(new[] { 420f, 330f, 380f }[nr], 18));
                var ski = sk.GetComponent<Image>(); ski.sprite = rund; ski.type = Image.Type.Sliced; Radius(ski, 9); ski.color = Hex("3A2E24"); ski.raycastTarget = false; EditorUtility.SetDirty(ski);
                sk.gameObject.SetActive(false);
                var hw = TextKind(t, "Hinweis");
                var hr = hw.rectTransform; hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.offsetMin = new Vector2(150, 0); hr.offsetMax = new Vector2(-60, 0);
                Txt(hw, regular, 26, TextLeise, TextAlignmentOptions.MidlineLeft); hw.text = "Engine off · tap Stockfish to analyse"; hw.overflowMode = TextOverflowModes.Ellipsis;
                hw.gameObject.SetActive(false);
                var lz = t.GetComponent<EngineZeileLeer>(); if (lz == null) lz = t.gameObject.AddComponent<EngineZeileLeer>();
                lz.zuege = zuege; lz.skelett = ski; lz.hinweis = hw; lz.ersteZeile = beste; lz.index = nr;
                lz.flaeche = beste ? li : null; lz.rand = beste && li && li.transform.Find("AkzentRand") ? li.transform.Find("AkzentRand").GetComponent<Image>() : null;
                lz.flaecheVoll = EbeneBeste; lz.flaecheLeer = EbeneKarte;
                lz.badge = beste ? evi : null; lz.badgeVoll = Hex("221910"); lz.badgeLeer = BadgeDunkel;
                var sfc = t.GetComponentInParent<StockFishController>(true);
                if (sfc == null) { var sz = t.gameObject.scene; if (sz.IsValid()) foreach (var r in sz.GetRootGameObjects()) { sfc = r.GetComponentInChildren<StockFishController>(true); if (sfc) break; } }
                lz.sf = sfc; EditorUtility.SetDirty(lz);
            }
            // Navigation (<< < > >> und Drehen): umrandete Kacheln mit Chevron-Icons
            var btnText = t.GetComponent<Button>() ? t.GetComponentInChildren<TMP_Text>(true) : null;
            string chev = null;
            switch (t.name) { case "startButton": chev = "chevron_ll"; break; case "undoButton": chev = "chevron_l"; break; case "nextButton": chev = "chevron_r"; break; case "endButton": chev = "chevron_rr"; break; case "RotateButton": chev = "drehen"; break; }
            if (chev != null && img != null)
            {
                FlaecheSetzen(img, 16, EbeneKnopf);
                var ic = IconKind(t, t.name == "RotateButton" ? 22 : 24); Icon(ic, chev, TextHell);
                if (btnText) { btnText.text = ""; EditorUtility.SetDirty(btnText); }
                foreach (var o in t.GetComponents<Outline>()) o.enabled = false;
                // v58: « ‹ › » blass, wenn in die Richtung kein Zug da ist (nur Anzeige)
                var cb = t.GetComponentInParent<ControllButtons>(true);
                var nv = t.GetComponent<NavVerfuegbar>();
                if (t.name != "RotateButton" && cb != null)
                {
                    if (nv == null) nv = t.gameObject.AddComponent<NavVerfuegbar>();
                    nv.steuerung = cb; nv.vorwaerts = t.name == "nextButton" || t.name == "endButton"; nv.symbol = ic; nv.kachel = img;
                    EditorUtility.SetDirty(nv);
                }
            }
            // Datenbank-Zeilen: Zug fett links, Gewinn-/Remis-/Verlustbalken grün/grau/rot
            switch (t.name)
            {
                case "SanText": var st = t.GetComponent<TMP_Text>(); if (st) Txt(st, bold, 30, TextHell, TextAlignmentOptions.MidlineLeft); break;
                case "WhiteColorImage": if (img) { img.color = BalkenWeiss; EditorUtility.SetDirty(img); } break;
                case "GrayColorImage": if (img) { img.color = BalkenRemis; EditorUtility.SetDirty(img); } break;
                case "BlackColorImage": if (img) { img.color = BalkenSchwarz; EditorUtility.SetDirty(img); } break;
            }
        }
    }

    /// <summary>Zeile der Eröffnungsdatenbank (Referenz): "1... e5" | "54.2k games" | Balken mit Prozenten.</summary>
    static void DbZeile(Transform zeile)
    {
        var zr = (RectTransform)zeile; zr.sizeDelta = new Vector2(zr.sizeDelta.x, BoardRootScaler.DbZeile); EditorUtility.SetDirty(zr);
        var hl = zeile.Find("HorizontalLayoutGroup"); if (hl == null) return;
        var h = hl.GetComponent<HorizontalLayoutGroup>();
        if (h) { h.spacing = 16; h.padding = new RectOffset(8, 8, 0, 0); h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true; h.childForceExpandHeight = true; h.childAlignment = TextAnchor.MiddleLeft; EditorUtility.SetDirty(h); }
        foreach (var o in hl.GetComponents<Outline>()) { o.enabled = false; EditorUtility.SetDirty(o); }
        { var hi = hl.GetComponent<Image>(); if (hi) { hi.color = new Color(0, 0, 0, 0); EditorUtility.SetDirty(hi); } }
        LayoutElement LE(Transform x) { var le = x.GetComponent<LayoutElement>() ?? x.gameObject.AddComponent<LayoutElement>(); EditorUtility.SetDirty(le); return le; }
        var san = hl.Find("SanText");
        if (san) { var le = LE(san); le.preferredWidth = 150; le.flexibleWidth = 0; var st = san.GetComponent<TMP_Text>(); if (st) Txt(st, bold, 30, TextHell, TextAlignmentOptions.MidlineLeft); }
        var people = hl.Find("PeopleImage");
        if (people) { LE(people).ignoreLayout = true; var pi = people.GetComponent<Image>(); if (pi) { pi.enabled = false; EditorUtility.SetDirty(pi); } }
        var games = TextKind(hl, "GamesText");
        if (san) games.transform.SetSiblingIndex(san.GetSiblingIndex() + 1);
        { var le = LE(games.transform); le.preferredWidth = 190; le.flexibleWidth = 0; }
        Txt(games, regular, 25, TextLeise, TextAlignmentOptions.MidlineLeft); games.text = "";
        var ctrl = zeile.GetComponent<OpeningLineController>();
        if (ctrl) { var so = new SerializedObject(ctrl); so.FindProperty("gamesText").objectReferenceValue = games; so.ApplyModifiedPropertiesWithoutUndo(); }
        var balkenHalter = hl.Find("GameObject");
        if (balkenHalter)
        {
            var le = LE(balkenHalter); le.flexibleWidth = 1; le.preferredWidth = 0; le.ignoreLayout = false;
            var sl = balkenHalter.Find("OpeningSlider");
            if (sl)
            {
                Setze((RectTransform)sl, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 30));
                var slh = sl.GetComponent<HorizontalLayoutGroup>(); if (slh) { slh.childControlHeight = true; slh.childForceExpandHeight = true; EditorUtility.SetDirty(slh); }   // Teile so hoch wie der Balken, sonst liegt der Text außerhalb der Maske
                foreach (Transform teil in sl)
                {
                    var pt = TextKind(teil, "Prozent");
                    Setze(pt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    Txt(pt, semibold, 21, teil.name.StartsWith("White") || teil.name.StartsWith("Gray") ? TextDunkel : TextHell, TextAlignmentOptions.Center); pt.text = "";   // v67: Remis-Teil dunkle Schrift (4,9:1 statt 3,2:1)
                }
            }
        }
        // v66: Zeile, deren Pfeil auf dem Brett liegt, hervorheben (Fläche hinter der Zeile, Zug in Pfeilblau)
        if (ctrl)
        {
            var aw = zeile.Find("Auswahl");
            if (aw == null) { var go = new GameObject("Auswahl", typeof(RectTransform), typeof(Image)); go.transform.SetParent(zeile, false); aw = go.transform; }
            aw.SetAsFirstSibling();
            Setze((RectTransform)aw, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4, -6));
            var awi = aw.GetComponent<Image>(); awi.sprite = rund; awi.type = Image.Type.Sliced; Radius(awi, 12); awi.color = new Color(0, 0, 0, 0); awi.raycastTarget = false; EditorUtility.SetDirty(awi);
            var za = zeile.GetComponent<DbZeileAktiv>(); if (za == null) za = zeile.gameObject.AddComponent<DbZeileAktiv>();
            za.zeile = ctrl; za.flaeche = awi; za.san = san ? san.GetComponent<TMP_Text>() : null; za.sanNormal = TextHell; EditorUtility.SetDirty(za);
        }
    }

    /// <summary>Neue Felder der Laufzeit-Skripte mit den gestylten Objekten verbinden (nur in der Brett-Szene vorhanden).</summary>
    static void Verdrahten()
    {
        foreach (var sf in Object.FindObjectsByType<StockFishController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            TMP_Text label = null;
            foreach (var tg in Object.FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (tg.name == "StockFishToggle") label = tg.GetComponentInChildren<TMP_Text>(true);
            var so = new SerializedObject(sf); so.FindProperty("statusLabel").objectReferenceValue = label; so.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (var db in Object.FindObjectsByType<OpeningDataBaseController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            TMP_Text titel = null;
            foreach (var tx in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (tx.name == "Titel" && tx.transform.parent && tx.transform.parent.name == "OpeningDataBase") titel = tx;
            TMP_Text status = null;
            foreach (var tx in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (tx.name == "DbStatus" && tx.transform.parent && tx.transform.parent.name == "OpeningDataBase") status = tx;
            var so = new SerializedObject(db); so.FindProperty("titleText").objectReferenceValue = titel; so.FindProperty("statusText").objectReferenceValue = status; so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void Setze(RectTransform r, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        EditorUtility.SetDirty(r);
    }

    /// <summary>Kopfzeilen-Kind von HLG/AspectRatioFitter lösen, damit feste Anker greifen.</summary>
    static void KopfLayoutAus(Transform t)
    {
        foreach (var f in t.GetComponents<AspectRatioFitter>()) { f.enabled = false; EditorUtility.SetDirty(f); }
        var le = t.GetComponent<LayoutElement>(); if (le) { le.ignoreLayout = true; EditorUtility.SetDirty(le); }
    }

    static bool IstFeldTeil(Transform t) { for (var p = t; p != null; p = p.parent) if (p.GetComponent<Field>()) return true; return false; }

    static void FeldStylen(Field f)
    {
        int i = f.transform.GetSiblingIndex();
        bool hell = ((i % 8) + (i / 8)) % 2 == 0;     // Index 0 = a8 = helles Feld
        if (f.fieldImage)
        {
            if (brettTextur)
            {   // jedes Feld zeigt seinen Ausschnitt der gebackenen Holztextur (Index 0 = a8 = oben links)
                f.fieldImage.texture = brettTextur; f.fieldImage.color = Color.white;
                f.fieldImage.uvRect = new Rect((i % 8) / 8f, (7 - i / 8) / 8f, 1f / 8f, 1f / 8f);
            }
            else f.fieldImage.color = hell ? FeldHell : FeldDunkel;
            EditorUtility.SetDirty(f.fieldImage);
        }
        foreach (var img in f.GetComponentsInChildren<Image>(true))
        {
            switch (img.name)
            {
                // 08.12. spät: weicher Goldschimmer (Rand kräftiger, Mitte zart) statt flacher Senf-Fläche
                case "LastMoveImage": img.sprite = null; img.type = Image.Type.Simple; img.color = new Color(1f, 0.81f, 0.36f, 0.42f); break;   // v13: flächig – der Schimmer wirkte auf leeren Feldern wie ein Fleck
                case "SelectedPieceImage": img.sprite = null; img.type = Image.Type.Simple; img.color = new Color(1f, 0.81f, 0.36f, 0.62f); break;
                case "OnPossibleHoverImage": img.sprite = null; img.type = Image.Type.Simple; img.color = new Color(1f, 0.81f, 0.36f, 0.30f); break;
                case "possiblePointImage":
                    img.sprite = kreis; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = new Color(0.10f, 0.05f, 0.02f, 0.38f);
                    {   // v36: Kreis-Sprite hat eigenen Rand → Anker 0,19–0,81 ≈ ein Drittel der Feldbreite sichtbar (vorher ~55 % aus dem Prefab – wirkte wie ein Loch im Holz)
                        var pr = img.rectTransform; pr.anchorMin = new Vector2(0.19f, 0.19f); pr.anchorMax = new Vector2(0.81f, 0.81f);
                        pr.pivot = new Vector2(0.5f, 0.5f); pr.offsetMin = Vector2.zero; pr.offsetMax = Vector2.zero; EditorUtility.SetDirty(pr);
                        // v37: auf Feldern mit Figur (Schlag) Ring statt Punkt
                        var zf = img.GetComponent<ZielForm>(); if (zf == null) zf = img.gameObject.AddComponent<ZielForm>();
                        zf.feld = f; zf.punkt = kreis; zf.ring = SpriteErzeugen("schlag_ring", 128, 64f, 0, 11f, 1f, true);
                        zf.punktFarbe = img.color; zf.ringFarbe = new Color(0.10f, 0.05f, 0.02f, 0.34f); EditorUtility.SetDirty(zf);
                    }
                    break;
                default: continue;
            }
            // v17: Markierungen blenden weich ein statt hart aufzuploppen (Zugfelder passend zur 0,26-s-Zuganimation, Zielpunkte wachsen leicht)
            float dauer = img.name == "possiblePointImage" ? 0.16f : img.name == "OnPossibleHoverImage" ? 0f : 0.2f;
            var ein = img.GetComponent<Einblenden>();
            if (dauer > 0f)
            {
                if (ein == null) ein = img.gameObject.AddComponent<Einblenden>();
                ein.dauer = dauer; ein.startSkala = 1f;   /* v37: Zielpunkte nur weich einblenden, nicht wachsen (Skala blieb bei 0,55 hängen) */ ein.staffelung = 0f; ein.basisSkala = Vector3.one; img.rectTransform.localScale = Vector3.one;
                EditorUtility.SetDirty(ein);
            }
            EditorUtility.SetDirty(img);
        }
        foreach (var t in f.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!t.name.StartsWith("fieldName")) continue;
            Txt(t, bold, 22, hell ? FeldDunkel : FeldHell, TextAlignmentOptions.TopLeft);   // Video: Koordinate in der Farbe des anderen Feldes; v69: 26 → 22 (Buchstaben klebten an den Figurensockeln der Reihe 1)
            if (t.text.Trim().Length > 1) t.color = new Color(t.color.r, t.color.g, t.color.b, 0f);   // „b6“ usw.: nur Rand-Koordinaten (Zahl an der a-Linie, Buchstabe auf Reihe 1) sichtbar
            // Zahl oben links, Buchstabe unten rechts – mit Innenabstand, damit die runde Brettecke nichts abschneidet
            string inhalt = t.text.Trim();
            if (inhalt.Length == 1)
            {
                bool zahl = char.IsDigit(inhalt[0]);
                var tr = t.rectTransform;
                tr.anchorMin = tr.anchorMax = tr.pivot = zahl ? new Vector2(0, 1) : new Vector2(1, 0);
                tr.anchoredPosition = zahl ? new Vector2(5, -2) : new Vector2(-4, 1);   // eckiges Brett: wie im Video dicht an der Ecke; v69: Buchstabe 2 px weiter in die Ecke
                tr.sizeDelta = new Vector2(30, 36);
                t.alignment = zahl ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.BottomRight;
                // v70: auf Zuletzt-/Auswahl-Feld dunkelbraun statt im Gold zu verschwinden
                var km = t.GetComponent<KoordinateMarke>(); if (km == null) km = t.gameObject.AddComponent<KoordinateMarke>();
                km.text = t;
                var lm = f.transform.Find("LastMoveImage"); km.zuletzt = lm != null ? lm.gameObject : null;
                var sp = f.transform.Find("SelectedPieceImage"); km.gewaehlt = sp != null ? sp.gameObject : null;
                EditorUtility.SetDirty(km);
            }
            EditorUtility.SetDirty(t);
        }
    }

    static bool HatButton(Component c, out Button b) { b = c.GetComponent<Button>(); return b != null; }

    static bool IstStandardSprite(Sprite s) => s == null || s.name == "UISprite" || s.name == "Background" || s.name == "InputFieldBackground" || s.name == "rund";

    static void BildStylen(Image img)
    {
        string n = img.name, sp = img.sprite ? img.sprite.name : "";
        if (sp.EndsWith("_weiss")) sp = sp.Substring(0, sp.Length - 6);   // erneuter Lauf: schon getauschte Icons neu einfärben
        if (sp == "Plus") sp = "+_black";
        if (img.GetComponent<Mask>() && sp == "UIMask") return;          // Masken nicht anfassen
        if (img.GetComponentInParent<Slider>(true) && img.transform != img.GetComponentInParent<Slider>(true).transform) return; // macht ReglerStylen
        // Icons: schwarze Original-Icons -> weiße Fassung, dann einfärben
        string icon = sp == "BackArrow" ? "BackArrow" : sp == "Star" ? "Star" : sp == "Thrash_1" ? "Thrash_1" : sp == "SortArrows" ? "SortArrows"
                    : sp == "+_black" ? "Plus" : sp == "Settings" ? "Settings" : sp == "ProfileButton" ? "ProfileButton" : null;
        if (icon != null && icons.TryGetValue(icon, out var weiss) && weiss)
        {
            img.sprite = weiss; img.preserveAspect = true;
            img.color = icon == "Star" || icon == "Plus" ? Gold : TextHell;
            EditorUtility.SetDirty(img); return;
        }
        if (img.sprite == hintergrundBild && hintergrundBild) return;   // schon gesetzt (erneuter Lauf)
        if (n == "SortImage" && img.sprite == null && icons.TryGetValue("SortArrows", out var sortier) && sortier)
        { img.sprite = sortier; img.preserveAspect = true; img.color = TextLeise; EditorUtility.SetDirty(img); return; }
        if (sp == "karte") { img.color = Rand; EditorUtility.SetDirty(img); return; }   // erneuter Lauf: Rahmen-Flächen auf die aktuelle Palette (Sonderfarben setzt BrettAnsicht danach)
        if (!IstStandardSprite(img.sprite) && sp != "Knob") return;     // farbige Icons (Haken, X, Start, Mülleimer) bleiben
        if (sp == "Knob") { img.sprite = kreis; img.color = TextHell; EditorUtility.SetDirty(img); return; }

        var c = img.color;
        if (c.a < 0.05f) return;                                          // unsichtbare Klickflächen (z. B. LoadOpeningButton über der Karte) bleiben unsichtbar
        bool button = HatButton(img, out _);
        if (button)
        {
            if (IstPrimaer(n) || IstGefahr(n)) { img.sprite = rund; img.type = Image.Type.Sliced; Radius(img, 18); img.color = IstPrimaer(n) ? Gold : Schlecht; }
            else KarteSetzen(img, 18, Rand);
        }
        else if (n == "UI Squircle" || n == "SureDelete" || n == "ShowOpeningResult" || n == "OpeningDelete")
        { KarteSetzen(img, 28, Rand); Schatten(img.gameObject, 0.5f, 14); }
        else if (c.a < 0.99f && c.r < 0.1f && c.g < 0.1f && c.b < 0.1f && c.a > 0.2f)
        { img.color = Abdunkeln; }                                       // Overlays (Popups, Löschen)
        else if (c.a < 0.05f) { return; }                                // unsichtbare Hilfsflächen
        else if (Naehe(c, Hex("8B4513")) || Naehe(c, Hex("6E2C2C")) || Naehe(c, Hex("333333")))
        { KarteSetzen(img, 22, Rand); }
        else if (img.sprite == null || sp == "Background")
        {
            // große Flächen = Hintergrund, kleine weiße Flächen (Vorschau-Rahmen, Farbfelder) bleiben
            var rt = img.rectTransform; bool gross = rt.rect.width > 700 && rt.rect.height > 700;
            if (gross && hintergrundBild && rt.rect.height > 1500)
            { img.sprite = hintergrundBild; img.type = Image.Type.Simple; img.preserveAspect = false; img.color = Color.white; }   // Vollbild: warmes Lampenlicht + Vignette
            else if (gross || Naehe(c, Hex("746042")) || Naehe(c, Hex("4F2700")) || Naehe(c, Hex("1A1A1A")) || (c.r < 0.05f && c.g < 0.05f && c.b < 0.05f))
                img.color = Hintergrund;
            else if (c.r > 0.95f && c.g > 0.95f && c.b > 0.95f && rt.rect.height < 200 && rt.rect.width > 300)
            { img.sprite = rund; img.type = Image.Type.Sliced; Radius(img, 22); img.color = KarteHell; }
            else return;
        }
        else if (sp == "UISprite" || sp == "InputFieldBackground")
        { img.sprite = rund; img.type = Image.Type.Sliced; Radius(img, 22); img.color = sp == "InputFieldBackground" ? KarteHell : Karte; }
        EditorUtility.SetDirty(img);
    }

    static bool IstPrimaer(string n) => n.Contains("Start") || n.Contains("Continue") || n.Contains("Save") || n.Contains("Analyse");
    static bool IstTab(Transform t) => t != null && (t.name == "LeftButton" || t.name == "MiddleButton" || t.name == "RightButton");
    static bool IstGefahr(string n) => n.Contains("FinalDelete") || n == "DeleteButton";

    static void Radius(Image img, float px) { img.pixelsPerUnitMultiplier = 40f / px; }

    static void Schatten(GameObject go, float alpha, float abstand)
    {
        var s = go.GetComponent<Shadow>();
        if (s == null || s is Outline) s = go.AddComponent<Shadow>();
        s.enabled = true; s.effectColor = new Color(0, 0, 0, alpha); s.effectDistance = new Vector2(0, -abstand); s.useGraphicAlpha = true;
        EditorUtility.SetDirty(s);
    }

    static void TextStylen(TMP_Text t)
    {
        // Platzhalter und Tippfehler
        string neu = null;
        var p = t.transform.parent ? t.transform.parent.name : "";
        if (t.text == "Button")
            neu = p == "LeftButton" ? "Openings" : p == "MiddleButton" ? "Profile" : p == "RightButton" ? "Games"
                : p == "AbbortButton" ? "Abort" : p == "HideButton" ? "Hide" : p == "AnalyseButton" ? "Analyse" : null;
        if (t.text.Contains("Openinig")) neu = t.text.Replace("Openinig Data Base", "Opening Database").Replace("Openinig", "Opening");
        if (t.text == "Test" && t.name == "SortText") neu = "Sort";
        if (neu != null) t.text = neu;

        bool aufPrimaer = false, aufButton = false;
        var b = t.GetComponentInParent<Button>(true);
        if (b != null && b.GetComponent<Image>() != null && (b.transform == t.transform || b.transform == t.transform.parent))
        { aufButton = true; aufPrimaer = IstPrimaer(b.name); }

        bool gross = t.fontSize >= 100 || t.name.Contains("Header") || t.name == "OpeningsText" || t.name.Contains("Mini Games") || t.name == "OpeningName" || t.name == "ResultText" || t.name == "TrainingText";
        // Hierarchie (08.12. spät): Überschriften ExtraBold, Buttons SemiBold, Fließtext Regular, Beschriftungen („Depth:“) leise
        t.font = gross ? extrabold : aufButton ? semibold : (t.fontSize >= 60 ? semibold : regular);
        t.fontStyle = FontStyles.Normal;
        bool leise = t.text.EndsWith(":") || t.name.Contains("GamesText");
        bool gefahr = aufButton && IstGefahr(b.name);
        t.color = aufPrimaer ? TextDunkel : gefahr ? Color.white : leise && !aufButton ? TextLeise : TextHell;
        if (gross) t.characterSpacing = -1.5f;      // große Schrift etwas enger – wirkt hochwertiger
        t.margin = Vector4.zero; t.raycastTarget = aufButton && b.transform == t.transform;

        // winzige Schrift in großen Flächen (Standard 14) -> an die Fläche anpassen
        var h = t.rectTransform.rect.height;
        if (t.fontSize <= 20 && h > 50 && !t.name.StartsWith("fieldName"))
        {
            t.enableAutoSizing = true; t.fontSizeMin = 12;
            t.fontSizeMax = Mathf.Clamp(Mathf.RoundToInt(h * (gross ? 0.62f : aufButton ? 0.36f : 0.45f)), 16, gross ? 150 : 72);
        }
        if (aufButton && IstTab(b.transform)) { t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 40; t.font = semibold; }
        EditorUtility.SetDirty(t);
    }

    static void ReglerStylen(Slider s)
    {
        if (s.name == "EngineSlider")
        {   // Video: dunkler Balken, weiße Füllung von unten, rote Mittellinie
            if (s.direction != Slider.Direction.BottomToTop) { s.direction = Slider.Direction.BottomToTop; EditorUtility.SetDirty(s); }   // höherer Wert = Weiß besser = mehr Weiß von unten
            var mitte = s.transform.Find("Mitte");
            if (mitte == null) { var go = new GameObject("Mitte", typeof(RectTransform), typeof(Image)); go.transform.SetParent(s.transform, false); mitte = go.transform; }
            Setze((RectTransform)mitte, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 3));
            var mi = mitte.GetComponent<Image>(); mi.sprite = null; mi.color = new Color(Gold.r, Gold.g, Gold.b, 0.9f); mi.raycastTarget = false; mitte.SetAsLastSibling(); EditorUtility.SetDirty(mi);
            // 08.12. spät: Balken sitzt jetzt im Holzrahmen des Bretts (BoardRootScaler) – eigener Ring-Rand entfällt
            var rahmen = s.transform.Find("Rahmen"); if (rahmen) Object.DestroyImmediate(rahmen.gameObject);
            // v59: bei Engine aus tritt der Balken zurück (Füllung + Mittellinie blass, Hintergrund bleibt dunkel)
            var ruhe = s.GetComponent<EvalBalkenRuhe>(); if (ruhe == null) ruhe = s.gameObject.AddComponent<EvalBalkenRuhe>();
            var teile = new System.Collections.Generic.List<Graphic>();
            foreach (var g in s.GetComponentsInChildren<Graphic>(true)) if (g.name == "Fill" || g.name == "Mitte") teile.Add(g);
            ruhe.teile = teile.ToArray();
            var sfc = s.GetComponentInParent<StockFishController>(true);
            if (sfc == null) { var sz = s.gameObject.scene; if (sz.IsValid()) foreach (var r in sz.GetRootGameObjects()) { sfc = r.GetComponentInChildren<StockFishController>(true); if (sfc) break; } }
            ruhe.sf = sfc; EditorUtility.SetDirty(ruhe);
        }
        foreach (var img in s.GetComponentsInChildren<Image>(true))
        {
            string n = img.name;
            if (n == "Background")
            {
                img.sprite = rund; img.type = Image.Type.Sliced; Radius(img, Mathf.Max(6, Mathf.Min(img.rectTransform.rect.height, img.rectTransform.rect.width) / 2));
                // Engine-Balken bleibt schwarz/weiß (Bewertung), alle anderen Regler: dunkle Spur
                if (s.name != "EngineSlider") img.color = Spur;
                else { img.color = Hex("0C0907"); img.sprite = null; img.type = Image.Type.Simple; }
            }
            else if (n == "Fill")
            {
                img.sprite = rund; img.type = Image.Type.Sliced; Radius(img, Mathf.Max(6, Mathf.Min(img.rectTransform.rect.height, img.rectTransform.rect.width) / 2));
                if (s.name != "EngineSlider") img.color = Gold;
                else { img.color = BalkenWeiss; img.sprite = null; img.type = Image.Type.Simple; }
            }
            else if (n == "Handle") { img.sprite = kreis; img.color = TextHell; img.preserveAspect = true; }
            else continue;
            EditorUtility.SetDirty(img);
        }
    }

    // ---------- Hilfen ----------
    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static bool Naehe(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.06f;
}

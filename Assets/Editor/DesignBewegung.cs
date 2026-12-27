using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 08.12. Design-Nachtloop: Bewegungs-Einzelbilder. DesignBewegung.Starten("v18", "e2e4,e7e5") öffnet die RootScene,
// startet den Play Mode und legt eine BewegungsProbe an. Bilder: Aufnahmen/Screenshots/bewegung/<name>/
[InitializeOnLoad]
public static class DesignBewegung
{
    const string Schluessel = "DesignBewegung.Auftrag";

    static DesignBewegung() { EditorApplication.playModeStateChanged += Wechsel; }

    public static string Starten(string name, string zuege, bool engine = false, bool db = false)
    {
        if (EditorApplication.isPlaying) return "läuft schon";
        EditorSceneManager.OpenScene("Assets/Scenes/RootScene.unity", OpenSceneMode.Single);
        VideoWerkzeug.GameViewShorts();
        SessionState.SetString(Schluessel, name + "|" + zuege + "|" + (engine ? "1" : "0") + "|" + (db ? "1" : "0"));
        EditorApplication.EnterPlaymode();
        return Ordner(name);
    }

    public static string Ordner(string name) => Path.Combine(VideoWerkzeug.ScreenshotOrdner, "bewegung", name);

    static void Wechsel(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredPlayMode) return;
        var auftrag = SessionState.GetString(Schluessel, "");
        if (string.IsNullOrEmpty(auftrag)) return;
        SessionState.EraseString(Schluessel);
        var teile = auftrag.Split('|');
        var ordner = Ordner(teile[0]);
        if (Directory.Exists(ordner)) foreach (var f in Directory.GetFiles(ordner, "*.png")) File.Delete(f);
        Application.runInBackground = true;
        var go = new GameObject("BewegungsProbe");
        var p = go.AddComponent<BewegungsProbe>();
        p.name_ = teile[0]; p.zuege = teile[1].Split(','); p.ordner = ordner; p.engine = teile.Length > 2 && teile[2] == "1"; p.db = teile.Length > 3 && teile[3] == "1";
        Object.DontDestroyOnLoad(go);
    }
}

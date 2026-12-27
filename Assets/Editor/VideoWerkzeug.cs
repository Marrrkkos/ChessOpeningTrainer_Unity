// Video-Werkzeug (08.12.): Game View auf Shorts-Format stellen und Screenshots speichern.
// Menü: Tools/Video/… – wird auch von außen (Unity MCP) über EditorApplication.ExecuteMenuItem benutzt.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class VideoWerkzeug
{
    public const int Breite = 1080, Hoehe = 1920;
    public static string ScreenshotOrdner => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Aufnahmen", "Screenshots"));

    [MenuItem("Tools/Video/Game View 1080x1920")]
    public static void GameViewShorts() => GameViewGroesse(Breite, Hoehe, "Shorts 1080x1920");

    [MenuItem("Tools/Video/Screenshot speichern")]
    public static void Screenshot()
    {
        Directory.CreateDirectory(ScreenshotOrdner);
        var datei = Path.Combine(ScreenshotOrdner, DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(datei);
        Debug.Log("Screenshot: " + datei);
    }

    /// <summary>Wählt im Game View eine feste Auflösung (legt sie bei Bedarf als eigene Größe an).</summary>
    public static void GameViewGroesse(int w, int h, string name)
    {
        var asm = typeof(EditorWindow).Assembly;
        var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var inst = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(inst, new object[] { (int)GameViewSizeGroupType.Standalone });
        var sizeType = asm.GetType("UnityEditor.GameViewSize");
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null), idx = -1;
        for (int i = 0; i < count && idx < 0; i++)
        {
            var gs = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            if ((int)sizeType.GetProperty("width").GetValue(gs) == w && (int)sizeType.GetProperty("height").GetValue(gs) == h) idx = i;
        }
        if (idx < 0)
        {
            var enumType = asm.GetType("UnityEditor.GameViewSizeType");
            var gs = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) })
                .Invoke(new object[] { Enum.Parse(enumType, "FixedResolution"), w, h, name });
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new object[] { gs });
            idx = count;
        }
        var gvType = asm.GetType("UnityEditor.GameView");
        var gv = EditorWindow.GetWindow(gvType);
        gvType.GetMethod("SizeSelectionCallback", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(gv, new object[] { idx, null });
        Debug.Log($"Game View: {w}x{h}");
    }
}

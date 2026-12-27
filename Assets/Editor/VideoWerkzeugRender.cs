// Rendert die aktuelle Hauptkamera in 1080x1920 als PNG (Game View muss dafür nicht sichtbar sein).
using System.IO;
using UnityEditor;
using UnityEngine;

public static class VideoWerkzeugRender
{
    [MenuItem("Tools/Video/Kamera rendern (1080x1920)")]
    public static void Menue() => Rendern("render");

    public static string Rendern(string name)
    {
        Camera cam = null;
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (c.isActiveAndEnabled && c.targetTexture == null && (cam == null || c.depth > cam.depth)) cam = c;
        if (cam == null) { Debug.LogWarning("Keine aktive Kamera"); return null; }
        var rt = new RenderTexture(VideoWerkzeug.Breite, VideoWerkzeug.Hoehe, 24);
        var altRect = cam.rect; cam.rect = new Rect(0, 0, 1, 1);   // FestesFormat-Ränder nicht mit ins Bild nehmen
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null; cam.rect = altRect;
        Directory.CreateDirectory(VideoWerkzeug.ScreenshotOrdner);
        var pfad = Path.Combine(VideoWerkzeug.ScreenshotOrdner, name + ".png");
        File.WriteAllBytes(pfad, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); rt.Release();
        Debug.Log("Gerendert: " + pfad + " (Kamera " + cam.name + ")");
        return pfad;
    }
}

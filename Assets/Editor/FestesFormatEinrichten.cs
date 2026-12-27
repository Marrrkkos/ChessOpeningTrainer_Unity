// Festes Layout (08.12.): alle Canvases der App auf 1080x1920 skalieren.
// Zusammen mit FestesFormat (9:16 + schwarze Ränder) sieht jedes Handy exakt dasselbe Bild wie das Video.
// Bei 1080x1920 ändert sich nichts (Skalierung 1).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FestesFormatEinrichten
{
    [MenuItem("Tools/Design/Festes Layout 9:16 einrichten")]
    public static void Einrichten()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Erst den Play Mode beenden."); return; }
        for (int i = 0; i < SceneManager.sceneCount; i++)
        { var s = SceneManager.GetSceneAt(i); if (s.isDirty && !string.IsNullOrEmpty(s.path)) EditorSceneManager.SaveScene(s); }
        var aktiv = SceneManager.GetActiveScene().path;
        int n = 0;
        foreach (var pfad in new[] { "Assets/Scenes/MainScene.unity", "Assets/Scenes/ChessBoardScene.unity", "Assets/Scenes/RootScene.unity" })
        {
            var szene = EditorSceneManager.OpenScene(pfad, OpenSceneMode.Single);
            foreach (var go in szene.GetRootGameObjects())
                foreach (var cs in go.GetComponentsInChildren<CanvasScaler>(true))
                {
                    if (!cs.GetComponent<Canvas>().isRootCanvas) continue;
                    cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    cs.referenceResolution = new Vector2(FestesFormat.Breite, FestesFormat.Hoehe);
                    cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    cs.matchWidthOrHeight = 0.5f;   // egal bei festem 9:16, falls doch mal abweichend: Mitte
                    EditorUtility.SetDirty(cs); n++;
                }
            EditorSceneManager.MarkSceneDirty(szene);
            EditorSceneManager.SaveScene(szene);
        }
        if (!string.IsNullOrEmpty(aktiv)) EditorSceneManager.OpenScene(aktiv, OpenSceneMode.Single);
        Debug.Log($"Festes Layout: {n} Canvases auf 1080x1920 gestellt.");
    }
}

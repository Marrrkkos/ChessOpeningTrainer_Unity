using System.IO;
using UnityEditor.Android;

/// <summary>
/// Stockfish läuft auf Android als eigener Prozess. Seit Android 10 darf eine App nur Programme aus ihrem
/// Native-Library-Ordner starten. Deshalb liegt die Engine als Assets/Plugins/Android/libstockfish.so im Projekt,
/// und hier wird Gradle gesagt, die .so-Dateien bei der Installation auszupacken (sonst bleiben sie in der APK
/// und der Ordner ist leer).
/// </summary>
public class StockfishAndroidBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string launcherGradle = Path.Combine(unityLibraryPath, "..", "launcher", "build.gradle");
        if (!File.Exists(launcherGradle)) return;

        const string zeile = "android.packagingOptions.jniLibs.useLegacyPackaging = true";
        string text = File.ReadAllText(launcherGradle);
        if (!text.Contains(zeile))
            File.AppendAllText(launcherGradle, "\n// Stockfish: native Libs auspacken (StockfishAndroidBuild.cs)\n" + zeile + "\n");
    }
}

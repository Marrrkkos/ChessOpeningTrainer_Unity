using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Language of the app: English texts are the keys, German.cs holds the translations.
// New text in code: Lang.T("My text") + one line in German.cs. New text in a scene: only the line in German.cs.
public static class Lang
{
    private const string Key = "language";
    public static bool German { get; private set; }
    public static event Action Changed;   // for texts that are put together in code

    private static Dictionary<string, string> toEnglish;

    // Without a choice of the user the language of the device counts
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        Changed = null;
        German = PlayerPrefs.GetString(Key, Application.systemLanguage == SystemLanguage.German ? "de" : "en") == "de";
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (German) TranslateScenes(); }

    public static void Set(bool german)
    {
        if (german == German) return;
        German = german;
        PlayerPrefs.SetString(Key, german ? "de" : "en");
        PlayerPrefs.Save();
        TranslateScenes();
        Changed?.Invoke();
    }

    public static string T(string english) => German && english != null && global::German.Texts.TryGetValue(english, out string german) ? german : english;
    public static string T(string english, params object[] values) => string.Format(T(english), values);

    // Fixed texts of the loaded scenes, hidden objects included. Everything that is not in the list stays as it is.
    private static void TranslateScenes()
    {
        toEnglish ??= global::German.Texts.GroupBy(t => t.Value).ToDictionary(g => g.Key, g => g.First().Key);
        Dictionary<string, string> list = German ? global::German.Texts : toEnglish;
        foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (text.text != null && list.TryGetValue(text.text, out string other)) text.text = other;
        foreach (Text text in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (text.text != null && list.TryGetValue(text.text, out string other)) text.text = other;
    }
}

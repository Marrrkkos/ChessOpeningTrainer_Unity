using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Android-Zurück-Taste (im Editor: Escape). Auf einen Button legen, der "zurück" bedeutet (Dialog schließen, Abbrechen, ...).
/// Beim Drücken wird von allen sichtbaren Zurück-Buttons der mit der höchsten Priorität geklickt
/// (Dialoge höher als die Seite darunter). Ist keiner sichtbar (Hauptmenü), wird die App beendet.
/// </summary>
[RequireComponent(typeof(Button))]
public class ZurueckTaste : MonoBehaviour
{
    [Tooltip("Höher gewinnt: 0 = Seite, 1 = laufendes Training, 2 = Dialog/Overlay")]
    public int prioritaet;

    private static readonly List<ZurueckTaste> aktive = new();
    private Button button;

    void Awake() => button = GetComponent<Button>();
    void OnEnable() => aktive.Add(this);
    void OnDisable() => aktive.Remove(this);

    private static void TasteGedrueckt()
    {
        ZurueckTaste ziel = null;
        foreach (var z in aktive)
            if (z.button.IsInteractable() && (ziel == null || z.prioritaet > ziel.prioritaet))
                ziel = z;

        if (ziel != null) ziel.button.onClick.Invoke();
        else if (!Breitbild.Aktiv) Application.Quit();   // PC: closed with the window
    }

    // Ein einziger, unsichtbarer Wächter für die ganze App – fragt die Taste ab, auch wenn gerade kein Zurück-Button aktiv ist.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void WaechterAnlegen()
    {
        var go = new GameObject("ZurueckTaste");
        go.AddComponent<Waechter>();
        DontDestroyOnLoad(go);
    }

    private class Waechter : MonoBehaviour
    {
        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TasteGedrueckt();
        }
    }
}

using TMPro;
using UnityEngine;

// 08.12. Design (User-Wunsch): Name der vom Nutzer angelegten Eröffnung in der Aktionsreihe neben „Start Training“.
// Zweizeilig: leises gesperrtes Label + Name. Liest nur board.opening.name (keine Logik-Änderung).
public class EroeffnungsName : MonoBehaviour
{
    public Board board;
    public TMP_Text text;
    public string label = "MY OPENING";
    private string letzter;

    void OnEnable() { letzter = null; Aktualisieren(); }
    void Update() { Aktualisieren(); }

    public void Aktualisieren()
    {
        string n = board != null && board.opening != null ? board.opening.name : "";
        if (n == letzter) return;
        letzter = n;
        Setzen(n);
    }

    public void Setzen(string name)
    {
        if (text == null) return;
        text.text = string.IsNullOrEmpty(name) ? ""
            : "<size=58%><color=#A8977F><cspace=0.14em>" + Lang.T(label) + "</cspace></color></size>\n" + name;
    }
}

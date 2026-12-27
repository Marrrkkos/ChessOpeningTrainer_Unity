using UnityEngine;

// 09.12. Design Hauptmenü: Hinweis bei leerer Eröffnungsliste (erster Start).
// Nur Anzeige: zeigt das Ziel-Objekt, solange in der Liste keine Karte aktiv ist.
public class LeerHinweis : MonoBehaviour
{
    public Transform liste;
    public GameObject hinweis;

    void LateUpdate()
    {
        if (liste == null || hinweis == null) return;
        bool leer = true;
        foreach (Transform k in liste) if (k.gameObject.activeSelf) { leer = false; break; }
        if (hinweis.activeSelf != leer) hinweis.SetActive(leer);
    }
}

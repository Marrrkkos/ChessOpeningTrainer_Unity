using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 08.12. Design: Buttons geben beim Drücken kurz nach (96 %) und federn zurück. Wird von DesignBoost an Buttons gehängt.
public class DrueckEffekt : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float gedrueckt = 0.94f;
    public float tempo = 22f;
    private float ziel = 1f, wert = 1f;
    private Vector3 basis = Vector3.one;
    private Selectable sel;

    void Awake() { basis = transform.localScale; sel = GetComponent<Selectable>(); }
    void OnDisable() { wert = ziel = 1f; transform.localScale = basis; }

    public void OnPointerDown(PointerEventData e) { if (sel == null || sel.IsInteractable()) ziel = gedrueckt; }
    public void OnPointerUp(PointerEventData e) => ziel = 1f;
    public void OnPointerExit(PointerEventData e) => ziel = 1f;

    void Update()
    {
        if (Mathf.Abs(wert - ziel) < 0.0005f) return;
        wert = Mathf.Lerp(wert, ziel, 1f - Mathf.Exp(-tempo * Time.deltaTime));
        transform.localScale = basis * wert;
    }
}

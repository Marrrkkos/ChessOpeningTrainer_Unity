using UnityEngine;
using UnityEngine.UI;

// v43 Design: Umwandlungs-Auswahl als richtige Auswahl statt "leeres Brett mit vier Figuren":
// Brett abgedunkelt, die vier Wahlfiguren auf hellen runden Kacheln darüber (0,15 s Blende).
// Nur Anzeige: liest ActionService.UmwandlungAktiv/UmwandlungsFelder; Klicks gehen wie bisher an die Felder (raycastTarget aus).
public class UmwandlungsAnzeige : MonoBehaviour
{
    public Board board;
    public Sprite kreis;
    public Color abdunkeln = new Color(0.06f, 0.04f, 0.03f, 0.62f);
    public Color kachel = new Color(0.96f, 0.92f, 0.86f, 1f);
    public float dauer = 0.15f;

    private RectTransform ebene;
    private Image scrim;
    private readonly Image[] kacheln = new Image[4], figuren = new Image[4];
    private float a;
    private readonly Vector3[] ecken = new Vector3[4];

    void LateUpdate()
    {
        if (board == null || board.actionService == null || board.fields == null || board.fields.Length < 64) return;
        bool an = board.actionService.UmwandlungAktiv;
        a = Mathf.MoveTowards(a, an ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, dauer));
        if (a <= 0f) { if (ebene != null && ebene.gameObject.activeSelf) ebene.gameObject.SetActive(false); return; }
        if (ebene == null) Bauen();
        if (!ebene.gameObject.activeSelf) ebene.gameObject.SetActive(true);
        ebene.SetAsLastSibling();

        float e = a * a * (3f - 2f * a);
        var c = abdunkeln; c.a *= e; scrim.color = c;
        var felder = board.actionService.UmwandlungsFelder;
        for (int i = 0; i < 4; i++)
        {
            int idx = felder[i];
            bool ok = idx >= 0 && idx < 64;
            kacheln[i].gameObject.SetActive(ok);
            if (!ok) continue;
            var f = board.fields[idx];
            var krt = kacheln[i].rectTransform;
            // Zelle vom Figurenbild abmessen (Feld-Rect ist kleiner als die sichtbare Zelle, vgl. v37)
            var pr = f.pieceImage != null ? f.pieceImage.rectTransform : (RectTransform)f.transform;
            pr.GetWorldCorners(ecken);
            krt.position = (ecken[0] + ecken[2]) * 0.5f;
            float zelle = Mathf.Abs(ebene.InverseTransformVector(ecken[2] - ecken[0]).x);
            krt.sizeDelta = new Vector2(zelle, zelle) * 0.9f;
            krt.localScale = Vector3.one * (0.85f + 0.15f * e);
            var kc = kachel; kc.a *= e; kacheln[i].color = kc;
            figuren[i].sprite = f.pieceImage != null ? f.pieceImage.sprite : null;
            figuren[i].color = new Color(1, 1, 1, e);
            figuren[i].rectTransform.localEulerAngles = new Vector3(0, 0, board.rotation ? 180 : 0);
        }
    }

    void Bauen()
    {
        var eltern = board.fields[0].transform.parent;
        var go = new GameObject("UmwandlungsEbene", typeof(RectTransform), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        ebene = (RectTransform)go.transform;
        ebene.SetParent(eltern, false);
        ebene.anchorMin = Vector2.zero; ebene.anchorMax = Vector2.one; ebene.offsetMin = Vector2.zero; ebene.offsetMax = Vector2.zero;
        scrim = NeuesBild("Abdunkeln", ebene, null);
        var srt = scrim.rectTransform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
        for (int i = 0; i < 4; i++)
        {
            kacheln[i] = NeuesBild("Wahl" + i, ebene, kreis);
            kacheln[i].rectTransform.anchorMin = kacheln[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            figuren[i] = NeuesBild("Figur", kacheln[i].rectTransform, null);
            var frt = figuren[i].rectTransform; frt.anchorMin = new Vector2(0.08f, 0.08f); frt.anchorMax = new Vector2(0.92f, 0.92f); frt.offsetMin = frt.offsetMax = Vector2.zero;
            figuren[i].preserveAspect = true;
        }
    }

    static Image NeuesBild(string name, Transform eltern, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(eltern, false);
        var img = go.GetComponent<Image>(); img.sprite = sprite; img.raycastTarget = false;
        return img;
    }
}

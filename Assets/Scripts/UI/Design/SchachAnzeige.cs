using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// v35 Design: Schach sichtbar machen – weicher roter Schein unter dem König, der im Schach steht.
// Liest nur board.currentGame.playedMoves.Last().check (keine Logik-Änderung). Blendet in 0,2 s ein/aus.
public class SchachAnzeige : MonoBehaviour
{
    public Board board;
    public Sprite schein;
    public Color farbe = new Color32(0xE8, 0x4A, 0x3A, 0xFF);
    public float dauer = 0.2f;

    private Image bild;
    private Field aktuellesFeld;
    private float a;

    void LateUpdate()
    {
        if (board == null || board.fields == null) return;
        Field ziel = null;
        var g = board.currentGame;
        if (g != null && g.playedMoves != null && g.playedMoves.Count > 0)
        {
            var m = g.playedMoves.Last();
            if (m.check && m.movedPiece != null)
            {
                var koenig = m.movedPiece.color ? board.blackKing : board.whiteKing;   // im Schach steht die Gegenseite
                if (koenig != null) foreach (var f in board.fields) if (f != null && f.piece == koenig) { ziel = f; break; }
            }
        }

        if (ziel != null && ziel != aktuellesFeld) Setzen(ziel);
        float sollA = ziel != null ? 1f : 0f;
        a = Mathf.MoveTowards(a, sollA, Time.deltaTime / Mathf.Max(0.01f, dauer));
        if (bild != null)
        {
            var c = farbe; c.a *= a * a * (3f - 2f * a); bild.color = c;
            if (a <= 0f && bild.gameObject.activeSelf) bild.gameObject.SetActive(false);
        }
    }

    void Setzen(Field f)
    {
        aktuellesFeld = f;
        if (bild == null)
        {
            var go = new GameObject("SchachSchein", typeof(RectTransform), typeof(Image));
            bild = go.GetComponent<Image>(); bild.sprite = schein; bild.raycastTarget = false; bild.color = Color.clear;
        }
        var rt = (RectTransform)bild.transform;
        rt.SetParent(f.transform, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        if (f.pieceImage != null && f.pieceImage.transform.parent == f.transform) rt.SetSiblingIndex(f.pieceImage.transform.GetSiblingIndex());   // unter der Figur
        bild.gameObject.SetActive(true);
    }
}

using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// 08.12. Design: Zug-Animation wie in den Schach-Shorts (StoryStudio SchachBrett.tsx):
// Figur gleitet mit Ease-In-Out, hebt sich dabei leicht an (größer + Schatten), geschlagene Figur schrumpft und blendet aus.
// Dazu die Zug-Geräusche der Videos (Zug, Schlag, Rochade).
public class AnimationHandler : MonoBehaviour
{
    public Board board;
    public BoardScaler boardScaler;
    public float duration = 0.26f;          // Video: ZD = 0.26 s
    [Range(0, 0.3f)] public float anheben = 0.18f;

    [Header("Geräusche (optional)")]
    public AudioClip zugTon;
    public AudioClip schlagTon;
    public AudioClip rochadeTon;
    // 11.12.: CC0-Töne aus earshot – Schach + Training (richtig ist schon der Zug-Ton)
    public AudioClip schachTon;
    public AudioClip falschTon;
    public AudioClip linieFertigTon;
    public AudioClip trainingFertigTon;
    [Range(0, 1)] public float lautstaerke = 0.8f;
    [Range(0, 1)] public float tonLeiser = 0.45f;   // die tonalen earshot-Töne sind lauter als die kurzen Zug-Klicks

    private AudioSource quelle;
    private float letzterTon = -1f;

    public void DoAnimation(Piece piece, int pos1, int pos2, int[] refreshIDs)
    {
        Image ghost = Instantiate(board.fields[63].pieceImage, board.fields[63].transform);
        geister.RemoveAll(g => g == null); geister.Add(ghost);
        ghost.color = Color.white;   // Vorlage könnte gerade blass angehoben sein (Drag von h1/h8)
        ghost.gameObject.SetActive(false);   // v81: erst sichtbar, wenn die Animation wirklich startet
        ghost.transform.position = board.fields[pos1].pieceImage.transform.position;
        // v34: zweite Animation im selben Frame (Rochade-Turm) gleitet flach UNTER der ersten (König) durch
        // v81: nur bei gleicher Farbe – eine Antwort der Gegenseite im selben Frame (Training: Bot antwortet sofort)
        //      ist kein Rochade-Turm, sondern ein eigener Zug: der startet erst, wenn der vorige gelandet ist.
        bool begleiter = Time.frameCount == letzterStart && letzterGeist != null && piece.color == letzteFarbe;
        Image ueber = begleiter ? letzterGeist : null;
        bool folge = !begleiter && Time.frameCount == letzterStart && Time.time < letztesEnde;   // nur im selben Frame – schnelles Zurückklicken bleibt flott
        float warten = folge ? letztesEnde - Time.time + folgePause : 0f;
        if (warten > 0f) FolgeStart = Time.time + warten;
        letzterStart = Time.frameCount;
        if (!begleiter) { letzterGeist = ghost; letzteFarbe = piece.color; letztesEnde = Time.time + warten + duration; }
        StartCoroutine(MoveGhostImage(pos1, pos2, piece, refreshIDs, ghost, ueber, warten));
    }
    // 15.12.: Szene mitten im Zug verlassen → Unity bricht die Animation ab. Schwebende Figuren entfernen, halb ausgeblendete zurücksetzen.
    private readonly System.Collections.Generic.List<Image> geister = new();
    void OnDisable()
    {
        foreach (Image g in geister) if (g != null) Destroy(g.gameObject);
        geister.Clear();
        if (board == null || board.fields == null) return;
        for (int i = 0; i < board.fields.Length; i++)
        {
            Image bild = board.fields[i] != null ? board.fields[i].pieceImage : null;
            if (bild == null) continue;
            bild.rectTransform.localScale = Vector3.one;
            var c = bild.color; c.a = 1f; bild.color = c;
            Zeigen(i);
        }
    }

    private int letzterStart = -1;
    private Image letzterGeist;
    private bool letzteFarbe;
    private float letztesEnde = -1f;
    /// <summary>v81: Startzeit des zuletzt in die Warteschlange gestellten Zugs (DrawOnBoard setzt die Markierung erst dann).</summary>
    public float FolgeStart { get; private set; } = -1f;
    [Range(0, 0.4f)] public float folgePause = 0.12f;   // v81: Atempause zwischen eigenem Zug und Antwort

    IEnumerator MoveGhostImage(int pos1, int pos2, Piece piece, int[] refreshIDs, Image ghost, Image ueber = null, float warten = 0f)
    {
        if (warten > 0f)
        {
            yield return new WaitForSeconds(warten);
            // Brett wurde inzwischen neu aufgebaut (Linienwechsel/Ende) → nichts mehr zu zeigen, nur Stand anzeigen
            if (ghost == null || board.fields[pos2].piece == null) { if (ghost) Destroy(ghost.gameObject); Zeigen(pos1); Zeigen(pos2); yield break; }
        }
        Sprite pieceSprite = piece.color ? board.pieceSet.whitePieces[piece.id] : board.pieceSet.blackPieces[piece.id];
        ghost.sprite = pieceSprite;
        ghost.raycastTarget = false;

        Vector3 startPos = board.fields[pos1].pieceImage.rectTransform.position;
        Vector3 endPos = board.fields[pos2].pieceImage.rectTransform.position;

        // Ziel noch belegt (Bild aktiv) = Schlag: diese Figur verschwindet während des Zugs
        Image geschlagen = board.fields[pos2].pieceImage.gameObject.activeSelf && pos1 != pos2 ? board.fields[pos2].pieceImage : null;
        bool rochade = piece.id == 5 && Mathf.Abs(pos2 - pos1) == 2;   // Reihenfolge im PieceSet: P B R N Q K
        Ton(geschlagen != null ? schlagTon : rochade ? rochadeTon : zugTon);

        board.fields[pos1].pieceImage.gameObject.SetActive(false);

        ghost.rectTransform.position = startPos;
        ghost.gameObject.SetActive(true);
        ghost.transform.SetAsLastSibling();
        if (ueber != null && ueber.transform.parent == ghost.transform.parent) ghost.transform.SetSiblingIndex(ueber.transform.GetSiblingIndex());   // unter den König
        float hebFaktor = ueber != null ? 0.25f : 1f;
        var schatten = ghost.GetComponent<Shadow>(); if (schatten == null) schatten = ghost.gameObject.AddComponent<Shadow>();   // kein ?? bei Unity-Objekten (Fake-Null im Editor)
        Vector3 grundGroesse = ghost.rectTransform.localScale;

        float elapsed = 0;
        while (elapsed < duration)
        {
            float u = elapsed / duration;
            float t = InOut(u), heb = Mathf.Sin(Mathf.PI * u) * hebFaktor;
            ghost.rectTransform.position = Vector3.LerpUnclamped(startPos, endPos, t);
            ghost.rectTransform.localScale = grundGroesse * (1f + anheben * heb);
            schatten.effectColor = new Color(0, 0, 0, 0.45f * heb);
            schatten.effectDistance = new Vector2(0, -10f * heb);
            if (geschlagen)
            {
                float weg = Ein3(Mathf.Clamp01((u - 0.4f) / 0.6f));   // v33: verschwindet erst, wenn der Angreifer ankommt (Treffer statt Leerfeld)
                geschlagen.rectTransform.localScale = Vector3.one * (1f - 0.4f * weg);
                var c = geschlagen.color; c.a = 1f - weg; geschlagen.color = c;
            }
            if (Zurueckgenommen(pos1, pos2, piece)) board.fields[pos1].pieceImage.gameObject.SetActive(false);   // v51: kein Doppel auf dem Startfeld
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Schach: kleines Signal, wenn die Figur landet (move.check setzt Board.DoMove erst nach dem Start der Animation)
        var letzter = board.currentGame.playedMoves.Count > 0 ? board.currentGame.playedMoves[^1] : null;
        if (letzter != null && letzter.check && letzter.movedPiece == piece && letzter.to == pos2) TonDazu(schachTon);

        if (geschlagen)
        {
            geschlagen.rectTransform.localScale = Vector3.one;
            var c = geschlagen.color; c.a = 1f; geschlagen.color = c;
        }

        // v51: Zug wurde schon zurückgenommen (Training: falscher Zug) → Figur gleitet sichtbar zurück aufs Startfeld
        if (Zurueckgenommen(pos1, pos2, piece))
        {
            if (geschlagen) geschlagen.gameObject.SetActive(board.fields[pos2].piece != null);
            Vector3 von = ghost.rectTransform.position;
            float t0 = 0f;
            while (t0 < rueckDauer)
            {
                float t = InOut(t0 / rueckDauer);
                ghost.rectTransform.position = Vector3.LerpUnclamped(von, startPos, t);
                ghost.rectTransform.localScale = grundGroesse;
                schatten.effectColor = new Color(0, 0, 0, 0);
                board.fields[pos1].pieceImage.gameObject.SetActive(false);
                t0 += Time.deltaTime;
                yield return null;
            }
        }
        SetFinalPieces(pos1, pos2, piece, refreshIDs);
        Destroy(ghost.gameObject);
    }

    public float rueckDauer = 0.22f;

    // v51: nur lesend – die gezogene Figur steht wieder auf dem Start, nicht mehr auf dem Ziel
    bool Zurueckgenommen(int pos1, int pos2, Piece piece)
        => pos1 != pos2 && board.fields[pos1].piece == piece && board.fields[pos2].piece != piece;

    static float InOut(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
    static float Ein3(float x) => 1f - Mathf.Pow(1f - x, 3f);

    void Ton(AudioClip clip)
    {
        if (clip == null) return;
        if (Time.unscaledTime - letzterTon < 0.05f) return;   // Rochade: König + Turm = ein Ton
        letzterTon = Time.unscaledTime;
        if (quelle == null) { quelle = gameObject.AddComponent<AudioSource>(); quelle.playOnAwake = false; }
        float regler = GameManager.instance != null ? GameManager.instance.settings.soundStrength : 1f;   // Sound-Regler aus den Einstellungen
        if (regler <= 0f) return;
        quelle.PlayOneShot(clip, lautstaerke * regler);
    }

    /// <summary>Zusatz-Ton (Schach, Training) – ohne die 50-ms-Sperre der Zug-Töne, leiser gemischt.</summary>
    public void TonDazu(AudioClip clip)
    {
        if (clip == null) return;
        if (quelle == null) { quelle = gameObject.AddComponent<AudioSource>(); quelle.playOnAwake = false; }
        float regler = GameManager.instance != null ? GameManager.instance.settings.soundStrength : 1f;
        if (regler <= 0f) return;
        quelle.PlayOneShot(clip, lautstaerke * tonLeiser * regler);
    }

    private void SetFinalPieces(int pos1, int pos2, Piece piece, int[] refreshIDs)
    {
        foreach(int id in refreshIDs)
        {
            board.fields[id].refreshImage();
        }

        // v43: Anzeige = Figur, die jetzt wirklich auf dem Zielfeld steht (bei Umwandlung die neue Dame statt des Bauern)
        // v49: Start- und Zielfeld nach dem tatsächlichen Stand zeigen – wurde der Zug während der Animation
        // schon zurückgenommen (Training: falscher Zug), blieb sonst ein Geister-Bauer auf dem Zielfeld stehen.
        Zeigen(pos1); Zeigen(pos2);
    }

    void Zeigen(int pos)
    {
        var f = board.fields[pos];
        if (f.piece == null) { f.pieceImage.gameObject.SetActive(false); return; }
        f.pieceImage.sprite = f.piece.color ? board.pieceSet.whitePieces[f.piece.id] : board.pieceSet.blackPieces[f.piece.id];
        f.pieceImage.gameObject.SetActive(true);
    }
}

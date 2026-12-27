using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DrawOnBoard : MonoBehaviour
{
    public Board board;
    public UIArrow arrow;
    public BoardScaler boardScaler;

    private int lastMove1 = 0;   // FOR lastMoveIMages
    private int lastMove2 = 0;
    private List<int> currentPossibles = new List<int>();
    public void drawPossibles(List<Vector2Int> possibleMoves, bool refreshGUI) {
        foreach (Vector2Int pm in possibleMoves) {
            int id = pm.x;
            if (refreshGUI)
            {
                board.fields[id].possibleImage.gameObject.SetActive(true);
            }
            currentPossibles.Add(id);
        }
    }
    public void refreshPossibles(bool refreshGUI) {
        if (refreshGUI)
        {
            foreach (int i in currentPossibles) {
            
            board.fields[i].possibleImage.gameObject.SetActive(false);
                }
        }
        currentPossibles.Clear();
    }
    public void drawArrow(int f1, int f2, int index) {
        Vector2 pos1 = new Vector2(f1 % 8, -f1 / 8);
        Vector2 pos2 = new Vector2(f2 % 8, -f2 / 8);
        // v82: Trainingsbrett wird nie über BoardScaler.ScaleBoard skaliert (cellSize = 0) → Feldgröße aus der echten Brettbreite
        float zelle = boardScaler != null && boardScaler.cellSize > 0f ? boardScaler.cellSize : arrow.rectTransform.rect.width / 8f;
        float offSetF = 3.5f*zelle;
        Vector2 offSet = new Vector2(offSetF, -offSetF);
        Color color = new Color();
        switch (index)
        {
            case 0: 
                color = UIArrow.FarbeRepertoire;   // 08.12. Design: Video-Palette
                break;
            case 1: 
                color = UIArrow.FarbeEngine;
                break;
            case 2:
                color = UIArrow.FarbeDatenbank;
                break;
            default:
                color = UnityEngine.Color.white;
                break;
        }

        if(index == 1)
        {
            
        }

        arrow.AddArrow(BoardUtil.IndexToString(f1),BoardUtil.IndexToString(f2),pos1 * zelle - offSet, pos2 * zelle - offSet, color, index);
    }
    // v81 Design: wartet der Zug noch (Training: Antwort direkt nach dem eigenen Zug), bleibt die Markierung
    // auf dem eigenen Zug, bis die Antwort-Figur losfliegt. Nur Anzeige – der Spielstand ist unverändert.
    private Coroutine markeSpaeter;
    public void DrawLastMove()
    {
        if (markeSpaeter != null) { StopCoroutine(markeSpaeter); markeSpaeter = null; }
        float warten = board.animationHandler != null ? board.animationHandler.FolgeStart - Time.time : 0f;
        if (warten > 0f && isActiveAndEnabled) { markeSpaeter = StartCoroutine(MarkeSpaeter(warten)); return; }
        LetztenZugMarkieren();
    }
    private System.Collections.IEnumerator MarkeSpaeter(float warten)
    {
        yield return new WaitForSeconds(warten);
        markeSpaeter = null;
        LetztenZugMarkieren();
    }
    private void LetztenZugMarkieren()
    {
        UIArrow.zugZeit = Time.time;   // v25 Design: neue Engine-/DB-Pfeile warten, bis die Figur gelandet ist
        board.fields[lastMove1].lastMoveImage.gameObject.SetActive(false);
        board.fields[lastMove2].lastMoveImage.gameObject.SetActive(false);
        if(board.currentGame.playedMoves.Count != 0)
        {
            Move lastMove = board.currentGame.playedMoves.Last();
            board.fields[lastMove.from].lastMoveImage.gameObject.SetActive(true);
            board.fields[lastMove.to].lastMoveImage.gameObject.SetActive(true);
            lastMove1 = lastMove.from;
            lastMove2 = lastMove.to;
        }
    }
}

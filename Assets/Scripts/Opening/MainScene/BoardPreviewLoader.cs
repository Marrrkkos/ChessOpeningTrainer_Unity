using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
public class BoardPreviewLoader : MonoBehaviour{
    public List<BoardPreview> boardPreviews;
    public Board dummyBoard;
    public BoardScaler dummyBoardScaler;
    public SnapPreview snapPreview;
    public bool Loaded { get; private set; }   // openings are read from the device
    public void Start()
    {

        OpeningTreesData openingsTreesData = OpeningTreesData.Load();
        GameManager.instance.openingTreesData = openingsTreesData;
        //Debug.Log(Application.persistentDataPath);

        foreach(string openingString in openingsTreesData.openingNames)
        {
            Opening opening = new();
            if (!opening.LoadGame(openingString)) continue;   // Datei fehlt oder ist kaputt → die übrigen trotzdem zeigen
            GameManager.instance.openings.Add(opening);
            //opening.PrintTreeDepth5();
        }
        LoadPreviews();
        Loaded = true;

    }
    public void LoadPreviews()
    {
        foreach(BoardPreview boardPreview in boardPreviews)
        {
            boardPreview.gameObject.SetActive(false);
        }
        // Es gibt nur 8 Karten in der Szene → bei mehr Eröffnungen weitere Karten als Kopie anlegen (vorher: Absturz ab der 9.)
        while (boardPreviews.Count < GameManager.instance.openings.Count)
        {
            BoardPreview vorlage = boardPreviews[boardPreviews.Count - 1];
            BoardPreview kopie = Instantiate(vorlage, vorlage.transform.parent);
            kopie.transform.SetSiblingIndex(vorlage.transform.GetSiblingIndex() + 1);
            boardPreviews.Add(kopie);
        }
        for (int i = 0; i < GameManager.instance.openings.Count; i++)
        {
            Opening opening = GameManager.instance.openings[i];
            if (opening.startPos == null)   // Bild nur einmal machen: vorher bei jedem Aufruf neu (1 MB je Eröffnung, nie freigegeben)
            {
                dummyBoard.ResetBoard(true);
                foreach(Move move in opening.moves){
                    dummyBoard.DoMove(move, true, false);
                }
                dummyBoardScaler.SetRotation(!opening.color);   // vorher nur für Schwarz gesetzt → Weiß nach Schwarz stand verdreht
                opening.startPos = snapPreview.TakePhoto();
                dummyBoard.ResetBoard(true);
            }

            boardPreviews[i].LoadOpening(opening);
            boardPreviews[i].gameObject.SetActive(true);
        }
    }

}
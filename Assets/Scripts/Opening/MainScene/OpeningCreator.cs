using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class OpeningCreator : MonoBehaviour
{
    public Board board;
    public BoardScaler boardScaler;
    public InputField nameInput;
    public Image colorImage;
    public Board dummyBoard;
    public BoardScaler dummyBoardScaler;

    public BoardPreviewLoader boardPreviewLoader;

    public SnapPreview snapPreview;
    private bool colorToggle = false;
    public void SwitchColor() { SetColor(!colorToggle); }
    private void SetColor(bool black)
    {
        colorToggle = black;
        colorImage.color = black ? Color.black : Color.white;
        boardScaler.SetRotation(black);
    }


    public void CreateOpening() { 
        string name = nameInput.text.Trim();

        if(name == "")
        {
            DiscardOpening();
            return;
        }
        name = Opening.FreeName(name, GameManager.instance.openingTreesData.openingNames);

        List<Move> moves = board.currentGame.playedMoves;


        foreach(Move move in moves){
            dummyBoard.DoMove(move, true, false);
        }
        dummyBoardScaler.SetRotation(colorToggle);


        Opening opening = new Opening(name,!colorToggle, snapPreview.TakePhoto(), moves);
        opening.SaveGame(name);

        

        //reset
        dummyBoard.ResetBoard(true);
        dummyBoardScaler.SetRotation(false);
        DiscardOpening();

        GameManager.instance.openings.Add(opening);
        GameManager.instance.openingTreesData.openingNames.Add(opening.name);
        GameManager.instance.openingTreesData.Save();

        boardPreviewLoader.LoadPreviews();
    }

    // Fenster beim nächsten Öffnen leer: Name, Züge und Farbe (Farbe blieb vorher schwarz, das Brett aber weiß)
    public void DiscardOpening()
    {
        board.ResetBoard(true);
        board.currentGame.movesMemory.Clear();
        nameInput.text = "";
        SetColor(false);
    }
    public void DeleteOpening()
    {
        board.ResetBoard(true);
        boardScaler.SetRotation(false);

    }
}

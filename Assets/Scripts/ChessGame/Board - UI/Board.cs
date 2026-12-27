using System.Collections.Generic;
using UnityEngine;
using System.Linq;
public class Board : MonoBehaviour
{   
    [Header("Current Objective")]
    public Game currentGame;
    public Opening opening;

    public GameController gameController;
    
    
    [Header("Util")]
    public AnimationHandler animationHandler;
    public DrawOnBoard drawOnBoard;
    public bool rotation = false;

    [Header("BoardDesign")]
    public PieceSet pieceSet;
    public Color boardColor1;
    public Color boardColor2;

    // ActionServices
    public ActionService actionService;
    // Fields
    public Field[] fields;
    // Pieces
    public Piece whiteKing;
    public Piece blackKing;

    public List<Piece> whitePieces = new List<Piece>();
    public List<Piece> blackPieces = new List<Piece>();

    //INITIALIZE
    public void Awake()
    {
        actionService = new ActionService(this);
        //LOAD BOARD

        //Pawns
        for (int i = 0; i < 8; i++)
        {
            fields[i + 8].piece = new Pawn(this, false, i + 8);
        }
        for (int i = 0; i < 8; i++)
        {
            fields[i + 48].piece = new Pawn(this, true, i + 48);
        }
        fields[0].piece = new Rook(this, false, 0);
        fields[1].piece = new Knight(this, false, 1);
        fields[2].piece = new Bishop(this, false, 2);
        fields[3].piece = new Queen(this, false, 3);
        fields[4].piece = new King(this, false, 4);
        fields[5].piece = new Bishop(this, false, 5);
        fields[6].piece = new Knight(this, false, 6);
        fields[7].piece = new Rook(this, false, 7);

        fields[56].piece = new Rook(this, true, 56);
        fields[57].piece = new Knight(this, true, 57);
        fields[58].piece = new Bishop(this, true, 58);
        fields[59].piece = new Queen(this, true, 59);
        fields[60].piece = new King(this, true, 60);
        fields[61].piece = new Bishop(this, true, 61);
        fields[62].piece = new Knight(this, true, 62);
        fields[63].piece = new Rook(this, true, 63);

        whiteKing = fields[60].piece; //WHITE AND BLACK KING 
        blackKing = fields[4].piece;
        for (int i = 48; i < 64; i++)
        {
            whitePieces.Add(fields[i].piece);
        }
        for (int i = 0; i < 16; i++)
        {
            blackPieces.Add(fields[i].piece);
        }

        //LOAD DEFAULT GAME

        currentGame = new Game(new PlayerData[] { new("Player 1", 0, true), new("Player 2", 0, false) });
    }
    public Move UndoMove(bool refreshGUI, bool animation){

        if (currentGame.playedMoves.Count == 0) { return null;}
        Piece piece = currentGame.playedMoves[currentGame.playedMoves.Count - 1].movedPiece;
        Move move = piece.undoMove(refreshGUI, animation);

        currentGame.movesMemory.Add(move);

        NextTurn(refreshGUI);
        return move;
    }
    public bool DoSimpleMove(Game.SimpleMove simpleMove, bool refreshGUI,bool animation) {
        //Debug.Log("specialrule: " + simpleMove.specialRule + " field1: " + getString(simpleMove.from) + " field2: " + getString(simpleMove.to) + " san: " + simpleMove.san);
        return DoMove(simpleMove.specialRule, BoardUtil.IndexToString(simpleMove.from), BoardUtil.IndexToString(simpleMove.to), refreshGUI,animation);
    }
    public bool DoMove(Move move, bool refreshGUI,bool animation)
    {
        string m1 = BoardUtil.IndexToString(move.from);
        string m2 = BoardUtil.IndexToString(move.to);
        return DoMove(move.specialRule, m1, m2, refreshGUI,animation);
    }
    //public bool doSANMove(string san, bool refreshGUI) {
    //        return doSimpleMove(SAN_Handler.SANToMove(this, san, currentGame.players[currentGame.currentPlayer].color, true), refreshGUI);
    //}
    public bool DoMove(int specialRule, string m1, string m2, bool refreshGUI, bool animation)
    {
        int fieldID_1 = BoardUtil.StringToIndex(m1);
        int fieldID_2 = BoardUtil.StringToIndex(m2);
        Piece piece = this.fields[fieldID_1].piece;

        if (piece == null) {
            Debug.Log("Piece is zero!");
            return false;
        }

        if (piece.color != currentGame.playerDatas[currentGame.currentPlayer].color) {
            Debug.Log("Piece is Wrong Color!");
            return false;
        }

        Move move = piece.doMove(fieldID_2, specialRule, GetPossible(m1, refreshGUI), refreshGUI, animation);
        
        move.check = GameRules.checkOchecks(this, !piece.color);
        move.checkMate = GameRules.checkCheckMate(this, !piece.color);
        //move.san = SAN_Handler.MoveToSAN(this, move);


        if (currentGame.movesMemory.Count != 0)
        {
            Move m = currentGame.movesMemory.Last();
            if (m.Equals(move))
            {
                currentGame.movesMemory.Remove(m);
            }
            else
            {
                currentGame.movesMemory.Clear();
            }
        }

        NextTurn(refreshGUI);
        return true;
    }
    public List<Vector2Int> GetPossible(string m1, bool refreshGUI)
    {
        int fieldID = BoardUtil.StringToIndex(m1);
        Piece piece = this.fields[fieldID].piece;

        if (piece == null)
        {
            Debug.Log("Piece is zero!");
            return new List<Vector2Int>();
        }

        if (piece.color != currentGame.playerDatas[currentGame.currentPlayer].color)
        {
            Debug.Log("Piece is Wrong Color!");
            return new List<Vector2Int>();
        }
        List<Vector2Int>  possibleMoves = new List<Vector2Int>();

        possibleMoves = piece.getPossibleMoves();
        possibleMoves = GameRules.removeChecks(fieldID, possibleMoves, this);
        this.drawOnBoard.drawPossibles(possibleMoves, refreshGUI);

        return possibleMoves;
    }
    
    private void NextTurn(bool refreshGUI)
    {
        //Move move = currentGame.moves[currentGame.moves.Count - 1];
        //string san = BoardUtil.MoveToSAN(this, move);
        //currentGame.moves[currentGame.moves.Count - 1].san = san;

        int x = this.currentGame.currentPlayer;
        this.currentGame.currentPlayer = (x + 1) % 2;
        this.drawOnBoard.refreshPossibles(refreshGUI);
        if(refreshGUI){
            actionService?.Cancel();
            this.drawOnBoard.DrawLastMove();
        }

        if(gameController != null)
            gameController.OnMoveDone(opening, currentGame);
           
        
    }



    public void ResetBoard(bool refreshGUI)
    {
        LoadPosition(FEN_Handler.GetStartPositionFen(), refreshGUI);
    }

    // Sets up any position. Returns false if the FEN is not a legal position:
    // unreadable FEN = board unchanged, wrong side in check = normal starting position.
    // movesMemory stays untouched, because ControllButtons.GoStart fills it right before.
    public bool LoadPosition(string fen, bool refreshGUI)
    {
        if (!FEN_Handler.IsValid(fen)) return false;
        FEN_Handler.FenData data = FEN_Handler.FENToPos(fen);

        whitePieces.Clear();
        blackPieces.Clear();
        whiteKing = null;
        blackKing = null;

        for (int i = 0; i < 64; i++)
        {
            Piece piece = null;
            if (data.pieceIds[i] != FEN_Handler.EMPTY_SQUARE_ID)
            {
                piece = CreatePiece(data.pieceIds[i], data.pieceColors[i] == FEN_Handler.WHITE, i);
                piece.hasMoved = HasMoved(piece, data.castlingRights);
                (piece.color ? whitePieces : blackPieces).Add(piece);
                if (piece is King) { if (piece.color) whiteKing = piece; else blackKing = piece; }
            }
            fields[i].SetPiece(piece, refreshGUI);
        }

        currentGame.playedMoves.Clear();
        currentGame.currentPlayer = data.isWhiteTurn ? 0 : 1;
        currentGame.startFen = fen;
        currentGame.startHalfMoves = data.halfMoveClock;
        if (refreshGUI)
        {
            actionService?.Cancel();
            drawOnBoard.refreshPossibles(true);
        }
        drawOnBoard.DrawLastMove();

        if (GameRules.checkOchecks(this, !data.isWhiteTurn))
        {
            ResetBoard(refreshGUI);
            return false;
        }
        return true;
    }
    private Piece CreatePiece(int id, bool color, int position)
    {
        switch (id)
        {
            case 0: return new Pawn(this, color, position);
            case 1: return new Bishop(this, color, position);
            case 2: return new Rook(this, color, position);
            case 3: return new Knight(this, color, position);
            case 4: return new Queen(this, color, position);
            default: return new King(this, color, position);
        }
    }
    // Pawn (double step) and King/Rook (castling) read hasMoved and rely on standing on their starting field
    private static bool HasMoved(Piece piece, string castlingRights)
    {
        int lastRow = piece.color ? 56 : 0;
        bool kingSide = castlingRights.Contains(piece.color ? "K" : "k");
        bool queenSide = castlingRights.Contains(piece.color ? "Q" : "q");

        if (piece is Pawn) return piece.position / 8 != (piece.color ? 6 : 1);
        if (piece is King) return piece.position != lastRow + 4 || !(kingSide || queenSide);
        if (piece is Rook) return !(kingSide && piece.position == lastRow + 7 || queenSide && piece.position == lastRow);
        return false;
    }
}

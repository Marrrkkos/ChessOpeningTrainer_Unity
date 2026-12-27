using UnityEngine;
using System.Text;
using System;

public class FEN_Handler
{
    public struct FenData
    {
        public int[] pieceIds;
        public int[] pieceColors;
        public bool isWhiteTurn;
        public string castlingRights;
        public string enPassant;
        public int halfMoveClock;
        public int fullMoveNumber;
    }
    public static string GetStartPositionFen()
    {
        return "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    }
    public const int EMPTY_SQUARE_ID = -1;
    public const int WHITE = 0;
    public const int BLACK = 1;

    public static string BoardToFEN(Board board)
    {
        StringBuilder fen = new StringBuilder();

        for (int i = 0; i < 8; i++)
        {
            int emptyCount = 0;

            for (int j = 0; j < 8; j++)
            {
                int fieldIndex = i * 8 + j;
                if(fieldIndex >= board.fields.Length) break;

                var field = board.fields[fieldIndex];

                if (field.piece != null)
                {
                    if (emptyCount > 0)
                    {
                        fen.Append(emptyCount);
                        emptyCount = 0;
                    }

                    bool isWhite = field.piece.color; 
                    char pieceChar = BoardUtil.IdToChar(field.piece.id, isWhite);
                    
                    fen.Append(pieceChar);
                }
                else
                {
                    emptyCount++;
                }
            }

            if (emptyCount > 0)
            {
                fen.Append(emptyCount);
            }

            if (i != 7)
            {
                fen.Append('/');
            }
        }

        string color = (board.currentGame.currentPlayer == WHITE) ? "w" : "b";
        fen.Append(" " + color);

        string castling = GetCastlingString(board); 
        fen.Append(" " + castling);

        string enPassant = GetEnPassantString(board);
        fen.Append(" " + enPassant);

        fen.Append(" " + GameRules.HalfMoveClock(board.currentGame));

        fen.Append(" 1");

        return fen.ToString();
    }

    // Is the board part of the FEN usable? 8 rows with 8 fields, one king per side, no pawns on the first or last row.
    // (Whether the side that is not to move stands in check is tested by Board.LoadPosition.)
    public static bool IsValid(string fen)
    {
        if (string.IsNullOrWhiteSpace(fen)) return false;

        string[] rows = fen.Trim().Split(' ')[0].Split('/');
        if (rows.Length != 8) return false;

        int whiteKings = 0, blackKings = 0;
        for (int row = 0; row < 8; row++)
        {
            int fields = 0;
            foreach (char c in rows[row])
            {
                if (c >= '1' && c <= '8') { fields += c - '0'; continue; }
                if (BoardUtil.CharToInt(c) == -1) return false;
                if ((c == 'p' || c == 'P') && (row == 0 || row == 7)) return false;
                if (c == 'K') whiteKings++;
                if (c == 'k') blackKings++;
                fields++;
            }
            if (fields != 8) return false;
        }
        return whiteKings == 1 && blackKings == 1;
    }

    public static FenData FENToPos(string fen)
    {
        FenData data = new FenData();
        data.pieceIds = new int[64];
        data.pieceColors = new int[64];
        
        for(int k = 0; k < 64; k++) 
        {
            data.pieceIds[k] = EMPTY_SQUARE_ID;
            data.pieceColors[k] = -1; 
        }

        string[] sections = fen.Trim().Split(' ');

        string placement = sections[0];
        int squareIndex = 0;

        for (int i = 0; i < placement.Length; i++)
        {
            char c = placement[i];

            if (c == '/') continue;

            if (char.IsDigit(c))
            {
                int emptySquares = c - '0';
                squareIndex += emptySquares;
            }
            else
            {
                int pieceID = BoardUtil.CharToInt(c);
                int pieceColor = char.IsUpper(c) ? WHITE : BLACK;
                
                if (squareIndex < 64)
                {
                    data.pieceIds[squareIndex] = pieceID;
                    data.pieceColors[squareIndex] = pieceColor;
                    squareIndex++;
                }
            }
        }

        if (sections.Length > 1)
        {
            data.isWhiteTurn = (sections[1] == "w");
        }
        else
        {
            data.isWhiteTurn = true;
        }

        if (sections.Length > 2)
        {
            data.castlingRights = sections[2];
        }
        else
        {
            data.castlingRights = "-";
        }

        if (sections.Length > 3)
        {
            data.enPassant = sections[3];
        }
        else
        {
            data.enPassant = "-";
        }

        data.fullMoveNumber = 1;
        if (sections.Length > 4) int.TryParse(sections[4], out data.halfMoveClock);
        if (sections.Length > 5) int.TryParse(sections[5], out data.fullMoveNumber);

        return data;
    }


    private static string GetCastlingString(Board board)
    {
        string castling = "";
        if (CanCastle(board, true, 63)) castling += "K";
        if (CanCastle(board, true, 56)) castling += "Q";
        if (CanCastle(board, false, 7)) castling += "k";
        if (CanCastle(board, false, 0)) castling += "q";
        return castling == "" ? "-" : castling;
    }
    private static bool CanCastle(Board board, bool color, int rookField)
    {
        Piece king = board.fields[color ? 60 : 4].piece;
        Piece rook = board.fields[rookField].piece;
        return king is King && king.color == color && !king.hasMoved
            && rook is Rook && rook.color == color && !rook.hasMoved;
    }

    private static string GetEnPassantString(Board board)
    {
        // TODO
        
        return "-"; 
    }
}
using System.Collections.Generic;

public enum EndgameGoal
{
    Checkmate = 0,
    Promote = 1,   // get a new queen (or rook) that survives the reply and wins
    Draw = 2
}

// One endgame position. The trainee always plays the side that is to move in the FEN.
public class EndgameExercise
{
    public readonly string id;      // never change: solved exercises are saved under this id
    public readonly string group;
    public readonly string name;
    public readonly EndgameGoal goal;
    public readonly string fen;

    private EndgameExercise(string id, string group, string name, EndgameGoal goal, string fen)
    {
        this.id = id;
        this.group = group;
        this.name = name;
        this.goal = goal;
        this.fen = fen;
    }

    public string GoalText => goal == EndgameGoal.Checkmate ? "Checkmate"
                            : goal == EndgameGoal.Promote ? "Promote and win"
                            : "Hold the draw";

    public static readonly List<EndgameExercise> All = new List<EndgameExercise>
    {
        new("mate_rooks",    "Basic mates", "Two rooks",               EndgameGoal.Checkmate, "8/8/8/4k3/8/8/8/R3K2R w - - 0 1"),
        new("mate_queen",    "Basic mates", "Queen",                   EndgameGoal.Checkmate, "8/8/8/4k3/8/8/8/3QK3 w - - 0 1"),
        new("mate_rook",     "Basic mates", "Rook",                    EndgameGoal.Checkmate, "8/8/8/4k3/8/8/8/4K2R w - - 0 1"),
        new("mate_bishops",  "Basic mates", "Two bishops",             EndgameGoal.Checkmate, "8/8/8/4k3/8/8/8/2B1KB2 w - - 0 1"),
        new("mate_knight",   "Basic mates", "Bishop and knight",       EndgameGoal.Checkmate, "8/8/8/4k3/8/8/8/2B1K1N1 w - - 0 1"),

        new("pawn_square",   "Pawn endings", "The square of the pawn", EndgameGoal.Promote,   "8/8/8/8/P6k/8/8/7K w - - 0 1"),
        new("pawn_front",    "Pawn endings", "King in front",          EndgameGoal.Promote,   "8/8/4k3/8/4K3/8/4P3/8 w - - 0 1"),
        new("pawn_hold",     "Pawn endings", "Hold the opposition",    EndgameGoal.Draw,      "4k3/8/8/4K3/4P3/8/8/8 b - - 0 1"),
        new("pawn_break",    "Pawn endings", "Breakthrough",           EndgameGoal.Promote,   "6k1/ppp5/8/PPP5/8/8/8/6K1 w - - 0 1"),
        new("pawn_reti",     "Pawn endings", "Réti's idea",            EndgameGoal.Draw,      "7K/8/k1P5/7p/8/8/8/8 w - - 0 1"),

        new("rook_lucena",   "Rook endings", "Lucena position",        EndgameGoal.Promote,   "1K6/1P1k4/8/8/8/8/r7/2R5 w - - 0 1"),
        new("rook_philidor", "Rook endings", "Philidor position",      EndgameGoal.Draw,      "4k3/7R/8/3KP3/8/r7/8/8 b - - 0 1"),
        new("rook_saavedra", "Rook endings", "Saavedra position",      EndgameGoal.Promote,   "8/8/1KP5/3r4/8/8/8/k7 w - - 0 1"),

        new("queen_pawn",    "Queen endings", "Queen against pawn",    EndgameGoal.Checkmate, "4Q1K1/8/8/8/8/8/1pk5/8 w - - 0 1"),
        new("queen_rook",    "Queen endings", "Queen against rook",    EndgameGoal.Checkmate, "1k6/1r6/2K5/Q7/8/8/8/8 w - - 0 1"),
        new("wrong_bishop",  "Bishop endings", "The wrong bishop",     EndgameGoal.Draw,      "7k/8/5K1P/8/8/3B4/8/8 b - - 0 1"),
    };
}

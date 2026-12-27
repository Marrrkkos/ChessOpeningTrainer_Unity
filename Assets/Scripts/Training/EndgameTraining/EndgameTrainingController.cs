using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Plays an endgame position against Stockfish until the goal is reached or missed.
public class EndgameTrainingController : MonoBehaviour
{
    private const int EngineTime = 400;        // milliseconds per reply
    private const float EngineTimeout = 10f;
    private const int HoldMoves = 20;          // a draw that still stands after this many own moves counts as held

    [Header("Board")]
    public Board board;
    public BoardScaler boardScaler;
    public CanvasGroup boardInput;             // blocks the board while Stockfish is to move
    public StockFishController engine;

    [Header("Panel")]
    public TMP_Text goalLabel;
    public TMP_Text exerciseName;
    public TMP_Text counter;
    public TMP_Text status;
    public TMP_Text hint;
    public Button nextButton;

    private static readonly Color Normal = new Color32(0xF4, 0xEA, 0xDC, 0xFF);
    private static readonly Color Right = new Color32(0x3D, 0xBE, 0x6A, 0xFF);
    private static readonly Color Wrong = new Color32(0xE8, 0x6A, 0x5F, 0xFF);

    private EndgameExercise exercise;
    private bool userColor;
    private bool running;
    private float engineDeadline = -1f;
    private int engineScore;                   // last score from Stockfish's point of view
    private readonly List<string> positions = new List<string>();   // for threefold repetition

    public void StartExercise(EndgameExercise newExercise)
    {
        Stop();
        exercise = newExercise;
        GameManager.instance.selectedExercise = exercise;

        board.opening = new Opening { name = "" };            // no repertoire arrows
        board.actionService = new ActionService(board);       // forget a half finished move or promotion
        board.currentGame.movesMemory.Clear();
        board.drawOnBoard.refreshPossibles(true);
        board.LoadPosition(exercise.fen, true);

        userColor = board.currentGame.currentPlayer == 0;
        boardScaler.SetRotation(!userColor);

        positions.Clear();
        engineScore = 0;
        RememberPosition();

        goalLabel.text = "● " + Lang.T("ENDGAME") + " · " + Lang.T(exercise.GoalText).ToUpper();
        exerciseName.text = Lang.T(exercise.name);
        counter.text = (EndgameExercise.All.IndexOf(exercise) + 1) + "/" + EndgameExercise.All.Count;
        hint.text = Lang.T(userColor ? "You play White against Stockfish" : "You play Black against Stockfish");
        HighlightNext(false);

        engine.opponentMode = true;
        board.gameController.MoveDone += OnMoveDone;
        running = true;
        UserToMove();
    }

    public void Restart() { StartExercise(exercise); }

    public void Next()
    {
        int index = EndgameExercise.All.IndexOf(exercise);
        StartExercise(EndgameExercise.All[(index + 1) % EndgameExercise.All.Count]);
    }

    public void Exit()
    {
        Stop();
        GameManager.instance.sceneSwitcher.Switch();
    }

    // Also called by RootSelecter when the board scene is left
    public void Stop()
    {
        running = false;
        engineDeadline = -1f;
        board.gameController.MoveDone -= OnMoveDone;
        engine.CancelMove();
        engine.opponentMode = false;
    }

    private void Update()
    {
        if (engineDeadline < 0f || Time.time < engineDeadline) return;
        engineDeadline = -1f;
        Show("Stockfish does not answer", Wrong);
        hint.text = Lang.T("Tap Restart to try again");
    }

    private void OnMoveDone()
    {
        if (!running) return;
        RememberPosition();
        if (CheckEnd()) return;

        if (UserIsToMove) UserToMove();
        else AskEngine();
    }

    private bool UserIsToMove => (board.currentGame.currentPlayer == 0) == userColor;

    private void UserToMove()
    {
        boardInput.blocksRaycasts = true;
        Show("Your move", Normal);
    }

    private void AskEngine()
    {
        boardInput.blocksRaycasts = false;
        Show("Stockfish is thinking", Normal);
        engineDeadline = Time.time + EngineTimeout;
        engine.AskForMove(board.currentGame, EngineTime, OnEngineMove);
    }

    private void OnEngineMove(string uci, int score)
    {
        engineDeadline = -1f;
        if (!running) return;
        engineScore = score;

        string from = uci.Substring(0, 2), to = uci.Substring(2, 2);
        int target = BoardUtil.StringToIndex(to);
        int promotion = uci.Length > 4 ? 5 + "qnrb".IndexOf(uci[4]) : -1;
        foreach (Vector2Int move in board.GetPossible(from, false))
        {
            if (move.x != target || (promotion != -1 && move.y != promotion)) continue;
            board.DoMove(move.y, from, to, true, true);
            return;
        }
        Debug.LogError("Stockfish move not possible: " + uci);
    }

    private bool CheckEnd()
    {
        GameRules.GameResult result = GameRules.GetResult(board);
        bool drawGoal = exercise.goal == EndgameGoal.Draw;

        if (result == GameRules.GameResult.Checkmate)
            return End(!UserIsToMove, UserIsToMove ? "Stockfish checkmated you" : "Checkmate");

        if (result == GameRules.GameResult.Running && positions.Count(p => p == positions.Last()) >= 3)
            result = GameRules.GameResult.Repetition;

        if (result != GameRules.GameResult.Running)
            return End(drawGoal, DrawText(result));

        if (!UserIsToMove) return false;

        List<Move> moves = board.currentGame.playedMoves;
        if (exercise.goal == EndgameGoal.Promote && engineScore < -200 && moves.Count >= 2 && moves[^2].specialRule >= 5
            && board.fields[moves[^2].to].piece is Piece piece && piece.color == userColor)
            return End(true, "Promoted and winning");

        if (drawGoal && moves.Count >= 2 * HoldMoves && Mathf.Abs(engineScore) < 150)
            return End(true, Lang.T("Draw held for {0} moves", HoldMoves));

        return false;
    }

    private bool End(bool solved, string reason)
    {
        Stop();
        boardInput.blocksRaycasts = false;
        TrainingStats.Current.AddEndgame(exercise.id, solved);

        Show(solved ? "Solved!" : "Not solved", solved ? Right : Wrong);
        hint.text = Lang.T(reason);
        HighlightNext(solved);

        AnimationHandler sounds = board.animationHandler;
        sounds.TonDazu(solved ? sounds.trainingFertigTon : sounds.falschTon);
        return true;
    }

    private static string DrawText(GameRules.GameResult result)
    {
        switch (result)
        {
            case GameRules.GameResult.Stalemate: return "Draw by stalemate";
            case GameRules.GameResult.FiftyMoves: return "Draw by the fifty-move rule";
            case GameRules.GameResult.Repetition: return "Draw by repetition";
            default: return "Draw: nobody can checkmate any more";
        }
    }

    private void RememberPosition()
    {
        // board, side to move and castling rights
        positions.Add(string.Join(" ", FEN_Handler.BoardToFEN(board).Split(' ').Take(3)));
    }

    // Skipping is always possible, after solving it is the main button
    private void HighlightNext(bool on)
    {
        nextButton.image.color = on ? new Color32(0xFF, 0xC4, 0x6B, 0xFF) : new Color32(0x2B, 0x21, 0x19, 0xFF);
        nextButton.GetComponentInChildren<TMP_Text>().color = on ? new Color32(0x15, 0x10, 0x0C, 0xFF) : Normal;
    }

    private void Show(string text, Color color)
    {
        status.text = Lang.T(text);
        status.color = color;
    }
}

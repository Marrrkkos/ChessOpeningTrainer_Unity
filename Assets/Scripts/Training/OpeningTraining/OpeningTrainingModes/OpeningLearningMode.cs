public class OpeningLearningMode : OpeningTrainerBase
{
    private int mistakeCount;
    private bool mistakeInLine;   // 09.12.: a line counts as "right" only if it was played without a mistake

    protected override void Bootstrap()
    {
        mistakeCount = 0;
        mistakeInLine = false;
        base.Bootstrap();
    }

    protected override void OnPlayerMoveCorrect(Move played)
    {
        AdvancePastCorrectMove();   // may complete the line → counters updated before the GUI reads them
        onGuiUpdateCallback?.Invoke(true, rightCounter, lineCounter - rightCounter, null);
    }

    protected override void OnPlayerMoveWrong(Move played)
    {
        board.UndoMove(true, false);
        mistakeCount++;
        mistakeInLine = true;
        // Same pendingNode stays active - player retries the same move until correct.
        onGuiUpdateCallback?.Invoke(false, rightCounter, lineCounter - rightCounter, pendingNode.move);
    }

    protected override void OnLineComplete()
    {
        lineCounter++;
        if (!mistakeInLine) rightCounter++;
        mistakeInLine = false;
        AdvanceToNextLineOrEnd();
    }
}

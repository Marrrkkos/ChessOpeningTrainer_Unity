using System;

public class OpeningTestingMode : OpeningTrainerBase
{
    protected override void OnPlayerMoveCorrect(Move played)
    {
        AdvancePastCorrectMove();
    }

    protected override void OnPlayerMoveWrong(Move played)
    {
        int wrongLines = Math.Max(1, CountLeavesWithinDepth(pendingNode));
        lineCounter += wrongLines;
        onGuiUpdateCallback?.Invoke(false, rightCounter, lineCounter - rightCounter, null);
        AdvanceToNextLineOrEnd();
    }

    protected override void OnLineComplete()
    {
        lineCounter++;
        rightCounter++;
        onGuiUpdateCallback?.Invoke(true, rightCounter, lineCounter - rightCounter, null);
        AdvanceToNextLineOrEnd();
    }
}

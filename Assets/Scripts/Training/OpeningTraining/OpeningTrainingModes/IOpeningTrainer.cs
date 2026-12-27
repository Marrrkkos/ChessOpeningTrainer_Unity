using System;

interface IOpeningTrainer
{
    public void InitTraining(Opening opening, int depth, Board board, Action<int, int, string> onGuiInitCallback, Action<float, float, float> onTrainingEndCallback);
    public Move GetNextTrainingBotMove();

    public void CheckPlayerMove(Action<bool, int, int, Move> onGuiUpdateCallback);
    public void ResetTraining();

}
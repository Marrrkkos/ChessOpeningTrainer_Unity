using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum TrainingMode
{
    Testing = 0,
    Randomized = 1,
    Learning = 2
}
public class OpeningTrainingController : MonoBehaviour
{
    public RootSelecter rootSelecter;


    [Header("Board")]
    public Board board;
    public BoardScaler boardScaler;


    [Header("TrainingPanel")]
    public TMP_Text percentNumber;
    public TMP_Text time;
    public TMP_Text openingName;
    public TMP_Text possibleLines;

    [Header("OpeningResult")]
    public OpeningResultController openingResultController;

    private readonly OpeningLearningMode openingLearningMode = new();
    private readonly OpeningTestingMode openingTestingMode = new();
    private readonly OpeningRandomizedMode openingRandomizedMode = new();

    private IOpeningTrainer currentOpeningTrainer;
    private Opening opening;
    private TrainingMode mode;

    private bool isProcessingInternalMove = false;

    private int totalLinesForGUI;
    private float trainingTimer;
    private bool timerRunning;
    private int letzteFertig;   // fertige Linien beim letzten GUI-Update (für den „Linie fertig“-Ton)

    private void Update()
    {
        if (timerRunning)
        {
            trainingTimer += Time.deltaTime;
            time.text = FormatTime(trainingTimer);
        }
    }

    private static string FormatTime(float seconds)
    {
        System.TimeSpan span = System.TimeSpan.FromSeconds(seconds);
        return span.ToString(@"mm\:ss");
    }

    public void InitTraining(Opening opening, int depth, TrainingMode mode)
    {

        if(opening.GetStartNode().children.Count == 0){rootSelecter.SetOpening(); return; }   // nichts nach der Startstellung → kein Training

        this.opening = opening;
        this.mode = mode;
        board.gameController.openingTrainingActive = true;

        board.drawOnBoard.arrow.ClearAllArrows();
        board.ResetBoard(true);
        boardScaler.SetRotation(!opening.color);


        switch (mode)
        {
            case TrainingMode.Learning:
                currentOpeningTrainer = openingLearningMode;
                break;
            case TrainingMode.Testing:
                currentOpeningTrainer = openingTestingMode;
                break;
            case TrainingMode.Randomized:
                currentOpeningTrainer = openingRandomizedMode;
                break;
        }

        // 09.12.: never subscribe twice (after Abort the old subscription stayed → every move was checked twice,
        // the second check undid the bot's reply and the training got stuck)
        board.gameController.MoveDone -= GameLoop;

        currentOpeningTrainer.InitTraining(opening, depth, board, InitGUI, OnTrainingEnded);

        // Start Game (not if it is already over, because there was nothing to play)
        if (board.gameController.openingTrainingActive) board.gameController.MoveDone += GameLoop;
        HinweisAktualisieren();

    }

    public void ResetTraining(bool restart)
    {
        board.gameController.openingTrainingActive = restart;

        board.drawOnBoard.arrow.ClearAllArrows();
        boardScaler.SetRotation(!opening.color);

        if (restart)
        {
            board.gameController.MoveDone -= GameLoop;
            currentOpeningTrainer.ResetTraining();
            InitGUI(totalLinesForGUI, 0, opening.name);
            if (board.gameController.openingTrainingActive) board.gameController.MoveDone += GameLoop;
            HinweisAktualisieren();
        }
        else
        {
            board.ResetBoard(true);
        }
    }

    // Bot plies are now resolved internally by the trainer (see OpeningTrainerBase),
    // so GameLoop only ever needs to validate the trainee's own move. The guard below
    // swallows the MoveDone events that the trainer's own internal DoMove/UndoMove
    // calls (line jumps, bot replies, undoing a wrong move) fire while this runs.
    private void GameLoop()
    {
        if (isProcessingInternalMove) return;

        isProcessingInternalMove = true;
        try
        {
            currentOpeningTrainer.CheckPlayerMove(UpdateGUI);
        }
        finally
        {
            isProcessingInternalMove = false;
        }
        HinweisAktualisieren();
    }

    // 11.12.: Trainingsmodus klar erkennbar (goldenes Label mit Modus) + Hinweis, wenn hier mehrere eigene Linien abzweigen
    static readonly Color Gold = new Color32(0xFF, 0xC4, 0x6B, 0xFF);
    private TMP_Text hinweis;
    private void HinweisAktualisieren()
    {
        Transform label = openingName.transform.parent.Find("TrainingLabel");
        if (label != null && label.TryGetComponent(out TMP_Text l))
        {
            l.text = "● TRAINING · " + Lang.T(mode.ToString()).ToUpper();
            l.color = Gold;
        }
        if (hinweis == null && label != null)
        {
            Transform karte = possibleLines.transform.parent;
            hinweis = Instantiate(label.gameObject, karte).GetComponent<TMP_Text>();
            hinweis.name = "MehrereLinienHinweis";
            var rt = hinweis.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -28); rt.sizeDelta = new Vector2(0, 40);
            hinweis.alignment = TextAlignmentOptions.Center;
            hinweis.characterSpacing = 0; hinweis.fontStyle = FontStyles.Normal; hinweis.fontSize = 30;
            hinweis.color = Gold;
        }
        int n = (currentOpeningTrainer as OpeningTrainerBase)?.EigeneZuegeHier ?? 0;
        if (hinweis != null) hinweis.text = n > 1 ? Lang.T("More than one line here – play any of your {0} moves", n) : "";
    }

    // 09.12.: Abort button – stop the running training (before: only the view switched, the training kept listening to moves and the timer kept running)
    public void AbortTraining()
    {
        board.gameController.MoveDone -= GameLoop;
        timerRunning = false;
        board.gameController.openingTrainingActive = false;
        board.drawOnBoard.arrow.ClearAllArrows();
        board.ResetBoard(true);
    }

    private void OnTrainingEnded(float allLines, float rightLines, float trainingTime)
    {
        board.gameController.MoveDone -= GameLoop;
        timerRunning = false;

        // 09.12.: Learning also ends on the result screen (before: silent jump back to the editor);
        // time comes from the controller's running timer (the trainer's own timer is never advanced → always 00:00)
        board.animationHandler.TonDazu(board.animationHandler.trainingFertigTon);
        openingResultController.SetResult(allLines, rightLines, trainingTimer);
        TrainingStats.Current.AddOpeningTraining(opening.name, (int)allLines, (int)rightLines, trainingTimer);
        rootSelecter.SetOpeningResult();
    }

    public void UpdateGUI(bool isCorrectMove, int correctMovesCount, int wrongMoveCount, Move correctMove)
    {
        int done = correctMovesCount + wrongMoveCount;
        // 11.12.: Töne – falscher Zug / Linie fertig (ein richtiger Zug klingt schon über den Zug-Ton)
        var ah = board.animationHandler;
        if (!isCorrectMove) ah.TonDazu(ah.falschTon);
        else if (done > letzteFertig && timerRunning) ah.TonDazu(ah.linieFertigTon);
        letzteFertig = done;
        float percent = done > 0 ? (correctMovesCount / (float)done) * 100f : 0f;

        percentNumber.text = done > 0 ? percent.ToString("0") + "%" : "-";   // noch keine Linie fertig → „-“ statt „0%“
        possibleLines.text = done + "/" + totalLinesForGUI;

        // v82 Design (nur Anzeige): Learning – nach einem Fehlzug zeigt ein Pfeil den richtigen Zug (wurde schon übergeben,
        // aber nicht angezeigt); beim nächsten Update (richtiger Zug) verschwindet er wieder.
        board.drawOnBoard.arrow.ClearAllArrows();
        if (mode == TrainingMode.Learning && !isCorrectMove && correctMove != null)
            board.drawOnBoard.drawArrow(correctMove.from, correctMove.to, 0);
    }
    public void InitGUI(int allLinesCount, int rightCount, string openingNameText)
    {
        totalLinesForGUI = allLinesCount;
        letzteFertig = 0;

        percentNumber.text = "-";
        possibleLines.text = rightCount + "/" + allLinesCount;
        openingName.text = openingNameText;

        trainingTimer = 0f;
        time.text = FormatTime(trainingTimer);
        timerRunning = true;
    }

}

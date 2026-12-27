using Unity.VisualScripting;
using UnityEngine;

public class RootSelecter : MonoBehaviour
{
    [Header("General GameObjects")]
    public GameObject InGameSettings;

    public GameObject MainPanel;

    [Header("Opening GameObjects")]
    public GameObject OpeningTrainingCreator;
    public GameObject OpeningTraining;
    public GameObject OpeningResult;
    [Header("GameSense GameObjects")]
    public GameObject GameSense;
    [Header("Endgame GameObjects")]
    public GameObject Endgame;
    public EndgameTrainingController endgameTrainingController;
    [Header("GameView GameObjects")]
    //public GameObject GameView;

    [Header("Loaders")]
    public OpeningLoader openingLoader;

    [Header("MiniGamesInitializer")]
    public GameSenseTrainingController gameSenseTrainingController;
    public BoardRootScaler boardRootScaler;

    public void OnEnable()
    {
        string selected = GameManager.instance.selectedMode;
        if(selected == "GameSense")
        {
            GameSense.SetActive(true);
            gameSenseTrainingController.InitTrainig();
        }else if( selected == "Opening")
        {
            MainPanel.SetActive(true);
            openingLoader.LoadOpening();
        }else if( selected == "Endgame")
        {
            Endgame.SetActive(true);
            endgameTrainingController.StartExercise(GameManager.instance.selectedExercise);
        }else if(selected == "GameView")
        {
            //GameView.SetActive(true);
        }
    }
    public void OnDisable()
    {
        SetDefault();
    }

    public void SetDefault()
    {
        
        //boardRootScaler.SetEngineSetUp();

        if (endgameTrainingController) endgameTrainingController.Stop();
        if (endgameTrainingController) endgameTrainingController.engine.Pause(false);

        // Beim Beenden/Szenenwechsel sind Panels evtl. schon zerstört → nur ausblenden, was noch existiert
        foreach (var panel in new[] { MainPanel, InGameSettings, OpeningResult, OpeningTraining, OpeningTrainingCreator, Endgame })
            if (panel) panel.SetActive(false);
    }
    public void SetOpeningTraining()
    {
        OpeningResult.SetActive(false);
        OpeningTrainingCreator.SetActive(false);
        MainPanel.SetActive(false); 
        OpeningTraining.SetActive(true);
        endgameTrainingController.engine.Pause(true);

        //boardRootScaler.SetTrainingSetUp();
    }
    public void SetGameSenseTraining()
    {
        
    }
    public void SetOpeningTrainingCreation()
    {
        OpeningTrainingCreator.SetActive(true);
    }
    public void SetOpeningResult()
    {
        OpeningResult.SetActive(true);
    }
    public void SetOpening()
    {
        OpeningTrainingCreator.SetActive(false);
        OpeningTraining.SetActive(false);
        OpeningResult.SetActive(false);
        InGameSettings.SetActive(false);
        MainPanel.SetActive(true);
        endgameTrainingController.engine.Pause(false);
        
         //boardRootScaler.SetEngineSetUp();
    }
    public void SetIngameSettings()
    {
        InGameSettings.SetActive(true);
    }
    
}
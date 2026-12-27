using System.Collections.Generic;
using UnityEngine;

using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    
    public static GameManager instance;
    public SceneSwitcher sceneSwitcher;
    [Header("DataBases")]
    public PieceSetDataBase pieceSetData;

    public string selectedMode = "";
    public List <Opening> openings = new ();
    public OpeningTreesData openingTreesData = new();
    public Opening selcetedOpening = new();
    public EndgameExercise selectedExercise;

    public Settings settings = new Settings();
    //SingleTon
    void Awake() {
        // Release-Build: keine Log-Ausgaben (kosten Zeit und landen im Android-Log). Im Editor und Development Build bleiben sie an.
        Debug.unityLogger.logEnabled = Debug.isDebugBuild;
        // Android läuft ohne Vorgabe mit 30 fps → flüssige Animationen nur mit 60 (vSync aus, sonst wird targetFrameRate ignoriert)
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(instance);
            settings = Settings.Load();
        }
        else {
            Destroy(gameObject);
        }
    
    }
    public void OnMoveDone()
    {
        
    }
}

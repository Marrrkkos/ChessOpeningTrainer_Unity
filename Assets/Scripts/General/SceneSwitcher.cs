using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneSwitcher : MonoBehaviour
{
    [SerializeField] private string sceneAName = "MainScene";
    [SerializeField] private string sceneBName = "ChessBoardScene";

    private Scene sceneA, sceneB;

    async void Start()
    {
        await SceneManager.LoadSceneAsync(sceneAName, LoadSceneMode.Additive);
        await SceneManager.LoadSceneAsync(sceneBName, LoadSceneMode.Additive);

        sceneA = SceneManager.GetSceneByName(sceneAName);
        sceneB = SceneManager.GetSceneByName(sceneBName);

        // 08.12. Design: Szenenwechsel blendet weich über statt hart umzuschalten
        foreach (var s in new[] { sceneA, sceneB })
            foreach (var obj in s.GetRootGameObjects())
                if (obj.GetComponentInChildren<Canvas>(true) && !obj.GetComponent<Einblenden>())
                    { var e = obj.AddComponent<Einblenden>(); e.dauer = 0.25f; e.startSkala = 1f; }

        SetSceneState(sceneA, true);
        SetSceneState(sceneB, false);
    }

    public void Switch()
    {
        bool isAActive = sceneA.GetRootGameObjects()[0].activeSelf;
        
        SetSceneState(sceneA, !isAActive);
        SetSceneState(sceneB, isAActive);
    }

    private void SetSceneState(Scene scene, bool state)
    {
        // RootSelecter starts the selected mode in OnEnable, so everything it uses has to be awake before.
        // The order of the root objects is not the same on every device.
        GameObject starter = null;
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            if (state && obj.GetComponent<RootSelecter>()) starter = obj;
            else obj.SetActive(state);
        }
        if (starter) starter.SetActive(true);

        if (state) SceneManager.SetActiveScene(scene);
    }
}

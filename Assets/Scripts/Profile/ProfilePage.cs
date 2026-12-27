using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Profile" page of the main menu: shows TrainingStats.
public class ProfilePage : MonoBehaviour
{
    public TMP_Text streak;
    public TMP_Text streakHint;
    public TMP_Text accuracy;
    public TMP_Text lines;
    public TMP_Text trainings;
    public TMP_Text time;
    public TMP_Text endgames;
    public Slider endgameProgress;
    public TMP_Text weakestName;
    public TMP_Text weakestAccuracy;
    public Button weakestButton;

    private void Awake() { weakestButton.onClick.AddListener(OpenWeakest); }

    // Also runs when coming back from the board scene
    private void OnEnable() { Lang.Changed += Show; Show(); }
    private void OnDisable() { Lang.Changed -= Show; }

    public void Show()
    {
        TrainingStats stats = TrainingStats.Current;

        streak.text = stats.CurrentStreak == 1 ? Lang.T("1 day") : Lang.T("{0} days", stats.CurrentStreak);
        streakHint.text = Lang.T(stats.trainings == 0 ? "Finish a training to start your streak"
                        : stats.TrainedToday ? "You trained today"
                        : "Train today to keep going");

        accuracy.text = Percent(stats.Accuracy, stats.lines);
        lines.text = stats.lines.ToString();
        trainings.text = stats.trainings.ToString();
        int minutes = Mathf.RoundToInt(stats.seconds / 60f);
        time.text = minutes < 60 ? Lang.T("{0} min", minutes) : Lang.T("{0} h {1} min", minutes / 60, minutes % 60);

        int solved = EndgameExercise.All.Count(e => stats.solvedEndgames.Contains(e.id));
        endgames.text = Lang.T("{0} of {1} solved", solved, EndgameExercise.All.Count);
        endgameProgress.value = solved / (float)EndgameExercise.All.Count;

        TrainingStats.OpeningStat weakest = stats.Weakest;
        weakestName.text = weakest != null ? weakest.name : Lang.T("Train at least 5 lines of an opening");
        weakestAccuracy.text = weakest != null ? Percent(weakest.Accuracy, weakest.lines) : "";
        weakestButton.interactable = weakest != null;
    }

    private static string Percent(float value, int count) { return count > 0 ? Mathf.RoundToInt(value * 100f) + "%" : "-"; }

    private void OpenWeakest()
    {
        string name = TrainingStats.Current.Weakest?.name;
        Opening opening = GameManager.instance.openings.Find(o => o.name == name);
        if (opening == null) return;
        GameManager.instance.selcetedOpening = opening;
        GameManager.instance.selectedMode = "Opening";
        GameManager.instance.sceneSwitcher.Switch();
    }
}

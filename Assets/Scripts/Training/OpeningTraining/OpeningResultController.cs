using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class OpeningResultController : MonoBehaviour
{
    public OpeningTrainingController openingTrainingController;

    public TMP_Text AllLines;
    public TMP_Text RightLines;
    public TMP_Text WrongLines;
    public TMP_Text Percentage;
    public TMP_Text time;
    

    public void SetResult(float allLines, float rightLines, float time)
    {
        // v53: nur Anzeige-Format (vorher z. B. „33.33333%“ und Sekunden als Kommazahl)
        AllLines.text = allLines + "";
        RightLines.text = rightLines + "";
        WrongLines.text = allLines-rightLines + "";
        Percentage.text = allLines > 0 ? Mathf.RoundToInt((rightLines/allLines) * 100) + "%" : "–";
        int s = Mathf.Max(0, Mathf.FloorToInt(time));
        this.time.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    public void RestartTrainig()
    {
        openingTrainingController.ResetTraining(true);
    }
    public void Continue()
    {
        openingTrainingController.ResetTraining(false);
    }
}
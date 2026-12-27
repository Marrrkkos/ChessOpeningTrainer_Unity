using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    public Slider musicStrength;
    public Slider soundStrength;


    public Slider engineArrowCountSlider;
    public Slider engineStrengthSlider;

    // Row "Cores": copy of the row "Arrows", placed below it. The card gets higher for it.
    private Slider engineCoresSlider;
    private TMP_Text engineCoresText;
    private const float RowHeight = 100f;

    private void Awake()
    {
        var arrows = (RectTransform)engineArrowCountSlider.transform.parent;
        var row = Instantiate(arrows, arrows.parent);
        row.name = "Cores";
        row.anchoredPosition -= new Vector2(0, RowHeight);
        var label = (RectTransform)Instantiate(arrows.parent.Find("ArrowCountText"), arrows.parent);
        label.name = "CoresText";
        label.anchoredPosition -= new Vector2(0, RowHeight);
        engineCoresText = label.GetComponent<TMP_Text>();

        var slider = row.GetComponentInChildren<Slider>(true);
        var changed = slider.onValueChanged;                 // SaveSettings
        slider.onValueChanged = new Slider.SliderEvent();    // not while the limits are set
        slider.wholeNumbers = true;
        slider.minValue = 1;
        slider.maxValue = Settings.MaxCores;
        slider.onValueChanged = changed;
        engineCoresSlider = slider;

        var card = (RectTransform)arrows.parent.parent;
        card.sizeDelta += new Vector2(0, RowHeight);
        ((RectTransform)card.Find("GeneralSettings")).offsetMax -= new Vector2(0, RowHeight);
        ((RectTransform)card.parent.Find("GoBackButton")).anchoredPosition += new Vector2(0, RowHeight);
    }

    private void ShowCores() { engineCoresText.text = Lang.T("Cores: {0}", (int)engineCoresSlider.value); }

    public void SaveSettings()
    {
        //GENERAL
        GameManager.instance.settings.musicStrength = musicStrength.value;   // Regler 0..1 – (int) machte daraus 0 oder 1
        GameManager.instance.settings.soundStrength = soundStrength.value;

        //STOCKFISH
        GameManager.instance.settings.engineArrowCount = (int)engineArrowCountSlider.value;
        GameManager.instance.settings.engineStrength = (int)engineStrengthSlider.value;
        GameManager.instance.settings.engineCores = (int)engineCoresSlider.value;
        ShowCores();

        GameManager.instance.settings.Save();
    }
    public void OnEnable()
    {
        //GENERAL
        // WithoutNotify: sonst löst jeder Regler SaveSettings aus und speichert die noch alten Werte der übrigen Regler
        musicStrength.SetValueWithoutNotify(GameManager.instance.settings.musicStrength);
        soundStrength.SetValueWithoutNotify(GameManager.instance.settings.soundStrength);

        //STOCKFISH
        engineStrengthSlider.SetValueWithoutNotify(GameManager.instance.settings.engineStrength);
        engineArrowCountSlider.SetValueWithoutNotify(GameManager.instance.settings.engineArrowCount);
        engineCoresSlider.SetValueWithoutNotify(GameManager.instance.settings.EngineCores);
        ShowCores();
    }
    public void OnDisable()
    {
        PlayerPrefs.Save();
    }
}

using UnityEngine;

[System.Serializable]
public class Settings
{
    // GENERAL
    public float musicStrength = 1;
    public float soundStrength = 1;

    // STOCKFISH
    public int engineArrowCount = 1;
    public int engineStrength = 10;
    public int engineCores = 0;   // 0 = not chosen yet

    // The phone starts with one core (battery, heat), the PC with half of them
    public static int MaxCores => Mathf.Max(1, SystemInfo.processorCount);
    public int EngineCores => engineCores > 0 ? Mathf.Min(engineCores, MaxCores) : Breitbild.Aktiv ? Mathf.Max(1, MaxCores / 2) : 1;

    // 09.12.: Einstellungen überleben jetzt einen App-Neustart (vorher bei jedem Start zurückgesetzt)
    const string Schluessel = "settings";

    public void Save()
    {
        PlayerPrefs.SetString(Schluessel, JsonUtility.ToJson(this));   // auf die Platte: SettingsController.OnDisable
    }

    public static Settings Load()
    {
        string json = PlayerPrefs.GetString(Schluessel, "");
        return json == "" ? new Settings() : JsonUtility.FromJson<Settings>(json);
    }
}

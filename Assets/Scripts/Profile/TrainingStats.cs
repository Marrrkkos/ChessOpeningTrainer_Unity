using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

// Everything the profile page shows. Only sums are stored, not every single attempt.
public class TrainingStats
{
    public class OpeningStat
    {
        public string name;
        public int lines;
        public int rightLines;
        [JsonIgnore] public float Accuracy => lines > 0 ? rightLines / (float)lines : 0f;
    }

    public int trainings;
    public int lines;
    public int rightLines;
    public float seconds;
    public string lastDay = "";
    public int streak;
    public List<string> solvedEndgames = new List<string>();
    public List<OpeningStat> openings = new List<OpeningStat>();

    private static string SavePath => Path.Combine(Application.persistentDataPath, "training_stats.json");
    private static TrainingStats current;
    public static TrainingStats Current => current ??= Load();

    private static TrainingStats Load()
    {
        try
        {
            if (File.Exists(SavePath))
                return JsonConvert.DeserializeObject<TrainingStats>(File.ReadAllText(SavePath)) ?? new TrainingStats();
        }
        catch (Exception e) { Debug.LogError("Training statistics not readable: " + e.Message); }
        return new TrainingStats();
    }

    public void Save()
    {
        File.WriteAllText(SavePath, JsonConvert.SerializeObject(this));
        Cloud.RequestSync();
    }

    // Values of another device (see Cloud.SyncStats)
    public static void Combine(TrainingStats other)
    {
        List<string> solved = Current.solvedEndgames.Union(other.solvedEndgames).ToList();
        if (other.trainings > Current.trainings) current = other;
        else if (solved.Count == Current.solvedEndgames.Count) return;   // nothing new
        current.solvedEndgames = solved;
        File.WriteAllText(SavePath, JsonConvert.SerializeObject(current));
    }

    public void AddOpeningTraining(string opening, int allLines, int right, float time)
    {
        OpeningStat stat = openings.Find(o => o.name == opening);
        if (stat == null) openings.Add(stat = new OpeningStat { name = opening });
        stat.lines += allLines;
        stat.rightLines += right;

        lines += allLines;
        rightLines += right;
        seconds += time;
        AddTraining();
    }

    public void AddEndgame(string id, bool solved)
    {
        if (solved && !solvedEndgames.Contains(id)) solvedEndgames.Add(id);
        AddTraining();
    }

    private void AddTraining()
    {
        trainings++;
        string today = Day(0);
        if (lastDay != today) streak = lastDay == Day(-1) ? streak + 1 : 1;
        lastDay = today;
        Save();
    }

    // A streak is over when yesterday was missed
    [JsonIgnore] public int CurrentStreak => lastDay == Day(0) || lastDay == Day(-1) ? streak : 0;
    [JsonIgnore] public bool TrainedToday => lastDay == Day(0);
    [JsonIgnore] public float Accuracy => lines > 0 ? rightLines / (float)lines : 0f;

    // Needs a few lines, otherwise one mistake decides it
    [JsonIgnore] public OpeningStat Weakest => openings.Where(o => o.lines >= 5).OrderBy(o => o.Accuracy).FirstOrDefault();

    private static string Day(int offset) => DateTime.Now.AddDays(offset).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public void RenameOpening(string oldName, string newName)
    {
        OpeningStat stat = openings.Find(o => o.name == oldName);
        if (stat == null) return;
        stat.name = newName;
        Save();
    }

    public void RemoveOpening(string name)
    {
        if (openings.RemoveAll(o => o.name == name) > 0) Save();
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class JoshuaAblationStudy
{
    const string ScenePath = "Assets/Joshua/Scenes/Joshua_VillageEvolution.unity";
    const string CsvPath = "Assets/Joshua/Data/evolution_metrics.csv";
    const string SummaryPath = "Assets/Joshua/Data/experiment_summary.md";
    static readonly string[] Conditions = { "Full", "NoDangerZones", "NoAlarms", "StaticDragon", "NoSocialCues" };

    static JoshuaAblationStudy()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += ResumePending;
    }

    static void ResumePending()
    {
        if (!SessionState.GetBool("JoshuaAblation.Pending", false) || EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        SessionState.SetBool("JoshuaAblation.Pending", false);
        StartJob(SessionState.GetInt("JoshuaAblation.Index", 0));
    }

    [MenuItem("Joshua/Run Quick Ablation Study")]
    public static void RunQuick()
    {
        Run(new[] { 42, 43, 44, 45 }, 20);
    }

    public static void Run(int[] seeds, int generations)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before starting the ablation study");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        string tag = "ABL" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        SessionState.SetBool("JoshuaAblation.Running", true);
        SessionState.SetString("JoshuaAblation.Seeds", string.Join(",", Array.ConvertAll(seeds, x => x.ToString())));
        SessionState.SetInt("JoshuaAblation.Generations", generations);
        SessionState.SetInt("JoshuaAblation.Index", 0);
        SessionState.SetString("JoshuaAblation.Tag", tag);
        StartJob(0);
    }

    static int[] Seeds()
    {
        return Array.ConvertAll(SessionState.GetString("JoshuaAblation.Seeds", "42").Split(','), int.Parse);
    }

    static void StartJob(int index)
    {
        int[] seeds = Seeds();
        PlayerPrefs.SetInt("JoshuaAblation.Active", 1);
        PlayerPrefs.SetInt("JoshuaAblation.RunDone", 0);
        PlayerPrefs.SetString("JoshuaAblation.Condition", Conditions[index % Conditions.Length]);
        PlayerPrefs.SetInt("JoshuaAblation.Seed", seeds[index / Conditions.Length]);
        PlayerPrefs.SetInt("JoshuaAblation.Generations", SessionState.GetInt("JoshuaAblation.Generations", 10));
        PlayerPrefs.SetFloat("JoshuaAblation.Speed", 50f);
        PlayerPrefs.SetString("JoshuaAblation.Tag", SessionState.GetString("JoshuaAblation.Tag", "ABL"));
        PlayerPrefs.Save();
        EditorApplication.isPlaying = true;
    }

    static void ClearPrefs()
    {
        string[] keys = { "Active", "RunDone", "Condition", "Seed", "Generations", "Speed", "Tag" };
        for (int i = 0; i < keys.Length; i++)
            PlayerPrefs.DeleteKey("JoshuaAblation." + keys[i]);
        PlayerPrefs.Save();
        SessionState.SetBool("JoshuaAblation.Running", false);
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool("JoshuaAblation.Running", false)) return;

        if (PlayerPrefs.GetInt("JoshuaAblation.RunDone", 0) != 1)
        {
            ClearPrefs();
            Debug.LogWarning("Ablation study aborted");
            return;
        }

        int next = SessionState.GetInt("JoshuaAblation.Index", 0) + 1;
        int total = Seeds().Length * Conditions.Length;
        if (next < total)
        {
            SessionState.SetInt("JoshuaAblation.Index", next);
            SessionState.SetBool("JoshuaAblation.Pending", true);
            return;
        }

        string tag = SessionState.GetString("JoshuaAblation.Tag", "ABL");
        int generations = SessionState.GetInt("JoshuaAblation.Generations", 10);
        ClearPrefs();
        WriteSummary(tag, generations);
    }

    static float Mean(List<float> v)
    {
        float s = 0f;
        for (int i = 0; i < v.Count; i++) s += v[i];
        return v.Count > 0 ? s / v.Count : 0f;
    }

    static float Std(List<float> v)
    {
        if (v.Count < 2) return 0f;
        float m = Mean(v);
        float s = 0f;
        for (int i = 0; i < v.Count; i++) s += (v[i] - m) * (v[i] - m);
        return Mathf.Sqrt(s / (v.Count - 1));
    }

    static void AppendTable(StringBuilder sb, string title, string[] lines, string tag, int from, int to)
    {
        string[] header = lines[0].Split(',');
        Dictionary<string, int> col = new Dictionary<string, int>();
        for (int i = 0; i < header.Length; i++) col[header[i]] = i;

        string[] metrics = { "BestFitness", "AvgFitness", "AliveCount", "ArmedPct", "ForagerPct", "SentinelPct", "SlayerPct", "Alarms", "VillagersEaten", "CoopHits", "DragonDefeats" };
        Dictionary<string, Dictionary<string, Dictionary<string, List<float>>>> data = new Dictionary<string, Dictionary<string, Dictionary<string, List<float>>>>();
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split(',');
            if (f.Length < header.Length || !f[col["RunID"]].StartsWith(tag)) continue;
            int gen = int.Parse(f[col["Generation"]], CultureInfo.InvariantCulture);
            if (gen < from || gen > to) continue;
            string cond = f[col["Condition"]];
            string run = f[col["RunID"]];
            if (!data.ContainsKey(cond)) data[cond] = new Dictionary<string, Dictionary<string, List<float>>>();
            if (!data[cond].ContainsKey(run)) data[cond][run] = new Dictionary<string, List<float>>();
            for (int m = 0; m < metrics.Length; m++)
            {
                if (!data[cond][run].ContainsKey(metrics[m])) data[cond][run][metrics[m]] = new List<float>();
                data[cond][run][metrics[m]].Add(float.Parse(f[col[metrics[m]]], CultureInfo.InvariantCulture));
            }
        }

        sb.AppendLine("## " + title);
        sb.AppendLine();
        sb.Append("| Condition | Runs |");
        for (int m = 0; m < metrics.Length; m++) sb.Append(" " + metrics[m] + " |");
        sb.AppendLine();
        sb.Append("|---|---|");
        for (int m = 0; m < metrics.Length; m++) sb.Append("---|");
        sb.AppendLine();
        for (int c = 0; c < Conditions.Length; c++)
        {
            if (!data.ContainsKey(Conditions[c])) continue;
            Dictionary<string, Dictionary<string, List<float>>> runs = data[Conditions[c]];
            sb.Append("| " + Conditions[c] + " | " + runs.Count + " |");
            for (int m = 0; m < metrics.Length; m++)
            {
                List<float> perRun = new List<float>();
                foreach (KeyValuePair<string, Dictionary<string, List<float>>> run in runs)
                    perRun.Add(Mean(run.Value[metrics[m]]));
                sb.Append(" " + Mean(perRun).ToString("F2", CultureInfo.InvariantCulture) + " ± " + Std(perRun).ToString("F2", CultureInfo.InvariantCulture) + " |");
            }
            sb.AppendLine();
        }
        sb.AppendLine();
    }

    static void WriteSummary(string tag, int generations)
    {
        string[] lines = File.ReadAllLines(CsvPath);
        int lateFrom = generations / 2 + 1;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Ablation study summary");
        sb.AppendLine();
        sb.AppendLine("Study tag: `" + tag + "`  ");
        sb.AppendLine("Generations per run: " + generations + "  ");
        sb.AppendLine("Each run is reduced to its own mean over the phase first; cells show the mean and standard deviation across runs (seeds).");
        sb.AppendLine();
        AppendTable(sb, "Early phase (generations 1-5)", lines, tag, 1, 5);
        AppendTable(sb, "Late phase (generations " + lateFrom + "-" + generations + ")", lines, tag, lateFrom, generations);
        sb.AppendLine("Runs share initial worlds per seed, but agent dynamics depend on frame timing, so repeated runs of the same seed are close but not bit-identical.");

        File.WriteAllText(SummaryPath, sb.ToString());
        AssetDatabase.Refresh();
        Debug.Log("Ablation study finished: " + SummaryPath);
    }
}

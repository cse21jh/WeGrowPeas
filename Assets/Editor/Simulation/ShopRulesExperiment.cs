using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 상점 규칙 실험. 지금 규칙과 새 규칙(<see cref="ShopRules"/>)을 같은 시드로 완두콩·땅콩 모두 돌린다.
/// 새 규칙에서 일반 가격이 남는 돈(번 골드 - 세금 - 고정 물품 - 리롤)의 1/3이 되게 기본가를 보정해 한 번 더 돌리고,
/// 모두 <see cref="ReportPath"/>에 남긴다. Tools > 상점 규칙 실험
/// </summary>
public static class ShopRulesExperiment
{
    public const string ReportPath = "Temp/ShopRules/report.txt";

    [MenuItem("Tools/상점 규칙 실험")]
    private static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Run(500);
        EditorUtility.RevealInFinder(ReportPath);
    }

    /// <param name="rules">새 규칙의 처음 수치. 비우면 기본값.</param>
    public static string Run(int runs, ShopRules rules = null, int firstSeed = 3000001)
    {
        rules ??= new ShopRules();
        var sb = new StringBuilder();
        var watch = Stopwatch.StartNew();
        try
        {
            var bases = new List<double>();
            foreach (string species in new[] { PlantIds.Pea, PlantIds.Peanut })
            {
                RunOne(sb, species, false, rules, runs, firstSeed);
                SimConfig config = RunOne(sb, species, true, rules, runs, firstSeed, out List<SimRunResult> results);
                if (SimulatorWindow.TryFitPrices(config, results, out _, out double keepBase, out _)) bases.Add(keepBase);
            }

            if (bases.Count > 0)
            {
                double average = 0;
                foreach (double b in bases) average += b;
                average /= bases.Count;
                ShopRules tuned = Scale(rules, average / rules.commonPrice);
                sb.AppendLine($"##### 보정: 기본가 ×{average / rules.commonPrice:F2} → 일반 {tuned.commonPrice}, 희귀 {tuned.rarePrice}, 특수 {tuned.specialPrice}, 전설 {tuned.legendaryPrice} (지수 {tuned.priceExponent:F2}) #####").AppendLine();
                foreach (string species in new[] { PlantIds.Pea, PlantIds.Peanut })
                    RunOne(sb, species, true, tuned, runs, firstSeed, "보정한 새 규칙");
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        sb.AppendLine($"전체 {watch.Elapsed.TotalSeconds:F0}초");
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, sb.ToString(), new UTF8Encoding(true));
        UnityEngine.Debug.Log($"[상점 규칙 실험] {ReportPath}");
        return sb.ToString();
    }

    private static void RunOne(StringBuilder sb, string species, bool newShop, ShopRules rules, int runs, int firstSeed)
        => RunOne(sb, species, newShop, rules, runs, firstSeed, out _);

    private static void RunOne(StringBuilder sb, string species, bool newShop, ShopRules rules, int runs, int firstSeed, string label)
        => RunOne(sb, species, newShop, rules, runs, firstSeed, out _, label);

    private static SimConfig RunOne(StringBuilder sb, string species, bool newShop, ShopRules rules, int runs, int firstSeed,
        out List<SimRunResult> results, string label = null)
    {
        var config = new SimConfig
        {
            runs = runs,
            firstSeed = firstSeed,
            species = species,
            shopRules = newShop,
            rules = rules,
        };
        string title = $"{species} / {label ?? (newShop ? "새 규칙" : "지금 규칙")}";
        var watch = Stopwatch.StartNew();
        results = RunSimulator.RunMany(config, i =>
            !EditorUtility.DisplayCancelableProgressBar("상점 규칙 실험", $"{title} {i}/{runs}", (float)i / runs));
        sb.AppendLine($"===== {title} =====");
        sb.AppendLine(SimulatorWindow.BuildReport(config, results));
        sb.AppendLine($"{watch.Elapsed.TotalSeconds:F1}초").AppendLine();
        return config;
    }

    private static ShopRules Scale(ShopRules source, double factor)
    {
        ShopRules copy = JsonUtility.FromJson<ShopRules>(JsonUtility.ToJson(source));
        copy.commonPrice = Round100(source.commonPrice * factor);
        copy.rarePrice = Round100(source.rarePrice * factor);
        copy.specialPrice = Round100(source.specialPrice * factor);
        copy.legendaryPrice = Round100(source.legendaryPrice * factor);
        copy.rerollPrice = Round100(source.rerollPrice * factor);
        return copy;
    }

    private static int Round100(double value) => Math.Max(100, (int)Math.Round(value / 100) * 100);
}

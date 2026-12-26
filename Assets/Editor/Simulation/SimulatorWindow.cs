using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>판을 여러 번 돌려 결과를 보는 창. Tools > 판 시뮬레이터</summary>
public class SimulatorWindow : EditorWindow
{
    [SerializeField] private SimConfig config = new SimConfig();
    private string report = "";
    private List<SimRunResult> results;
    private Vector2 scroll;
    private int tuneSeconds = 180;

    [MenuItem("Tools/판 시뮬레이터")]
    private static void Open() => GetWindow<SimulatorWindow>("판 시뮬레이터");

    private void OnGUI()
    {
        config.runs = Mathf.Max(1, EditorGUILayout.IntField("판 수", config.runs));
        config.firstSeed = EditorGUILayout.IntField("첫 시드", config.firstSeed);
        config.days = Mathf.Clamp(EditorGUILayout.IntField("목표 일차", config.days), 1, 200);
        int plant = EditorGUILayout.Popup("식물", config.species == PlantIds.Peanut ? 1 : 0, new[] { PlantIds.Pea, PlantIds.Peanut });
        config.species = plant == 1 ? PlantIds.Peanut : PlantIds.Pea;
        config.bot = (SimBotKind)EditorGUILayout.EnumPopup("봇", config.bot);
        config.dawnStage = Mathf.Clamp(EditorGUILayout.IntField("새벽 단계", config.dawnStage), 0, DawnSystem.StageCount);
        config.startGold = EditorGUILayout.IntField("시작 골드", config.startGold);
        config.breedAttempts = EditorGUILayout.IntField("교배 횟수", config.breedAttempts);
        config.buyItems = EditorGUILayout.Toggle("아이템 구매", config.buyItems);
        config.allUnlocked = EditorGUILayout.Toggle("모든 아이템 해금", config.allUnlocked);
        config.rotationCount = Mathf.Max(0, EditorGUILayout.IntField("로테이션 칸 수", config.rotationCount));
        config.buySeedlings = EditorGUILayout.Toggle("모종 구매", config.buySeedlings);
        config.payTax = EditorGUILayout.Toggle("세금", config.payTax);

        config.bugs = EditorGUILayout.Toggle("벌레", config.bugs);
        config.bugReaction = Mathf.Max(0f, EditorGUILayout.FloatField("벌레 잡는 시간(초)", config.bugReaction));
        config.curses = EditorGUILayout.Toggle("저주 (새벽 단계에 따라)", config.curses);
        config.requests = EditorGUILayout.Toggle("의뢰", config.requests);
        config.specialItems = EditorGUILayout.Toggle("특수 아이템", config.specialItems);
        config.shopRules = EditorGUILayout.Toggle("새 상점 규칙 (구매권·판당 1회)", config.shopRules);
        if (config.shopRules)
        {
            config.rules ??= new ShopRules();
            config.rules.ticketsPerBlock = EditorGUILayout.IntField("  5일마다 구매권", config.rules.ticketsPerBlock);
            config.rules.maxTickets = EditorGUILayout.IntField("  구매권 최대", config.rules.maxTickets);
            config.rules.commonPrice = EditorGUILayout.IntField("  일반 기본가", config.rules.commonPrice);
            config.rules.rarePrice = EditorGUILayout.IntField("  희귀 기본가", config.rules.rarePrice);
            config.rules.specialPrice = EditorGUILayout.IntField("  특수 기본가", config.rules.specialPrice);
            config.rules.legendaryPrice = EditorGUILayout.IntField("  전설 기본가", config.rules.legendaryPrice);
            config.rules.priceExponent = EditorGUILayout.FloatField("  가격 지수 (세금^지수)", config.rules.priceExponent);
        }

        EditorGUILayout.HelpBox("특성과 교배 시간 제한은 아직 없습니다. 벌레는 정해진 시간 뒤에 잡는 것으로 칩니다. "
            + "절대 수치보다 값을 바꾸기 전후의 비교로 읽어 주세요. 밸런스를 크게 바꿨으면 봇도 다시 튜닝해야 공정합니다.", MessageType.Info);

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("돌리기", GUILayout.Height(28))) Run();
        tuneSeconds = EditorGUILayout.IntField("봇 튜닝 시간(초)", tuneSeconds);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || config.bot != SimBotKind.Planner))
            if (GUILayout.Button("지금 설정으로 봇 튜닝 (그동안 에디터가 멈춥니다)")) Tune();
        using (new EditorGUI.DisabledScope(results == null))
            if (GUILayout.Button("CSV로 저장")) SaveCsv();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(report, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private void Run()
    {
        var watch = Stopwatch.StartNew();
        try
        {
            results = RunSimulator.RunMany(config, i =>
                !EditorUtility.DisplayCancelableProgressBar("판 시뮬레이터", $"{i}/{config.runs}", (float)i / config.runs));
        }
        finally { EditorUtility.ClearProgressBar(); }
        report = BuildReport(config, results) + $"\n{watch.Elapsed.TotalSeconds:F1}초";
    }

    // 찾은 값은 이 창에서만 쓴다. 계속 쓰려면 SimBotParams의 기본값에 옮긴다.
    private void Tune()
    {
        var log = new StringBuilder();
        var target = JsonUtility.FromJson<SimConfig>(JsonUtility.ToJson(config));
        target.runs = 80;
        config.botParams = SimBotTuner.Tune(new[] { target }, config.botParams, tuneSeconds, Environment.TickCount, log);
        report = log + SimBotTuner.Describe(config.botParams).Replace(';', (char)10);
    }

    public static string BuildReport(SimConfig config, List<SimRunResult> results)
    {
        int n = results.Count, cleared = 0, taxDeaths = 0, bugDeaths = 0;
        var deaths = new int[config.days + 1];
        var hits = new long[Wave.NumberOfWave];
        var faced = new long[Wave.NumberOfWave];
        var wipes = new int[Wave.NumberOfWave];
        foreach (var r in results)
        {
            if (r.Cleared) cleared++;
            else deaths[r.DeathDay]++;
            if (r.DiedToTax) taxDeaths++;
            else if (r.DiedToBug) bugDeaths++;
            else if (!r.Cleared) wipes[(int)r.DeathWave]++;
            for (int i = 0; i < hits.Length; i++) { hits[i] += r.WaveHits[i]; faced[i] += r.WaveFaced[i]; }
        }

        (double low, double high) = Wilson(cleared, n);
        var sb = new StringBuilder();
        sb.AppendLine($"{n}판, {config.species}, 봇 {config.bot}, 새벽 {config.dawnStage}, 시드 {config.firstSeed}~");
        sb.AppendLine($"{config.days}일 클리어 {100.0 * cleared / n:F1}%  (95% 구간 {low * 100:F1}~{high * 100:F1}%)");
        sb.AppendLine($"세금 때문에 전멸 {taxDeaths}판");
        double requests = 0, curses = 0, bugs = 0, eaten = 0;
        foreach (var r in results) { requests += r.RequestsCompleted; curses += r.CursesApplied; bugs += r.BugsKilled; eaten += r.PlantsEaten; }
        sb.AppendLine($"판마다 달성한 의뢰 {requests / n:F1}개, 겪은 단발형 저주 {curses / n:F1}일");
        sb.AppendLine($"판마다 잡은 벌레 {bugs / n:F1}마리, 벌레에게 먹힌 식물 {eaten / n:F1}포기, 벌레 때문에 전멸 {bugDeaths}판");
        sb.AppendLine();
        sb.AppendLine("일차 | 도달 전 전멸(누적) | 그날 전멸 | 남은 식물 평균 | 골드 평균");
        int dead = 0;
        for (int day = 1; day <= config.days; day++)
        {
            dead += deaths[day];
            if (day % 5 != 0 && day != 1 && day != config.days) continue;
            double plants = 0, gold = 0; int alive = 0;
            foreach (var r in results)
                if (r.Plants.Count >= day) { alive++; plants += r.Plants[day - 1]; gold += r.GoldByDay[day - 1]; }
            sb.AppendLine(alive == 0 ? $"{day,4} | {100.0 * dead / n,6:F1}% | {deaths[day],5} | - | -"
                : $"{day,4} | {100.0 * dead / n,6:F1}% | {deaths[day],5} | {plants / alive,5:F1} | {gold / alive,8:F0}");
        }
        sb.AppendLine();
        sb.AppendLine("웨이브 | 한 번에 못 버틴 식물 평균 | 전멸시킨 판");
        for (int i = 0; i < hits.Length; i++)
            if (faced[i] > 0) sb.AppendLine($"{(WaveType)i} | {(double)hits[i] / faced[i]:F2} | {wipes[i]}");
        AppendBlocks(sb, config, results);
        AppendSpecialItems(sb, results);
        AppendItems(sb, results);
        return sb.ToString();
    }

    // 특수 아이템은 봇이 무작위로 고르므로, 하나라도 받은 판끼리 클리어율과 버틴 날을 견줄 수 있다
    private static void AppendSpecialItems(StringBuilder sb, List<SimRunResult> results)
    {
        var rows = new Dictionary<string, (int runs, int cleared, double days)>();
        int total = 0, totalCleared = 0; double totalDays = 0;
        foreach (var r in results)
        {
            if (r.SpecialItems.Count == 0) continue;
            total++; totalDays += r.Plants.Count; if (r.Cleared) totalCleared++;
            string first = r.SpecialItems[0]; // 첫 선물만 본다. 두 번째부터는 오래 산 판에만 있다
            rows.TryGetValue(first, out var row);
            rows[first] = (row.runs + 1, row.cleared + (r.Cleared ? 1 : 0), row.days + r.Plants.Count);
        }
        if (total == 0) return;

        var sorted = new List<KeyValuePair<string, (int runs, int cleared, double days)>>(rows);
        sorted.Sort((a, b) => (b.Value.days / b.Value.runs).CompareTo(a.Value.days / a.Value.runs));
        sb.AppendLine().AppendLine($"첫 특수 아이템 | 판 | 클리어 (95% 구간) | 버틴 날 평균  (전체 {100.0 * totalCleared / total:F1}%, {totalDays / total:F1}일)");
        foreach (var kv in sorted)
        {
            (double low, double high) = Wilson(kv.Value.cleared, kv.Value.runs);
            sb.AppendLine($"{kv.Key} | {kv.Value.runs} | {100.0 * kv.Value.cleared / kv.Value.runs:F1}% ({low * 100:F0}~{high * 100:F0}) | {kv.Value.days / kv.Value.runs:F1}");
        }
    }

    // 늦게 산 아이템은 오래 산 판에만 있어 좋아 보인다(생존 편향). 그래서 처음 산 날 이후 며칠을 더 버텼는지와,
    // 같은 날까지 살아 있던 다른 판이 버틴 날을 견준다.
    private static void AppendItems(StringBuilder sb, List<SimRunResult> results)
    {
        var buyers = new Dictionary<string, List<SimRunResult>>();
        foreach (var r in results)
            foreach (string name in r.FirstBought.Keys)
            {
                if (!buyers.TryGetValue(name, out var list)) buyers[name] = list = new List<SimRunResult>();
                list.Add(r);
            }
        if (buyers.Count == 0) return;

        var survivedFrom = new Dictionary<int, double>();
        double AverageAfter(int day)
        {
            if (survivedFrom.TryGetValue(day, out double cached)) return cached;
            double sum = 0; int n = 0;
            foreach (var r in results)
                if (r.Plants.Count >= day) { sum += r.Plants.Count - day; n++; }
            return survivedFrom[day] = n == 0 ? 0 : sum / n;
        }

        var rows = new List<(string name, int count, double diff)>();
        foreach (var kv in buyers)
        {
            double diff = 0; int n = 0;
            foreach (var r in kv.Value)
            {
                int day = r.FirstBought[kv.Key];
                if (r.Plants.Count < day) continue;
                diff += r.Plants.Count - day - AverageAfter(day);
                n++;
            }
            if (n > 0) rows.Add((kv.Key, n, diff / n));
        }
        rows.Sort((a, b) => b.diff.CompareTo(a.diff));
        sb.AppendLine().AppendLine("아이템 | 산 판 | 산 뒤 더 버틴 날(같은 날 생존 판 평균 대비)");
        foreach (var row in rows) sb.AppendLine($"{row.name} | {row.count} | {row.diff:+0.0;-0.0;0.0}");
    }

    // 5일 구간마다 번 골드와 상점 지출. "가격/수입"은 상점 규칙의 일반 가격을 그 구간에 번 골드에 견준다(목표 25~35%).
    private static void AppendBlocks(StringBuilder sb, SimConfig config, List<SimRunResult> results)
    {
        ShopRules rules = config.rules ?? new ShopRules();
        int blocks = config.days / rules.blockDays;
        if (blocks == 0 || results.Count == 0) return;

        sb.AppendLine().AppendLine("구간 | 판 | 번 골드 | 세금 | 고정 물품 지출 | 리롤 지출 | 남는 돈 | 로테이션 지출 | 로테이션 구매 | 남은 구매권 | 일반 가격 | 가격/수입 | 가격/남는 돈");
        var points = new List<BlockPoint>();
        for (int b = 0; b < blocks; b++)
        {
            int from = b * rules.blockDays, to = from + rules.blockDays;
            double earned = 0, rotation = 0, fixedSpent = 0, reroll = 0, bought = 0, tickets = 0;
            int n = 0;
            foreach (var r in results)
            {
                if (r.EarnedByDay.Count < to) continue; // 구간 끝까지 산 판만
                n++;
                for (int d = from; d < to; d++)
                {
                    earned += r.EarnedByDay[d];
                    rotation += r.RotationSpentByDay[d];
                    fixedSpent += r.FixedSpentByDay[d];
                    reroll += r.RerollSpentByDay[d];
                    bought += r.RotationBoughtByDay[d];
                }
                tickets += r.TicketsByDay[to - 1];
            }
            int price = rules.RotationPrice(ItemRarity.Common, to);
            if (n == 0)
            {
                sb.AppendLine($"{from + 1}-{to} | 0 | - | - | - | - | - | - | - | - | {price} | - | -");
                continue;
            }
            earned /= n;
            double tax = PaidTax(to);
            // 남는 돈: 번 골드에서 실제로 낸 세금과 고정 물품·리롤 지출을 뺀 것. 로테이션 아이템에 쓸 수 있는 돈이다.
            double spare = earned - tax - fixedSpent / n - reroll / n;
            points.Add(new BlockPoint(b, TaxLevel(to), earned, spare));
            string ratio = earned > 0 ? $"{price / earned * 100:F0}%" : "-";
            string spareRatio = spare > 0 ? $"{price / spare * 100:F0}%" : "-";
            sb.AppendLine($"{from + 1}-{to} | {n} | {earned:F0} | {tax:F0} | {fixedSpent / n:F0} | {reroll / n:F0} | {spare:F0} | {rotation / n:F0} | {bought / n:F2} | {tickets / n:F2} | {price} | {ratio} | {spareRatio}");
        }

        var rarity = new double[4];
        foreach (var r in results)
            for (int i = 0; i < rarity.Length; i++) rarity[i] += r.RotationBoughtByRarity[i];
        double runs = results.Count;
        sb.AppendLine($"판마다 산 로테이션 아이템: 일반 {rarity[0] / runs:F1}, 희귀 {rarity[1] / runs:F1}, 특수 {rarity[2] / runs:F1}, 전설 {rarity[3] / runs:F2}");

        AppendPriceFit(sb, rules, points, blocks);
    }

    private readonly struct BlockPoint
    {
        public readonly int block;
        /// <summary>가격 배수를 정하는 세금 수준(<see cref="TaxLevel"/>). 낸 세금과 다를 수 있다.</summary>
        public readonly double tax;
        public readonly double income, spare;
        public BlockPoint(int block, double tax, double income, double spare)
        {
            this.block = block;
            this.tax = tax;
            this.income = income;
            this.spare = spare;
        }
    }

    /// <summary>
    /// 일반 가격이 "남는 돈"(번 골드 - 세금 - 고정 물품 - 리롤)의 1/3쯤 되는 일반 기본가를 구한다. 첫 구간과 마지막 구간은 뺀다.
    /// keepBase는 지금 지수를 유지할 때, fittedBase는 지수를 남는 돈이 느는 속도(spareBeta)에 맞출 때의 값이다.
    /// </summary>
    public static bool TryFitPrices(SimConfig config, List<SimRunResult> results, out double spareBeta, out double keepBase, out double fittedBase)
    {
        ShopRules rules = config.rules ?? new ShopRules();
        int blocks = config.days / rules.blockDays;
        var points = new List<BlockPoint>();
        for (int b = 0; b < blocks; b++)
        {
            int to = (b + 1) * rules.blockDays;
            double earned = 0, spent = 0;
            int n = 0;
            foreach (var r in results)
            {
                if (r.EarnedByDay.Count < to) continue;
                n++;
                for (int d = to - rules.blockDays; d < to; d++)
                {
                    earned += r.EarnedByDay[d];
                    spent += r.FixedSpentByDay[d] + r.RerollSpentByDay[d];
                }
            }
            if (n == 0) continue;
            points.Add(new BlockPoint(b, TaxLevel(to), earned / n, (earned - spent) / n - PaidTax(to)));
        }
        return TryFit(rules, points, blocks, out _, out spareBeta, out keepBase, out fittedBase);
    }

    private const double TargetSpareRatio = 1.0 / 3;

    private static bool TryFit(ShopRules rules, List<BlockPoint> points, int blocks,
        out double incomeBeta, out double spareBeta, out double keepBase, out double fittedBase)
    {
        incomeBeta = spareBeta = keepBase = fittedBase = 0;
        var usable = points.FindAll(p => p.block > 0 && p.block < blocks - 1 && p.tax > 0 && p.income > 0 && p.spare > 0);
        if (usable.Count < 3) return false;

        incomeBeta = Slope(usable, p => p.income);
        double beta = Slope(usable, p => p.spare);
        spareBeta = beta;

        double BaseFor(double exponent)
        {
            double sum = 0;
            foreach (var p in usable) sum += Math.Pow(p.tax / 1000, exponent) / p.spare;
            return TargetSpareRatio / (sum / usable.Count);
        }
        keepBase = BaseFor(rules.priceExponent);
        fittedBase = BaseFor(Math.Max(0, beta));
        return true;
    }

    // log(값) = a + slope * log(세금 / 1000) 의 기울기
    private static double Slope(List<BlockPoint> points, Func<BlockPoint, double> value)
    {
        double mx = 0, my = 0;
        foreach (var p in points) { mx += Math.Log(p.tax / 1000); my += Math.Log(value(p)); }
        mx /= points.Count;
        my /= points.Count;
        double sxy = 0, sxx = 0;
        foreach (var p in points)
        {
            double x = Math.Log(p.tax / 1000) - mx;
            sxy += x * (Math.Log(value(p)) - my);
            sxx += x * x;
        }
        return sxx > 0 ? sxy / sxx : 0;
    }

    // 그 구간에 실제로 낸 세금(새벽 배수 포함). 엔딩 날 세금은 걷지 않는다(TaxState.SettleAtEnding).
    private static double PaidTax(int blockEndDay)
        => blockEndDay == EndlessMode.StartStage ? 0 : TaxSchedule.GetTaxAmount(blockEndDay);

    // 상점 가격 배수를 정하는 세금 수준. ShopRules.PriceMultiplier처럼 새벽 배수를 빼고, 엔딩 날도 표의 값을 쓴다.
    private static double TaxLevel(int blockEndDay)
    {
        double tax = TaxSchedule.GetTaxAmount(blockEndDay);
        double dawn = GameRun.Dawn.taxMultiplier;
        return dawn > 0 ? tax / dawn : tax;
    }

    // 수입과 남는 돈이 세금에 따라 느는 속도, 그리고 일반 가격이 남는 돈의 1/3이 되는 기본가
    private static void AppendPriceFit(StringBuilder sb, ShopRules rules, List<BlockPoint> points, int blocks)
    {
        if (!TryFit(rules, points, blocks, out double incomeBeta, out double spareBeta, out double keep, out double fitted)) return;
        sb.AppendLine($"구간 수입 ≈ 세금^{incomeBeta:F2}, 남는 돈 ≈ 세금^{spareBeta:F2} (첫 구간과 마지막 구간 제외).");
        sb.AppendLine($"일반 가격을 남는 돈의 {TargetSpareRatio:P0}로 맞추려면:");
        sb.AppendLine($"  지수 {rules.priceExponent:F2} 유지 → 일반 기본가 {Math.Round(keep / 100) * 100:F0} (지금 {rules.commonPrice}, 모든 등급 ×{keep / rules.commonPrice:F2})");
        sb.AppendLine($"  지수 {Math.Max(0, spareBeta):F2} → 일반 기본가 {Math.Round(fitted / 100) * 100:F0} (모든 구간이 같은 비율)");
    }

    /// <summary>비율의 95% 신뢰 구간.</summary>
    private static (double, double) Wilson(int success, int n)
    {
        if (n == 0) return (0, 1);
        const double z = 1.96;
        double p = (double)success / n, d = 1 + z * z / n;
        double c = (p + z * z / (2 * n)) / d, h = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / d;
        return (Math.Max(0, c - h), Math.Min(1, c + h));
    }

    private void SaveCsv()
    {
        string path = EditorUtility.SaveFilePanel("결과 저장", "", "sim.csv", "csv");
        if (string.IsNullOrEmpty(path)) return;
        var sb = new StringBuilder("seed,cleared,deathDay,diedToTax,deathWave,gold\n");
        foreach (var r in results)
            sb.AppendLine($"{r.Seed},{(r.Cleared ? 1 : 0)},{r.DeathDay},{(r.DiedToTax ? 1 : 0)},{r.DeathWave},{r.Gold}");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}

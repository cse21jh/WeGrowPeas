using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 강화 웨이브: 그날의 웨이브에 기믹이 하나 붙는다. 새벽 단계가 높을수록 자주 온다.
/// 오늘이 강화 웨이브인지와 다음 추첨에 쓸 값을 갖는다. 대상과 수치는 <see cref="WaveGimmickRules"/>가 정한다.
/// </summary>
public sealed class WaveGimmickState
{
    /// <summary>오늘의 웨이브가 강화 웨이브인가.</summary>
    public bool IsActive { get; private set; }

    /// <summary>마지막 강화 웨이브 뒤로 그냥 지나간 웨이브 수. 이만큼 다음 확률이 오른다.</summary>
    public int Misses { get; private set; }

    /// <summary>바람: 왼쪽(0번 세로줄 쪽)에서 불어오는가. 강화된 바람이 올 때마다 다시 정한다.</summary>
    public bool WindFromLeft { get; private set; }

    /// <summary>
    /// 오늘의 웨이브가 정해졌을 때 강화 여부를 굴린다.
    /// 확률은 새벽 단계의 값에서 시작해 빗나갈 때마다 그만큼씩 오르고, 한 번 오면 처음으로 돌아간다.
    /// </summary>
    public void Roll(WaveType wave)
    {
        IsActive = false;
        if (!WaveGimmickRules.HasGimmick(wave)) return; // 기믹이 없는 웨이브는 세지 않는다

        float chance = GameRun.Dawn.waveGimmickChancePercent * (Misses + 1);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (WaveGimmickDebug.TakeForced()) chance = 100f; // 디버그 패널(F11)
#endif
        if (chance <= 0f) return; // 강화 웨이브가 없는 판

        if (GameRun.Rng.Gimmick.Range(0f, 100f) >= chance)
        {
            Misses++;
            return;
        }

        IsActive = true;
        Misses = 0;
        if (wave == WaveType.Wind) WindFromLeft = GameRun.Rng.Gimmick.Range(0, 2) == 0;
    }

    /// <summary>오늘 웨이브가 사라졌다(타임 머신). 기믹도 함께 사라진다.</summary>
    public void Cancel() => IsActive = false;

    /// <summary>이어하기: 저장해 둔 값으로 되돌린다.</summary>
    public void Restore(bool isActive, int misses, bool windFromLeft)
    {
        IsActive = isActive;
        Misses = misses;
        WindFromLeft = windFromLeft;
    }
}

/// <summary>
/// 강화 웨이브의 대상과 수치. 화면의 경고 표시와 웨이브 판정이 같은 함수로 대상을 구한다.
/// 낮 동안 실시간으로 벌어지는 기믹(해충의 큰 벌레, 폭우의 번개, 더위의 불)은 게임 쪽에만 있다.
/// </summary>
public static class WaveGimmickRules
{
    public const string ResourcePath = "Data/WaveGimmickConfig";

    private static WaveGimmickConfig config;

    /// <summary>수치. Resources의 <see cref="WaveGimmickConfig"/> 에셋을 쓰고, 없으면 코드 기본값을 쓴다.</summary>
    public static WaveGimmickConfig Config
    {
        get
        {
            if (config == null) config = Resources.Load<WaveGimmickConfig>(ResourcePath);
            if (config == null) config = ScriptableObject.CreateInstance<WaveGimmickConfig>();
            return config;
        }
    }

    public static void Reload() => config = null;

    /// <summary>기믹이 붙을 수 있는 웨이브인가. 자연사에는 기믹이 없다.</summary>
    public static bool HasGimmick(WaveType wave) => wave != WaveType.Aging && wave != WaveType.None;

    /// <summary>대상 식물의 저항력에 그날만 곱하는 값. 저항력을 건드리지 않는 기믹이면 1.</summary>
    public static float GetResistanceMultiplier(WaveType wave)
    {
        switch (wave)
        {
            case WaveType.Wind: return Config.windResistanceMultiplier;
            case WaveType.Flood: return Config.floodResistanceMultiplier;
            case WaveType.Drought: return Config.droughtResistanceMultiplier;
            case WaveType.Cold: return Config.coldResistanceMultiplier;
            default: return 1f;
        }
    }

    /// <summary>대상 조건에 들어가는 숫자. 홍수는 잠기는 가로줄, 가뭄과 추위는 이웃 수. 설명 문구에 쓴다.</summary>
    public static int GetConditionNumber(WaveType wave)
    {
        switch (wave)
        {
            case WaveType.Flood: return Config.floodRow;
            case WaveType.Drought: return Config.droughtNeighborCount;
            case WaveType.Cold: return Config.coldNeighborCount;
            default: return 0;
        }
    }

    /// <summary>
    /// 오늘 웨이브에서 저항력이 깎이는 식물의 칸을 모은다.
    /// 강화 웨이브가 아니거나 저항력을 건드리지 않는 기믹이면 비어 있다. 완두와 땅콩만 대상이다.
    /// </summary>
    public static void CollectWeakened(PlantBoard board, WaveType wave, WaveGimmickState gimmick, List<int> cells)
    {
        cells.Clear();
        if (!gimmick.IsActive) return;

        switch (wave)
        {
            case WaveType.Wind:
                CollectWindFront(board, gimmick.WindFromLeft, cells);
                break;

            case WaveType.Flood:
                int row = Config.floodRow - 1;
                for (int idx = 0; idx < board.CellCount; idx++)
                    if (idx % PlantBoard.RowCount == row && IsTarget(board, idx)) cells.Add(idx);
                break;

            case WaveType.Drought:
                for (int idx = 0; idx < board.CellCount; idx++)
                    if (IsTarget(board, idx) && CountNeighbors(board, idx) >= Config.droughtNeighborCount) cells.Add(idx);
                break;

            case WaveType.Cold:
                for (int idx = 0; idx < board.CellCount; idx++)
                    if (IsTarget(board, idx) && CountNeighbors(board, idx) < Config.coldNeighborCount) cells.Add(idx);
                break;
        }
    }

    // 가로줄마다 바람이 오는 쪽에서 처음 만나는 식물이 뒤를 막아 준다.
    // 그 식물이 완두나 땅콩이 아니면(고추, 스프링클러 등) 그 줄에는 대상이 없다.
    private static void CollectWindFront(PlantBoard board, bool fromLeft, List<int> cells)
    {
        for (int row = 0; row < PlantBoard.RowCount; row++)
        {
            for (int i = 0; i < board.MaxCol; i++)
            {
                int col = fromLeft ? i : board.MaxCol - 1 - i;
                int idx = col * PlantBoard.RowCount + row;
                if (!HasPlant(board, idx)) continue;

                if (IsTarget(board, idx)) cells.Add(idx);
                break;
            }
        }
    }

    private static bool IsTarget(PlantBoard board, int idx)
        => board.States.TryGetValue(idx, out PlantState plant) && plant.IsMovableKind && !plant.IsDying;

    private static bool HasPlant(PlantBoard board, int idx)
        => board.States.TryGetValue(idx, out PlantState plant) && !plant.IsDying;

    // 위, 아래, 왼쪽, 오른쪽 칸의 식물 수. 종류는 가리지 않는다.
    private static int CountNeighbors(PlantBoard board, int idx)
    {
        int row = idx % PlantBoard.RowCount;
        int count = 0;
        if (row > 0 && HasPlant(board, idx - 1)) count++;
        if (row < PlantBoard.RowCount - 1 && HasPlant(board, idx + 1)) count++;
        if (HasPlant(board, idx - PlantBoard.RowCount)) count++; // 밭 밖의 칸 번호에는 식물이 없다
        if (HasPlant(board, idx + PlantBoard.RowCount)) count++;
        return count;
    }
}

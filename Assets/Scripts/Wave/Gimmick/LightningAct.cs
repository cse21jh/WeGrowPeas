using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 폭우: 낮 동안 일정 간격으로 무작위 칸에 번개가 떨어진다.
/// 먼저 그 칸에 경고가 뜨고, 경고 시간이 지나면 번개가 떨어져 그 칸의 완두나 땅콩이 죽는다.
/// 경고가 떠 있는 동안 식물을 다른 칸으로 옮기거나 들고 있으면 피한다.
/// 떨어지기 직전에는 화면이 잠깐 어두워지고, 떨어지는 순간 번쩍인 뒤 서서히 밝아진다.
/// </summary>
public sealed class LightningAct : WaveGimmickAct
{
    private const int NoCell = -1;

    private readonly WaveGimmickMarks warning = new WaveGimmickMarks(ResourcePaths.WaveGimmickWarningPrefab);
    private readonly GameObject strikePrefab = Resources.Load<GameObject>(ResourcePaths.WaveGimmickLightningPrefab);

    private float timer;              // 지금 단계(대기 또는 경고)가 끝날 때까지
    private int warnedCell = NoCell;  // 경고가 떠 있는 칸
    private LightningDarknessVisual darkness; // 번개 앞뒤로 화면을 덮는 어둠. 프리팹이 없으면 쓰지 않는다

    // 번개와 번개 사이에서 경고가 떠 있지 않은 시간
    private static float IdleSeconds => Mathf.Max(0.5f, Config.lightningIntervalSeconds - Config.lightningWarningSeconds);

    protected override void OnBegin()
    {
        timer = IdleSeconds;

        LightningDarknessVisual prefab = Resources.Load<LightningDarknessVisual>(ResourcePaths.WaveGimmickLightningDarknessPrefab);
        if (prefab != null) darkness = Object.Instantiate(prefab);
    }

    public override void Tick(float deltaTime, float remainingSeconds)
    {
        timer -= deltaTime;
        if (timer <= 0f) Advance(remainingSeconds);
        else if (warnedCell != NoCell && darkness != null) darkness.Approach(timer);
    }

    public override void End(bool daySkipped, float remainingSeconds)
    {
        // 낮을 스킵하면 남은 시간 동안 떨어졌을 번개가 한꺼번에 떨어진다
        StrikeAllWithin(daySkipped ? remainingSeconds : 0f);
        warning.Clear();
        if (darkness != null) Object.Destroy(darkness.gameObject);
    }

    // 대기가 끝났으면 경고를 띄우고, 경고가 끝났으면 번개를 떨어뜨린다
    private void Advance(float remainingSeconds)
    {
        if (warnedCell == NoCell)
        {
            if (PickCell(remainingSeconds)) warning.Show(Grid.GetSoilTransform(warnedCell));
            return;
        }

        ShowStrike(warnedCell);
        if (darkness != null) darkness.Strike();
        GameManager.Instance.waveManager.FlashLightning();
        Land();
    }

    // 남은 시간 안에 떨어질 번개를 한 프레임에 모두 떨어뜨린다.
    // 낮을 일찍 스킵하면 백 번 넘게 몰리므로 경고는 건너뛰고, 번개 이펙트는 맞은 칸마다 한 번, 번쩍임은 한 번만 보여 준다.
    private void StrikeAllWithin(float seconds)
    {
        var struck = new HashSet<int>();
        while (timer <= seconds)
        {
            seconds -= timer;
            if (warnedCell == NoCell)
            {
                PickCell(seconds);
                continue;
            }
            struck.Add(warnedCell);
            Land();
        }

        foreach (int cell in struck) ShowStrike(cell);
        if (struck.Count > 0) GameManager.Instance.waveManager.FlashLightning();
    }

    /// <summary>다음 번개가 떨어질 칸을 정한다.</summary>
    /// <returns>낮이 끝나기 전에 떨어질 수 없어서 정하지 않았으면 false. 그날은 더 떨어지지 않는다.</returns>
    private bool PickCell(float remainingSeconds)
    {
        if (remainingSeconds < Config.lightningWarningSeconds)
        {
            timer = float.PositiveInfinity;
            return false;
        }

        warnedCell = GameRun.Rng.Hazard.Range(0, Grid.Board.CellCount);
        timer = Config.lightningWarningSeconds;
        return true;
    }

    // 경고한 칸에 번개가 떨어진다. 화면에 보여 주는 일은 ShowStrike가 따로 한다.
    private void Land()
    {
        if (Grid.Board.Plants.TryGetValue(warnedCell, out Plant plant) && CanHit(plant)) Kill(plant);

        warnedCell = NoCell;
        timer = IdleSeconds;
    }

    // 그 칸의 경고를 지우고 번개 이펙트를 띄운다
    private void ShowStrike(int cell)
    {
        Transform soil = Grid.GetSoilTransform(cell);
        if (soil == null) return;

        warning.Hide(soil);
        if (strikePrefab != null) Object.Instantiate(strikePrefab, soil.position, Quaternion.identity);
    }

    // 완두와 땅콩만 맞는다. 손에 들고 있는 식물은 그 칸에 없는 것으로 친다.
    private static bool CanHit(Plant plant)
        => plant != null && plant.State.IsMovableKind && !(plant is MovablePlant movable && movable.IsLifted);
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 바람, 홍수, 가뭄, 추위: 저항력이 깎일 식물에 경고를 띄운다.
/// 대상은 웨이브 판정과 같은 함수(<see cref="WaveGimmickRules.CollectWeakened"/>)로 구하고, 밭이 바뀌면 바로 다시 구한다.
/// </summary>
public sealed class WeakenWarningAct : WaveGimmickAct
{
    private readonly WaveState waves;
    private readonly WaveGimmickMarks marks = new WaveGimmickMarks(ResourcePaths.WaveGimmickWarningPrefab);
    private readonly List<int> cells = new List<int>();
    private readonly List<Transform> targets = new List<Transform>();

    public WeakenWarningAct(WaveState waves) => this.waves = waves;

    protected override void OnBegin()
    {
        Grid.Board.Changed += Refresh;
        Refresh();
    }

    // 들고 옮기는 식물을 경고가 따라간다
    public override void Tick(float deltaTime, float remainingSeconds) => marks.Follow();

    public override void End(bool daySkipped, float remainingSeconds)
    {
        Grid.Board.Changed -= Refresh;
        marks.Clear();
    }

    private void Refresh()
    {
        WaveGimmickRules.CollectWeakened(Grid.Board, waves.Current, waves.Gimmick, cells);

        targets.Clear();
        foreach (int cell in cells)
            if (Grid.Board.Plants.TryGetValue(cell, out Plant plant) && plant != null) targets.Add(plant.transform);
        marks.SetTargets(targets);
    }
}

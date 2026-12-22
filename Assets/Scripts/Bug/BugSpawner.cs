using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 벌레와 무당벌레 소환을 맡는다. 낮의 시간은 교배 진행 쪽에서 <see cref="Tick"/>으로 넘겨 준다.
/// 밤에는 낮에 남은 벌레가 잠들고, 낮을 스킵해 나오지 못한 벌레(<see cref="SkipRestOfDay"/>)도 잠든 채로 나온다.
/// </summary>
public class BugSpawner
{
    private readonly PlantBoard board;
    private readonly GridModifiers modifiers;
    private readonly List<GameObject> bugPrefabs;
    private readonly GameObject ladybugPrefab;

    private readonly BugSpawnState state = new BugSpawnState();

    // 낮을 스킵해 나오지 못한 벌레 수. 밤이 시작될 때 잠든 채로 나온다.
    private int sleepersTonight;
    private readonly List<Bug> sleepers = new List<Bug>();

    public BugSpawner(PlantBoard board, GridModifiers modifiers, List<GameObject> bugPrefabs, GameObject ladybugPrefab)
    {
        this.board = board;
        this.modifiers = modifiers;
        this.bugPrefabs = bugPrefabs;
        this.ladybugPrefab = ladybugPrefab;
    }

    /// <summary>하루를 시작하며 오늘의 소환 주기를 계산한다.</summary>
    public void BeginDay()
        => state.BeginDay(GameManager.Instance.stage, ModManager.Instance.GetMul(StatId.BugSpawnIntervalMul, -1));

    public void Tick(float deltaTime)
    {
        for (int count = state.Tick(deltaTime, modifiers, board.Plants.Count > 0); count > 0; count--)
            Spawn();
    }

    public void Spawn(bool ignoreStageGate = false)
    {
        if (GameManager.Instance?.Tutorial?.CanSpawnBugs == false) return;
        if (GameManager.Instance != null && GameManager.Instance.GetGameIsStopped())
            return;

        int stage = GameManager.Instance.stage;
        if (!ignoreStageGate && stage < BugSchedule.AppearStage) // 벌레 등장 전엔 스폰 X
            return;

        int kind = BugSpawnState.RollKind(modifiers, board.LadybugCount, stage, bugPrefabs.Count);
        Object.Instantiate(kind == BugSpawnState.Ladybug ? ladybugPrefab : bugPrefabs[kind]);
    }

    /// <summary>낮을 스킵했을 때: 남은 시간 동안 나왔을 벌레를 세어 둔다.</summary>
    public void SkipRestOfDay(float remainingSeconds)
    {
        // 소환 주기는 벌레가 등장하기 전에도 흐른다. 등장 전이면 세기만 하고 내보내지 않는다.
        int count = state.SkipRest(remainingSeconds, modifiers, board.Plants.Count > 0);
        sleepersTonight = GameManager.Instance.stage >= BugSchedule.AppearStage ? count : 0;
    }

    /// <summary>
    /// 밤이 시작될 때: 낮에 남아 있던 벌레는 그 자리에서 잠들고, 세어 둔 벌레는 잠든 채로 나타난다.
    /// 잡으면 낮의 벌레와 같은 보상을 준다.
    /// </summary>
    public void BeginNight()
    {
        foreach (Bug bug in Bug.All)
            if (bug.FallAsleep()) sleepers.Add(bug);

        int stage = GameManager.Instance.stage;
        for (; sleepersTonight > 0; sleepersTonight--)
        {
            int kind = BugSpawnState.RollHostileKind(stage, bugPrefabs.Count);
            Bug bug = Object.Instantiate(bugPrefabs[kind]).GetComponent<Bug>();
            bug.SpawnAsleep();
            sleepers.Add(bug);
        }
    }

    /// <summary>아침이 될 때: 밤새 잡히지 않은 벌레는 보상 없이 사라진다.</summary>
    public void EndNight()
    {
        foreach (Bug bug in sleepers)
            if (bug != null) bug.VanishAtMorning();
        sleepers.Clear();
    }

    public void Save(GridSave save)
    {
        save.bugSpawnTimeInterval = state.Interval;
        save.lastBugSpawnTimeInterval = state.Elapsed;
    }

    public void Load(GridSave saveData)
    {
        state.Interval = saveData.bugSpawnTimeInterval;
        state.Elapsed = saveData.lastBugSpawnTimeInterval;
    }
}

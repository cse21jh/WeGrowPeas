using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 더위: 낮 동안 일정 간격으로 완두나 땅콩 하나에 불이 붙는다. 정해진 시간 안에 끄지 못하면 그 식물이 죽는다.
/// 불은 식물을 들어 올려 흔들면 꺼지고, 옮길 수 없는 식물(뿌리내림)은 여러 번 눌러서 끈다.
/// </summary>
public sealed class FireAct : WaveGimmickAct
{
    private sealed class BurningPlant
    {
        public MovablePlant plant;
        public float secondsLeft;     // 죽을 때까지 남은 시간
        public float shaken;          // 들고 흔든 거리
        public Vector3 lastPosition;
        public int pressesAtStart;    // 불이 붙을 때까지 눌린 횟수
    }

    private readonly WaveGimmickMarks flames = new WaveGimmickMarks(ResourcePaths.WaveGimmickFirePrefab);
    private readonly List<BurningPlant> burning = new List<BurningPlant>();
    private readonly List<MovablePlant> candidates = new List<MovablePlant>();

    private float untilNextFire;

    private static float Interval => Mathf.Max(1f, Config.fireIntervalSeconds);

    protected override void OnBegin() => untilNextFire = Interval;

    public override void Tick(float deltaTime, float remainingSeconds)
    {
        untilNextFire -= deltaTime;
        if (untilNextFire <= 0f)
        {
            untilNextFire += Interval;
            // 낮이 끝나기 전에 끌 시간이 모자라면 불을 붙이지 않는다
            if (remainingSeconds >= Config.fireBurnSeconds) Ignite();
        }

        for (int i = burning.Count - 1; i >= 0; i--)
            if (!KeepBurning(burning[i], deltaTime)) burning.RemoveAt(i);
        flames.Follow();
    }

    public override void End(bool daySkipped, float remainingSeconds)
    {
        // 낮을 스킵하면 타고 있던 식물은 끄지 못한 것으로 친다
        if (daySkipped)
            foreach (BurningPlant fire in burning)
                if (fire.plant != null) Kill(fire.plant);

        burning.Clear();
        flames.Clear();
    }

    private void Ignite()
    {
        candidates.Clear();
        for (int idx = 0; idx < Grid.Board.CellCount; idx++) // 칸 번호 순서로 모아야 같은 난수에 같은 식물이 뽑힌다
        {
            if (!Grid.Board.Plants.TryGetValue(idx, out Plant plant)) continue;
            if (plant is MovablePlant movable && CanCatchFire(movable)) candidates.Add(movable);
        }
        if (candidates.Count == 0) return;

        MovablePlant target = candidates[GameRun.Rng.Hazard.Range(0, candidates.Count)];
        burning.Add(new BurningPlant
        {
            plant = target,
            secondsLeft = Config.fireBurnSeconds,
            lastPosition = target.transform.position,
            pressesAtStart = target.PressCount,
        });
        flames.Show(target.transform);
    }

    private bool CanCatchFire(MovablePlant plant)
    {
        if (plant.State.IsDying || plant.State.IsFrozen) return false;
        foreach (BurningPlant fire in burning)
            if (fire.plant == plant) return false;
        return true;
    }

    /// <returns>아직 타고 있으면 true.</returns>
    private bool KeepBurning(BurningPlant fire, float deltaTime)
    {
        MovablePlant plant = fire.plant;
        if (plant == null) return false; // 이미 사라졌다. 불 이펙트는 Follow가 치운다.

        // 다른 이유로 죽는 중이거나 얼었으면 불도 꺼진다
        if (plant.State.IsDying || plant.State.IsFrozen || PutOutByPlayer(fire))
        {
            flames.Hide(plant.transform);
            return false;
        }

        fire.secondsLeft -= deltaTime;
        if (fire.secondsLeft > 0f) return true;

        flames.Hide(plant.transform);
        Kill(plant); // 페트병이 막으면 불만 꺼진다
        return false;
    }

    // 흔든 거리를 쌓고, 불이 꺼질 만큼 조치했는지 본다
    private static bool PutOutByPlayer(BurningPlant fire)
    {
        MovablePlant plant = fire.plant;

        // 옮길 수 없는 식물은 흔들 수 없으니 누른 횟수로 끈다
        if (!plant.IsMovable)
            return plant.PressCount - fire.pressesAtStart >= Config.fireClicksToExtinguish;

        Vector3 position = plant.transform.position;
        if (plant.IsLifted) fire.shaken += Vector3.Distance(position, fire.lastPosition);
        fire.lastPosition = position;
        return fire.shaken >= Config.fireShakeDistance;
    }
}

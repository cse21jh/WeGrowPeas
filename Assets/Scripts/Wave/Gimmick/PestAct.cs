using UnityEngine;

/// <summary>
/// 해충: 낮이 시작될 때 큰 벌레 한 마리가 나온다. 벌레가 무엇을 하는지는 프리팹의 <see cref="GiantBug"/>가 정한다.
/// 낮이 끝나면(스킵해도) 벌레는 보상 없이 사라진다.
/// </summary>
public sealed class PestAct : WaveGimmickAct
{
    private Bug bug;

    protected override void OnBegin()
    {
        GameObject prefab = Resources.Load<GameObject>(ResourcePaths.WaveGimmickGiantBugPrefab);
        if (prefab == null)
        {
            Debug.LogWarning($"[WaveGimmick] 큰 벌레 프리팹이 없습니다: Resources/{ResourcePaths.WaveGimmickGiantBugPrefab}");
            return;
        }
        bug = Object.Instantiate(prefab).GetComponent<Bug>();
    }

    public override void End(bool daySkipped, float remainingSeconds)
    {
        if (bug != null) bug.Leave(); // 무당벌레나 네펜데스가 먼저 잡았으면 이미 없다
        bug = null;
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 강화 웨이브가 식물이나 칸 위에 띄우는 표시 묶음. 대상마다 프리팹 하나를 만들어 대상의 자리에 둔다.
/// 프리팹은 Resources에 있어서 아트가 통째로 바꿀 수 있고, 프리팹에 스크립트는 필요 없다.
/// </summary>
public sealed class WaveGimmickMarks
{
    private readonly GameObject prefab;
    private readonly Dictionary<Transform, GameObject> marks = new Dictionary<Transform, GameObject>();
    private readonly List<Transform> removing = new List<Transform>();

    /// <param name="resourcePath">표시 프리팹의 Resources 경로. <see cref="ResourcePaths"/>에 모아 둔다.</param>
    public WaveGimmickMarks(string resourcePath)
    {
        prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null) Debug.LogWarning($"[WaveGimmick] 표시 프리팹이 없습니다: Resources/{resourcePath}");
    }

    public void Show(Transform target)
    {
        if (prefab == null || target == null || marks.ContainsKey(target)) return;
        marks[target] = Object.Instantiate(prefab, target.position, Quaternion.identity);
    }

    public void Hide(Transform target)
    {
        if (!marks.TryGetValue(target, out GameObject mark)) return;
        if (mark != null) Object.Destroy(mark);
        marks.Remove(target);
    }

    /// <summary>대상을 통째로 바꾼다. 목록에 없는 표시는 지우고 새 대상에는 표시를 띄운다.</summary>
    public void SetTargets(List<Transform> targets)
    {
        removing.Clear();
        foreach (Transform shown in marks.Keys)
            if (!targets.Contains(shown)) removing.Add(shown);
        foreach (Transform target in removing) Hide(target);

        foreach (Transform target in targets) Show(target);
    }

    /// <summary>표시를 대상의 자리로 옮긴다. 대상이 사라졌으면 표시도 지운다. 대상이 움직일 수 있으면 매 프레임 부른다.</summary>
    public void Follow()
    {
        removing.Clear();
        foreach (KeyValuePair<Transform, GameObject> pair in marks)
        {
            if (pair.Key == null) removing.Add(pair.Key);
            else if (pair.Value != null) pair.Value.transform.position = pair.Key.position;
        }
        foreach (Transform target in removing) Hide(target);
    }

    public void Clear()
    {
        foreach (GameObject mark in marks.Values)
            if (mark != null) Object.Destroy(mark);
        marks.Clear();
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 마우스 옆의 벌레 경고. 벌레마다 화살표 하나가 그 벌레 쪽을 가리키고, 벌레가 잡히면 그 화살표는 바로 사라진다.
/// 잠든 벌레는 위험하지 않으므로 가리키지 않는다.
/// 화살표 하나의 움직임은 <see cref="MouseEffectController"/>가 맡는다.
/// </summary>
[RequireComponent(typeof(MouseEffectController))]
public class BugCursorWarning : MonoBehaviour
{
    // 첫 화살표는 이 오브젝트의 것이다. 벌레가 더 많으면 복제해서 늘리고, 남는 화살표는 숨겨 두었다가 다시 쓴다.
    private readonly List<MouseEffectController> arrows = new List<MouseEffectController>();

    void Awake()
    {
        arrows.Add(GetComponent<MouseEffectController>());
    }

    void Update()
    {
        int used = 0;
        IReadOnlyList<Bug> bugs = Bug.All;
        for (int i = 0; i < bugs.Count; i++)
        {
            if (bugs[i].IsDying || bugs[i].IsAsleep) continue;
            if (used == arrows.Count) arrows.Add(AddArrow());
            arrows[used++].SetTarget(bugs[i].transform);
        }

        for (int i = used; i < arrows.Count; i++) arrows[i].SetTarget(null);
    }

    void OnDisable()
    {
        foreach (MouseEffectController arrow in arrows)
            if (arrow != null) arrow.SetTarget(null);
    }

    private MouseEffectController AddArrow()
    {
        GameObject copy = Instantiate(gameObject, transform.parent);
        copy.transform.SetSiblingIndex(transform.GetSiblingIndex() + 1);

        // 복제본은 화살표 노릇만 한다. 벌레를 찾는 일은 이 오브젝트만 한다.
        BugCursorWarning extra = copy.GetComponent<BugCursorWarning>();
        extra.enabled = false;
        Destroy(extra);

        return copy.GetComponent<MouseEffectController>();
    }
}

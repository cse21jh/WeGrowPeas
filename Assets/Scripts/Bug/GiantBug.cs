using System.Collections;
using UnityEngine;

/// <summary>
/// 강화 해충의 큰 벌레. 느리게 가장 가까운 식물로 다가가 먹는다.
/// 때려도 죽지 않고, 누른 곳의 반대쪽으로 밀려났다가 잠깐 멈춘 뒤 다시 다가온다. 낮이 끝나면 사라진다.
/// 속도, 맞는 범위, 크기는 프리팹에서, 밀려나는 거리와 멈추는 시간, 먹는 시간은 <see cref="WaveGimmickConfig"/>에서 정한다.
/// </summary>
public class GiantBug : Bug
{
    // 밀려나도 다시 때릴 수 있게 화면 안에 남긴다
    private const float StayX = 8.5f, StayY = 4.5f;
    private const float KnockbackSeconds = 0.25f;

    protected override BugMove Move => BugMove.ChaseNearest;
    protected override bool SleepsAtNight => false;
    // 한 포기를 먹고 나면 한동안 그 자리에 머문다. 그 사이에 밀어내지 않으면 옆의 식물로 넘어간다.
    protected override float EatingSeconds => WaveGimmickRules.Config.giantBugEatSeconds;
    // 첫 등장 설명처럼 메시지로 게임이 멈춘 동안에는 다가오지 않는다
    protected override bool CanMove => base.CanMove && !GameManager.Instance.GetGameIsStopped();

    protected override IEnumerator HitBug()
    {
        if (isDie || isHit) yield break;

        // isHit인 동안에는 스스로 움직이지 않고 다시 맞지도 않는다
        isHit = true;
        SoundManager.Instance.PlayEffect(SoundIds.HitBug);
        StartCoroutine(ShowBugKiller());

        WaveGimmickConfig config = WaveGimmickRules.Config;
        Vector2 start = Motion.Position;
        Vector2 end = start + AwayFromClick(start) * config.giantBugKnockbackDistance;
        end.x = Mathf.Clamp(end.x, -StayX, StayX);
        end.y = Mathf.Clamp(end.y, -StayY, StayY);

        // 처음에 빠르게 튕겨 나가다가 멈춘다. 자리는 움직임 루프(Moving)가 화면에 옮긴다.
        for (float t = 0f; t < KnockbackSeconds; t += Time.deltaTime)
        {
            float progress = t / KnockbackSeconds;
            Motion.Position = Vector2.Lerp(start, end, 1f - (1f - progress) * (1f - progress));
            yield return null;
        }
        Motion.Position = end;

        yield return new WaitForSeconds(config.giantBugStunSeconds);
        isHit = false;
    }

    private static Vector2 AwayFromClick(Vector2 from)
    {
        Vector2 click = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 away = from - click;
        // 정확히 한가운데를 눌렀으면 밭의 바깥쪽으로 민다
        if (away.sqrMagnitude < 0.0001f) away = from.sqrMagnitude > 0.0001f ? from : Vector2.up;
        return away.normalized;
    }
}

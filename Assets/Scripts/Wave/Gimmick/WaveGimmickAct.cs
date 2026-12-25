/// <summary>
/// 강화 웨이브 한 종류가 낮 동안 하는 일. <see cref="WaveGimmickDirector"/>가 하루에 하나를 만들어 돌린다.
/// 게임이 멈춰 있는 동안(왼쪽 메시지를 읽는 중 등)에는 <see cref="Tick"/>이 불리지 않는다.
/// </summary>
public abstract class WaveGimmickAct
{
    protected Grid Grid { get; private set; }
    protected static WaveGimmickConfig Config => WaveGimmickRules.Config;

    /// <summary>
    /// 기믹이 식물을 죽인다. 웨이브에 죽는 것과 같게 다뤄서 페트병과 냉동이 막아 준다. 막혔으면 false.
    /// </summary>
    protected bool Kill(Plant plant)
    {
        if (!plant.Die()) return false;
        Grid.Scouter.UpdateGoldScouterImageInGrid(); // 웨이브 판정과 달리 낮에 한 포기씩 죽으므로 바로 갱신한다
        return true;
    }

    public void Begin(Grid grid)
    {
        Grid = grid;
        OnBegin();
    }

    protected virtual void OnBegin() { }

    /// <param name="remainingSeconds">낮이 끝날 때까지 남은 시간.</param>
    public virtual void Tick(float deltaTime, float remainingSeconds) { }

    /// <summary>낮이 끝났거나 오늘 웨이브를 건너뛰었다. 띄워 둔 것을 모두 치운다.</summary>
    /// <param name="daySkipped">남은 낮을 스킵했는가. 스킵하면 그동안 일어났을 일이 한꺼번에 일어난다.</param>
    /// <param name="remainingSeconds">스킵하지 않았다면 남아 있었을 낮 시간.</param>
    public abstract void End(bool daySkipped, float remainingSeconds);
}

/// <summary>
/// 강화 웨이브가 낮 동안 화면에서 벌이는 일을 맡는다. 무엇을 할지는 웨이브마다 다른 <see cref="WaveGimmickAct"/>가 정한다.
/// 낮의 시간은 교배 진행 쪽에서 <see cref="Tick"/>으로 넘겨 준다. (<see cref="BugSpawner"/>와 같은 방식)
///
/// 오늘이 강화 웨이브인지는 하루를 시작할 때 한 번만 읽는다.
/// 웨이브 판정이 끝나면 <see cref="WaveState.Gimmick"/>은 이미 내일의 값이라서, 끝낼 때는 다시 읽지 않는다.
/// </summary>
public sealed class WaveGimmickDirector
{
    private readonly Grid grid;
    private readonly WaveGimmickGuide guide = new WaveGimmickGuide();

    private bool running;
    private WaveGimmickAct act;

    /// <summary>강화 웨이브의 낮이 진행 중인가. 예고와 경고는 이 동안에만 나온다.</summary>
    public bool IsRunning => running;

    /// <summary>
    /// 낮 동안 실시간으로 벌어지는 기믹(번개, 불, 큰 벌레)을 쓸지. 끄면 예고와 경고만 나온다.
    /// 시뮬레이터에는 이 기믹들이 없어서 대조 테스트가 끈다.
    /// </summary>
    public bool RealtimeHazards { get; set; } = true;

    public WaveGimmickDirector(Grid grid) => this.grid = grid;

    /// <summary>
    /// 하루를 시작한다. 오늘이 강화 웨이브면 기믹을 시작하고, 타이머 말풍선과 잔잔한 웨이브 이펙트로 알린다.
    /// 처음 만난 기믹이면 게임을 멈추고 설명한다.
    /// </summary>
    public void BeginDay()
    {
        Stop(false, 0f);

        WaveState waves = grid.Enemy.Waves;
        if (!waves.Gimmick.IsActive) return;

        running = true;
        act = Create(waves);
        act?.Begin(grid);
        grid.Enemy.PinWaveText(true);
        // 저주(기상이변)로 웨이브 유형을 가린 판에서는 이펙트와 설명으로도 알려 주지 않는다
        if (GameRun.Curse.WaveBlind) return;
        GameManager.Instance.waveManager.StartAmbient(waves.Current, waves.Gimmick.WindFromLeft);
        guide.Show(waves.Current); // 말풍선을 띄운 뒤에 부른다. 메시지 창이 말풍선 문구를 잠시 가렸다가 되돌린다.
    }

    /// <param name="remainingSeconds">낮이 끝날 때까지 남은 시간.</param>
    public void Tick(float deltaTime, float remainingSeconds) => act?.Tick(deltaTime, remainingSeconds);

    /// <summary>낮이 끝났다.</summary>
    /// <param name="skipped">남은 낮을 스킵했는가.</param>
    public void EndDay(bool skipped, float remainingSeconds) => Stop(skipped, remainingSeconds);

    /// <summary>타임머신으로 오늘 웨이브를 건너뛰었다. 기믹도 함께 사라진다.</summary>
    public void Cancel() => Stop(false, 0f);

    private void Stop(bool daySkipped, float remainingSeconds)
    {
        if (!running) return;
        running = false;

        act?.End(daySkipped, remainingSeconds);
        act = null;
        grid.Enemy.PinWaveText(false);
        GameManager.Instance.waveManager.StopAmbient();
    }

    private WaveGimmickAct Create(WaveState waves)
    {
        switch (waves.Current)
        {
            case WaveType.Wind:
            case WaveType.Flood:
            case WaveType.Drought:
            case WaveType.Cold:
                return new WeakenWarningAct(waves);

            case WaveType.Pest:
                return RealtimeHazards ? new PestAct() : null;

            case WaveType.HeavyRain:
                return RealtimeHazards ? new LightningAct() : null;

            case WaveType.Heat:
                return RealtimeHazards ? new FireAct() : null;

            default:
                return null;
        }
    }
}

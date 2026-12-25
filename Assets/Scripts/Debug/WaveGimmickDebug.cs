/// <summary>
/// 강화 웨이브 테스트용 디버그 설정. 디버그 패널(F11)에서 바꾸며 저장되지 않는다.
/// </summary>
public static class WaveGimmickDebug
{
    /// <summary>다음에 정해지는 웨이브를 강화 웨이브로 만든다. 한 번 쓰면 꺼진다.</summary>
    public static bool ForceNext;

    /// <summary>기믹이 있는 웨이브를 전부 강화 웨이브로 만든다.</summary>
    public static bool ForceAlways;

    // 에디터는 Play를 다시 시작해도 static이 남아서(도메인 리로드 꺼짐) 지난 Play의 설정을 지운다
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ForceNext = false;
        ForceAlways = false;
    }

    /// <summary>이번 추첨을 강제로 맞힐지 정하고, 한 번짜리 설정은 끈다.</summary>
    public static bool TakeForced()
    {
        bool forced = ForceAlways || ForceNext;
        ForceNext = false;
        return forced;
    }
}

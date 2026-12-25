using UnityEngine;

/// <summary>
/// 임시 천둥 이펙트. 번개가 떨어지기 직전에 화면을 잠깐 어둡게 덮고, 어두운 가운데 한 번 짧게 번쩍인다.
/// 번개가 떨어진 뒤에는 번쩍임이 지나가자마자 다시 어두워졌다가 서서히 밝아진다.
/// 번개가 떨어지는 순간의 번쩍임은 <see cref="WaveManager.FlashLightning"/>이 따로 맡는다.
///
/// 얼마나 어두운지는 스프라이트의 색과 투명도가 정한다.
/// 떨어지기 전의 시간은 번개 쪽에서 넘겨받으므로, 게임이 멈추면 함께 멈춘다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class LightningDarknessVisual : MonoBehaviour
{
    // 떨어진 뒤의 여운에서 가장 어두운 때. 그 앞은 번쩍임이 지나가는 동안이다.
    private const float AfterPeak = 0.3f;

    [Header("떨어지기 전")]
    [Tooltip("번개가 떨어지기 몇 초 전부터 어두워지기 시작하는가")]
    [SerializeField] private float leadSeconds = 0.6f;
    [Tooltip("다 어두워질 때까지 걸리는 시간")]
    [SerializeField, Min(0.01f)] private float darkenSeconds = 0.25f;
    [Tooltip("어두운 가운데 짧게 번쩍이는 때. 번개가 떨어지기 몇 초 전인가")]
    [SerializeField] private float flickerBefore = 0.22f;
    [Tooltip("그 번쩍임의 길이. 0이면 번쩍이지 않는다")]
    [SerializeField] private float flickerSeconds = 0.06f;
    [Tooltip("그 번쩍임 동안 어둠 대신 화면에 덮는 빛")]
    [SerializeField] private Color flickerColor = new Color(0.82f, 0.9f, 1f, 0.2f);

    [Header("떨어진 뒤")]
    [Tooltip("다시 어두워졌다가 다 밝아질 때까지 걸리는 시간. 0이면 떨어지는 순간 바로 걷힌다")]
    [SerializeField] private float afterSeconds = 0.5f;
    [Tooltip("그때 가장 어두운 정도. 떨어지기 전의 어둠을 1로 본다")]
    [SerializeField, Range(0f, 1f)] private float afterStrength = 0.6f;

    private SpriteRenderer sprite;
    private Color darkColor; // 프리팹에 정해 둔, 가장 어두울 때의 색
    private float afterLeft; // 떨어진 뒤의 여운이 끝날 때까지

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        darkColor = sprite.color;
        Clear();
    }

    /// <summary>번개가 다가온다. 경고가 떠 있는 동안 매 프레임 부른다.</summary>
    /// <param name="secondsToStrike">번개가 떨어질 때까지 남은 시간.</param>
    public void Approach(float secondsToStrike)
    {
        enabled = false; // 앞 번개의 여운이 아직 남아 있었다면 여기서 끊는다

        bool flickering = secondsToStrike <= flickerBefore && secondsToStrike > flickerBefore - flickerSeconds;
        if (flickering) Show(flickerColor, 1f);
        else Show(darkColor, Mathf.SmoothStep(0f, 1f, (leadSeconds - secondsToStrike) / darkenSeconds));
    }

    /// <summary>번개가 떨어졌다. 어둠을 걷어 번쩍임이 보이게 하고, 여운을 시작한다.</summary>
    public void Strike()
    {
        Clear();
        afterLeft = afterSeconds;
        enabled = afterSeconds > 0f;
    }

    // 여운이 이어지는 동안에만 돈다
    private void Update()
    {
        afterLeft -= Time.deltaTime;
        if (afterLeft <= 0f)
        {
            Clear();
            return;
        }

        float progress = 1f - afterLeft / afterSeconds;
        float pulse = progress < AfterPeak ? progress / AfterPeak : (1f - progress) / (1f - AfterPeak);
        Show(darkColor, afterStrength * pulse);
    }

    private void Clear()
    {
        enabled = false;
        Show(darkColor, 0f);
    }

    private void Show(Color color, float amount)
    {
        sprite.enabled = amount > 0f; // 걷혀 있는 동안에는 화면을 덮는 그림을 그리지 않는다
        if (!sprite.enabled) return;

        color.a *= amount;
        sprite.color = color;
    }
}

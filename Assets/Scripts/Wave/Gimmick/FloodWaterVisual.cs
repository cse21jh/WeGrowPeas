using UnityEngine;

/// <summary>
/// 임시 홍수 이펙트. 강화 홍수 날 낮에, 물에 잠기는 가로줄부터 화면 아래쪽을 얕은 물로 덮는다.
/// 아래에서 차올랐다가 낮이 끝나면 다시 내려가며 빠지고, 차 있는 동안에는 수면이 살짝 출렁인다.
///
/// 루트는 잠기는 줄의 높이에 놓인다. 수면이 그 줄의 어디에 오는지, 좌우와 아래로 어디까지 덮는지, 그림이 무엇인지는 프리팹의 자식이 정한다.
/// 카메라를 끌거나 축소해도 물의 끝이 보이지 않도록, 자식은 카메라가 움직일 수 있는 범위보다 넓게 만든다.
/// 아트가 그림을 바꿀 때는 루트에 이 스크립트를 둔 채 자식만 바꾸면 된다.
/// </summary>
public class FloodWaterVisual : MonoBehaviour
{
    private static readonly int TintId = Shader.PropertyToID("_Color");

    // 한 프레임에 흐른 것으로 치는 시간의 한도. 날이 바뀌며 프레임이 길어져도 물이 한 번에 차오르지 않는다.
    private const float MaxFrameSeconds = 0.05f;

    [Tooltip("물이 다 차오르거나 다 빠지는 데 걸리는 시간")]
    [SerializeField, Min(0.01f)] private float riseSeconds = 1.2f;
    [Tooltip("차오르기 전과 빠진 뒤의 수면이, 다 찼을 때보다 얼마나 아래에 있는가")]
    [SerializeField] private float riseHeight = 1.2f;
    [Tooltip("수면이 출렁이며 오르내리는 높이")]
    [SerializeField] private float bobHeight = 0.03f;
    [Tooltip("한 번 출렁이는 데 걸리는 시간")]
    [SerializeField, Min(0.01f)] private float bobSeconds = 3.2f;

    private SpriteRenderer[] sprites;
    private float[] alphas; // 프리팹에 정해 둔 투명도
    private ParticleSystem[] particles;
    private ParticleSystemRenderer[] particleRenderers;
    private MaterialPropertyBlock particleTint;

    private Vector3 fullPosition; // 다 찼을 때의 자리
    private float level;          // 0이면 물이 없고 1이면 다 찼다
    private bool receding;

    // 차오르기 시작할 때와 다 찰 때를 부드럽게 한 값
    private float Filled => Mathf.SmoothStep(0f, 1f, level);

    private void Awake()
    {
        sprites = GetComponentsInChildren<SpriteRenderer>();
        alphas = new float[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) alphas[i] = sprites[i].color.a;

        particles = GetComponentsInChildren<ParticleSystem>();
        particleRenderers = GetComponentsInChildren<ParticleSystemRenderer>();
        particleTint = new MaterialPropertyBlock();

        fullPosition = transform.position;
        ShowOpacity();
    }

    /// <summary>이 줄부터 화면 아래쪽을 덮는다.</summary>
    /// <param name="rowPosition">잠기는 가로줄의 흙 위치. 높이만 쓰고, 좌우로는 프리팹이 정해 둔 폭을 그대로 덮는다.</param>
    public void Cover(Vector3 rowPosition)
    {
        fullPosition = new Vector3(transform.position.x, rowPosition.y, rowPosition.z);
        ShowHeight();
    }

    /// <summary>물이 빠진다. 다 빠지면 스스로 사라진다.</summary>
    public void Recede()
    {
        receding = true;
        foreach (ParticleSystem system in particles) system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Update()
    {
        float target = receding ? 0f : 1f;
        if (level != target)
        {
            // 설명 메시지로 게임이 멈춰 있는 동안에도 차오르도록 실제 시간을 쓴다
            float elapsed = Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds);
            level = Mathf.MoveTowards(level, target, elapsed / riseSeconds);
            ShowOpacity();
        }

        if (receding && level <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        ShowHeight();
    }

    // 물이 찬 만큼 수면이 올라오고, 다 찬 뒤에는 제자리에서 출렁인다
    private void ShowHeight()
    {
        float filled = Filled;
        float bob = Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / bobSeconds)) * bobHeight;
        transform.position = fullPosition + Vector3.up * ((filled - 1f) * riseHeight + bob * filled);
    }

    // 물이 찬 만큼 짙어진다
    private void ShowOpacity()
    {
        float filled = Filled;
        for (int i = 0; i < sprites.Length; i++)
        {
            Color color = sprites[i].color;
            color.a = alphas[i] * filled;
            sprites[i].color = color;
        }

        // 파티클은 떠 있는 것들의 색을 한꺼번에 바꿀 수 없어서, 렌더러마다 머티리얼의 색을 덮어써 함께 옅어지게 한다
        particleTint.SetColor(TintId, new Color(1f, 1f, 1f, filled));
        foreach (ParticleSystemRenderer particleRenderer in particleRenderers) particleRenderer.SetPropertyBlock(particleTint);
    }
}

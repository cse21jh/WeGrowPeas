using UnityEngine;

/// <summary>
/// 임시 번개 이펙트. 하늘에서 이 오브젝트의 자리까지 지그재그 선을 긋고, 잠깐 번쩍인 뒤 스스로 사라진다.
/// 아트가 번개 프리팹을 새로 만들면 이 스크립트는 필요 없다. (프리팹이 스스로 사라지기만 하면 된다)
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class LightningBoltVisual : MonoBehaviour
{
    [SerializeField] private float height = 7f;
    [SerializeField] private int segments = 9;
    [SerializeField] private float jitter = 0.35f;
    [SerializeField] private float flashSeconds = 0.35f;
    [Tooltip("자식 파티클이 끝날 때까지 기다렸다가 오브젝트를 없앤다")]
    [SerializeField] private float lifeSeconds = 1.2f;
    [SerializeField] private Color color = new Color(1f, 1f, 0.75f, 1f);

    private LineRenderer line;
    private float elapsed;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = segments + 1;
        for (int i = 0; i <= segments; i++)
        {
            // 0이 땅, 끝이 하늘. 땅에 닿는 점만 정확히 칸 위에 둔다.
            float x = i == 0 ? 0f : Random.Range(-jitter, jitter);
            line.SetPosition(i, new Vector3(x, height * i / segments, 0f));
        }
        Destroy(gameObject, lifeSeconds);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= flashSeconds)
        {
            line.enabled = false;
            enabled = false;
            return;
        }

        // 꺼지면서 두어 번 깜빡인다
        float fade = 1f - elapsed / flashSeconds;
        float flicker = Mathf.PingPong(elapsed * 20f, 1f) > 0.3f ? 1f : 0.4f;
        Color c = color;
        c.a = fade * flicker;
        line.startColor = c;
        line.endColor = c;
    }
}

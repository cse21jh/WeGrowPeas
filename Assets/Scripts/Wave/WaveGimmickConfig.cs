using UnityEngine;

/// <summary>
/// 강화 웨이브(웨이브에 붙는 기믹)의 수치.
/// 등장 확률은 새벽 단계가 정하므로 <see cref="DawnStageConfig"/>에 있다.
/// 런타임 접근은 <see cref="WaveGimmickRules.Config"/>로 한다. 에셋이 없으면 아래 기본값을 쓴다.
/// </summary>
[BalanceGroup("Config")]
[CreateAssetMenu(menuName = "Wave/Wave Gimmick Config", fileName = "WaveGimmickConfig")]
public class WaveGimmickConfig : ScriptableObject
{
    [Header("바람: 바람이 오는 쪽 맨 앞의 식물이 뒤를 막아 준다")]
    [Balance("바람 저항력 배수")]
    [Tooltip("막아 주는 식물의 바람 저항력에 그날만 곱하는 값")]
    public float windResistanceMultiplier = 0.8f;

    [Header("홍수: 가로줄 하나가 물에 잠긴다")]
    [Balance("홍수 가로줄")]
    [Tooltip("잠기는 가로줄. 1이 맨 위, 4가 맨 아래")]
    public int floodRow = 4;
    [Balance("홍수 저항력 배수")]
    [Tooltip("잠긴 줄에 있는 식물의 홍수 저항력에 그날만 곱하는 값")]
    public float floodResistanceMultiplier = 0.7f;

    [Header("가뭄: 붙어 있는 식물끼리 물을 나눠 쓴다")]
    [Balance("가뭄 이웃 수")]
    [Tooltip("위, 아래, 왼쪽, 오른쪽에 식물이 이만큼 이상 있으면 대상")]
    public int droughtNeighborCount = 3;
    [Balance("가뭄 저항력 배수")]
    [Tooltip("대상 식물의 가뭄 저항력에 그날만 곱하는 값")]
    public float droughtResistanceMultiplier = 0.7f;

    [Header("추위: 떨어져 있는 식물이 더 춥다")]
    [Balance("추위 이웃 수")]
    [Tooltip("위, 아래, 왼쪽, 오른쪽의 식물이 이보다 적으면 대상")]
    public int coldNeighborCount = 2;
    [Balance("추위 저항력 배수")]
    [Tooltip("대상 식물의 추위 저항력에 그날만 곱하는 값")]
    public float coldResistanceMultiplier = 0.7f;
}

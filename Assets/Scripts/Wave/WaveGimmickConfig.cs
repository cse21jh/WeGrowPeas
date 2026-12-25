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

    [Header("해충: 낮이 시작될 때 큰 벌레가 나온다 (속도와 크기는 큰 벌레 프리팹에서)")]
    [Balance("큰 벌레 밀려나는 거리")]
    [Tooltip("큰 벌레를 때리면 누른 곳의 반대쪽으로 이만큼 밀려난다. 밭 한 칸의 너비가 1.2쯤이다")]
    public float giantBugKnockbackDistance = 3f;
    [Balance("큰 벌레 멈춰 있는 시간(초)")]
    [Tooltip("밀려난 뒤 다시 움직이기까지")]
    public float giantBugStunSeconds = 0.5f;
    [Balance("큰 벌레 먹는 시간(초)")]
    [Tooltip("식물 하나를 먹고 다음 식물로 넘어가기까지. 일반 벌레는 1초다")]
    public float giantBugEatSeconds = 4f;

    [Header("폭우: 낮 동안 무작위 칸에 번개가 떨어진다")]
    [Balance("번개 간격(초)")]
    [Tooltip("번개가 떨어지는 간격. 경고 시간을 포함한다")]
    public float lightningIntervalSeconds = 8f;
    [Balance("번개 경고 시간(초)")]
    [Tooltip("칸에 경고가 뜨고 나서 번개가 떨어질 때까지. 이 사이에 식물을 옮기면 피한다")]
    public float lightningWarningSeconds = 2.5f;

    [Header("더위: 낮 동안 식물에 불이 붙는다")]
    [Balance("불 간격(초)")]
    [Tooltip("불이 붙는 간격")]
    public float fireIntervalSeconds = 10f;
    [Balance("불 버티는 시간(초)")]
    [Tooltip("불이 붙고 나서 이 시간 안에 끄지 못하면 죽는다")]
    public float fireBurnSeconds = 6f;
    [Balance("불 끄는 흔들기 거리")]
    [Tooltip("들어 올린 채로 이만큼 움직이면 불이 꺼진다. 밭 한 칸의 너비가 1.2쯤이다")]
    public float fireShakeDistance = 6f;
    [Balance("불 끄는 누르기 횟수")]
    [Tooltip("옮길 수 없는 식물은 이만큼 누르면 불이 꺼진다")]
    public int fireClicksToExtinguish = 5;
}

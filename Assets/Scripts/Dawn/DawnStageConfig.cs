using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 새벽 모드(승천) 단계별 데이터. 단계가 올라갈수록 제약이 "누적"된다.
/// 수치는 인스펙터에서, 제약 문구는 번역 표에서 수정한다. 저주는 별도(여기선 curseLevel만 참고값).
/// 런타임 접근은 <see cref="DawnSystem"/>을 통해서 한다.
/// </summary>
[BalanceGroup("Dawn", "DawnStages")]
[CreateAssetMenu(menuName = "Dawn/Dawn Stage Config", fileName = "DawnStageConfig")]
[LocGroup(LocPrefix)]
public class DawnStageConfig : ScriptableObject, ILocKeyed
{
    public const string LocPrefix = "dawn";
    public const string LocGroupId = "stages";

    [BalanceRows("stage")] // 단계별 한 행으로 표에 펼침
    public List<DawnStageData> stages = new List<DawnStageData>();

    /// <inheritdoc/>
    public string LocId => LocGroupId;

    public DawnStageData Get(int stage) => stages.Find(s => s != null && s.stage == stage);
}

[Serializable]
public class DawnStageData
{
    /// <summary>번역 키에 쓰는 id.</summary>
    public string LocId => $"stage{stage}";

    /// <summary>화면에 보여줄 제약 설명.</summary>
    public string LocalizedConstraint
        => Loc.Or(LocKey.For(DawnStageConfig.LocPrefix, DawnStageConfig.LocGroupId, LocId), "");

    [Tooltip("새벽 단계 번호 (1..N)")]
    public int stage;

    [Balance("유전자 배율")]
    [Tooltip("유전자 배율(절대값). 표 기준 1.5~2.6")]
    public float geneticsMultiplier = 1f;

    [Tooltip("이 단계 클리어 시 해금되는 아이템 리스트")]
    public List<ItemData> unlockItems = new List<ItemData>();

    [Tooltip("이 단계 클리어 시 해금되는 특수 아이템 리스트")]
    public List<SpecialItemData> unlockSpecialItems = new List<SpecialItemData>();

    // ── 향후 제약 적용용 수치(지금은 데이터로만 보관, 누적은 DawnSystem에서 합/곱) ──
    [Header("제약 수치 (향후 적용용)")]
    [Balance("저주 단계")]
    [Tooltip("저주 단계(0=없음). 저주 로직은 추후 구현")]
    public int curseLevel = 0;
    [Balance("강화 웨이브 확률+%p")]
    [Tooltip("강화 웨이브 등장 확률(%p, 가산). 누적값에서 시작해 등장하지 않은 날마다 누적값만큼 오르고, 등장하면 처음으로 돌아간다")]
    public float waveGimmickChancePercent = 0f;
    [Balance("벌레 가격-")]
    [Tooltip("벌레 기본 가격 감소(가산)")]
    public int bugPriceReduction = 0;
    [Balance("벌레 딜레이-초")]
    [Tooltip("벌레 등장 딜레이 감소(초, 가산)")]
    public float bugDelayReduction = 0f;
    [Balance("상점가 배수")]
    [Tooltip("상점 가격 배수(곱산, 1=변화없음)")]
    public float shopPriceMultiplier = 1f;
    [Balance("매일 저항-%p")]
    [Tooltip("매일 저항력 감소(%p, 가산)")]
    public float dailyResistanceDecayAddPercent = 0f;
    [Balance("세금 배수")]
    [Tooltip("세금 배수(곱산, 1=변화없음)")]
    public float taxMultiplier = 1f;
    [Balance("저항 상한-%p")]
    [Tooltip("저항력 상한 감소(%p, 가산)")]
    public float resistanceCapReductionPercent = 0f;
    [Balance("뿌리 확률%")]
    [Tooltip("식물 등장/이동 시 뿌리 확률(%, 가산)")]
    public float rootChancePercent = 0f;
}

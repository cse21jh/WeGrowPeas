using System;

/// <summary>
/// 상점 규칙. 구매권(5일마다 2장, 이월 없음), 로테이션 아이템 판당 1회, 세금에 따라 오르는 가격,
/// 로테이션 아이템을 살 때마다 오르는 가격, 일차별 등급 가중치.
/// 게임은 <see cref="GameRun"/>에서 켜고, 시뮬레이터는 설정에 따라 켜거나 끈다(<see cref="ShopState.Rules"/>가 null이면 예전 규칙).
/// </summary>
[Serializable]
public sealed class ShopRules
{
    public int blockDays = 5;
    public int ticketsPerBlock = 2;
    /// <summary>쌓아 둘 수 있는 구매권. ticketsPerBlock과 같으면 안 쓴 구매권은 다음 구간으로 넘어가지 않는다.</summary>
    public int maxTickets = 2;

    // 등급별 기본가(일반·희귀·특수·전설). 고정 물품과 달리 아이템 에셋의 가격은 쓰지 않는다. 예전 에셋 평균(일반 950 / 희귀 1640 / 특수 2600 / 전설 5000, 약 5배)보다 차이를 벌렸다(10배).
    public int commonPrice = 1000;
    public int rarePrice = 2500;
    public int specialPrice = 5000;
    public int legendaryPrice = 10000;

    /// <summary>
    /// 로테이션 아이템을 하나 살 때마다 이후 로테이션 가격에 붙는 비율. 0.1이면 1개 산 뒤 ×1.1, 2개 산 뒤 ×1.2.
    /// 구매권으로 한 판에 최대 16개를 사므로 마지막은 ×2.5이고, 여기에 세금 구간 배수가 또 곱해진다.
    /// </summary>
    public float purchasePriceStep = 0.1f;

    /// <summary>구간 배수 = (그 구간 세금 ÷ 1000) ^ 이 값.</summary>
    public float priceExponent = 0.5f;
    /// <summary>첫 리롤 가격. 그날 리롤할 때마다 이만큼씩 더 비싸진다(구간 배수 적용).</summary>
    public int rerollPrice = 400;

    /// <summary>일차 구간별 등급 가중치. 일차가 untilDay 이하인 첫 줄을 쓴다.</summary>
    public WeightRow[] weights =
    {
        new WeightRow(10, 10f, 4f, 1.5f, 0.3f),
        new WeightRow(20, 8f, 5f, 2.5f, 0.8f),
        new WeightRow(30, 6f, 5f, 3.5f, 1.5f),
        new WeightRow(int.MaxValue, 5f, 5f, 4f, 2.5f),
    };

    [Serializable]
    public struct WeightRow
    {
        public int untilDay;
        public float common, rare, special, legendary;

        public WeightRow(int untilDay, float common, float rare, float special, float legendary)
        {
            this.untilDay = untilDay;
            this.common = common;
            this.rare = rare;
            this.special = special;
            this.legendary = legendary;
        }
    }

    // ───── 구간 ─────

    /// <summary>구간의 첫날. 이날 낮에 구매권을 받는다.</summary>
    public bool IsBlockStart(int stage) => stage >= 1 && (stage - 1) % blockDays == 0;

    /// <summary>구간의 마지막 날. 다음 날 구매권을 받으면 넘칠 수 있다.</summary>
    public bool IsBlockEnd(int stage) => stage >= 1 && stage % blockDays == 0;

    // ───── 가격 ─────

    /// <summary>그날이 속한 구간의 세금으로 정하는 가격 배수. 새벽 배수는 상점 가격에 따로 붙으므로 뺀다.</summary>
    public float PriceMultiplier(int stage)
    {
        int taxStage = (Math.Max(1, stage) - 1) / blockDays * blockDays + blockDays;
        float tax = TaxSchedule.GetTaxAmount(taxStage);
        float dawn = GameRun.Dawn.taxMultiplier;
        if (dawn > 0f) tax /= dawn;
        return (float)Math.Pow(Math.Max(1f, tax / 1000f), priceExponent);
    }

    public int BasePrice(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return commonPrice;
            case ItemRarity.Rare: return rarePrice;
            case ItemRarity.Special: return specialPrice;
            default: return legendaryPrice;
        }
    }

    /// <param name="purchases">이번 판에 산 로테이션 아이템 수.</param>
    public int RotationPrice(ItemRarity rarity, int stage, int purchases = 0)
        => Round100(BasePrice(rarity) * PriceMultiplier(stage) * (1f + purchaseStepOrZero * Math.Max(0, purchases)));

    private float purchaseStepOrZero => Math.Max(0f, purchasePriceStep);

    /// <summary>값이 고정된 고정 물품(모종, 황금 시계)에 구간 배수를 붙인다.</summary>
    public int ScaleFixedPrice(int price, int stage) => Round100(price * PriceMultiplier(stage));

    public int RerollPrice(int stage, int rerollsToday) => Round100(rerollPrice * PriceMultiplier(stage) * (rerollsToday + 1));

    private static int Round100(float value) => Math.Max(100, (int)Math.Round(value / 100f) * 100);

    // ───── 가중치 ─────

    public float Weight(ItemRarity rarity, int stage)
    {
        WeightRow row = weights[weights.Length - 1];
        foreach (WeightRow w in weights)
            if (stage <= w.untilDay) { row = w; break; }

        switch (rarity)
        {
            case ItemRarity.Common: return row.common;
            case ItemRarity.Rare: return row.rare;
            case ItemRarity.Special: return row.special;
            default: return row.legendary;
        }
    }
}

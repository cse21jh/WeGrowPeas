using System;

/// <summary>
/// 맛 규칙. 맛은 <see cref="Min"/>~<see cref="Max"/>이고 종별 기본 판매가를 고른다.
/// 부모 없이 생긴 식물(시작 식물, 상점 모종)은 무작위, 태어난 식물은 부모에게서 물려받는다.
/// 게임과 시뮬레이터가 함께 쓴다.
/// </summary>
public static class TasteRules
{
    public const int Min = 0;
    /// <summary>기본 최대 맛. 아이템으로 늘어난 최대치는 <see cref="MaxTaste"/>로 묻는다.</summary>
    public const int Max = 6;
    /// <summary>상점 모종의 최대 맛.</summary>
    public const int SeedlingMax = 3;

    // 유전될 때 부모 평균에 더해지는 변동의 범위
    public const int MinOffset = -2;
    public const int MaxOffset = 1;
    public const int OffsetCount = MaxOffset - MinOffset + 1;

    /// <summary>변동값 하나의 기본 추첨 가중치. 아이템은 <see cref="GridModifiers.AddTasteOffsetWeight"/>로 여기에 더한다.</summary>
    public const float BaseOffsetWeight = 1f;

    /// <summary>아이템까지 더한 최대 맛.</summary>
    public static int MaxTaste(GridModifiers modifiers) => Max + modifiers.TasteMaxBonus;

    /// <summary>부모 없이 생긴 식물의 맛.</summary>
    public static int RollRandom(RngStream rng) => rng.Range(Min, Max + 1);

    /// <summary>상점에서 산 모종의 맛.</summary>
    public static int RollSeedling(RngStream rng) => rng.Range(Min, SeedlingMax + 1);

    /// <summary>맛에 맞는 기본 판매가. 표보다 높은 맛은 표 마지막 칸의 오름폭을 이어 간다.</summary>
    public static int BasePrice(int[] table, int taste)
    {
        if (taste < 0 || table.Length == 0) return 0;
        int last = table.Length - 1;
        if (taste <= last) return table[taste];
        int step = last > 0 ? table[last] - table[last - 1] : 0;
        return table[last] + step * (taste - last);
    }

    /// <summary>
    /// 부모 평균에 변동을 더한 자식의 맛. 평균이 .5로 끝나면 절반 확률로 올리거나 내린다.
    /// 자가번식은 부모 하나를 양쪽에 넣는다. 변종이면 아이템(미각 변이)만큼 더 오르고, 이때는 최대치를 넘을 수 있다.
    /// </summary>
    public static int Inherit(int parentA, int parentB, GridModifiers modifiers, MutationKind mutation, RngStream rng)
    {
        int sum = parentA + parentB;
        int average = sum / 2;
        if (sum % 2 != 0) average += rng.Range(0, 2);

        int taste = Math.Max(Min, Math.Min(MaxTaste(modifiers), average + RollOffset(modifiers, rng)));
        return mutation == MutationKind.None ? taste : taste + modifiers.MutationTasteBonus;
    }

    // 가중치에 비례해 변동값 하나를 뽑는다
    private static int RollOffset(GridModifiers modifiers, RngStream rng)
    {
        float total = 0f;
        for (int offset = MinOffset; offset <= MaxOffset; offset++)
            total += modifiers.GetTasteOffsetWeight(offset);
        if (total <= 0f) return 0;

        float roll = rng.Range(0f, total);
        for (int offset = MinOffset; offset < MaxOffset; offset++)
        {
            roll -= modifiers.GetTasteOffsetWeight(offset);
            if (roll < 0f) return offset;
        }
        return MaxOffset;
    }
}

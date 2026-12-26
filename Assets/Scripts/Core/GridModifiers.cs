using UnityEngine;

/// <summary>
/// 아이템과 능력이 쌓은 밭 전체 보정치. 씬 참조 없이 숫자만 들고 있다.
/// 값은 Add 메서드로만 바꾼다. 식물이나 표시도 갱신해야 하면 <see cref="Grid"/>의 같은 이름 메서드를 쓴다.
/// </summary>
public class GridModifiers
{
    public float BugSpeedDecreasement { get; private set; } = 0f;
    public float BugSpawnIntervalIncreasement { get; private set; } = 0f;
    public float LadybugSpawnProbability { get; private set; } = 0f;
    public int MaxLadybugCount { get; private set; } = 0; // 최대 무당벌레 수 (0 = 무제한)
    public int AdditionalLadybugGoldPerUnit { get; private set; } = 0; // 무당벌레당 골드 (웨이브 종료 시)
    public float AdditionalLadybugResistancePerUnit { get; private set; } = 0f; // 무당벌레당 저항력 증가
    public int AdditionalBugGold { get; private set; } = 0;
    public int AdditionalNepenthesGold { get; private set; } = 0; // 네펜데스가 벌레 먹을 때 추가 골드
    public bool HasNepenthesPheromone { get; private set; } = false; // 네펜데스 페로몬 활성화 여부
    public float AdditionalNepenthesPheromoneSizeMultiplier { get; private set; } = 0f; // 네펜데스 페로몬 범위 증가 배수 (합적용, 0 = 기본값, 0.2 = +20%)
    public float NepenthesSpawnProbability { get; private set; } = 0f; // 네펜데스 등장 확률 (rotation weight 증가로 구현)
    public float WeakGeneticsResistanceBonus { get; private set; } = 0f; // 약한 유전자(열성이 아닌 형질, 최초 저항력 80%가 아닌 형질) 저항력 증가 보너스
    public float StrongGeneticsResistanceBonus { get; private set; } = 0f; // 강한 유전자(우성, 최초 저항력 80%인 형질) 저항력 증가 보너스
    public float GoldenGeneticsProbabilityBonus { get; private set; } = 0f; // 황금 유전자 확률 보너스 (genetics = 1에서 우수한 형질이 나올 확률 증가)
    public float AdditionalPlantGoldMultiplier { get; private set; } = 0.2f; // 기본값 0.2f (웨이브 저항 횟수당 골드 배수)
    public float AdditionalPestResistance { get; private set; } = 0f;
    public float ResistanceBonus { get; private set; } = 0f; // 기본 저항력 보너스
    public int AdditionalPlantGold { get; private set; } = 0; // 기본 식물 가격 보너스
    public int SprinklerRangeBonus { get; private set; } = 0; // 스프링클러 범위 보너스
    public float SprinklerFertilizerSynergyBonus { get; private set; } = 0f; // 스프링클러 비료 시너지 보너스
    public int TimeIsGoldLevel { get; private set; } = 0; // 시간은 금이다 레벨
    public int BadGuyMoreRiceLevel { get; private set; } = 0; // 미운 놈 떡 하나 더 준다 레벨
    public float ResistanceDecayReduction { get; private set; } = 0f; // 웨이브를 버텼을 때, 감소하는 저항력의 감소량
    public float ResistanceAdaptation { get; private set; } = 0f; // 웨이브를 버텼을 때, 해당 웨이브의 저항력 증가량
    public float AdditionalPeanutCopyProbability { get; private set; } = 0f; // 땅콩 복사 확률 증가
    public float BonusRatioWhenDie { get; private set; } = 0f; // 죽었을 때, 추가 골드
    public int AdditionalInheritance { get; private set; } = 0;
    public int PetBottleInitialStockBonus { get; private set; } = 0; // 페트병 일일 최대 구매 횟수 보너스
    public int PetBottlePriceReduction { get; private set; } = 0; // 페트병 가격 감소량
    public float PetBottleSpawnProbability { get; private set; } = 0f; // 페트병 등장 확률 (rotation weight 증가로 구현)
    public int ChiliPepperRangeLevel { get; private set; } = 0; // 고추 영향 범위 레벨 (0: 가로 2칸, 1: 십자 4칸, 2: 대각선까지 8칸)
    public float ChiliPepperSpawnProbability { get; private set; } = 0f; // 고추 등장 확률 (rotation weight 증가로 구현)
    public float ChiliPepperHealPercent { get; private set; } = 0f; // 치료형 캡사이신 회복 퍼센트 (구매 횟수 * 3%)
    public float CreditCardRefundPercent { get; private set; } = 0f;
    public float TwinBreedProbability { get; private set; } = 0f;
    public float PeaCoffeeMultiplier { get; private set; } = 0f; // 완두커피: 자유시간이 지날 때마다 붙는 판매 골드 배수
    public float SuperMutationChanceBonus { get; private set; } = 0f; // 슈퍼 변종: 변종 발생 확률 가산(%p)
    public bool HasSuperMutation { get; private set; } = false; // 슈퍼 변종: 양성/악성 변종 확률 반전
    public float ActiveShellProbability { get; private set; } = 0f; // 활성형 껍질: 미교배 식물의 자가번식 확률 가산
    public float SuccessionInheritRatio { get; private set; } = 0f; // 왕위 계승: 자가번식 시 계승되는 가격 배율 비율
    public int LandAndBeanLevel { get; private set; } = 0; // 땅과 콩: 웨이브 후 뿌리 확률 +10%p/구매 + 뿌리내린 식물 가격 +10%p/구매
    // 맛 유전: 변동값(TasteRules.MinOffset~MaxOffset)마다 기본 추첨 가중치에 더해진 값
    private readonly float[] tasteOffsetWeightBonus = new float[TasteRules.OffsetCount];
    public int TasteMaxBonus { get; private set; } = 0; // 맛 최대치 증가 (품종 개량 +2, 전설 품종 +4)
    public int MutationTasteBonus { get; private set; } = 0; // 미각 변이: 변종이면 맛 +2 (최대치 무시)

    /// <summary><see cref="Load"/>와 짝이다. 저장 파일의 필드 이름은 바꾸지 않는다.</summary>
    public void Save(GridSave save)
    {
        save.bugSpeedDecreasement = BugSpeedDecreasement;
        save.bugSpawnIntervalIncreasement = BugSpawnIntervalIncreasement;
        save.ladybugSpawnProbability = LadybugSpawnProbability;
        save.maxLadybugCount = MaxLadybugCount;
        save.additionalLadybugGoldPerUnit = AdditionalLadybugGoldPerUnit;
        save.additionalLadybugResistancePerUnit = AdditionalLadybugResistancePerUnit;
        save.additionalBugGold = AdditionalBugGold;
        save.additionalNepenthesGold = AdditionalNepenthesGold;
        save.hasNepenthesPheromone = HasNepenthesPheromone;
        save.additionalNepenthesPheromoneSizeMultiplier = AdditionalNepenthesPheromoneSizeMultiplier;
        save.nepenthesSpawnProbability = NepenthesSpawnProbability;
        save.weakGeneticsResistanceBonus = WeakGeneticsResistanceBonus;
        save.strongGeneticsResistanceBonus = StrongGeneticsResistanceBonus;
        save.goldenGeneticsProbabilityBonus = GoldenGeneticsProbabilityBonus;
        save.additionalPlantGoldMultiplier = AdditionalPlantGoldMultiplier;
        save.additionalPestResistance = AdditionalPestResistance;
        save.resistanceBonus = ResistanceBonus;
        save.additionalPlantGold = AdditionalPlantGold;
        save.sprinklerRangeBonus = SprinklerRangeBonus;
        save.sprinklerFertilizerSynergyBonus = SprinklerFertilizerSynergyBonus;
        save.timeIsGoldLevel = TimeIsGoldLevel;
        save.badGuyMoreRiceLevel = BadGuyMoreRiceLevel;
        save.resistanceDecayReduction = ResistanceDecayReduction;
        save.resistanceAdaptation = ResistanceAdaptation;
        save.additionalPeanutCopyProbability = AdditionalPeanutCopyProbability;
        save.bonusRatioWhenDie = BonusRatioWhenDie;
        save.additionalInheritance = AdditionalInheritance;
        save.petBottleInitialStockBonus = PetBottleInitialStockBonus;
        save.petBottlePriceReduction = PetBottlePriceReduction;
        save.petBottleSpawnProbability = PetBottleSpawnProbability;
        save.chiliPepperRangeLevel = ChiliPepperRangeLevel;
        save.chiliPepperSpawnProbability = ChiliPepperSpawnProbability;
        save.chiliPepperHealPercent = ChiliPepperHealPercent;
        save.creditCardRefundPercent = CreditCardRefundPercent;
        save.twinBreedProbability = TwinBreedProbability;
        save.peaCoffeeMultiplier = PeaCoffeeMultiplier;
        save.superMutationChanceBonus = SuperMutationChanceBonus;
        save.hasSuperMutation = HasSuperMutation;
        save.activeShellProbability = ActiveShellProbability;
        save.successionInheritRatio = SuccessionInheritRatio;
        save.landAndBeanLevel = LandAndBeanLevel;
        save.tasteOffsetWeightBonus = (float[])tasteOffsetWeightBonus.Clone();
        save.tasteMaxBonus = TasteMaxBonus;
        save.mutationTasteBonus = MutationTasteBonus;
    }

    public void Load(GridSave saveData)
    {
        BugSpeedDecreasement = saveData.bugSpeedDecreasement;
        BugSpawnIntervalIncreasement = saveData.bugSpawnIntervalIncreasement;
        LadybugSpawnProbability = saveData.ladybugSpawnProbability;
        MaxLadybugCount = saveData.maxLadybugCount;
        AdditionalLadybugGoldPerUnit = saveData.additionalLadybugGoldPerUnit;
        AdditionalLadybugResistancePerUnit = saveData.additionalLadybugResistancePerUnit;
        AdditionalBugGold = saveData.additionalBugGold;
        AdditionalNepenthesGold = saveData.additionalNepenthesGold;
        HasNepenthesPheromone = saveData.hasNepenthesPheromone;
        AdditionalNepenthesPheromoneSizeMultiplier = saveData.additionalNepenthesPheromoneSizeMultiplier;
        NepenthesSpawnProbability = saveData.nepenthesSpawnProbability;
        WeakGeneticsResistanceBonus = saveData.weakGeneticsResistanceBonus;
        StrongGeneticsResistanceBonus = saveData.strongGeneticsResistanceBonus;
        GoldenGeneticsProbabilityBonus = saveData.goldenGeneticsProbabilityBonus;
        AdditionalPlantGoldMultiplier = saveData.additionalPlantGoldMultiplier;
        AdditionalPestResistance = saveData.additionalPestResistance;
        ResistanceBonus = saveData.resistanceBonus;
        AdditionalPlantGold = saveData.additionalPlantGold;
        SprinklerRangeBonus = saveData.sprinklerRangeBonus;
        SprinklerFertilizerSynergyBonus = saveData.sprinklerFertilizerSynergyBonus;
        TimeIsGoldLevel = saveData.timeIsGoldLevel;
        BadGuyMoreRiceLevel = saveData.badGuyMoreRiceLevel;
        ResistanceDecayReduction = saveData.resistanceDecayReduction;
        ResistanceAdaptation = saveData.resistanceAdaptation;
        AdditionalPeanutCopyProbability = saveData.additionalPeanutCopyProbability;
        BonusRatioWhenDie = saveData.bonusRatioWhenDie;
        AdditionalInheritance = saveData.additionalInheritance;
        PetBottleInitialStockBonus = saveData.petBottleInitialStockBonus;
        PetBottlePriceReduction = saveData.petBottlePriceReduction;
        PetBottleSpawnProbability = saveData.petBottleSpawnProbability;
        ChiliPepperRangeLevel = saveData.chiliPepperRangeLevel;
        ChiliPepperSpawnProbability = saveData.chiliPepperSpawnProbability;
        ChiliPepperHealPercent = saveData.chiliPepperHealPercent;
        CreditCardRefundPercent = saveData.creditCardRefundPercent;
        TwinBreedProbability = saveData.twinBreedProbability;
        PeaCoffeeMultiplier = saveData.peaCoffeeMultiplier;
        SuperMutationChanceBonus = saveData.superMutationChanceBonus;
        HasSuperMutation = saveData.hasSuperMutation;
        ActiveShellProbability = saveData.activeShellProbability;
        SuccessionInheritRatio = saveData.successionInheritRatio;
        LandAndBeanLevel = saveData.landAndBeanLevel;

        // 이 값이 없던 세이브는 기본 가중치로 둔다
        float[] savedTasteWeights = saveData.tasteOffsetWeightBonus;
        for (int i = 0; i < tasteOffsetWeightBonus.Length; i++)
            tasteOffsetWeightBonus[i] = savedTasteWeights != null && i < savedTasteWeights.Length ? savedTasteWeights[i] : 0f;
        TasteMaxBonus = saveData.tasteMaxBonus;
        MutationTasteBonus = saveData.mutationTasteBonus;
    }
    public void AddBugSpeedDcreasement(float value)
    {
        BugSpeedDecreasement += value;
    }

    public void AddBugSpawnIntervalIncreasement(float value)
    {
        BugSpawnIntervalIncreasement += value;
    }

    public void AddLadybugSpawnProbability(float value)
    {
        LadybugSpawnProbability += value;
    }

    public void AddMaxLadybugCount(int value)
    {
        MaxLadybugCount += value;
    }

    public void AddAdditionalLadybugGoldPerUnit(int value)
    {
        AdditionalLadybugGoldPerUnit += value;
    }

    public void AddAdditionalLadybugResistancePerUnit(float value)
    {
        AdditionalLadybugResistancePerUnit += value;
    }

    public void AddAdditionalBugGold(int value)
    {
        AdditionalBugGold += value;
    }

    public void AddAdditionalNepenthesGold(int value)
    {
        AdditionalNepenthesGold += value;
    }

    public void AddGoldenGeneticsProbabilityBonus(float value)
    {
        GoldenGeneticsProbabilityBonus += value;
    }

    public void AddNepenthesSpawnProbability(float value)
    {
        NepenthesSpawnProbability += value;
    }

    public void AddSprinklerRangeBonus(int val)
    {
        SprinklerRangeBonus += val;
    }

    public void AddTimeIsGoldLevel(int val)
    {
        TimeIsGoldLevel += val;
    }

    public void AddBadGuyMoreRiceLevel(int val)
    {
        BadGuyMoreRiceLevel += val;
        //ShowAllPriceSign(); // 가격 변동 갱신
    }

    public void AddAdditionalInheritance(int value)
    {
        AdditionalInheritance += value;
        return;
    }

    public void AddPetBottleInitialStockBonus(int value)
    {
        PetBottleInitialStockBonus += value;
    }

    public void AddPetBottlePriceReduction(int value)
    {
        PetBottlePriceReduction += value;
    }

    public void AddPetBottleSpawnProbability(float value)
    {
        PetBottleSpawnProbability += value;
    }

    public void AddChiliPepperSpawnProbability(float value)
    {
        ChiliPepperSpawnProbability += value;
    }

    public void AddChiliPepperHealPercent(float value)
    {
        ChiliPepperHealPercent += value;
    }

    public void AddAdditionalPeanutCopyProbability(float value)
    {
        AdditionalPeanutCopyProbability += value;
    }

    /// <summary>신용카드: 3슬롯 이상 구매한 날의 소모 비용 환급 비율 증가.</summary>
    public void AddCreditCardRefundPercent(float value)
    {
        CreditCardRefundPercent += value;
    }

    /// <summary>쌍둥이: 교배 시 식물이 하나 더 생성될 확률 증가.</summary>
    public void AddTwinBreedProbability(float value)
    {
        TwinBreedProbability += value;
    }

    /// <summary>슈퍼 변종: 양성/악성 변종 확률을 반전시키고 변종 발생 확률(%p)을 증가.</summary>
    public void AddSuperMutation(float chanceBonusPercent)
    {
        HasSuperMutation = true;
        SuperMutationChanceBonus += chanceBonusPercent;
    }

    /// <summary>활성형 껍질: 한 번도 교배를 시도하지 않은 식물의 자가번식 확률 증가.</summary>
    public void AddActiveShellProbability(float value)
    {
        ActiveShellProbability += value;
    }

    /// <summary>왕위 계승: 자가번식 시 계승되는 가격 배율 비율 증가.</summary>
    public void AddSuccessionInheritRatio(float value)
    {
        SuccessionInheritRatio += value;
    }

    public void AddResistanceDecayReduction(float value)
    {
        ResistanceDecayReduction += value;
    }

    public void AddResistanceAdaptation(float value)
    {
        ResistanceAdaptation += value;
    }

    public void AddBonusRatioWhenDie(float value)
    {
        BonusRatioWhenDie += value;
    }

    public float GetAdditionalPlantGoldMultiplier()
    {
        // 특수(마법부여자): 밤낮 전환 발동형 아이템(고속 숙성 등)의 수치 2배 — 기본값(0.2) 초과분만 2배
        const float baseMul = 0.2f;
        float added = AdditionalPlantGoldMultiplier - baseMul;
        if (added > 0f && GameRun.Special.Has("enchanter"))
            return baseMul + added * 2f;
        return AdditionalPlantGoldMultiplier;
    }

    public float GetEffectiveNepenthesPheromoneSizeMultiplier()
    {
        return 1f + AdditionalNepenthesPheromoneSizeMultiplier; // 0.2 = +20% = 1.2배
    }

    /// <summary>땅과 콩: 웨이브가 지나간 후 식물이 뿌리를 내릴 확률(0~1). 구매 1회당 +10%p.</summary>
    public float GetLandAndBeanRootChance()
    {
        return 0.1f * LandAndBeanLevel;
    }

    /// <summary>땅과 콩: 뿌리내린 식물의 가격 배수(구매 1회당 +10%p, 다른 효과와 곱적용).</summary>
    public float GetRootedPriceMultiplier()
    {
        return 1f + 0.1f * LandAndBeanLevel;
    }

    public void AddAdditionalPestResistance(float value)
    {
        AdditionalPestResistance = Mathf.Min(AdditionalPestResistance + value, 0.15f);
    }

    public void SetNepenthesPheromone(bool enabled)
    {
        HasNepenthesPheromone = enabled;
    }

    public void AddAdditionalNepenthesPheromoneSizeMultiplier(float value)
    {
        AdditionalNepenthesPheromoneSizeMultiplier += value;
    }

    public void AddResistanceBonus(float value)
    {
        ResistanceBonus += value;
    }

    public void AddWeakGeneticsResistanceBonus(float value)
    {
        WeakGeneticsResistanceBonus += value;
    }

    public void AddStrongGeneticsResistanceBonus(float value)
    {
        StrongGeneticsResistanceBonus += value;
    }

    public void AddSprinklerFertilizerSynergyBonus(float value)
    {
        SprinklerFertilizerSynergyBonus += value;
    }

    public void AddChiliPepperRangeLevel(int value)
    {
        ChiliPepperRangeLevel = Mathf.Min(2, ChiliPepperRangeLevel + value); // 최대 2단계
    }

    public void AddAdditionalPlantGold(int value)
    {
        AdditionalPlantGold += value;
    }

    public void AddAdditionalPlantGoldMultiplier(float value)
    {
        AdditionalPlantGoldMultiplier += value;
    }

    public void AddPeaCoffeeMultiplier(float value)
    {
        PeaCoffeeMultiplier += value;
    }

    public void AddLandAndBeanLevel(int value)
    {
        LandAndBeanLevel += value;
    }

    /// <summary>맛 유전에서 이 변동값(-2~+1)이 뽑힐 가중치. 아이템이 없으면 모두 같다.</summary>
    public float GetTasteOffsetWeight(int offset)
        => Mathf.Max(0f, TasteRules.BaseOffsetWeight + tasteOffsetWeightBonus[offset - TasteRules.MinOffset]);

    /// <summary>맛 유전: 변동값 하나가 뽑힐 가중치를 바꾼다. 예) (+1, 1f)이면 +1이 나올 비중이 두 배가 된다.</summary>
    public void AddTasteOffsetWeight(int offset, float value)
    {
        if (offset < TasteRules.MinOffset || offset > TasteRules.MaxOffset) return;
        tasteOffsetWeightBonus[offset - TasteRules.MinOffset] += value;
    }

    /// <summary>맛 최대치를 늘린다.</summary>
    public void AddTasteMaxBonus(int value) => TasteMaxBonus += value;

    /// <summary>변종으로 태어난 식물의 맛을 더 올린다. 최대치를 넘을 수 있다.</summary>
    public void AddMutationTasteBonus(int value) => MutationTasteBonus += value;
}

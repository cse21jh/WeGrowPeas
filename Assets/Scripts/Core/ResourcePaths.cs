/// <summary>Resources 폴더 안의 경로. 폴더나 파일을 옮기면 여기만 고친다.</summary>
public static class ResourcePaths
{
    public const string Items = "Data/Item Data";
    public const string RotationItems = "Data/Item Data/Rotation";
    public const string CodexPlants = "Data/Codex/Plant";
    public const string CodexCurses = "Data/Codex/Curse";
    public const string CodexBugs = "Data/Codex/Bug";
    public const string PlantInfos = "Data/AbilityData/PlantAbilityData/Plant";
    public const string PlantAbilities = "Data/AbilityData/PlantAbilityData";
    public const string GeneralAbilities = "Data/AbilityData/GeneralAbilityData";
    public const string CustomizeItems = "Data/Customize";
    public const string CustomizeItemOrder = "Data/Customize/CustomizeItemOrder";
    public const string BugKillerPrefab = "BugKiller";
    public const string WarningPrefab = "Warning";
    public const string BugSleepEffectPrefab = "BugSleepEffect";
    // 강화 웨이브의 임시 표시. 아트가 준비되면 같은 경로의 프리팹만 바꾸면 된다.
    /// <summary>기믹의 대상이 되는 식물이나 칸 위의 경고.</summary>
    public const string WaveGimmickWarningPrefab = "Prefabs/WaveGimmick/Warning";
    /// <summary>번개가 떨어지는 순간의 이펙트. 칸의 자리에 만들어지고 스스로 사라져야 한다.</summary>
    public const string WaveGimmickLightningPrefab = "Prefabs/WaveGimmick/LightningStrike";
    /// <summary>번개가 떨어지기 앞뒤로 화면을 잠깐 어둡게 덮는 막. <see cref="LightningDarknessVisual"/>이 붙어 있어야 한다.</summary>
    public const string WaveGimmickLightningDarknessPrefab = "Prefabs/WaveGimmick/LightningDarkness";
    /// <summary>식물에 붙은 불. 식물의 자리를 따라다니고, 불이 꺼지면 코드가 없앤다.</summary>
    public const string WaveGimmickFirePrefab = "Prefabs/WaveGimmick/Fire";
    /// <summary>강화 해충의 큰 벌레. <see cref="GiantBug"/>가 붙어 있어야 한다.</summary>
    public const string WaveGimmickGiantBugPrefab = "Prefabs/WaveGimmick/GiantBug";
    /// <summary>강화 홍수 날 낮에 잠기는 가로줄부터 화면 아래쪽을 덮는 얕은 물. <see cref="FloodWaterVisual"/>이 붙어 있어야 한다.</summary>
    public const string WaveGimmickFloodWaterPrefab = "Prefabs/WaveGimmick/FloodWater";
    /// <summary>강화 웨이브를 처음 만난 날 설명 메시지 옆에 띄우는 예시 사진 창. <see cref="WaveGimmickGuidePopup"/>이 붙어 있어야 한다.</summary>
    public const string WaveGimmickGuidePopupPrefab = "Prefabs/WaveGimmick/GuidePopup";
    public const string AchievementListPopupPrefab = "Prefabs/UI/AchievementListPopup";
    public const string AchievementToastPrefab = "Prefabs/UI/AchievementToast";
    public const string PeaFaceSheet = "peaFace_1-sheet";
}

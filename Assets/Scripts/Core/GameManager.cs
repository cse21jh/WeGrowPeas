
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using System.Linq;


public class GameManager : Singleton<GameManager>
{
    /// <summary>지금 일차. 값은 이번 판(<see cref="GameRun"/>)에 있다.</summary>
    public int stage
    {
        get => GameRun.Current.Stage;
        set => GameRun.Current.Stage = value;
    }
    [HideInInspector] public bool seenFirstGold = false;
    public string currentPlant = PlantIds.Peanut;

    //위는 저장 필요

    private bool gameOver = false;
    private bool isStopped = false;

    private int gameMode = 0; //0: normal 1: endless

    public Grid grid;
    public EnemyController enemyController;
    public WaveManager waveManager;
    public ShopManager shopManager;
    public EconomyManager economyManager;
    public ModManager modManager;
    public RequestManager requestManager;
    public PhoneManager phoneManager;
    public CurseManager curseManager;

    [SerializeField] private GlowCanvasController gcController;

    [SerializeField] private TextMeshProUGUI textStage;

    [SerializeField] private int endStage = 40;
    [UnityEngine.Serialization.FormerlySerializedAs("tutorialChapter1")]
    [SerializeField] private TutorialChapter tutorialChapter;
    public TutorialChapter Tutorial => tutorialChapter;

    // 다른 스크립트의 Start에 이전 판의 값이 보이지 않게, 씬이 열리자마자 새 판을 만든다.
    // 이어하기면 LoadGame이 저장된 상태로 되돌린다.
    private void Awake()
    {
        GameRun.StartNew();
        Debug.Log($"[GameRun] 시드 {GameRun.Rng.Seed}");
    }

    // Start is called before the first frame update
    void Start()
    {
        SoundManager.Instance.StopBgm();
        SoundManager.Instance.PlayBgm(SoundIds.Farm);

        Time.timeScale = 1;

        ClickRouter.Instance.IsBlockedByUI = false;

        grid.Initialize();
        if (Tutorial != null)
        {
            StartCoroutine(Tutorial.Run(this));
            return;
        }

        // 결과창에서 "이번 판에 새로 해금된 아이템"을 뽑기 위한 시작 시점 스냅샷
        UnlockRunTracker.CaptureRunStart();

        switch (GameStartContext.StartType)
        {
            case GameStartType.NewGame:
                Debug.Log("새 게임");
                if (AbilityManager.Instance != null)
                {
                    AbilityManager.Instance.ResetRunStorage(); // 이전 판에서 남은 유전자·치장 토큰 저장고를 비운다
                    AbilityManager.Instance.ApplyAbilities(this);
                }
                enemyController.InitEnemyController();
                grid.InitGrid();                
                economyManager.InitEconomyManager();
                shopManager.InitializeGameSeed(); // 새 게임 시작 시 게임 고유 시드 초기화                
                PlayerRecordForGraph.ClearAll();
                RecallRecorder.ResetRun(); // 회상: 일자별 스냅샷 초기화
                DawnUnlockAnnouncement.Clear(); // 지난 런의 해금 연출이 남지 않게
                gameMode = 0;
                StageUpdate();
                break;

            case GameStartType.ContinueGame:
                Debug.Log("불러오기");
                enemyController.InitEnemyController();
                LoadGame();
                gameMode = (stage > endStage) ? 1 : 0;
                break;

            case GameStartType.ContinueAfterEnding:
                Debug.Log("40일 이후 계속 불러오기");
                enemyController.InitEnemyController();
                LoadGame();
                gameMode = 1;
                break;
        }

        if (gameMode == 1) StartCoroutine(StartEndlessGameMode()); 
        else StartCoroutine(StartNormalMode());
    }

    // Update is called once per frame
    void Update()
    {
        // 프로필 플레이 시간: 런을 하는 동안의 실제 시간(일시정지 포함, 창 비활성 제외)
        if (Tutorial == null && SaveManager.Instance != null)
            SaveManager.Instance.AddPlayTime(Time.unscaledDeltaTime);
    }

    private void OnEnable()
    {
        GameEvents.OnSaveGameRequested += SaveGame;
    }

    private void OnDisable()
    {
        GameEvents.OnSaveGameRequested -= SaveGame;
    }

    private DayFlow day;

    /// <summary>하루의 순서. 규칙은 여기, 연출과 입력은 <see cref="PlayStep"/>.</summary>
    public DayFlow Day => day ??= new DayFlow(new GameDayWorld(this));

    IEnumerator StartNormalMode()
    {
        while (!gameOver)
        {
            yield return StartCoroutine(RunDay());

            if (stage == endStage)
            {
                economyManager.PushEarnedGold();
                yield return StartCoroutine(ClearNormalMode());
                break;
            }

            StageUpdate();
            SaveGame();
        }
    }

    IEnumerator StartEndlessGameMode()
    {
        Debug.Log("무한 모드입니다.");

        while(!gameOver)
        {
            yield return StartCoroutine(RunDay());
            if (gameOver) break;

            // 엔딩 뒤 5일을 더 버틸 때마다 새벽 단계를 건너뛰어 연다(바로 저장된다).
            EndlessMode.OnDaySurvived(stage);

            StageUpdate();
            SaveGame();
        }
    }

    private void StageUpdate()
    {
        foreach (Mod mod in Day.NextDay())
            if (mod.IsSignPost) enemyController.signPost.HideSignPost();

        PhoneManager.Instance.messengerApp.RefreshchatPartnerList();

        // 매일 상점 자동 리롤 (비활성화된 오브젝트도 포함해서 찾기)
        var shopCanvases = FindObjectsOfType<ShopCanvasController>(true);
        if (shopCanvases != null && shopCanvases.Length > 0 && shopCanvases[0] != null)
        {
            shopCanvases[0].DailyReroll();
        }

        GameEvents.RaiseDayStarted(); // 일차를 기준으로 표시하는 UI 갱신 (D-day, "N일 전" 등)
    }

    private IEnumerator RunDay()
    {
        foreach (DayStep step in Day.Run())
        {
            IEnumerator wait = PlayStep(step);
            if (wait != null) yield return StartCoroutine(wait);
        }
    }

    /// <summary>하루의 각 단계에서 할 일. 기다릴 것이 없으면 null.</summary>
    private IEnumerator PlayStep(DayStep step)
    {
        switch (step)
        {
            case DayStep.DayStarted:
                UpdateStageUI();
                if (GameRun.Dawn.curseLevel > 0) curseManager.OnCurseApplied();
                return null;

            case DayStep.TaxOverdue: // 낮 시작 직후(웨이브 전) 강제징수/압류
                return TaxCollectionRoutine();

            case DayStep.FreeTime:
                enemyController.ShowNextWaveText();
                return grid.Breeder.Breeding();

            case DayStep.BeforeWave:
                return enemyController.PlayWaveRoutine();

            case DayStep.WaveResolved:
                return WaveResolvedRoutine();

            case DayStep.Evening:
                return EveningRoutine();

            case DayStep.Night:
                return NightRoutine();

            case DayStep.DayEnded:
                AchievementHooks.OnDayEnded(grid.Board); // 업적: 식물별 생존 일수

                // 회상: 자유시간이 끝난 지금이 하루의 마지막 상태.
                // PushEarnedGold보다 앞이어야 오늘 번 골드(EarnedGoldToday)가 아직 살아 있다.
                RecallRecorder.CaptureDay();

                economyManager.PushEarnedGold();
                return null;
        }
        return null;
    }

    private IEnumerator WaveResolvedRoutine()
    {
        enemyController.OnWaveResolved();
        yield return null;

        gameOver = grid.CheckGameOver();

        if (gameOver)
            yield return null;

        yield return new WaitForSeconds(2.0f);
        PlayerRecordForGraph.SetSP(grid.Board.Plants.Count);
    }

    private IEnumerator EveningRoutine()
    {
        yield return null;
        GameEvents.RaiseDayPassedForRequest(); // 저주 남은 일수 갱신

        // 여기다가 밤으로 바뀌는 이펙트 추가해야 함
        gcController.ToggleGlow(true);
        yield return waveManager.StartCoroutine(waveManager.StartNightCoroutine());
    }

    private IEnumerator NightRoutine()
    {
        // 선물은 폰에서 받으므로 폰 페이즈 직전에 알린다
        if (DayFlow.IsGiftNight)
        {
            PhoneNotificationBus.OnShow?.Invoke(new PhoneNotificationData
            {
                title = Loc.T("game.gift.title"),
                message = Loc.T("game.gift.message"),
                duration = 5f
            });
        }

        yield return StartCoroutine(NightFreeTimeRoutine());

        gcController.ToggleGlow(false);
        yield return waveManager.StartCoroutine(waveManager.StopNightCoroutine());
    }

    /// <summary>밤의 자유시간. 스킵할 때까지 이어진다. 본 게임과 튜토리얼이 함께 쓴다.</summary>
    public IEnumerator NightFreeTimeRoutine()
    {
        grid.Bugs.BeginNight(); // 남은 벌레가 잠들고, 낮을 스킵해 나오지 못한 벌레가 잠든 채로 나타난다
        yield return phoneManager.PhonePhase();
        grid.Bugs.EndNight(); // 아침: 밤새 잡히지 않은 벌레는 사라진다
    }

    /// <summary>튜토리얼의 낮. 본 게임과 같은 앞뒤 처리를 한다.</summary>
    public IEnumerator TutorialFreeTimeRoutine()
    {
        Day.StartFreeTime();
        yield return grid.Breeder.Breeding();
        Day.EndFreeTime();
    }

    private void UpdateStageUI()
    {
        textStage.text = $"{stage}";
    }

    public void SetTutorialStage(int value)
    {
        stage = value;
        UpdateStageUI();
    }

    public void SetTutorialNightGlow(bool enabled) => gcController.ToggleGlow(enabled);

    /// <summary>엔딩(클리어) 일차.</summary>
    public int EndStage => endStage;

    /// <summary>
    /// 디버그 전용: 현재 일차를 강제로 변경한다.
    /// 진행 중인 하루는 그대로 끝나고, 그 뒤 일차 판정부터 새 값이 적용된다.
    /// (endStage로 맞추면 이번 날이 끝나는 즉시 엔딩으로 진입)
    /// </summary>
    public void DebugSetStage(int newStage)
    {
        // 무한 모드에서는 엔딩 뒤 일차로도 옮길 수 있다.
        stage = Mathf.Clamp(newStage, 1, gameMode == 1 ? 999 : endStage);
        // 일차별 기록 리스트(kill/wave/noTrait)를 새 일차 크기까지 0으로 채워 인덱스 접근 오류를 막는다.
        enemyController?.DebugPadStageRecords(stage);
        UpdateStageUI();
        Debug.Log($"[Debug] 일차를 {stage}일차로 변경했습니다.");
    }

    public IEnumerator BreedEndRoutine()
    {
        DayRules.AfterWave(grid.Field, new GridFieldActions(grid));
        yield return null;
    }

    // 세금 연체 강제징수(낮 시작): 있으면 강제 차감, 부족하면 음수 + 10초 압류 페이즈 → 강제매각.
    public IEnumerator TaxCollectionRoutine()
    {
        int owed = TaxManager.Instance != null ? TaxManager.Instance.OverdueAmount : 0;
        TaxManager.Instance?.MarkPaidForcibly(); // 세금 자체는 징수 처리(다음 세금일로)

        // 강제징수 처리됐으니 국세청 앱 red dot(알람) 끔
        if (phoneManager != null)
            phoneManager.UpdateAppAlarmState(AppKey.Tax, AlarmState.None);

        if (owed <= 0) yield break;

        economyManager.SpendGold(owed, GoldFeedbackReason.Tax); // 강제 차감(부족하면 음수)

        if (economyManager.GetGold() >= 0)
        {
            Debug.Log($"[Tax] 강제징수 {owed} 완료(잔액 충분).");
            yield break;
        }

        // 부족 → 빚(음수). 압류 대상은 삽으로 팔 수 있는 Pea/Peanut만.
        var seized = new System.Collections.Generic.HashSet<Plant>();
        RefreshSeizure(seized);
        Debug.Log($"[Tax] 세금 부족! 빚 {-economyManager.GetGold()}, 식물 {seized.Count}개 압류. 10초 내 상환 필요.");

        // 10초 유예: 기존 타이머 UI 재사용. 삽으로 '안 압류' 식물을 팔면 골드↑ → 압류 스티커 실시간 갱신.
        // (웨이브 전이라 StopGame 불필요 — 안 멈춰야 타이머가 흐르고 삽질 가능)
        phoneManager.StartTaxTimer(10);
        float t = 10f;
        int lastGold = economyManager.GetGold();
        while (t > 0f && economyManager.GetGold() < 0)
        {
            t -= Time.deltaTime;
            int g = economyManager.GetGold();
            if (g != lastGold) { lastGold = g; RefreshSeizure(seized); } // 골드 변할 때마다 스티커 갱신
            yield return null;
        }
        phoneManager.StopTaxTimer();

        if (economyManager.GetGold() >= 0)
        {
            foreach (var p in seized) if (p != null) p.SetSeized(false); // 상환 완료 → 압류 해제
            Debug.Log("[Tax] 상환 완료 — 압류 해제.");
        }
        else
        {
            // 압류분 강제매각(비싼 것부터, 골드 0 이상 될 때까지)
            RefreshSeizure(seized); // 유예 중 압류 식물이 벌레에 먹혔을 수 있어 매각 대상과 스티커를 맞춘다
            foreach (PlantState target in TaxState.PickSeizure(grid.Board, -economyManager.GetGold()))
            {
                if (!grid.Board.Plants.TryGetValue(target.GridIndex, out Plant p) || p.State != target) continue;
                if (economyManager.GetGold() >= 0) { p.SetSeized(false); continue; }
                economyManager.AddGold(p.GetSellingPrice());
                p.Die(DeathCause.Other);
                yield return new WaitForSeconds(0.12f); // 순차 매각 연출
            }
            Debug.Log("[Tax] 압류분 강제매각 완료.");
        }

        // 다 팔려 Pea/Peanut이 없으면 게임오버
        if (grid.CheckGameOver())
            yield return StartCoroutine(GameOver());
    }

    // 현재 빚(-gold)만큼 Pea/Peanut을 비싼 순으로 압류. seized 집합과 스티커를 갱신.
    private void RefreshSeizure(System.Collections.Generic.HashSet<Plant> seized)
    {
        var needed = new System.Collections.Generic.HashSet<Plant>();
        foreach (PlantState plant in TaxState.PickSeizure(grid.Board, Mathf.Max(0, -economyManager.GetGold())))
            needed.Add(grid.Board.Plants[plant.GridIndex]);

        // 더 이상 불필요한 압류 해제
        foreach (var p in new System.Collections.Generic.List<Plant>(seized))
            if (!needed.Contains(p)) { if (p != null) p.SetSeized(false); seized.Remove(p); }
        // 새로 필요한 압류
        foreach (var p in needed)
            if (seized.Add(p)) p.SetSeized(true);
    }

    public IEnumerator GameOver()
    {
        if (gameOver) yield break; // 중복 호출 방지(자동 트리거 + 명시 호출)
        gameOver = true;

        //Debug.Log("게임오버");
        PlayerRecordForGraph.SetSP(grid.Board.Plants.Count);

        // 회상: 게임오버 당일은 자유시간을 채우지 못하고 끝나므로 여기서 마지막 스냅샷을 찍는다.
        // PushEarnedGold보다 앞이어야 오늘 번 골드가 아직 남아 있다.
        RecallRecorder.CaptureDay(isFinalPartial: true);

        economyManager.PushEarnedGold();
        yield return new WaitForSeconds(1.0f);

        // 요약의 일수 보정(stage - 1)이 걸리도록 결과 종류를 먼저 확정한다.
        GameStartContext.SetStartType(GameStartType.GameOver);

        // 런 종료 공통 처리 — 세이브 파일을 지우기 전에 끝나야 타임라인이 살아 있다.
        yield return StartCoroutine(FinishRunRoutine());

        // 화면 덮기/열기 연출은 SceneLoader가 담당한다.
        SceneLoader.Instance.LoadGameOverScene();
        RunSave.Delete(GetSavePath());
        //Time.timeScale = 0.0f;
        Debug.Log("GameOver");
    }
     
    private IEnumerator ClearNormalMode()
    {
        TaxManager.Instance?.State.SettleAtEnding();

        AchievementHooks.OnRunCleared(economyManager.GetGold());
        DawnSystem.RecordRunCleared(); // 엔딩 도달: 다음 새벽 단계 해금(= 이번 단계 클리어 기록)

        // 런 종료 공통 처리. 엔딩 연출(카메라 전환 + 편지)이 시작되기 전이라
        // 게임오버 때와 같은 농장 시점으로 사진이 남는다.
        yield return StartCoroutine(FinishRunRoutine());

        FindAnyObjectByType<UIAnimationManager>().SwitchCameras(CameraManager.CameraType.Ending);
        //File.Delete(GetSavePath());
        //Time.timeScale = 0.0f;
        stage++;
        GameStartContext.SetStartType(GameStartType.ContinueAfterEnding);
        SaveGame();
        Debug.Log("40일 클리어했습니다. YEAH!");
        while(true)
            yield return null;
    }

    /// <summary>
    /// 런 종료 공통 처리. 끝난 방식(엔딩/게임오버)을 가리지 않는다.
    /// 요약 확정 → 유전자 지급 → 농장 사진 + 회상 기록 순서.
    ///
    /// 유전자 지급이 결과 화면이 아니라 여기 있는 이유는, 결과 화면을 회상으로 다시 열어도
    /// 다시 지급되지 않게 하기 위해서다. 지급 결과는 회상 기록에도 그대로 남는다.
    /// </summary>
    private IEnumerator FinishRunRoutine()
    {
        PassRecordToGameRecordHolder();
        RunRecordFormatter.AwardGenetics(GameRecordHolder.Current);

        byte[] png = null;
        yield return StartCoroutine(RecallScreenshot.CaptureRoutine(bytes => png = bytes));
        RecallStore.Commit(png);

        // 지급한 유전자가 종료 전 크래시로 날아가지 않도록 바로 기록한다.
        SaveManager.Instance?.SaveProfileData();
    }

    private void LoadGame()
    {
        if (!RunSave.TryLoad(GetSavePath(), out SaveData saveData))
        {
            Debug.LogError($"[GameManager] 세이브를 불러오지 못했습니다: {GetSavePath()}");
            return;
        }

        // 진행 상황
        stage = saveData.progress.stage;
        seenFirstGold = saveData.progress.seenFirstGold;
        currentPlant = saveData.progress.currentPlant;
        if (TaxManager.Instance != null) TaxManager.Instance.LoadFromSave(saveData.progress.lastPaidTaxStage);
        DawnSystem.SetSelectedStage(saveData.progress.selectedDawnStage);
        GameRun.Current.DawnStage = saveData.progress.selectedDawnStage; // 새벽 제약이 이어하기에도 적용되도록

        // 시스템별 복원. 각 필드가 무엇인지는 해당 시스템의 LoadXxx가 안다.
        // 순서를 바꾸면 로드 중 초기화 순서가 달라지므로 주의.
        grid.LoadGrid(saveData.grid);
        enemyController.LoadEnemyController(saveData.wave, saveData.progress.stage);
        economyManager.LoadEconomyManager(saveData.economy);
        shopManager.LoadShopManager(saveData.shop);
        modManager.LoadModManager(saveData.mod);
        requestManager.LoadRequestManager(saveData.request);
        phoneManager.LoadPhoneManager(saveData.phone);
        curseManager.LoadCurseManager(saveData.curse);
        GameRun.Special.LoadFromSave(saveData.specialItem);
        if (AbilityManager.Instance != null)
        {
            AbilityManager.Instance.LoadCurrentAbilityManager(saveData.ability, saveData.progress.currentPlant);
        }
        // 특수 아이템까지 복원된 최종 판매가를 표시한다. 로드 자체는 가치 상승 연출 대상이 아니다.
        grid.Upgrades.RefreshAllPlantSellingPriceDisplays();
        PlayerRecordForGraph.SetDataFromLoad(saveData.graph);
        RecallRecorder.LoadFromSave(saveData.recall);

        // 반드시 마지막. 위에서 식물을 다시 만들면서 난수를 쓰기 때문에(맛 등),
        // 먼저 되돌리면 저장했을 때와 다른 지점에서 이어 가게 된다.
        GameRun.Current.RestoreRng(saveData.rng);

        Debug.Log($"불러옴 (시드 {GameRun.Rng.Seed})");
    }

    private void SaveGame()
    {
        if (Tutorial != null) return;
        var saveData = new SaveData();

        // 진행 상황
        saveData.progress.stage = stage;
        saveData.progress.seenFirstGold = seenFirstGold;
        saveData.progress.currentPlant = currentPlant;
        saveData.progress.lastPaidTaxStage = TaxManager.Instance != null ? TaxManager.Instance.GetSaveValue() : 0;
        saveData.progress.selectedDawnStage = GameRun.Current.DawnStage;
        // 불러올 때 무조건 이어하기 상태로 시작하도록 정규화해서 저장
        saveData.progress.gst = stage > endStage ? GameStartType.ContinueAfterEnding : GameStartType.ContinueGame;

        // 시스템별 저장. LoadGame과 같은 순서로 두어 짝을 눈으로 확인할 수 있게 한다.
        grid.SaveGrid(saveData.grid);
        enemyController.SaveEnemyController(saveData.wave);
        economyManager.SaveEconomyManager(saveData.economy);
        shopManager.SaveShopManager(saveData.shop);
        modManager.SaveModManager(saveData.mod);
        requestManager.SaveRequestManager(saveData.request);
        phoneManager.SavePhoneManager(saveData.phone);
        curseManager.SaveCurseManager(saveData.curse);
        GameRun.Special.SaveTo(saveData.specialItem);
        if (AbilityManager.Instance != null)
        {
            AbilityManager.Instance.SaveCurrentAbilityManager(saveData.ability);
        }
        PlayerRecordForGraph.SaveTo(saveData.graph);
        RecallRecorder.SaveTo(saveData.recall);
        GameRun.Rng.Save(saveData.rng);

        RunSave.Save(GetSavePath(), saveData);
        GameStartContext.SetStartType(GameStartType.ContinueGame);

        // 계정 진행(유전자·해금 등)도 같은 시점에 기록한다. 종료 시에만 저장하면 크래시 때 날아간다.
        SaveManager.Instance?.SaveProfileData();

        Debug.Log("저장됨");
    }

    private string GetSavePath()
    {
        // 시작 화면을 거치지 않고 정원 씬을 바로 실행했을 때(에디터 테스트)는 슬롯이 정해져 있지 않다.
        if (SaveContext.Instance != null && SaveContext.Instance.CurrentSaveFilePath != null)
            return SaveContext.Instance.CurrentSaveFilePath;
        return SaveContext.GetSavePath(SaveContext.EditorFallbackSlot);
    }

    private void PassRecordToGameRecordHolder()
    {
        WaveType mostKillWave = enemyController.GetMostKillWaveType();
        string itemName = shopManager.ReturnMostPurchasedItem();

        GameRecordHolder.SaveRecord(stage,
            grid.Breeder.totalPeaBreedcount,
            grid.Breeder.totalPeanutBreedCount,
            economyManager.PeaSellCount,
            economyManager.PeanutSellCount,
            grid.killBugCount,
            economyManager.TotalGold,
            economyManager.ConsumeGold,
            mostKillWave,
            itemName,
            grid.Upgrades.MostExpensivePlant,
            requestManager.CompleteRequestCount
            );
            

    }

    public void StopGame()
    {
        isStopped = true;
    }

    public void ResumeGame()
    {
        isStopped = false;
    }

    public bool GetGameIsStopped()
    {
        return isStopped;
    }
}

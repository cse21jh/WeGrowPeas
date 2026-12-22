using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum AlarmState
{
    None = 0,        // 알람 없음
    NonMandatory = 1, // 읽지 않아도 되는 알람 (선택)
    Mandatory = 2     // 반드시 읽어야 하는 알람 (필수)
}
public enum AppKey
{
    Weather,
    Shop,
    Quest,
    Messenger,
    Info,
    Tax,   // 국세청 앱 (5일마다 세금 납부). 맨 끝에 추가 — 기존 패널 인덱스 보존
}

[RequireComponent(typeof(PhoneAlarmEffectController))]
public class PhoneManager : Singleton<PhoneManager>
{

    private Dictionary<AppKey, AlarmState> appAlarmStates = new Dictionary<AppKey, AlarmState>();
    private Dictionary<AppKey, bool> appAlarmPausing = new Dictionary<AppKey, bool>(); // 앱별: mandatory 알람이 게임을 멈출지 (기본 true)
    private Dictionary<AppKey, bool> appAlarmEffects = new Dictionary<AppKey, bool>();
    private Dictionary<AppKey, bool> appAlarmUIVisible = new Dictionary<AppKey, bool>();
    private bool anyPausingMandatory = false;
    public AlarmState TotalPhoneAlarmState { get; private set; } = AlarmState.None;
    public bool ShouldResumePermanentAlarm => appAlarmStates.Any(pair =>
        pair.Value == AlarmState.Mandatory
        && (!appAlarmEffects.TryGetValue(pair.Key, out bool enabled) || enabled));

    [SerializeField] private GameObject mandatoryAlarm;
    [SerializeField] private GameObject nonMandatoryAlarm;
    [SerializeField] private GameObject empEffect;

    // 저장 요소

    public bool PlayAlarmForSeenMessages => MessengerSaveSystem.PlayAlarmForSeenMessages;

    public void SetPlayAlarmForSeenMessages(bool val)
    {
        MessengerSaveSystem.PlayAlarmForSeenMessages = val;
    }

    [SerializeField] private List<GameObject> mandatoryAppAlarm;
    [SerializeField] private List<GameObject> nonMandatoryAppAlarm;

    private PhoneAlarmEffectController alarm;

    private PhoneAlarmEffectController AlarmController
    {
        get
        {
            if (alarm == null)
                alarm = GetComponent<PhoneAlarmEffectController>();

            return alarm;
        }
    }

    [Serializable]
    public class AppEntry
    {
        public AppKey key;
        public string displayName;   // (선택) 상단 타이틀용
        public GameObject prefab;    // 앱 프리팹
    }

    //[Header("Apps (prefab, created once at startup)")]
    //[SerializeField] private List<AppEntry> apps = new();

    [Header("UI Roots")]
    [SerializeField] private GameObject phoneRoot;   // 폰 전체 루트 (열고/닫기)
    [SerializeField] private GameObject phoneBtn;    // 폰 열기 버튼
    [SerializeField] private PhoneMenuPageSwitcher pageSwitcher;
    [SerializeField] private BottomMenuCarousel bottomMenu;  // Renewal 하단 메뉴 (하단 버튼 클릭을 재현할 때 사용)

    [Header("Input")]

    //private readonly Dictionary<AppKey, GameObject> _instances = new();
    private AppKey? _current = null;
    public AppKey? CurrentApp => _current;
    private bool _isOpen;
    private PhonePanelMotion phoneMotion;

    private PhonePanelMotion PhoneMotion
    {
        get
        {
            if (phoneMotion == null && phoneBtn != null)
                phoneMotion = phoneBtn.GetComponentInParent<PhonePanelMotion>(true);
            return phoneMotion;
        }
    }


    public MessengerApp messengerApp;
    [SerializeField] public TaxApp taxApp;
    [SerializeField] public TaxCanvasController taxCanvas; // Renewal 국세청 UI

    //폰 페이즈 관련
    private float phoneTimer = 0;
    public bool IsPhonePhase => isPhoneTime;
    private bool skipPhoneTime = false;
    private bool isPhoneTime = false;

    [SerializeField] private GameObject skipPhoneTimeButton;
    [SerializeField] private BreedTimerManager breedTimerManager;
    [SerializeField] private TimerUI phoneTimerUI;
    [SerializeField] TextMeshProUGUI phoneTimerText;
    [SerializeField] public bool isTutorial = false;
    private string phasePhoneText;

    private void OnEnable() => Loc.LanguageChanged += RefreshPhonePhaseText;

    private void OnDisable() => Loc.LanguageChanged -= RefreshPhonePhaseText;

    private void RefreshPhonePhaseText()
    {
        if (phoneTimerText != null && phoneTimerText.text == phasePhoneText) ShowPhonePhaseText();
    }

    private void Awake()
    {

        _isOpen = false;
        if (PhoneMotion != null) PhoneMotion.SetOpenImmediate(false);
        else
        {
            if (phoneRoot != null) phoneRoot.SetActive(false);
            if (phoneBtn != null) phoneBtn.SetActive(true);
        }

        foreach (AppKey key in Enum.GetValues(typeof(AppKey)))
            appAlarmStates[key] = AlarmState.None;

        alarm = GetComponent<PhoneAlarmEffectController>();
    }

    private void Start()
    {
        //CreateAllAppsOnce();

        //if (homePanel != null) homePanel.SetActive(true);

        //RefreshTopBar();
    }

    private void Update()
    {
        if (GameInput.GetDown(GameAction.Phone))
            Toggle();

        UpdateEmpNoise(); // 통신장애 시간이 끝나면 노이즈가 자동으로 꺼지도록
    }



    public bool IsOpen => _isOpen;

    private float _empBlockEndTime = -1f; // 저주(통신장애): 이 시각(Time.time)까지 통신장애 지속

    [Header("저주(통신장애)")]
    [Tooltip("통신장애 중 폰 위에 켜지는 노이즈 오브젝트(검은 네모/스프라이트 등). 비워두면 표시 없음.")]
    [SerializeField] private GameObject empNoiseOverlay;

    /// <summary>저주(통신장애)가 지금 적용 중인가.</summary>
    public bool IsEmpActive => GameRun.Curse.EmpBlockRatio > 0f && Time.time < _empBlockEndTime;

    /// <summary>저주(통신장애): 자유시간 시작 시 호출 — 낮 시간의 일부(EmpBlockRatio) 동안 통신장애.</summary>
    public void BeginEmpBlockIfActive(float freeTimeDuration)
    {
        _empBlockEndTime = GameRun.Curse.EmpBlockRatio > 0f
            ? Time.time + freeTimeDuration * GameRun.Curse.EmpBlockRatio
            : -1f;
        UpdateEmpNoise();
    }

    /// <summary>자유시간이 끝나면(스킵 포함) 통신장애를 즉시 해제한다.</summary>
    public void EndEmpBlock()
    {
        _empBlockEndTime = -1f;
        UpdateEmpNoise();
    }

    /// <summary>통신장애 지속 시간에 맞춰 노이즈 오브젝트를 켜고 끈다.</summary>
    private void UpdateEmpNoise()
    {
        if (empNoiseOverlay == null) return;

        bool active = IsEmpActive;
        if (empNoiseOverlay.activeSelf != active)
            empNoiseOverlay.SetActive(active);
    }

    public void Toggle()
    {
        // 저주(통신장애) 중에도 폰은 정상적으로 열린다. 대신 화면 위에 노이즈 오버레이가 켜진다.
        SetOpen(!_isOpen);
    }

    public void SetOpen(bool open)
    {
        if ((open && !CanOpenPhone) || _isOpen == open) return;
        PhoneTouchEffect();
        _isOpen = open;
        AlarmController?.DisableAlarm();
        if (!open)
        {
            // 핸드폰을 닫을 때 notification이 표시 중이면 먼저 닫기 (알람과의 충돌 방지)
            PhoneNotificationBus.OnHide?.Invoke();
            // 핸드폰을 닫을 때 알람 UI 닫기
            if (mandatoryAlarm != null) mandatoryAlarm.SetActive(false);
            if (nonMandatoryAlarm != null) nonMandatoryAlarm.SetActive(false);
        }

        if (PhoneMotion != null)
            PhoneMotion.SetOpen(open, OnPhoneMotionCompleted);
        else
        {
            if (phoneRoot != null) phoneRoot.SetActive(open);
            if (phoneBtn != null) phoneBtn.SetActive(!open && CanOpenPhone);
            OnPhoneMotionCompleted();
        }
        if (messengerApp != null) messengerApp.CheckCoroutineByTab(open);
        //FindAnyObjectByType<UIAnimationManager>().SwitchFollowTarget();
        //if (open) RefreshTopBar();
    }

    private void OnPhoneMotionCompleted()
    {
        if (_isOpen) return;
        if (!CanOpenPhone && phoneBtn != null) phoneBtn.SetActive(false);
        AlarmController?.EnableAlarm();
    }


    public void OpenAppByIndex(int index)
    {
        if (!TryAccessApp(index)) return;
        bool isInitialPageSetup = pageSwitcher != null && !pageSwitcher.IsInitialized;
        if (!isInitialPageSetup)
            PhoneTouchEffect();

        if (pageSwitcher != null)
        {
            pageSwitcher.ShowPage(index);
        }

        AppKey? mappedKey = null;
        switch (index)
        {
            case 0: // 메신저
                mappedKey = AppKey.Messenger;
                if (messengerApp != null) messengerApp.CheckCoroutineByTab(true);
                break;
            case 1: // 국세청
                mappedKey = AppKey.Tax;
                if (taxApp != null) taxApp.Refresh();
                if (taxCanvas != null) taxCanvas.Refresh(); // Renewal 국세청 UI
                break;
            case 2: // 홈
                messengerApp.CheckCoroutineByTab(false);
                mappedKey = null;
                if (messengerApp != null) messengerApp.CheckCoroutineByTab(false);
                break;
            case 3: // 상점
                mappedKey = AppKey.Shop;
                break;
            case 4: // 퀘스트
                mappedKey = AppKey.Quest;
                break;
        }

        _current = mappedKey;
    }

    // 하단 메뉴 인덱스. BottomMenuCarousel의 Items 순서와 위 switch가 이 순서를 공유한다.
    public const int MENU_INDEX_MESSENGER = 0;
    public const int MENU_INDEX_TAX = 1;
    public const int MENU_INDEX_HOME = 2;
    public const int MENU_INDEX_SHOP = 3;
    public const int MENU_INDEX_QUEST = 4;

    internal RectTransform OpenButtonRect => phoneBtn != null ? phoneBtn.transform as RectTransform : null;
    internal RectTransform GetMenuButtonRect(int index) => bottomMenu?.GetButtonRect(index);

    /// <summary>
    /// 하단 메뉴 버튼을 실제로 누른 것과 동일하게 동작한다.
    /// 버튼 강조 연출은 캐러셀이 처리하고, 그 결과로 OpenAppByIndex가 호출된다.
    /// OpenAppByIndex를 직접 부르면 페이지만 바뀌고 하단 메뉴 강조가 어긋난다.
    /// </summary>
    public void SelectBottomMenu(int menuIndex)
    {
        if (!TryAccessApp(menuIndex)) return;
        if (bottomMenu == null)
        {
            // 폰이 닫혀 있으면 하단 메뉴도 비활성 상태이므로 Include로 찾는다.
            bottomMenu = FindAnyObjectByType<BottomMenuCarousel>(
                FindObjectsInactive.Include);
        }

        if (bottomMenu == null)
        {
            Debug.LogWarning(
                "[PhoneManager] BottomMenuCarousel을 찾을 수 없어 페이지만 전환합니다.",
                this);

            OpenAppByIndex(menuIndex);
            return;
        }

        bottomMenu.SelectIndex(menuIndex);
    }

    /// <summary>국세청 앱 열기. 하단 메뉴의 MenuBtn_tax를 누른 것과 동일하다.</summary>
    public void OpenTaxApp()
    {
        SelectBottomMenu(MENU_INDEX_TAX);
    }
    public void PhoneTouchEffect()
    {
        SoundManager.Instance.PlayEffect(SoundIds.PhoneTouch);
    }

    // 이 밤에 "처음 등장"하는 웨이브가 있으면 해당 경고 메시지(명명 트리거)를 발송한다.
    // 트리거 발송 시점이 WaveSchedule.GetFirstAppearStage에서 파생되므로, 밸런스 변경 시 메시지도 자동으로 따라온다.
    private void FireWaveUnlockTriggers(int stage)
    {
        foreach (WaveType type in (WaveType[])System.Enum.GetValues(typeof(WaveType)))
        {
            if (type == WaveType.None || type == WaveType.Aging) continue;
            if (stage != WaveSchedule.GetFirstAppearStage(type)) continue;

            string trigger = WaveSchedule.GetUnlockTriggerId(type);
            if (!string.IsNullOrEmpty(trigger))
                messengerApp.ActivateTrigger(trigger);
        }
    }

    // 벌레 엔티티 진행(첫 등장 + 종류 증가)에 묶인 경고 메시지를 발송한다.
    // 발송 시점은 BugSchedule에서 파생되므로(벌레 등장 스테이지/주기 변경 시 자동으로 따라옴),
    // 여기서는 BugSchedule이 알려주는 트리거를 그대로 쏘기만 한다.
    private void FireBugTriggers(int stage)
    {
        string trigger = BugSchedule.GetMessageTrigger(stage);
        if (!string.IsNullOrEmpty(trigger))
            messengerApp.ActivateTrigger(trigger); // 해당 단계 메시지가 없으면 no-op
    }

    // 5n일(세금일)인데 세금이 미납 상태인가. (TaxManager 없으면 false → 안전)
    private bool IsTaxUnpaidNight()
    {
        int stage = GameManager.Instance.stage;
        if (stage == 40) return false; // 40스테이지 밤은 세금을 내지 않으므로 알람 표시 안 함

        return TaxSchedule.IsTaxStage(stage)
            && TaxManager.Instance != null
            && !TaxManager.Instance.IsPaidForStage(stage);
    }

    public IEnumerator PhonePhase()
    {
        TutorialChapter tutorial = GameManager.Instance.Tutorial;
        isPhoneTime = true;
        // 본편의 밤에는 밭을 계속 만질 수 있다(벌레 잡기, 식물 옮기기, 판매). 튜토리얼의 밤은 폰만 다룬다.
        bool blocksFarmInput = tutorial != null;
        if (blocksFarmInput) ClickRouter.Instance.IsBlockedByUI = true;
        if (tutorial != null && tutorial.WaitingForFirstTax)
        {
            phoneTimer = 0f;
            skipPhoneTimeButton.SetActive(false);
            yield return new WaitUntil(() => !tutorial.WaitingForFirstTax);
        }
        SetPhoneTimer();
        if (tutorial == null)
        {
            messengerApp.ActivateTrigger(GameManager.Instance.stage.ToString());
            FireWaveUnlockTriggers(GameManager.Instance.stage);
            FireBugTriggers(GameManager.Instance.stage);
        }

        if (tutorial != null) skipPhoneTime = false;
        skipPhoneTimeButton.SetActive(true);
        bool hasTimeLimit = HasNightTimeLimit;
        phoneTimer = hasTimeLimit ? GetMaxPhoneTimer() : 0f;
        phoneTimerUI.StartPhoneTimer();

        // 세금 미납 경고: 국세청(Tax) 앱 아이콘에 빨간 red dot(Mandatory)을 띄우되,
        // pauseIfMandatory:false 로 게임은 멈추지 않게 한다(미납인 채로도 밤을 넘길 수 있다).
        // 납부 시 TaxApp에서 None으로 해제.
        if (tutorial == null && IsTaxUnpaidNight())
            UpdateAppAlarmState(AppKey.Tax, AlarmState.Mandatory, pauseIfMandatory: false);

        // 제한 시간이 없는 밤은 스킵해야만 끝난다
        while (!skipPhoneTime && (!hasTimeLimit || phoneTimer > 0))
        {
            if (GameManager.Instance.GetGameIsStopped())
            {
                yield return null;
                continue;
            }

            if (hasTimeLimit) phoneTimer -= Time.deltaTime;

            if (GameInput.GetDown(GameAction.Skip))
            {
                SkipPhoneTime();
            }

            yield return null;
        }
        phoneTimerUI.StopTimerByPhone();
        skipPhoneTimeButton.SetActive(false);
        if (blocksFarmInput) ClickRouter.Instance.IsBlockedByUI = false;
        skipPhoneTime = false;
        isPhoneTime = false;

        // 미납이어도 밤은 그대로 끝난다. 소비(강제징수/압류)는 다음 낮 시작에 처리(GameManager.TaxCollectionRoutine).
        yield return null;
    }

    public void SetPhoneTimer()
    {
        breedTimerManager.SetPhoneTimer();
        ShowPhonePhaseText();
    }

    public void ShowPhonePhaseText()
    {
        if (phoneTimerText != null)
        {
            phasePhoneText = Loc.T("game.phone.before_sleep");
            phoneTimerText.text = phasePhoneText;
        }
    }

    // 세금 압류 유예 타이머(GameManager.TaxCollectionRoutine에서 사용)
    public void StartTaxTimer(int seconds) => breedTimerManager.StartTaxTimer(seconds);
    public void StopTaxTimer() => breedTimerManager.StopTaxTimer();

    public void SetPhoneTimerUI(TimerUI timerUI)
    {
        phoneTimerUI = timerUI;
    }

    /// <summary>
    /// 밤에 제한 시간이 있는가. 본편의 밤은 제한 없이 스킵으로만 넘어가고, 튜토리얼의 밤만 시간이 흐른다.
    /// </summary>
    public bool HasNightTimeLimit => GameManager.Instance == null || GameManager.Instance.Tutorial != null;

    /// <summary>제한 시간이 있는 밤의 길이(초). <see cref="HasNightTimeLimit"/>일 때만 의미가 있다.</summary>
    public float GetMaxPhoneTimer()
        => GameManager.Instance?.Tutorial != null ? TutorialChapter.PhoneSeconds : 30f;

    public void SkipPhoneTime()
    {
        if (GameManager.Instance.GetGameIsStopped())
            return;
        TutorialChapter tutorial = GameManager.Instance.Tutorial;
        if (tutorial != null && (!isPhoneTime || tutorial.WaitingForFirstTax)) return;
        skipPhoneTime = true;
    }

    public float RemainingPhoneTime => phoneTimer;

    private bool CanOpenPhone => GameManager.Instance?.Tutorial?.CanOpenPhone != false;

    /// <summary>마우스가 열려 있는 폰 위에 있는가. 폰을 누른 클릭이 그 뒤의 밭에 닿지 않게 하는 데 쓴다.</summary>
    public bool IsPointerOverPhone => IsOverPhone(Input.mousePosition);

    public bool IsOverPhone(Vector2 screenPoint)
    {
        if (!_isOpen || phoneRoot == null || !phoneRoot.activeInHierarchy) return false;

        Canvas canvas = phoneRoot.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)phoneRoot.transform, screenPoint, uiCamera);
    }

    public bool CanOpenApp(int index) => GameManager.Instance?.Tutorial?.CanOpenApp(index) != false;

    public bool TryAccessApp(int index)
    {
        if (CanOpenApp(index)) return true;
        UIManager.Instance?.Popup?.ShowFloatingPopup(Loc.T("game.phone.feature_locked"), 2);
        return false;
    }

    public void RefreshTutorialAccess()
    {
        if (phoneBtn != null && PhoneMotion?.IsTransitioning != true)
            phoneBtn.SetActive(!_isOpen && CanOpenPhone);
        if (bottomMenu == null)
            bottomMenu = phoneRoot.GetComponentInChildren<BottomMenuCarousel>(true);
        bottomMenu?.RefreshTutorialAccess(this);
        foreach (PhoneWidgetMenuButton widget in phoneRoot.GetComponentsInChildren<PhoneWidgetMenuButton>(true))
            widget.RefreshTutorialAccess(this);
    }

    /*

    public void HandleBack()
    {
        // 앱이면 홈으로, 홈이면 폰 닫기
        if (_current.HasValue) OpenHome();
        else SetOpen(false);
    }

    private void EnsureOpen()
    {
        if (!_isOpen) SetOpen(true);
    }

    private void HideCurrentApp()
    {
        if (!_current.HasValue) return;

        var key = _current.Value;
        if (_instances.TryGetValue(key, out var go) && go != null)
            go.SetActive(false);
    }

    private void CreateAllAppsOnce()
    {
        if (appContainer == null)
        {
            Debug.LogError("[Phone] appContainer is not assigned.");
            return;
        }

        _instances.Clear();

        for (int i = 0; i < apps.Count; i++)
        {
            var e = apps[i];
            if (e == null) continue;

            if (e.prefab == null)
            {
                Debug.LogWarning($"[Phone] Missing prefab for {e.key}");
                continue;
            }

            if (_instances.ContainsKey(e.key))
            {
                Debug.LogWarning($"[Phone] Duplicate AppKey: {e.key}");
                continue;
            }

            var go = Instantiate(e.prefab, appContainer);
            go.name = $"App_{e.key}";
            go.SetActive(false);

            _instances.Add(e.key, go);
        }
    }

    private void RefreshTopBar()
    {
        if (topBar == null) return;

        if (!_current.HasValue)
        {
            topBar.SetTitle("핸드폰");
            return;
        }

        // 타이틀: 엔트리 displayName 우선, 없으면 enum 이름
        var key = _current.Value;
        string title = null;

        for (int i = 0; i < apps.Count; i++)
        {
            var e = apps[i];
            if (e != null && e.key == key)
            {
                title = e.displayName;
                break;
            }
        }

        if (string.IsNullOrEmpty(title)) title = key.ToString();

        topBar.SetTitle(title);
    }
    */
    /// <summary>앱 알람 상태가 바뀔 때. 앱 아이콘 말고 다른 곳(홈 위젯 등)에서도 같은 표시를 하려고 둔다.</summary>
    public static event System.Action<AppKey, AlarmState> OnAppAlarmChanged;

    /// <summary>앱의 현재 알람 상태. 기록이 없으면 None.</summary>
    public AlarmState GetAppAlarmState(AppKey appKey)
        => appAlarmStates.TryGetValue(appKey, out var state) ? state : AlarmState.None;

    // pauseIfMandatory: 이 알람이 Mandatory일 때 게임을 멈출지(기본 true). 세금 같은 "빨간 알림이지만 멈추지 않는" 용도로 false.
    public void UpdateAppAlarmState(
        AppKey appKey,
        AlarmState newState,
        bool pauseIfMandatory = true,
        bool playAlarmEffect = true,
        bool showAlarmUI = true)
    {
        AlarmState previousAppState = GetAppAlarmState(appKey);
        appAlarmStates[appKey] = newState;
        appAlarmPausing[appKey] = pauseIfMandatory;
        appAlarmEffects[appKey] = playAlarmEffect;
        appAlarmUIVisible[appKey] = showAlarmUI;
        RefreshTotalAlarmState();
        UpdateAppIconUI(appKey, showAlarmUI ? newState : AlarmState.None);

        if (showAlarmUI && playAlarmEffect && previousAppState != newState && newState == TotalPhoneAlarmState)
            PlayAlarmEffect(newState);

        OnAppAlarmChanged?.Invoke(appKey, newState);
    }

    private void RefreshTotalAlarmState()
    {
        bool pausing = false;

        foreach (var kv in appAlarmStates)
        {
            if (kv.Value == AlarmState.Mandatory)
            {
                // 멈춤을 요청한 mandatory가 하나라도 있으면 폰 전체가 멈춤(기본 true)
                if (!appAlarmPausing.TryGetValue(kv.Key, out bool p) || p)
                    pausing = true;
            }
        }

        anyPausingMandatory = pausing;
        TotalPhoneAlarmState = GetHighestVisibleAlarmState();
        ApplyPhoneAlarmUI();
    }

    private void PlayAlarmEffect(AlarmState state)
    {
        switch (state)
        {
            case AlarmState.Mandatory:
                AlarmController?.AlarmPermanent();
                break;
            case AlarmState.NonMandatory:
                AlarmController?.AlarmImpermanent();
                break;
        }
    }

    private void ApplyPhoneAlarmUI()
    {
        PhoneAlarmEffectController alarmController = AlarmController;

        // 폰 외부 버튼이나 전체 루트 UI에 알람 수위 적용
        switch (TotalPhoneAlarmState)
        {
            case AlarmState.Mandatory:
                mandatoryAlarm.SetActive(true);
                nonMandatoryAlarm.SetActive(false);
                break;
            case AlarmState.NonMandatory:
                mandatoryAlarm.SetActive(false);
                nonMandatoryAlarm.SetActive(true);
                break;
            case AlarmState.None:
                mandatoryAlarm.SetActive(false);
                nonMandatoryAlarm.SetActive(false);
                alarmController?.StopAlarm();
                break;
        }

        if (GameManager.Instance == null)
            return;

        if (anyPausingMandatory)
        {
            GameManager.Instance.StopGame();
            bool isMessengerMandatory = appAlarmStates.TryGetValue(
                AppKey.Messenger,
                out AlarmState messengerState)
                && messengerState == AlarmState.Mandatory;
            var timer = GameManager.Instance.grid.Breeder.GetBreedTimerUI();
            if (GameManager.Instance.Tutorial?.ShowWavePreviewDuringMessage == true)
                timer?.HidePhoneAlarmText();
            else
                timer?.ShowPhoneAlarmText(isMessengerMandatory);
        }
        else
        {
            GameManager.Instance.ResumeGame();
            GameManager.Instance.grid.Breeder.GetBreedTimerUI()?.HidePhoneAlarmText();
        }
    }

    private AlarmState GetHighestVisibleAlarmState()
    {
        AlarmState highestState = AlarmState.None;

        foreach (KeyValuePair<AppKey, AlarmState> pair in appAlarmStates)
        {
            if (appAlarmUIVisible.TryGetValue(pair.Key, out bool visible) && !visible)
                continue;

            if (pair.Value == AlarmState.Mandatory)
                return AlarmState.Mandatory;

            if (pair.Value == AlarmState.NonMandatory)
                highestState = AlarmState.NonMandatory;
        }

        return highestState;
    }

    private void UpdateAppIconUI(AppKey key, AlarmState state)
    {
        int i = (int)key;
        if (mandatoryAppAlarm == null || nonMandatoryAppAlarm == null
            || i < 0 || i >= mandatoryAppAlarm.Count || i >= nonMandatoryAppAlarm.Count)
            return; // 해당 앱의 아이콘 알람 UI 미등록(예: Tax 앱 아이콘 미배선) — 크래시 방지

        // 리스트에 자리는 있어도 칸이 비어 있을 수 있다(예: 날씨 앱은 하단 메뉴 아이콘이 없음).
        // 그런 앱도 알람 상태 자체는 유효하므로, 여기서는 조용히 건너뛴다.
        GameObject mandatory = mandatoryAppAlarm[i];
        GameObject nonMandatory = nonMandatoryAppAlarm[i];

        switch (state)
        {
            case AlarmState.Mandatory:
                if (nonMandatory != null) nonMandatory.SetActive(false);
                if (mandatory != null) mandatory.SetActive(true);
                break;
            case AlarmState.NonMandatory:
                if (nonMandatory != null) nonMandatory.SetActive(true);
                if (mandatory != null) mandatory.SetActive(false);
                break;
            case AlarmState.None:
                if (nonMandatory != null) nonMandatory.SetActive(false);
                if (mandatory != null) mandatory.SetActive(false);
                break;
        }
    }

    /// <summary>메신저 진행을 저장 데이터에 담는다. <see cref="LoadPhoneManager"/>와 짝.</summary>
    public void SavePhoneManager(PhoneSave save)
    {
        MessengerProgress progress = messengerApp.GetProgress();

        save.chatPartners.Clear();
        save.conversationSeenIndices.Clear();
        foreach (KeyValuePair<string, int> p in progress.conversationSeenIndices)
        {
            save.chatPartners.Add(p.Key);
            save.conversationSeenIndices.Add(p.Value);
        }

        save.dayChatPartners.Clear();
        save.dayByChatPartners.Clear();
        foreach (KeyValuePair<string, Dictionary<int, int>> p in progress.daySeparators)
        {
            save.dayChatPartners.Add(p.Key);

            ChatDayData chatDayData = new ChatDayData { index = new List<int>(), day = new List<int>() };
            foreach (KeyValuePair<int, int> separator in p.Value)
            {
                chatDayData.index.Add(separator.Key);
                chatDayData.day.Add(separator.Value);
            }
            save.dayByChatPartners.Add(chatDayData);
        }

        save.activatedTriggers.Clear();
        save.activatedTriggers.AddRange(progress.activatedTriggersOrdered);

        save.messageStates ??= new List<ChatMessageStateData>();
        save.messageStates.Clear();
        var statePartners = new HashSet<string>(progress.revealedMessageIndices.Keys);
        statePartners.UnionWith(progress.readMessageIndices.Keys);
        foreach (string partnerName in statePartners.OrderBy(name => name))
        {
            var state = new ChatMessageStateData { partnerName = partnerName };
            if (progress.revealedMessageIndices.TryGetValue(partnerName, out HashSet<int> revealed))
                state.revealedIndices.AddRange(revealed.OrderBy(index => index));
            if (progress.readMessageIndices.TryGetValue(partnerName, out HashSet<int> read))
                state.readIndices.AddRange(read.OrderBy(index => index));
            save.messageStates.Add(state);
        }
    }

    public void LoadPhoneManager(PhoneSave saveData)
    {
        MessengerProgress progress = new MessengerProgress();

        if (saveData == null)
        {
            messengerApp.SetProgress(progress);
            return;
        }

        int legacyCount = Mathf.Min(
            saveData.chatPartners?.Count ?? 0,
            saveData.conversationSeenIndices?.Count ?? 0);
        for (int i = 0; i < legacyCount; i++)
        {
            string partnerName = saveData.chatPartners[i];
            int lastSeen = saveData.conversationSeenIndices[i];
            progress.conversationSeenIndices[partnerName] = lastSeen;
        }

        if (saveData.messageStates != null && saveData.messageStates.Count > 0)
        {
            foreach (ChatMessageStateData state in saveData.messageStates)
            {
                if (state == null || string.IsNullOrEmpty(state.partnerName)) continue;
                var revealed = new HashSet<int>(state.revealedIndices ?? new List<int>());
                var read = new HashSet<int>(state.readIndices ?? new List<int>());
                revealed.UnionWith(read);
                progress.revealedMessageIndices[state.partnerName] = revealed;
                progress.readMessageIndices[state.partnerName] = read;
            }
        }
        else
        {
            foreach (KeyValuePair<string, int> legacy in progress.conversationSeenIndices)
            {
                var revealed = new HashSet<int>();
                var read = new HashSet<int>();
                for (int index = 0; index <= legacy.Value; index++)
                {
                    revealed.Add(index);
                    read.Add(index);
                }
                progress.revealedMessageIndices[legacy.Key] = revealed;
                progress.readMessageIndices[legacy.Key] = read;
            }
        }

        int dayPartnerCount = Mathf.Min(
            saveData.dayChatPartners?.Count ?? 0,
            saveData.dayByChatPartners?.Count ?? 0);
        for (int i = 0; i < dayPartnerCount; i++)
        {
            string partnerName = saveData.dayChatPartners[i];

            ChatDayData chatDayData = saveData.dayByChatPartners[i];
            Dictionary<int, int> separatorsForPartner = new Dictionary<int, int>();
            int separatorCount = chatDayData == null
                ? 0
                : Mathf.Min(chatDayData.index?.Count ?? 0, chatDayData.day?.Count ?? 0);
            for (int j = 0; j < separatorCount; j++)
            {
                int messageIndex = chatDayData.index[j];
                int day = chatDayData.day[j];
                separatorsForPartner[messageIndex] = day;
            }
            progress.daySeparators[partnerName] = separatorsForPartner;
        }

        foreach (string trigger in saveData.activatedTriggers ?? new List<string>())
        {
            if (!string.IsNullOrEmpty(trigger) && !progress.activatedTriggersOrdered.Contains(trigger))
                progress.activatedTriggersOrdered.Add(trigger);
        }
        messengerApp.SetProgress(progress);
    }
    public void TutorialPhonePhase()
    {
        isPhoneTime = true;
        ClickRouter.Instance.IsBlockedByUI = true;
        SetPhoneTimer();

        skipPhoneTimeButton.SetActive(true);
        phoneTimer = GetMaxPhoneTimer();
        phoneTimerUI.StartPhoneTimer();
    }

    public bool GetIsPhoneTime()
    {
        return isPhoneTime;
    }

    public void SetEMPEffect(bool isOn)
    {
        if (empEffect != null)
        {
            empEffect.SetActive(isOn);
        }
    }
}



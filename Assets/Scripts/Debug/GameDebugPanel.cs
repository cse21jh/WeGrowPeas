using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 인게임 통합 디버그 패널 (F11 토글).
/// - 씬 배치 불필요: 게임 시작 시 자동 생성 (에디터/개발 빌드에서만).
/// - 특수 아이템 선물 지급, 언락, 골드 치트 등 테스트 기능 모음.
/// - 기존 디버그 키: F8 도감, F9 저주 상태 오버레이, F10 저주 강제 패널.
/// </summary>
public class GameDebugPanel : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private const KeyCode ToggleKey = KeyCode.F11;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoSpawn()
    {
        if (FindObjectOfType<GameDebugPanel>() != null) return;
        var go = new GameObject("GameDebugPanel(Debug)");
        go.AddComponent<GameDebugPanel>();
        DontDestroyOnLoad(go);
    }

    private bool show;
    private Vector2 scroll;
    private GUIStyle wrapLabel;

    private void Update()
    {
        DebugPanels.HandleToggleKey(); // F12: 디버그 패널 전체 on/off

        if (!DebugPanels.Enabled) { show = false; return; }
        if (Input.GetKeyDown(ToggleKey)) show = !show;
    }

    private void OnGUI()
    {
        if (GameManager.Instance?.Tutorial != null) return;
        if (!DebugPanels.Enabled || !show) return;

        if (wrapLabel == null)
            wrapLabel = new GUIStyle(GUI.skin.label) { wordWrap = true };

        GUILayout.BeginArea(new Rect(Screen.width - 330, 10, 320, Screen.height - 20), GUI.skin.box);
        GUILayout.Label("── 디버그 패널 (F11) ──");
        GUILayout.Label("F8 도감 · F9 저주 상태 · F10 저주 강제 · F12 전체 끄기", wrapLabel);

        scroll = GUILayout.BeginScrollView(scroll);

        // ── 프로필 ──
        DrawProfileSection();

        // ── 특수 아이템 ──
        GUILayout.Label("[특수 아이템]");
        GUILayout.Label($"미수령 선물: {GameRun.Special.PendingGifts}개");
        if (GUILayout.Button("선물 +1")) GameRun.Special.AddGift();
        // 식물별 특수 아이템은 이제 "그 식물로 새벽 unlockDawnStage(4/8/12) 클리어" 시 자동 해금된다.
        // (아래 [새벽] 섹션에서 각 식물 12단계로 올리면 해당 식물 특수 아이템이 전부 열림)
        if (GUILayout.Button("식물별 특수 아이템 해금 (양쪽 새벽 12단계)"))
        {
            foreach (var plant in DawnSystem.Plants)
            {
                DawnSystem.SetMaxUnlockedStage(plant, 13);       // 12단계 클리어 = 해금 13단계
                UnlockGrants.GrantDawnClearUnlocks(plant, 12);   // 상점+특수 아이템 실제 해금 기록
            }
            Debug.Log("[Debug] 양쪽 식물 새벽 12단계 클리어 처리 → 식물별 아이템 전부 해금");
        }
        GUILayout.Label("보유: " + (GameRun.Special.OwnedIds.Count > 0
            ? string.Join(", ", GameRun.Special.OwnedIds) : "없음"), wrapLabel);

        GUILayout.Space(8);

        // ── 변종 (악성/양성) ──
        GUILayout.Label("[변종]");
        GUILayout.Label(MutationDebug.HasChanceOverride
            ? $"발생 확률: {MutationDebug.ChanceOverride:0.#}% (강제)"
            : "발생 확률: 기본(1% + 저주)");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("기본")) MutationDebug.ChanceOverride = -1f;
        if (GUILayout.Button("50%")) MutationDebug.ChanceOverride = 50f;
        if (GUILayout.Button("100%")) MutationDebug.ChanceOverride = 100f;
        GUILayout.EndHorizontal();

        GUILayout.Label(MutationDebug.HasRatioOverride
            ? $"악성 : 양성 = {MutationDebug.MalignantRatioOverride * 100f:0}% : {(1f - MutationDebug.MalignantRatioOverride) * 100f:0}% (강제)"
            : "악성 : 양성 = 80% : 20% (기본)");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("기본")) MutationDebug.MalignantRatioOverride = -1f;
        if (GUILayout.Button("악성만")) MutationDebug.MalignantRatioOverride = 1f;
        if (GUILayout.Button("양성만")) MutationDebug.MalignantRatioOverride = 0f;
        GUILayout.EndHorizontal();

        GUILayout.Space(8);

        // ── 경제 ──
        GUILayout.Label("[경제]");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("골드 +1000")) GameManager.Instance?.economyManager.AddGold(1000);
        if (GUILayout.Button("골드 +10000")) GameManager.Instance?.economyManager.AddGold(10000);
        GUILayout.EndHorizontal();

        GUILayout.Space(8);

        // ── 진행 / 스폰 ──
        GUILayout.Label("[진행 / 스폰]");
        var gm = GameManager.Instance;
        if (gm == null)
        {
            GUILayout.Label("게임 씬이 아닙니다.", wrapLabel);
        }
        else
        {
            GUILayout.Label($"현재 {gm.stage}일차 / 엔딩 {gm.EndStage}일차");
            if (GUILayout.Button($"{gm.EndStage}일차로 넘기기 (이번 날 끝나면 엔딩)"))
                gm.DebugSetStage(gm.EndStage);

            if (GUILayout.Button($"{gm.currentPlant} 1개 생성 (무작위 형질)"))
                DebugSpawnRandomPlant();

            if (GUILayout.Button("벌레 1마리 소환"))
                DebugSpawnBug();

            // 다음 웨이브 지정
            var ec = gm.enemyController;
            if (ec != null)
            {
                GUILayout.Label($"현재 웨이브: {ec.CurrentWave?.WaveType} → 다음: {ec.NextWave?.WaveType}", wrapLabel);
                int drawn = 0;
                foreach (WaveType wt in (WaveType[])System.Enum.GetValues(typeof(WaveType)))
                {
                    if (drawn % 3 == 0) GUILayout.BeginHorizontal();
                    if (GUILayout.Button(wt.ToString())) ec.DebugSetNextWave(wt);
                    drawn++;
                    if (drawn % 3 == 0) GUILayout.EndHorizontal();
                }
                if (drawn % 3 != 0) GUILayout.EndHorizontal();

                DrawWaveGimmickSection(ec);
            }
        }

        GUILayout.Space(8);

        // ── 새벽 / 도감 / 해금 ──
        GUILayout.Label("[새벽 / 도감 / 해금]");
        // 새벽 진행도는 식물별로 따로 관리된다
        GUILayout.Label($"기준 식물: {DawnSystem.CurrentPlant}", wrapLabel);
        foreach (var plant in DawnSystem.Plants)
        {
            GUILayout.Label($"[{plant}] 해금 {DawnSystem.GetMaxUnlockedStage(plant)}단계 / 클리어 {DawnSystem.GetMaxClearedStage(plant)}단계");
            GUILayout.BeginHorizontal();
            // "N클리어" = N단계까지 클리어 처리(선택 해금 N+1) + 조건 아이템 실제 해금
            if (GUILayout.Button("1클리어")) { DawnSystem.SetMaxUnlockedStage(plant, 2); UnlockGrants.GrantDawnClearUnlocks(plant, 1); }
            if (GUILayout.Button("12클리어")) { DawnSystem.SetMaxUnlockedStage(plant, 13); UnlockGrants.GrantDawnClearUnlocks(plant, 12); }
            if (GUILayout.Button("잠금")) DawnSystem.SetMaxUnlockedStage(plant, 0);
            GUILayout.EndHorizontal();
        }
        if (GUILayout.Button("새벽 전체 초기화")) DawnSystem.ResetAllPlantProgress();

        // 결과 화면의 새벽 해금 연출을 바로 띄워 본다(진행도는 바꾸지 않는다).
        GUILayout.Label("해금 연출 미리보기", wrapLabel);
        GUILayout.BeginHorizontal();
        int current = DawnSystem.GetMaxUnlockedStage(DawnSystem.CurrentPlant);
        int next = Mathf.Min(current + 3, 12);
        if (GUILayout.Button(current > 0 && current < 12 ? $"{current}→{next}" : "3→6"))
            DawnUnlockOverlay.Show(current > 0 && current < 12 ? current : 3, current > 0 && current < 12 ? next : 6, 0f);
        if (GUILayout.Button("첫 해금 0→1")) DawnUnlockOverlay.Show(0, 1, 0f);
        if (GUILayout.Button("11→12")) DawnUnlockOverlay.Show(11, 12, 0f);
        GUILayout.EndHorizontal();

        // 인게임 사건 해금(황금 비료·급속 냉각기·냉각 방패·저항력 흡수 비료)
        GUILayout.Label("사건 해금: "
            + (UnlockManager.IsUnlocked(UnlockManager.Ids.GoldenPlantCreated) ? "황금식물 " : "")
            + (UnlockManager.IsUnlocked(UnlockManager.Ids.WinterReached) ? "겨울 " : "")
            + (UnlockManager.IsUnlocked(UnlockManager.Ids.FertilizerFourColumns) ? "비료4줄 " : ""), wrapLabel);
        if (GUILayout.Button("사건 해금 전부 적용"))
        {
            UnlockGrants.GrantEventUnlocks(UnlockManager.Ids.GoldenPlantCreated);
            UnlockGrants.GrantEventUnlocks(UnlockManager.Ids.WinterReached);
            UnlockGrants.GrantEventUnlocks(UnlockManager.Ids.FertilizerFourColumns);
            Debug.Log("[Debug] 사건 기반 해금 전부 적용");
        }
        if (GUILayout.Button("도감 진행 초기화")) CodexProgress.ResetAll();
        if (GUILayout.Button("아이템 해금 전부 초기화")) { UnlockManager.ResetAll(); Debug.Log("[Debug] 모든 해금 초기화"); }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // 강화 웨이브: 추첨을 기다리지 않고 바로 보거나, 다음 추첨을 강제로 당첨시킨다.
    private static void DrawWaveGimmickSection(EnemyController ec)
    {
        WaveGimmickState gimmick = ec.Waves.Gimmick;
        GUILayout.Label($"[강화 웨이브] 오늘: {(gimmick.IsActive ? "강화" : "보통")} / 연속 미등장 {gimmick.Misses}회");

        GUILayout.Label("오늘 웨이브를 강화 웨이브로 바꿔 바로 시작 (낮에만)");
        int drawn = 0;
        foreach (WaveType wt in (WaveType[])System.Enum.GetValues(typeof(WaveType)))
        {
            if (!WaveGimmickRules.HasGimmick(wt)) continue;
            if (drawn % 4 == 0) GUILayout.BeginHorizontal();
            if (wt == WaveType.Wind)
            {
                if (GUILayout.Button("Wind←")) ec.DebugStartGimmickToday(wt, windFromLeft: false);
                if (GUILayout.Button("Wind→")) ec.DebugStartGimmickToday(wt, windFromLeft: true);
                drawn += 2;
            }
            else
            {
                if (GUILayout.Button(wt.ToString())) ec.DebugStartGimmickToday(wt, gimmick.WindFromLeft);
                drawn++;
            }
            if (drawn % 4 == 0) GUILayout.EndHorizontal();
        }
        if (drawn % 4 != 0) GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button(WaveGimmickDebug.ForceNext ? "다음 웨이브 강화 (예약됨)" : "다음 웨이브 강화"))
            WaveGimmickDebug.ForceNext = !WaveGimmickDebug.ForceNext;
        if (GUILayout.Button(WaveGimmickDebug.ForceAlways ? "항상 강화: 켜짐" : "항상 강화: 꺼짐"))
            WaveGimmickDebug.ForceAlways = !WaveGimmickDebug.ForceAlways;
        GUILayout.EndHorizontal();
    }

    /// <summary>디버그 전용: 벌레(또는 확률에 따라 무당벌레) 1마리를 즉시 소환한다. 등장 스테이지 제한 무시.</summary>
    private static void DebugSpawnBug()
    {
        GameManager.Instance.grid.Bugs.Spawn(ignoreStageGate: true);
    }
    /// <summary>디버그 전용: 현재 재배 중인 식물을 무작위 형질로 1개 추가한다.</summary>
    private static Plant DebugSpawnRandomPlant()
    {
        if (!GameManager.Instance.grid.Board.HasEmptyCell())
        {
            Debug.LogWarning("[Debug] 빈 칸이 없어 식물을 추가할 수 없습니다.");
            return null;
        }

        // 대응 형질(가뭄·더위)은 SetTrait에서 자동으로 채워주므로 여기서는 제외한다.
        TraitType[] pickable =
        {
            TraitType.NaturalDeath, TraitType.Pest, TraitType.Wind,
            TraitType.Flood, TraitType.HeavyRain, TraitType.Cold
        };
        TraitType trait = pickable[Random.Range(0, pickable.Length)];
        int genetics = Random.Range(0, 3);

        var traits = new List<GeneticTrait>
        {
            new GeneticTrait(trait, Plant.GetResistanceBasedOnGenetics(trait, genetics), genetics, 0f)
        };

        Plant plant = GameManager.Instance.grid.Spawner.AddMovablePlant(traits);
        Debug.Log($"[Debug] {GameManager.Instance.currentPlant} 추가: {trait} (유전자 {genetics})");
        return plant;
    }

    private void DrawProfileSection()
    {
        GUILayout.Label("[프로필]");
        var sm = SaveManager.Instance;
        if (sm == null)
        {
            GUILayout.Label("SaveManager 없음 (시작 화면을 거치지 않음)", wrapLabel);
            return;
        }

        GUILayout.Label($"현재: 프로필 {ProfileStore.CurrentIndex + 1}"
            + (SaveManager.CanSwitchProfile ? "" : " (게임 중 — 전환 불가)"), wrapLabel);

        for (int i = 0; i < ProfileStore.ProfileCount; i++)
        {
            var s = ProfileStore.GetSummary(i);
            GUILayout.BeginHorizontal();
            string label = s.exists ? $"{i + 1}: {s.PlayTimeText} · {s.LastSavedLocal:MM/dd HH:mm}" : $"{i + 1}: 비어있음";
            if (i == ProfileStore.CurrentIndex) label = "▶ " + label;
            GUILayout.Label(label, GUILayout.Width(170));
            if (GUILayout.Button("전환")) sm.SwitchProfile(i);
            if (GUILayout.Button("삭제")) sm.DeleteProfile(i);
            GUILayout.EndHorizontal();
        }
    }
#endif
}

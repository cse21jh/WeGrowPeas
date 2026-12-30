using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>실제 정원과 상점 데이터를 사용하되 미리보기 세이브는 별도 폴더에 둔다.</summary>
[InitializeOnLoad]
public static class InventoryPreview
{
    private const string Garden = "Assets/Scenes/Garden_GrassUpdate.unity";
    private const string Key = "WeGrowPeas.InventoryPreview";
    private static readonly string[] Items =
    {
        "PeaCoffeeItemData", "PetBottleItemData", "GoldSoilItemData", "ChiliPepperItemData",
        "BugSprayItemData", "GoldenClockItem", "CoolingShieldItemData", "SprinklerItemData",
        "NepenthesItemData", "LadybugCollectionBoxItemData", "GoldenLadybugItemData", "MoneyTreeItemData",
        "BreedCountItemData", "AdrenalineItemData", "AddSoilItem", "Item_SignPost",
        "DNAExtraction", "BadGuyMoreRiceItemData", "GoldenGeneticsItemData", "LadybugLureDeviceItemData",
        "AbsorbFertilizerItemData", "Item_Fertilizer", "ChiliPepperRangeUpgradeItemData", "TimeIsGoldItemData",
        "RapidFreezerItemData", "Item_BugFan", "HealthyLadybugItemData", "TimeMachineItemData",
        "SprinklerFertilizerSynergyItemData", "PeaMaturationUpgradeItemData", "ShopContactItemData",
        "PeaTasteUpgradeItemData", "NepenthesDigestionUpgradeItemData"
    };

    static InventoryPreview()
    {
        string root = SessionState.GetString(Key, "");
        if (root == "") return;
        ProfileStore.EditorRootOverride = root;
        EditorApplication.playModeStateChanged += OnState;
        if (SessionState.GetBool(Key + ".pending", false)) EditorApplication.update += Enter;
        else if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.update += Prepare;
    }

    [MenuItem("Tools/Inventory/인벤토리 미리보기")]
    public static void Play() => StartPreview(false);

    public static void Verify() => StartPreview(true);

    private static void StartPreview(bool verify)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetString(Key, "") != "") return;
        string root = Path.GetFullPath("Temp/InventoryPreview/" + Guid.NewGuid().ToString("N"));
        if (!SaveIO.Write(Path.Combine(root, "profiles.json"),
            new ProfilesGlobal { version = ProfilesGlobal.CurrentVersion, legacyMigrated = true })) return;
        SessionState.SetString(Key + ".scene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Key + ".pending", true);
        SessionState.SetBool(Key + ".verify", verify);
        SessionState.SetString(Key, root);
        Debug.Log("[InventoryPreview] " + root);
        // Domain reload is normally disabled in this project. Clear cached profiles before entering.
        EditorUtility.RequestScriptReload();
    }

    private static void Enter()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= Enter;
        SessionState.EraseBool(Key + ".pending");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Garden);
        GameStartContext.SetStartType(GameStartType.NewGame);
        EditorApplication.update += Prepare;
        EditorApplication.EnterPlaymode();
    }

    private static void Prepare()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != Garden) return;
        var bar = UnityEngine.Object.FindFirstObjectByType<OwnedItemsBar>();
        var game = GameManager.Instance;
        if (!bar || !game || !bar.isActiveAndEnabled || !bar.transform.Find("Bar/Viewport")) return;
        EditorApplication.update -= Prepare;
        game.StopGame();
        game.StartCoroutine(Run(game, bar));
    }

    private static IEnumerator Run(GameManager game, OwnedItemsBar bar)
    {
        yield return null;
        game.enemyController.Waves.Skips = 1;
        var soil = game.grid.Field.Soil;
        soil.HasCoolingShield = true;
        if (soil.PetBottleTiles.Count == 0) soil.PetBottleTiles.Add(0);
        var mods = game.modManager.State;
        mods.AddTimed(StatId.BugSpeedMul, -1, ModOp.Multiply, .5f, game.stage, 4, "BugSpray");
        mods.AddTimed(StatId.BreedingPhaseDurationMul, -1, ModOp.Multiply, 1f, game.stage, 1, "Adrenaline_BreedTime");
        mods.AddTimed(StatId.WaveWeightMul, -1, ModOp.Multiply, 1f, game.stage, 2, Mod.SignPostTagPrefix + "Wind");

        void Show(int count)
        {
            var purchases = game.shopManager.PurchaseHistory;
            purchases.Clear();
            for (int i = 0; i < count; ++i)
                purchases[Items[i]] = i == 0 || i == 16 ? 3 : i == 2 || i == 12 ? 2 : 1;
            bar.RefreshPreview();
        }

        if (SessionState.GetBool(Key + ".verify", false))
        {
            SessionState.EraseBool(Key + ".verify");
            yield return CheckLayout(bar, Show);
        }
        Show(Items.Length);
        Debug.Log("[InventoryPreview] Ready. Game 창에서 1·2·3으로 줄 수 변경, Home·End로 첫 줄과 셋째 줄 발동");
        while (bar && game)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Show(8);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Show(18);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Show(Items.Length);
            if (Input.GetKeyDown(KeyCode.Home)) GameEvents.RaiseItemActivated("CoolingShieldItemData");
            if (Input.GetKeyDown(KeyCode.End)) GameEvents.RaiseItemActivated("TimeMachineItemData");
            yield return null;
        }
    }

    private static IEnumerator CheckLayout(OwnedItemsBar bar, Action<int> show)
    {
        var panel = (RectTransform)bar.transform.Find("Bar");
        var grain = (RectTransform)panel.Find("Wood surface/Grain");
        var content = (RectTransform)panel.Find("Viewport/Items");
        var arrow = panel.Find("ScrollHint");
        string output = Path.GetFullPath("Builds/InventoryPreview/" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(output);
        Debug.Log("[InventoryPreview] Captures " + output);
        foreach (int count in new[] { 0, 1, 8, 12, 13, 18, 24, 25, Items.Length })
        {
            show(count);
            yield return new WaitForSecondsRealtime(.2f);
            int slots = bar.GetComponentsInChildren<OwnedItemSlot>().Length;
            int height = count == 0 ? 0 : count <= 12 ? 130 : count <= 24 ? 228 : 248;
            Debug.Log($"[InventoryPreview] {count} items, {slots} slots, height {panel.rect.height}, arrow {arrow.gameObject.activeInHierarchy}");
            Debug.Assert(ShopManager.Instance.GetOwnedItems().Count == count &&
                slots == (count + 11) / 12 * 12 && panel.rect.height == height &&
                panel.gameObject.activeSelf == (count > 0) && arrow.gameObject.activeInHierarchy == (count > 24));
            if (count > 0)
            {
                // Unity writes the composited HUD at the end of this frame.
                ScreenCapture.CaptureScreenshot(Path.Combine(output, $"items-{count}.png"));
                yield return null;
            }
        }

        Vector2 center = RectTransformUtility.WorldToScreenPoint(null, panel.TransformPoint(panel.rect.center));
        foreach (string step in new[] { "outside", "down", "up", "activate-last", "activate-first" })
        {
            bool down = step == "down" || step == "activate-last";
            if (step.StartsWith("activate"))
                GameEvents.RaiseItemActivated(down ? "TimeMachineItemData" : "CoolingShieldItemData");
            else
            {
                var wheel = new PointerEventData(EventSystem.current) {
                    position = step == "outside" ? Vector2.zero : center,
                    scrollDelta = step == "up" ? Vector2.up : Vector2.down
                };
                ExecuteEvents.ExecuteHierarchy(panel.gameObject, wheel, ExecuteEvents.scrollHandler);
                Debug.Assert(wheel.used == (step != "outside"));
            }
            yield return new WaitForSecondsRealtime(.55f);
            float offset = grain.anchoredPosition.y;
            Debug.Log($"[InventoryPreview] {step} grain {offset}, content {content.anchoredPosition.y}, arrow {arrow.localPosition.y}");
            Debug.Assert(offset == (down ? 78 : 0) && content.anchoredPosition.y == offset - 9);
            if (step == "down" || step == "activate-last")
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(output, step + ".png"));
                yield return null;
            }
            if (step == "activate-last") yield return new WaitForSecondsRealtime(.65f);
        }
    }

    private static void OnState(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= OnState;
        EditorApplication.update -= Prepare;
        string previous = SessionState.GetString(Key + ".scene", "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        SessionState.EraseString(Key);
        SessionState.EraseString(Key + ".scene");
        SessionState.EraseBool(Key + ".verify");
        ProfileStore.EditorRootOverride = null;
        EditorUtility.RequestScriptReload();
    }
}

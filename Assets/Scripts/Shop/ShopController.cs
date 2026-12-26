using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 상점의 뷰 비의존 로직(인벤토리 생성/구매 플로우/리롤). MonoBehaviour가 아니므로 어떤 UI에서도 사용 가능.
/// 화면은 ShopCanvasController(Renewal)가 맡는다.
///
/// 사용:
///   var shop = new ShopController(showError: msg => ...);
///   var inv = shop.GetInventory();
///   shop.Buy(itemData, onPurchased: () => 슬롯갱신());
/// </summary>
public class ShopController
{
    private ShopManager shopManager;
    private EconomyManager economy;
    private PlacementController placement;

    private ShopContext ctx;

    private readonly Action<string> showError;

    public const int RerollPrice = 500;

    /// <summary>지금 유료 리롤 가격. 상점 규칙이 켜져 있으면 일차와 오늘 리롤 횟수에 따라 오른다.</summary>
    public static int CurrentRerollPrice => GameRun.Current.Shop.GetRerollPrice(RerollPrice);

    public ShopController(Action<string> showError = null)
    {
        this.showError = showError ?? DefaultShowError;
        InitializeIfNeeded();
    }

    public ShopContext Context { get { InitializeIfNeeded(); return ctx; } }

    /// <summary>이번 상점(세션)에서 이미 구매한 아이템인가. (비스택 1회 제한 표시용)</summary>
    // Buy()의 1회 제한 조건과 같아야 한다. OnePerShopIfNotStackable이 꺼진 아이템(땅문서 등)은 여러 번 살 수 있다.
    public bool WasBoughtThisShop(ItemData data) => GameRun.Current.Shop.WasBoughtThisShop(data);

    /// <summary>지금 살 수 없어 구매 버튼을 잠글 아이템인가. 이번 상점 1회 제한이나 상점 규칙(구매권 없음, 판당 1회).</summary>
    public bool IsLocked(ItemData data)
        => GameRun.Current.Shop.WasBoughtThisShop(data) || GameRun.Current.Shop.IsBlockedByRules(data);

    /// <summary>로테이션 배지 문구. 상점 규칙이 켜져 있으면 남은 구매권을 붙인다.</summary>
    public static string GetRotationBadgeText()
    {
        ShopState state = GameRun.Current.Shop;
        return state.Rules != null
            ? Loc.T("shop.badge.rotation_ticket", ("count", state.Tickets))
            : Loc.T("shop.badge.rotation");
    }

    // ── 인벤토리 ──────────────────────────────────────────────────────────────
    // 이번 상점 방문의 목록을 캐시한다. 탭 전환/구매 갱신마다 GenerateInventory를 다시 부르면
    // 아이템의 InitializePrice가 매번 실행돼 값이 흔들리므로,
    // 리롤/일일 리롤 때만 재생성한다.
    private ShopInventory cachedInventory;
    private int cachedStage = -1;

    /// <summary>현재 스테이지 기준 상점 목록(고정/로테이션). 리롤 전까지 동일한 목록을 반환.</summary>
    public ShopInventory GetInventory()
    {
        InitializeIfNeeded();
        if (shopManager == null) return new ShopInventory();

        int stage = GameManager.Instance != null ? GameManager.Instance.stage : 1;

        // 스테이지가 바뀌었는데 DailyReroll이 호출되지 않은 경우도 재생성
        if (cachedInventory == null || cachedStage != stage)
        {
            cachedInventory = shopManager.GenerateInventory(ctx, stage);
            cachedStage = stage;
        }
        return cachedInventory;
    }

    /// <summary>캐시를 버려 다음 <see cref="GetInventory"/>에서 목록을 새로 생성하게 한다.</summary>
    public void InvalidateInventory()
    {
        cachedInventory = null;
        cachedStage = -1;
    }


    // ── 구매 ──────────────────────────────────────────────────────────────────
    /// <summary>
    /// 아이템 구매. 세션 제한 → 구매 조건 → 골드 → 효과 시작(플로우 분기) → 결제/커밋 순으로 처리한다.
    /// 성공 시 <paramref name="onPurchased"/> 호출(UI 갱신용). 배치/선택형은 완료 시점에 호출된다.
    /// </summary>
    public void Buy(ItemData data, Action onPurchased = null)
    {
        if (GameManager.Instance?.Tutorial?.CanUseShop == false) return;
        InitializeIfNeeded();
        if (data == null) return;

        // 상점 규칙: 구매권이 없거나 이번 판에 이미 산 로테이션 아이템
        ShopState state = GameRun.Current.Shop;
        if (state.IsBlockedByRules(data))
        {
            showError(state.Tickets <= 0
                ? Loc.T("shop.error.no_ticket", ("day", state.NextTicketDay))
                : Loc.T("shop.error.cannot_buy"));
            return;
        }

        // 상점 세션 1회 제한, 하루 구매 한도
        if (!GameRun.Current.Shop.CanBuyToday(data, ctx))
        {
            showError(Loc.T("shop.error.cannot_buy"));
            return;
        }

        // 구매 가능 체크(중복 상태/해금 등)
        if (!data.CanPurchase(ctx, out string why))
        {
            showError(why ?? Loc.T("shop.error.cannot_buy"));
            return;
        }

        if (data.GetDisplayPrice() > (economy != null ? economy.GetGold() : 0))
        {
            showError(Loc.T("shop.error.cannot_buy"));
            return;
        }

        data.StartEffect(ctx,
            onReady: () =>
            {
                SoundManager.Instance?.PlayEffect(SoundIds.Button);
                switch (data.FlowType)
                {
                    case ShopFlowType.Instant:
                        TryChargeAndCommit(data, onPurchased);
                        break;

                    case ShopFlowType.PlaceOnTile:
                        UIManager.Instance?.Popup?.ShowGuide(data.GetPlacementGuide());
                        placement?.BeginTilePlacement(
                            ctx,
                            validate: pos => CellAt(pos) is int cell && data.ValidateCell(ctx, cell, out _),
                            onConfirm: pos =>
                            {
                                UIManager.Instance?.Popup?.HideGuide();
                                if (CellAt(pos) is int cell) data.SelectCell(cell);
                                TryChargeAndCommit(data, onPurchased);
                            },
                            onCancel: () =>
                            {
                                UIManager.Instance?.Popup?.HideGuide();
                                data.Cancel(ctx);
                            });
                        break;

                    case ShopFlowType.SelectExistingPlant:
                        if (placement == null)
                        {
                            Debug.LogError("[ShopController] PlacementController is null!");
                            showError(Loc.T("shop.error.no_placement"));
                            return;
                        }
                        try
                        {
                            UIManager.Instance?.Popup?.ShowGuide(data.GetPlacementGuide());
                            placement.BeginPlantSelection(
                                ctx,
                                validate: plant =>
                                {
                                    try { return data.ValidateTarget(ctx, plant != null ? plant.State : null, out _); }
                                    catch (Exception e)
                                    {
                                        Debug.LogError($"[ShopController] ValidateTarget error: {e.Message}");
                                        return false;
                                    }
                                },
                                onConfirm: plant =>
                                {
                                    UIManager.Instance?.Popup?.HideGuide();
                                    try
                                    {
                                        data.SelectCell(plant.gridIndex);
                                        TryChargeAndCommit(data, onPurchased);
                                    }
                                    catch (Exception e)
                                    {
                                        Debug.LogError($"[ShopController] onConfirm error: {e.Message}\n{e.StackTrace}");
                                        showError(Loc.T("shop.error.buy_failed", ("error", e.Message)));
                                    }
                                },
                                onCancel: () =>
                                {
                                    UIManager.Instance?.Popup?.HideGuide();
                                    try { data.Cancel(ctx); }
                                    catch (Exception e) { Debug.LogError($"[ShopController] onCancel error: {e.Message}"); }
                                });
                        }
                        catch (Exception e)
                        {
                            UIManager.Instance?.Popup?.HideGuide();
                            Debug.LogError($"[ShopController] BeginPlantSelection error: {e.Message}\n{e.StackTrace}");
                            showError(Loc.T("shop.error.select_failed", ("error", e.Message)));
                        }
                        break;
                }
            },
            onError: err => showError(err ?? Loc.T("shop.error.cannot_buy")));
    }

    private void TryChargeAndCommit(ItemData data, Action onPurchased)
    {
        if (shopManager.TryPurchase(ctx, data, cachedInventory)) onPurchased?.Invoke();
    }

    private static int? CellAt(Vector3 screenPos) => GameManager.Instance.grid.GetGridIndexFromPosition(screenPos);

    // ── 리롤 ──────────────────────────────────────────────────────────────────
    /// <summary>리롤 버튼 라벨(무료 횟수 or 가격).</summary>
    public string GetRerollLabel()
    {
        InitializeIfNeeded();
        int free = shopManager != null ? shopManager.DailyRerollCount : 0;
        return free > 0 ? Loc.T("shop.reroll.free", ("count", free)) : $"{CurrentRerollPrice} G";
    }

    /// <summary>사용자가 리롤 요청. 성공 시 true(호출 측에서 목록 다시 그림).</summary>
    public bool TryReroll()
    {
        if (GameManager.Instance?.Tutorial?.CanUseShop == false) return false;
        InitializeIfNeeded();
        if (shopManager == null) return false;

        // 무료 횟수 우선 사용
        if (shopManager.UseReroll())
        {
            SoundManager.Instance?.PlayEffect(SoundIds.Button);
            GameRun.Current.Shop.Reroll();
            InvalidateInventory();
            return true;
        }

        int price = CurrentRerollPrice;
        if (economy != null && economy.HasGold(price))
        {
            economy.SpendGold(price, GoldFeedbackReason.ShopReroll);
            SoundManager.Instance?.PlayEffect(SoundIds.Button);
            GameRun.Current.Shop.Reroll();
            InvalidateInventory();
            return true;
        }

        showError(Loc.T("shop.error.not_enough_gold"));
        return false;
    }

    /// <summary>매일 자동 리롤(스테이지 전환 시). 호출 후 목록을 다시 그릴 것.</summary>
    public void DailyReroll()
    {
        InitializeIfNeeded();
        if (shopManager == null)
        {
            Debug.LogError("[ShopController] DailyReroll: ShopManager.Instance is null!");
            return;
        }

        GameRun.Current.Shop.StartDay();
        InvalidateInventory();
    }

    // ── 초기화 ────────────────────────────────────────────────────────────────
    private void InitializeIfNeeded()
    {
        if (shopManager == null) shopManager = ShopManager.Instance;

        if (economy == null)
            economy = GameManager.Instance != null ? GameManager.Instance.economyManager : UnityEngine.Object.FindAnyObjectByType<EconomyManager>();

        if (placement == null) placement = UnityEngine.Object.FindAnyObjectByType<PlacementController>();

        if (ctx == null)
        {
            ctx = ShopContext.ForGame;
            ctx.ShowError = showError;
        }
    }

    private static void DefaultShowError(string msg)
    {
        PhoneNotificationBus.OnShow?.Invoke(new PhoneNotificationData
        {
            title = "Error",
            message = msg,
            duration = 3.5f
        });
    }
}

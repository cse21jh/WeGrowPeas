using System;
using System.Collections.Generic;

public class ShopInventory
{
    public List<ItemData> Fixed = new();
    public List<ItemData> Rotation = new();
}

/// <summary>한 판의 상점 상태. 구매 이력, 진열 시드, 리롤, 신용카드 집계. 판마다 새로 만들어진다.</summary>
public sealed class ShopState
{
    // 코드가 직접 찾는 아이템의 구매 이력 키. ItemData.PurchaseKey와 같은 값(에셋 이름)이다.
    public const string ShopContactKey = "ShopContactItemData";
    /// <summary>신용카드: 하루에 이만큼 사야 환급된다.</summary>
    public const int CreditCardRequiredPurchaseCount = 3;

    private readonly HashSet<ItemData> boughtThisShop = new HashSet<ItemData>();
    private readonly Dictionary<string, int> dailyPurchases = new Dictionary<string, int>(); // 오늘 아이템별 구매 횟수
    private int uniqueSeed = -1;
    private int rerollCount;

    /// <summary>에셋 이름 → 구매 횟수.</summary>
    public Dictionary<string, int> PurchaseHistory { get; } = new Dictionary<string, int>();
    /// <summary>(일차 * 1000 + 리롤 횟수) → 진열 시드.</summary>
    public Dictionary<int, int> Seeds { get; } = new Dictionary<int, int>();
    public int DailyRerollCount { get; private set; }
    /// <summary>확률 증가 이벤트: 오늘은 모든 아이템의 가중치가 같다.</summary>
    public bool IsProbabilityEqualized { get; set; }
    public int DailyPurchaseCount { get; private set; }
    public int DailySpentGold { get; private set; }

    /// <summary>실험 중인 상점 규칙. null이면 지금 규칙이다. (<see cref="ShopRules"/>)</summary>
    public ShopRules Rules { get; set; }
    /// <summary>남은 구매권. 규칙이 있을 때만 쓴다.</summary>
    public int Tickets { get; private set; }
    /// <summary>오늘 리롤한 횟수.</summary>
    public int RerollsToday => rerollCount;

    /// <summary>이번 판에 구매권을 써서 산 로테이션 아이템 수. 살 때마다 로테이션 가격이 오른다.</summary>
    public int RotationPurchases { get; private set; }
    /// <summary>다음 구매권을 받는 날. 규칙이 없으면 0.</summary>
    public int NextTicketDay
    {
        get
        {
            if (Rules == null) return 0;
            int stage = Math.Max(1, GameRun.Current.Stage);
            return ((stage - 1) / Rules.blockDays + 1) * Rules.blockDays + 1;
        }
    }

    /// <summary>진열대 확장: 로테이션 진열 칸이 이만큼 늘어난다.</summary>
    public int RotationSlotBonus { get; private set; }
    /// <summary>단골 할인: 유료 리롤 가격이 이 비율만큼 싸진다(0.25 = -25%). 최대 0.9.</summary>
    public float RerollDiscount { get; private set; }

    public void AddRotationSlots(int count) => RotationSlotBonus = Math.Max(0, RotationSlotBonus + count);
    public void AddRerollDiscount(float ratio) => RerollDiscount = Math.Max(0f, Math.Min(0.9f, RerollDiscount + ratio));

    private readonly HashSet<string> fixedKeys = new HashSet<string>();
    private int lastTicketDay;

    /// <summary>진열과 의뢰가 쓰는 이번 판의 시드. 처음 부를 때 정해진다.</summary>
    public int UniqueSeed
    {
        get
        {
            if (uniqueSeed == -1) uniqueSeed = GameRun.Rng.Item.Range(0, int.MaxValue);
            return uniqueSeed;
        }
    }

    public int GetItemPurchaseCount(ItemData data)
        => data != null && PurchaseHistory.TryGetValue(data.PurchaseKey, out int count) ? count : 0;

    public int GetDailyPurchaseCount(ItemData data)
        => data != null && dailyPurchases.TryGetValue(data.PurchaseKey, out int count) ? count : 0;

    /// <summary>오늘 살 수 있는 횟수를 다 썼는가.</summary>
    public bool IsSoldOutToday(ItemData data, ShopContext ctx)
    {
        int limit = data.GetDailyPurchaseLimit(ctx);
        return limit >= 0 && GetDailyPurchaseCount(data) >= limit;
    }

    // ───── 규칙 ─────

    /// <summary>로테이션 칸의 아이템인가. 진열을 한 번 만든 뒤에 맞다.</summary>
    public bool IsRotation(ItemData data) => data != null && !fixedKeys.Contains(data.PurchaseKey);

    /// <summary>규칙에서 구매권이 드는 아이템인가.</summary>
    public bool NeedsTicket(ItemData data) => Rules != null && IsRotation(data);

    /// <summary>규칙 때문에 지금 살 수 없는가. 구매권이 없거나, 이미 산 로테이션 아이템이다(판당 1회).</summary>
    public bool IsBlockedByRules(ItemData data) => NeedsTicket(data) && (Tickets <= 0 || GetItemPurchaseCount(data) > 0);

    /// <summary>지금 유료 리롤 가격. 규칙이 있으면 일차와 오늘 리롤 횟수로 오르고, 단골 할인이 붙는다.</summary>
    public int GetRerollPrice(int basePrice)
    {
        int price = Rules != null ? Rules.RerollPrice(GameRun.Current.Stage, rerollCount) : basePrice;
        if (RerollDiscount <= 0f) return price;
        // 할인한 값도 100 단위로 맞춘다
        return Math.Max(100, (int)Math.Round(price * (1f - RerollDiscount) / 100f) * 100);
    }

    // ───── 진열 ─────

    private int GetSeed(int day)
    {
        int key = day * 1000 + rerollCount;
        if (!Seeds.TryGetValue(key, out int seed))
            Seeds[key] = seed = unchecked(UniqueSeed + day * 12345 + rerollCount * 67890);
        return seed;
    }

    /// <param name="isUnlocked">계정 진행으로 해금된 아이템인가. 게임은 프로필을, 시뮬레이터는 설정을 본다.</param>
    public ShopInventory Generate(IEnumerable<ItemData> fixedItems, IEnumerable<ItemData> rotationPool, int rotationCount,
        ShopContext ctx, int day, Func<ItemData, bool> isUnlocked)
    {
        var inventory = new ShopInventory();

        foreach (ItemData item in fixedItems)
        {
            if (item == null) continue;
            fixedKeys.Add(item.PurchaseKey);
            if (!item.CanPurchaseByLimit()) continue;
            inventory.Fixed.Add(item);
            item.ResetPrice();
            item.InitializePrice(ctx);
            // 규칙: 값이 고정된 고정 물품은 구간 배수만 붙는다.
            // 황금 시계는 상점 개편에서 로테이션(일반)으로 옮기므로, 고정 목록에서 빠지면 로테이션 가격을 받는다.
            if (Rules != null && (item is PeaItemData || item is GoldenClockItemData))
                item.SetPriceFromRules(Rules.ScaleFixedPrice(item.Price, day));
        }

        var candidates = new List<ItemData>();
        foreach (ItemData item in rotationPool)
        {
            if (item == null || !isUnlocked(item)) continue;
            if (!item.IsRotationUnlockOk(ctx) || item.GetRotationWeight(ctx) <= 0 || !item.CanPurchaseByLimit() || IsSoldOutToday(item, ctx)) continue;
            if (Rules != null && GetItemPurchaseCount(item) > 0) continue; // 규칙: 판당 1회
            candidates.Add(item);
        }

        // 추첨은 목록 순서를 따르는데 에셋을 읽어 온 순서는 때마다 다를 수 있다
        candidates.Sort((a, b) => string.CompareOrdinal(a.PurchaseKey, b.PurchaseKey));

        inventory.Rotation = Game.Util.WeightedRandom.PickWithoutReplacement(
            candidates,
            // 확률 증가 이벤트 중에는 뜰 수 있는 아이템의 가중치가 모두 8이다
            item => IsProbabilityEqualized ? 8 : Rules != null ? Rules.Weight(item.Rarity, day) : item.GetRotationWeight(ctx),
            new Random(GetSeed(day)),
            rotationCount + RotationSlotBonus);
        foreach (ItemData item in inventory.Rotation)
        {
            item.ResetPrice();
            item.InitializePrice(ctx);
            if (Rules != null) item.SetPriceFromRules(Rules.RotationPrice(item.Rarity, day, RotationPurchases));
        }

        return inventory;
    }

    // ───── 구매 ─────

    /// <summary>이번 상점에서 이미 사서 더 살 수 없는가.</summary>
    public bool WasBoughtThisShop(ItemData data)
        => data != null && data.OnePerShopIfNotStackable && !data.IsStackable && boughtThisShop.Contains(data);

    /// <summary>결제 → 기록 → 효과 → 진열 정리. 구매 조건은 부르는 쪽이 먼저 확인한다. 골드가 모자라면 false.</summary>
    public bool TryPurchase(ItemData data, ShopContext ctx, ShopInventory inventory)
    {
        if (IsBlockedByRules(data)) return false;
        bool usesTicket = NeedsTicket(data);

        int price = data.GetDisplayPrice();
        if (!ctx.World.TrySpend(price)) return false;
        if (usesTicket)
        {
            Tickets--;
            RotationPurchases++;
        }

        ctx.World.OnPurchased(data);
        DailyPurchaseCount++;
        DailySpentGold += price;
        PurchaseHistory[data.PurchaseKey] = GetItemPurchaseCount(data) + 1;
        dailyPurchases[data.PurchaseKey] = GetDailyPurchaseCount(data) + 1;

        data.Commit(ctx);

        // 더 살 수 없게 됐으면 진열에서 뺀다
        if (!data.IsStackable) boughtThisShop.Add(data);
        if (inventory != null && (usesTicket || !data.CanPurchaseByLimit() || !CanBuyToday(data, ctx)))
        {
            inventory.Fixed.Remove(data);
            inventory.Rotation.Remove(data);
        }
        // 규칙: 산 만큼 남은 로테이션 아이템이 비싸진다
        if (usesTicket && inventory != null)
            foreach (ItemData item in inventory.Rotation)
                item.SetPriceFromRules(Rules.RotationPrice(item.Rarity, GameRun.Current.Stage, RotationPurchases));
        return true;
    }

    /// <summary>하루 1회 제한이나 하루 구매 한도에 걸리지 않았는가.</summary>
    public bool CanBuyToday(ItemData data, ShopContext ctx) => !WasBoughtThisShop(data) && !IsSoldOutToday(data, ctx);

    /// <summary>신용카드: 3번 이상 산 날이면 쓴 골드의 일부를 돌려준다. 다음 날 낮이 시작될 때 한 번 부른다.</summary>
    public int ConsumeDailyPurchaseRefund(float refundPercent)
    {
        int refund = 0;
        if (refundPercent > 0f && DailyPurchaseCount >= CreditCardRequiredPurchaseCount)
            refund = (int)Math.Round(DailySpentGold * refundPercent);

        DailyPurchaseCount = 0;
        DailySpentGold = 0;
        return refund;
    }

    // ───── 리롤 ─────

    public void AddDailyRerolls(int count) => DailyRerollCount += count;

    public bool UseFreeReroll()
    {
        if (DailyRerollCount <= 0) return false;
        DailyRerollCount--;
        return true;
    }

    /// <summary>리롤: 다음 진열은 다른 시드로 뽑고, 이번 상점의 1회 제한을 푼다.</summary>
    public void Reroll()
    {
        rerollCount++;
        boughtThisShop.Clear();
    }

    /// <summary>날이 바뀔 때.</summary>
    public void StartDay()
    {
        rerollCount = 0;
        IsProbabilityEqualized = false;
        boughtThisShop.Clear();
        dailyPurchases.Clear();
        // 규칙: 구간 첫날 구매권을 받는다. 하루에 여러 번 불려도 한 번만 준다.
        int today = GameRun.Current.Stage;
        if (Rules != null && Rules.IsBlockStart(today) && lastTicketDay != today)
        {
            lastTicketDay = today;
            Tickets = Math.Min(Rules.maxTickets, Tickets + Rules.ticketsPerBlock);
        }
        // 상점 연락처: 산 횟수만큼 매일 무료 리롤
        DailyRerollCount = PurchaseHistory.TryGetValue(ShopContactKey, out int contacts) ? contacts : 0;
    }

    // ───── 저장 ─────

    public void Save(ShopSave save)
    {
        save.itemName.Clear();
        save.itemPurchaseCount.Clear();
        foreach (var kv in PurchaseHistory)
        {
            save.itemName.Add(kv.Key);
            save.itemPurchaseCount.Add(kv.Value);
        }

        save.shopSeedDays.Clear();
        save.shopSeeds.Clear();
        foreach (var kv in Seeds)
        {
            save.shopSeedDays.Add(kv.Key);
            save.shopSeeds.Add(kv.Value);
        }
        save.gameUniqueShopSeed = uniqueSeed;
        save.tickets = Tickets;
        save.lastTicketDay = lastTicketDay;
        save.rotationPurchases = RotationPurchases;
        save.rotationSlotBonus = RotationSlotBonus;
        save.rerollDiscount = RerollDiscount;
    }

    public void Load(ShopSave save)
    {
        for (int i = 0; i < save.itemName.Count; i++)
            PurchaseHistory[save.itemName[i]] = save.itemPurchaseCount[i];

        uniqueSeed = save.gameUniqueShopSeed; // 예전 세이브에 없으면(-1) 처음 쓸 때 정해진다

        // 구매권이 없던 예전 세이브(-1)는 이번 구간 구매권을 새로 받은 것으로 본다
        if (save.tickets >= 0)
        {
            Tickets = save.tickets;
            lastTicketDay = save.lastTicketDay;
        }
        else if (Rules != null)
        {
            Tickets = Rules.ticketsPerBlock;
            lastTicketDay = GameRun.Current.Stage;
        }
        RotationPurchases = Math.Max(0, save.rotationPurchases);
        RotationSlotBonus = Math.Max(0, save.rotationSlotBonus);
        RerollDiscount = Math.Max(0f, save.rerollDiscount);

        Seeds.Clear();
        if (save.shopSeedDays == null || save.shopSeeds == null) return;
        for (int i = 0; i < save.shopSeedDays.Count && i < save.shopSeeds.Count; i++)
            Seeds[save.shopSeedDays[i]] = save.shopSeeds[i];
    }
}

using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>정원의 구매 목록. 테두리 안에서 나뭇결과 아이템 칸을 함께 스크롤한다.</summary>
public class OwnedItemsBar : MonoBehaviour, IScrollHandler
{
    [Header("인벤토리")]
    [SerializeField] private RectTransform bar;
    [SerializeField] private OwnedItemSlot slotTemplate;
    [SerializeField] private Sprite frameSprite;
    [SerializeField] private Sprite grainSprite;
    [SerializeField] private Sprite arrowSprite;
    [SerializeField] private Sprite arrowUpSprite;

    [Header("설명")]
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipName;
    [SerializeField] private TMP_Text tooltipGrade;
    [SerializeField] private TMP_Text tooltipDescription;
    [SerializeField] private TMP_Text tooltipTags;
    [SerializeField] private Color tagNameColor = new Color(.98f, .85f, .45f, 1f);
    [SerializeField] private float tooltipGap = 10f;
    [SerializeField] private float screenMargin = 8f;

    private static RectTransform activeBar;
    private readonly InventoryScroll scroll = new InventoryScroll();
    private readonly List<OwnedItemSlot> slots = new List<OwnedItemSlot>();
    private readonly Queue<string> pending = new Queue<string>();
    private List<(ItemData item, int count)> owned;
    private RectTransform content, grain;
    private Image arrow;
    private InventoryTooltipBubble bubble;
    private const float HoverGrace = .115f;
    private float hideAfter;
    private bool textVisible;
    private bool dirty = true;
    private bool wasNight;
    private int hovered = -1, shown = -1, flashing = -1;
    private float pulseStart;
    private const float PulseDuration = .72f;

    public static bool IsPointerOverBar() => ContainsScreenPoint(Input.mousePosition);

    public static bool ContainsScreenPoint(Vector2 position) =>
        activeBar != null && activeBar.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(activeBar, position, null);

    private void Awake()
    {
        slotTemplate.gameObject.SetActive(false);
        bar.gameObject.SetActive(false);
        HideTooltip();
        if (tooltip) bubble = tooltip.gameObject.AddComponent<InventoryTooltipBubble>();
    }

    private void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.Tutorial != null)
        {
            enabled = false;
            return;
        }

        // 마스크 경계가 반투명해져도 배경이 비치지 않게 9px 테두리 밑까지 나무색을 채운다.
        // 위쪽만 좁게 겹쳐서 둥근 바깥 모서리 너머로 바탕이 나오지 않도록 한다.
        AddBacking("Wood backing", 5, 14, 0);
        AddBacking("Wood backing top", 14, 5, 16);
        var surface = AddRect("Wood surface", bar);
        surface.anchorMin = Vector2.zero;
        surface.anchorMax = Vector2.one;
        surface.offsetMin = new Vector2(9, 0);
        surface.offsetMax = new Vector2(-9, -9);
        surface.gameObject.AddComponent<RectMask2D>();
        grain = AddRect("Grain", surface);
        grain.anchorMin = grain.anchorMax = grain.pivot = Vector2.up;
        grain.sizeDelta = grainSprite.rect.size;
        var grainImage = grain.gameObject.AddComponent<Image>();
        grainImage.sprite = grainSprite;
        grainImage.raycastTarget = false;

        // 줄이 적어도 모서리와 테두리를 늘이지 않고 남는 아랫부분은 화면 밖으로 보낸다.
        var frame = AddRect("Frame", bar);
        frame.anchorMin = frame.pivot = Vector2.up;
        frame.anchorMax = Vector2.one;
        frame.anchoredPosition = Vector2.zero;
        frame.sizeDelta = new Vector2(0, InventoryScroll.Height);
        frame.gameObject.AddComponent<Image>().sprite = frameSprite;

        var viewport = AddRect("Viewport", bar);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(0, -InventoryScroll.ClipTop);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = AddRect("Items", viewport);
        content.anchorMin = content.anchorMax = content.pivot = Vector2.up;
        var hint = AddRect("ScrollHint", bar);
        hint.anchorMin = hint.anchorMax = new Vector2(.5f, 1);
        hint.sizeDelta = new Vector2(56, 36);
        arrow = hint.gameObject.AddComponent<Image>();
        arrow.sprite = arrowSprite;
        var button = hint.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => Step(scroll.Up ? -1 : 1));
        FitBar();
    }

    private void AddBacking(string childName, float inset, float top, float height)
    {
        var rect = AddRect(childName, bar);
        rect.anchorMin = height > 0 ? Vector2.up : Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, height > 0 ? -top - height : -1);
        rect.offsetMax = new Vector2(-inset, -top);
        var fill = rect.gameObject.AddComponent<Image>();
        fill.color = new Color32(0x92, 0x3e, 0x2d, 255);
        fill.raycastTarget = false;
    }

    private static RectTransform AddRect(string childName, RectTransform parent)
    {
        var rect = (RectTransform)new GameObject(childName, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        return rect;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (content != null) FitBar();
    }

    private void FitBar()
    {
        Rect area = ((RectTransform)transform).rect;
        float scale = Mathf.Min(area.width / 1920f, area.height / 1080f);
        if (scale > 0) bar.localScale = new Vector3(scale, scale, 1);
        if (shown >= 0 && tooltip && tooltip.gameObject.activeSelf) ShowTooltip(shown);
    }

    private void OnEnable()
    {
        activeBar = bar;
        dirty = true;
        GameEvents.OnShopBought += OnShopBought;
        GameEvents.OnDayStarted += MarkDirty;
        GameEvents.OnItemActivated += OnItemActivated;
        Loc.LanguageChanged += MarkDirty;
    }

    private void OnDisable()
    {
        if (activeBar == bar) activeBar = null;
        GameEvents.OnShopBought -= OnShopBought;
        GameEvents.OnDayStarted -= MarkDirty;
        GameEvents.OnItemActivated -= OnItemActivated;
        Loc.LanguageChanged -= MarkDirty;
        ResetFeedback();
        bar.gameObject.SetActive(false);
    }

    private void ResetFeedback()
    {
        pending.Clear();
        ResetPulse();
        hovered = shown = -1;
        HideTooltip();
    }

#if UNITY_EDITOR
    public void RefreshPreview()
    {
        ResetFeedback();
        scroll.SetCount(0);
        dirty = true;
        if (isActiveAndEnabled) UpdateBar();
    }
#endif

    // 구매 알림 뒤에 기록과 효과가 반영되므로 같은 프레임의 LateUpdate에서 읽는다.
    private void OnShopBought(ItemData _) => MarkDirty();
    private void MarkDirty() => dirty = true;

    private void OnItemActivated(string key)
    {
        dirty = true;
        if (!string.IsNullOrEmpty(key) && !pending.Contains(key)) pending.Enqueue(key);
    }

    public void OnScroll(PointerEventData e)
    {
        if (!scroll.CanScroll || e.scrollDelta.y == 0 || !ContainsScreenPoint(e.position)) return;
        Step(e.scrollDelta.y < 0 ? 1 : -1);
        e.Use();
    }

    private void Step(int direction)
    {
        // 직접 스크롤하면 대기 중인 연출이 사용자 입력을 되돌리지 않는다.
        pending.Clear();
        scroll.Step(direction, Time.unscaledTime);
    }

    private void LateUpdate() => UpdateBar();

    private void UpdateBar()
    {
        if (content == null) return;
        bool night = WaveSchedule.IsNightNow;
        if ((dirty || night != wasNight) && ShopManager.Instance != null)
        {
            wasNight = night;
            Refresh();
        }
        if (owned == null || owned.Count == 0) return;

        float now = Time.unscaledTime;
        UpdateActivation(now);
        bool moved = scroll.Moving;
        scroll.Tick(now);
        if (moved) PlaceRows();
        if (scroll.CanScroll) UpdateArrow(now);

        UpdateTooltip(now);
    }

    private void Refresh()
    {
        dirty = false;
        HideTooltip();
        var next = ShopManager.Instance.GetOwnedItems();
        // 칸을 재사용할 때 이전 아이템의 툴팁이나 발동 효과가 다른 아이템으로 넘어가지 않게 한다.
        bool SameItem(int index) => owned != null && index < owned.Count && index < next.Count
            && owned[index].item == next[index].item;
        if (hovered >= 0 && !SameItem(hovered)) hovered = -1;
        if (flashing >= 0 && !SameItem(flashing)) ResetPulse();
        owned = next;
        int previousHeight = scroll.VisibleHeight;
        scroll.SetCount(owned.Count);
        if (previousHeight != scroll.VisibleHeight) hovered = -1;
        if (owned.Count == 0) pending.Clear();
        bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, scroll.VisibleHeight);
        arrow.gameObject.SetActive(scroll.CanScroll);
        int needed = InventoryScroll.Columns * scroll.Rows;
        content.sizeDelta = new Vector2(bar.rect.width, scroll.Rows * InventoryScroll.Pitch);
        while (slots.Count < needed)
        {
            int index = slots.Count;
            var slot = Instantiate(slotTemplate, content);
            var rect = (RectTransform)slot.transform;
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.anchoredPosition = new Vector2(37 + (index % InventoryScroll.Columns) * InventoryScroll.Pitch,
                -(index / InventoryScroll.Columns) * InventoryScroll.Pitch) + new Vector2(.5f, -.5f) * InventoryScroll.Slot;
            var hover = slot.gameObject.AddComponent<UIHoverHandler>();
            hover.Setup(() => hovered = index < owned.Count ? index : -1,
                () => { if (hovered == index) hovered = -1; });
            slots.Add(slot);
        }
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            slot.gameObject.SetActive(i < needed);
            if (i < owned.Count)
            {
                var (item, count) = owned[i];
                slot.Bind(item, DisplayNumber(item, count));
                slot.name = item.PurchaseKey;
            }
            else
            {
                slot.Bind(null, null);
                slot.SetVisibility(1f);
                slot.name = "Empty";
            }
        }
        bar.gameObject.SetActive(owned.Count > 0);
        PlaceRows();
    }

    private int? DisplayNumber(ItemData item, int count)
    {
        GameManager game = GameManager.Instance;
        if (item is TimeMachineItemData) return game.enemyController.WaveSkipCount;
        if (item is CoolingShieldItemData) return game.grid.Field.Soil.HasCoolingShield ? 1 : 0;
        if (item is PetBottleItemData)
        {
            var soil = game.grid.Field.Soil;
            int charges = 0;
            foreach (int tile in soil.PetBottleTiles)
                charges += soil.PetBottleBlockCount.TryGetValue(tile, out int value) ? Mathf.Max(1, value) : 1;
            return charges;
        }
        if (item is BugSprayItemData || item is AdrenalineItemData || item is SignPostItemData)
        {
            int days = 0;
            foreach (Mod mod in game.modManager.Mods)
            {
                if ((item is BugSprayItemData && mod.sourceTag == "BugSpray") ||
                    (item is AdrenalineItemData && mod.sourceTag == "Adrenaline_BreedTime") ||
                    (item is SignPostItemData && mod.IsSignPost))
                    days = Mathf.Max(days, mod.expireDay - game.stage - (wasNight ? 1 : 0));
            }
            return days;
        }
        return count > 1 ? count : (int?)null;
    }

    private void PlaceRows()
    {
        grain.anchoredPosition = Vector2.up * scroll.Offset;
        float top = InventoryScroll.Padding - scroll.Offset;
        content.anchoredPosition = new Vector2(0, InventoryScroll.ClipTop - top);
        for (int i = 0; i < owned.Count; i++)
        {
            float y = top + i / InventoryScroll.Columns * InventoryScroll.Pitch;
            float visible = Mathf.Min(y + InventoryScroll.Slot - InventoryScroll.ClipTop, scroll.VisibleHeight - y);
            slots[i].SetVisibility(Mathf.Lerp(.42f, 1, Mathf.InverseLerp(22, 80, visible)));
        }
    }

    private void UpdateArrow(float now)
    {
        // 흰 면은 반대로 향해도 두 스프라이트 모두 음영이 아래에 있다.
        arrow.sprite = scroll.Up ? arrowUpSprite : arrowSprite;
        float bob = 3.5f * Mathf.Sin(now * (2 * Mathf.PI / 1.4f));
        arrow.rectTransform.anchoredPosition = new Vector2(0, scroll.Up ? -24 + bob : -225 - bob);
        arrow.canvasRenderer.SetAlpha(scroll.ArrowAlpha);
        arrow.raycastTarget = !scroll.Moving;
    }

    private void UpdateActivation(float now)
    {
        if (flashing >= 0)
        {
            float t = (now - pulseStart) / PulseDuration;
            if (t < 0) return;
            if (t < 1)
            {
                slots[flashing].SetPulse(Mathf.Sin(Mathf.PI * Mathf.Pow(t, .7f)));
                return;
            }
            ResetPulse();
        }
        while (pending.Count > 0)
        {
            string key = pending.Dequeue();
            int index = owned.FindIndex(entry => entry.item.PurchaseKey == key);
            if (index < 0) continue;
            scroll.Reveal(index, now);
            flashing = index;
            pulseStart = now + (scroll.Moving ? InventoryScroll.Duration : 0);
            break;
        }
    }

    private void ResetPulse()
    {
        if (flashing >= 0) slots[flashing].SetPulse(0);
        flashing = -1;
    }

    // ───── 설명 ─────

    private void UpdateTooltip(float now)
    {
        if (!bubble) return;
        if (scroll.Moving || flashing >= 0)
        {
            if (shown >= 0) HideTooltip();
            return;
        }
        if (hovered >= 0 && hovered < owned.Count)
        {
            hideAfter = now + HoverGrace;
            if (shown != hovered) ShowTooltip(hovered);
        }
        else if (shown >= 0 && now >= hideAfter)
        {
            // 칸 사이 여백을 지나는 동안은 열어 둔다.
            HideTooltip();
        }
        if (shown < 0) return;
        bubble.Tick(now);
        // 처음 펼쳐질 때만 기다린다. 여러 칸을 연달아 지나도 설명은 바로 바뀐다.
        if (bubble.Expanded && !textVisible) SetTextVisible(true);
    }

    private void ShowTooltip(int index)
    {
        bool entering = !tooltip.gameObject.activeSelf;
        shown = index;
        if (entering)
        {
            tooltip.gameObject.SetActive(true);
            SetTextVisible(false);
        }
        var (item, count) = owned[index];

        if (tooltipName != null) tooltipName.text = count > 1 ? $"{item.LocalizedName} ×{count}" : item.LocalizedName;
        if (tooltipGrade != null) tooltipGrade.text = Loc.T("shop.badge.grade", ("grade", ShopBadge.GetGrade(item)));
        SetOptional(tooltipDescription, item.LocalizedDescription);
        SetOptional(tooltipTags, BuildTagText(item));

        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltip);
        PlaceTooltip((RectTransform)slots[index].transform, entering);
    }

    private void SetTextVisible(bool visible)
    {
        textVisible = visible;
        int limit = visible ? int.MaxValue : 0;
        if (tooltipName) tooltipName.maxVisibleCharacters = limit;
        if (tooltipGrade) tooltipGrade.maxVisibleCharacters = limit;
        if (tooltipDescription) tooltipDescription.maxVisibleCharacters = limit;
        if (tooltipTags) tooltipTags.maxVisibleCharacters = limit;
    }

    private static void SetOptional(TMP_Text text, string value)
    {
        if (text == null) return;
        text.text = value;
        text.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }

    /// <summary>태그(키워드)와 그 설명. 설명이 없는 태그는 이름만.</summary>
    private string BuildTagText(ItemData item)
    {
        if (item.Tags == null || item.Tags.Count == 0) return "";
        string nameColor = ColorUtility.ToHtmlStringRGB(tagNameColor);
        var sb = new StringBuilder();
        foreach (ItemTag tag in item.Tags)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append("<color=#").Append(nameColor).Append('>').Append(tag.ToDisplayName()).Append("</color>");
            string desc = tag.ToDescription();
            if (!string.IsNullOrEmpty(desc)) sb.Append(" - ").Append(desc);
        }
        return sb.ToString();
    }

    private void PlaceTooltip(RectTransform slot, bool entering)
    {
        // 설명창과 인벤토리는 같은 캔버스에 있다. 화면 가장자리에서도 꼬리는 슬롯을 가리킨다.
        var area = (RectTransform)tooltip.parent;
        Vector2 top = area.InverseTransformPoint(slot.TransformPoint(new Vector2(slot.rect.center.x, slot.rect.yMax)));
        Rect bounds = area.rect;
        float available = bounds.yMax - top.y - tooltipGap - screenMargin;
        float scale = Mathf.Clamp(Mathf.Min((bounds.width - 2 * screenMargin) / tooltip.rect.width,
            available / (tooltip.rect.height + InventoryTooltipBubble.TailHeight)), .01f, 1f);
        tooltip.localScale = new Vector3(scale, scale, 1);
        float x = Mathf.Clamp(top.x, bounds.xMin + screenMargin - tooltip.rect.xMin * scale,
            bounds.xMax - screenMargin - tooltip.rect.xMax * scale);
        float y = top.y + tooltipGap + InventoryTooltipBubble.TailHeight * scale;
        Vector2 anchorPoint = Rect.NormalizedToPoint(bounds, (tooltip.anchorMin + tooltip.anchorMax) * 0.5f);
        bubble.Aim(new Vector2(x, y) - anchorPoint, (top.x - x) / scale, tooltip.rect.height, entering);
    }

    private void HideTooltip()
    {
        shown = -1;
        if (tooltip != null) tooltip.gameObject.SetActive(false);
    }
}

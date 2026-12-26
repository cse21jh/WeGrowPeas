using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 플레이 화면 아래쪽에 이번 판에 산 아이템을 아이콘으로 늘어놓는 줄.
/// 아이콘에 마우스를 올리면 위쪽에 이름, 등급, 설명, 태그(키워드) 설명이 뜬다.
///
/// 정원 씬의 OwnedItemsCanvas(정렬 순서 6, 휴대폰과 팝업보다 위) 아래에 놓여 있다. 모양과 위치는 씬에서 고친다.
/// 정원 씬의 UICanvas는 시작 화면에서 넘어온 UICanvas와 겹쳐 실행 중에 지워지므로 거기에 두면 안 된다.
/// - <see cref="bar"/>: 아이콘이 늘어서는 줄. 산 아이템이 없으면 꺼진다.
/// - <see cref="slotTemplate"/>: 아이콘 칸 견본. 꺼 둔 채로 두면 아이템 수만큼 복제한다.
/// - <see cref="tooltip"/>: 마우스를 올린 칸 위에 뜨는 설명. 이 오브젝트(화면 전체) 기준으로 놓인다.
/// 튜토리얼에서는 숨긴다.
/// </summary>
public class OwnedItemsBar : MonoBehaviour
{
    [Header("줄")]
    [SerializeField] private RectTransform bar;
    [SerializeField] private OwnedItemSlot slotTemplate;

    [Header("설명")]
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipName;
    [SerializeField] private TMP_Text tooltipGrade;
    [SerializeField] private TMP_Text tooltipDescription;
    [SerializeField] private TMP_Text tooltipTags;
    [Tooltip("태그 이름 색. 설명은 tooltipTags의 글자색을 쓴다.")]
    [SerializeField] private Color tagNameColor = new Color(0.98f, 0.85f, 0.45f, 1f);
    [Tooltip("설명과 아이콘 사이 간격")]
    [SerializeField] private float tooltipGap = 10f;
    [Tooltip("설명이 화면 가장자리에서 떨어질 거리")]
    [SerializeField] private float screenMargin = 8f;

    private readonly List<OwnedItemSlot> slots = new List<OwnedItemSlot>();
    private int lastSignature = -1;
    private float nextCheck;
    private bool hidden;

    private void Awake()
    {
        if (slotTemplate != null) slotTemplate.gameObject.SetActive(false);
        if (bar != null) bar.gameObject.SetActive(false);
        HideTooltip();
    }

    private IEnumerator Start()
    {
        // 불러오기와 튜토리얼 설정은 GameManager.Start에서 끝난다
        yield return null;
        hidden = GameManager.Instance != null && GameManager.Instance.Tutorial != null;
        if (hidden)
        {
            if (bar != null) bar.gameObject.SetActive(false);
            yield break;
        }
        Refresh(force: true);
    }

    private void OnEnable()
    {
        GameEvents.OnShopBought += OnShopBought;
        GameEvents.OnDayStarted += OnDayStarted;
        Loc.LanguageChanged += OnLanguageChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnShopBought -= OnShopBought;
        GameEvents.OnDayStarted -= OnDayStarted;
        Loc.LanguageChanged -= OnLanguageChanged;
        HideTooltip();
    }

    private void OnShopBought(ItemData _) => Refresh(force: false);
    private void OnDayStarted() => Refresh(force: false);
    private void OnLanguageChanged() => Refresh(force: true);

    // 배치형 아이템은 고른 뒤에 결제된다. 이벤트를 놓쳐도 맞도록 가볍게 살핀다.
    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.5f;
        Refresh(force: false);
    }

    // ───── 갱신 ─────

    private void Refresh(bool force)
    {
        if (hidden || bar == null || slotTemplate == null) return;
        ShopManager shop = ShopManager.Instance;
        if (shop == null) return;

        List<(ItemData item, int count)> owned = shop.GetOwnedItems();
        int signature = 17;
        foreach (var (item, count) in owned) signature = signature * 31 + item.PurchaseKey.GetHashCode() * 7 + count;
        if (!force && signature == lastSignature) return;
        lastSignature = signature;

        HideTooltip();
        while (slots.Count < owned.Count)
            slots.Add(Instantiate(slotTemplate, slotTemplate.transform.parent));

        for (int i = 0; i < slots.Count; i++)
        {
            bool used = i < owned.Count;
            slots[i].gameObject.SetActive(used);
            if (!used) continue;

            var (item, count) = owned[i];
            slots[i].Bind(item, count);
            slots[i].name = item.PurchaseKey;
            slots[i].transform.SetSiblingIndex(slotTemplate.transform.GetSiblingIndex() + 1 + i);

            var hover = slots[i].GetComponent<UIHoverHandler>();
            if (hover == null) hover = slots[i].gameObject.AddComponent<UIHoverHandler>();
            var rect = (RectTransform)slots[i].transform;
            hover.Setup(() => ShowTooltip(item, count, rect), HideTooltip);
        }

        bar.gameObject.SetActive(owned.Count > 0);
    }

    // ───── 설명 ─────

    private void ShowTooltip(ItemData item, int count, RectTransform slot)
    {
        if (tooltip == null) return;

        if (tooltipName != null) tooltipName.text = count > 1 ? $"{item.LocalizedName} ×{count}" : item.LocalizedName;
        if (tooltipGrade != null) tooltipGrade.text = Loc.T("shop.badge.grade", ("grade", ShopBadge.GetGrade(item)));
        SetOptional(tooltipDescription, item.LocalizedDescription);
        SetOptional(tooltipTags, BuildTagText(item));

        tooltip.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltip);
        PlaceTooltip(slot);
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

    private void PlaceTooltip(RectTransform slot)
    {
        // 아이콘 바로 위 가운데. 화면 밖으로 나가지 않게 좌우를 맞춘다.
        var area = (RectTransform)tooltip.parent;
        Canvas canvas = area.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        Vector3[] corners = new Vector3[4];
        slot.GetWorldCorners(corners);
        Vector2 topCenter = RectTransformUtility.WorldToScreenPoint(cam, (corners[1] + corners[2]) * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, topCenter, cam, out Vector2 local);

        Rect bounds = area.rect;
        float half = tooltip.rect.width * tooltip.pivot.x;
        float otherHalf = tooltip.rect.width - half;
        local.x = Mathf.Clamp(local.x, bounds.xMin + half + screenMargin, bounds.xMax - otherHalf - screenMargin);
        local.y += tooltipGap;

        // 부모 기준 위치를 앵커 기준으로 바꾼다
        Vector2 anchorPoint = Rect.NormalizedToPoint(bounds, (tooltip.anchorMin + tooltip.anchorMax) * 0.5f);
        tooltip.anchoredPosition = local - anchorPoint;
    }

    private void HideTooltip()
    {
        if (tooltip != null) tooltip.gameObject.SetActive(false);
    }
}

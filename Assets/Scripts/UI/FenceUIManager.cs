using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FenceUIManager : MonoBehaviour
{
    public enum HoverTransition { PopAgain, Glide, Liquid }

    public static FenceUIManager Instance { get; private set; }

    [SerializeField] private FenceElementController[] fenceElements;
    [SerializeField] private bool isToggleOn;
    [Tooltip("다시 등장(Pop Again), 따라 이동(Glide), 움직임에 반응하며 이동(Liquid)")]
    [SerializeField] private HoverTransition hoverTransition = HoverTransition.Liquid;
    [Tooltip("Liquid 모드에서 이동과 주변 말풍선에 반응하는 정도")]
    [SerializeField, Range(0f, 1.5f)] private float rippleStrength = 1f;

    private readonly List<RectTransform> targets = new();
    private Canvas canvas;
    private PlantTraitPanel first;
    private PlantTraitPanel second;
    private Plant selected;
    private Plant previous;
    private bool compact;
    private int firstSide;

    internal IReadOnlyList<RectTransform> TraitDisplayPositions => targets;
    internal bool HasVisiblePlant => first.Visible || second.Visible;
    private Image gauge, gaugeSource;
    private Plant heldPlant;
    private Material gaugeMaterial;

    // The garden camera applies color grading. Draw the gauge on the same
    // canvas as the speech bubbles so their colors and stroke widths match.
    internal bool ShowHoldGauge(Plant plant, Image source)
    {
        if (!isActiveAndEnabled || !canvas || !canvas.enabled) return false;
        if (!gauge)
        {
            var shader = Resources.Load<Shader>("UI/PlantHoldGauge");
            if (!shader || !shader.isSupported) return false;
            gaugeMaterial = new Material(shader) { name = "Plant hold gauge" };
            gaugeMaterial.SetColor("_Outline", TraitBubbleGraphic.Outline);
            const float size = .75f;
            gaugeMaterial.SetFloat("_Thickness", TraitBubbleGraphic.OutlineWidth / size);
            gaugeMaterial.SetFloat("_Depth", TraitBubbleGraphic.ShadowDepth);
            gauge = new GameObject("Plant hold gauge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            gauge.gameObject.layer = gameObject.layer;
            gauge.rectTransform.SetParent(canvas.transform, false);
            gauge.rectTransform.sizeDelta = Vector2.one * (80 * size);
            gauge.raycastTarget = false;
            gauge.material = gaugeMaterial;
        }
        heldPlant = plant;
        gaugeSource = source;
        gauge.gameObject.SetActive(true);
        return true;
    }

    private void UpdateHoldGauge()
    {
        if (!gauge || !gauge.gameObject.activeSelf) return;
        var camera = Camera.main;
        if (!gaugeSource || !gaugeSource.gameObject.activeInHierarchy || !heldPlant || !camera)
        {
            gauge.gameObject.SetActive(false);
            gaugeSource = null;
            heldPlant = null;
            return;
        }
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3 screen = camera.WorldToScreenPoint(gaugeSource.transform.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,
            screen, uiCamera, out Vector2 center);
        gauge.rectTransform.localPosition = center;
        float scale = first.Plant == heldPlant ? first.Scale : second.Plant == heldPlant ? second.Scale : 1f;
        gauge.rectTransform.localScale = Vector3.one * scale;
        gaugeMaterial.SetFloat("_Progress", gaugeSource.fillAmount);
    }

    private void OnDestroy()
    {
        if (gaugeMaterial) Destroy(gaugeMaterial);
    }

    private void Awake()
    {
        Instance = this;
        canvas = GetComponent<Canvas>();
        // 원본에 말풍선을 붙이기 전에 두 번째 부모에 쓸 슬롯을 한 번만 복제한다.
        second = new PlantTraitPanel(transform, fenceElements, targets, true);
        first = new PlantTraitPanel(transform, fenceElements, targets, false);
    }

    private static bool CanShow(Plant plant) => plant != null && plant.isActiveAndEnabled && !plant.isDying;

    public void ToggleOn(int plantIndex, Plant plant)
    {
        if (selected != plant) previous = selected;
        selected = plant;
        SetFenceElements(plantIndex, plant);
    }

    public void ToggleOff(int plantIndex, Plant plant)
    {
        if (selected == plant)
        {
            selected = previous;
            previous = null;
        }
        else if (previous == plant) previous = null;
        HideFenceElements();
    }

    public void SetFenceElements(int plantIndex, Plant plant)
    {
        if (!CanShow(plant)) return;
        Present(plant);
    }

    public void HideFenceElements() => Present(null);

    private void Present(Plant hovered)
    {
        if (!CanShow(previous)) previous = null;
        if (!CanShow(selected))
        {
            selected = previous;
            previous = null;
        }

        // 부모를 둘 다 선택한 동안은 다른 식물을 지나가도 비교 대상을 유지한다.
        Plant a = isToggleOn ? previous ?? selected : null;
        Plant b = isToggleOn && previous != null ? selected : null;
        if (a == null) a = hovered;
        else if (b == null && hovered != a) b = hovered;

        // 한 부모만 남을 때 기존 패널이 제자리에서 원래 크기로 돌아가게 한다.
        if (a != null && a == second.Plant) (first, second) = (second, first);
        first.Show(a, a == hovered, hoverTransition);
        second.Show(b, b == hovered, hoverTransition);
    }

    public void RefreshCurseEffects()
    {
        first.RefreshFog();
        second.RefreshFog();
    }

    private void LateUpdate()
    {
        UpdateHoldGauge();
        if (!first.Active && !second.Active) return;
        // 녹화 중에는 고정 프레임 간격을, 플레이 중에는 게임 배속과 무관한 시간을 쓴다.
        float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        UpdatePanels(Input.mousePosition, dt);
    }

    internal void UpdatePanels(Vector2 screenPointer, float dt)
    {
        if ((first.HasTarget && !CanShow(first.Plant)) || (second.HasTarget && !CanShow(second.Plant)))
            HideFenceElements();

        var parent = (RectTransform)canvas.transform;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var grid = GameManager.Instance?.grid;
        bool hideTraits = (grid != null && grid.isDraggingShovel)
                          || (ClickRouter.Instance != null && ClickRouter.Instance.IsBlockedByUI);
        var camera = hideTraits ? null : Camera.main;
        bool showFirst = first.Project(camera, uiCamera, parent, dt);
        bool showSecond = second.Project(camera, uiCamera, parent, dt);
        var settings = DeviceSettings.Data;
        float strength = hoverTransition == HoverTransition.Liquid
            ? Mathf.Clamp(rippleStrength * settings.traitBubbleMotion, 0f, SettingsData.MaxTraitBubbleMotion)
            : 0f;
        Vector2 pointer = default;
        if (strength > 0f)
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPointer, uiCamera, out pointer);
        var bounds = parent.rect;
        var style = settings.traitBubbleStyle;
        if (style != TraitBubbleStyle.Rectangle && style != TraitBubbleStyle.Circle)
            style = TraitBubbleStyle.Separate;
        first.SetStyle(style);
        second.SetStyle(style);
        if (style != TraitBubbleStyle.Separate)
        {
            ArrangeCards(bounds, style, showFirst, showSecond, dt, pointer, strength);
            return;
        }
        // 아래쪽에서만 삽과 화면 전환(Tab) 버튼의 영역을 비운다. 두 패널은 같은 경계를 사용한다.
        float bottom = Mathf.Min(showFirst ? first.Anchor.y : bounds.yMax, showSecond ? second.Anchor.y : bounds.yMax);
        if (bottom < bounds.yMin + 176f) bounds.xMin += 78f;
        if (bottom < bounds.center.y + 48f) bounds.xMax -= 62f;

        if (!showFirst || !showSecond)
        {
            compact = false;
            firstSide = 0;
            if (showFirst) first.Arrange(bounds, 0, 1f, false, dt, pointer, strength);
            if (showSecond) second.Arrange(bounds, 0, 1f, false, dt, pointer, strength);
            return;
        }

        // 두 묶음이 원래 형태로 들어가는 배율을 계산한다. 경계에서는 배치가 튀지 않게 여유를 둔다.
        Vector2 delta = second.Anchor - first.Anchor;
        float fit = PlantTraitPanel.AvailableScale(first.Anchor, second.Anchor, bounds);
        compact = fit < (compact ? 0.88f : 0.82f);
        if (firstSide == 0 || Mathf.Abs(delta.x) > 8f) firstSide = delta.x < 0 ? 1 : -1;
        float scale = compact ? Mathf.Lerp(0.8f, 0.86f, fit) : Mathf.Min(1f, fit);
        int side = compact ? firstSide : 0;
        bool stacked = compact && Mathf.Abs(delta.x) < 42f;
        if (compact)
        {
            // 바깥 열을 두면 부모를 가릴 정도로 구석에 몰린 경우 두 묶음을 함께 안쪽으로 보낸다.
            float left = Mathf.Min(first.Anchor.x, second.Anchor.x);
            float right = Mathf.Max(first.Anchor.x, second.Anchor.x);
            float room = PlantTraitPanel.OuterWidth * scale - 10f;
            if (left - room < bounds.xMin) bounds.xMin = right + PlantRadius;
            else if (right + room > bounds.xMax) bounds.xMax = left - PlantRadius;
        }
        first.Arrange(bounds, side, scale, stacked, dt, pointer, strength);
        second.Arrange(bounds, -side, scale, stacked, dt, pointer, strength);
    }

    private const float PlantRadius = 34f;
    private const float CardGap = PlantRadius + 6f;
    private const float MinCardScale = 0.76f;

    private void ArrangeCards(Rect bounds, TraitBubbleStyle style, bool showFirst, bool showSecond,
        float dt, Vector2 pointer, float strength)
    {
        compact = false;
        if (!showFirst && !showSecond) return;
        Vector2 size = TraitCardGraphic.Size(style);
        bounds.yMax -= 62f;
        bounds.xMin += 4f;
        bounds.xMax -= 4f;
        bounds.yMin += 4f;
        float low = Mathf.Min(showFirst ? first.Anchor.y : bounds.yMax, showSecond ? second.Anchor.y : bounds.yMax);
        if (low - size.y * 0.5f < bounds.yMin + 75f) bounds.xMin += 75f;
        if (low - size.y * 0.5f < bounds.center.y - 32f) bounds.xMax -= 62f;

        // 한 포기일 때는 밭 바깥쪽에 띄워 옆 칸을 최대한 비운다.
        var panel = showFirst ? first : second;
        int side = panel.Anchor.x < bounds.center.x ? -1 : 1;
        float room = side < 0 ? panel.Anchor.x - bounds.xMin : bounds.xMax - panel.Anchor.x;
        if (room < CardGap + size.x * MinCardScale)
        {
            side = -side;
            room = bounds.width - room;
        }
        if (!showFirst || !showSecond)
        {
            firstSide = 0;
            float singleScale = Mathf.Clamp((room - CardGap) / size.x, MinCardScale, 1f);
            panel.ArrangeCard(CardCenter(panel.Anchor, bounds, size * singleScale, side), singleScale, dt, pointer, strength);
            return;
        }

        // 같은 열에서 두 번째 포기를 고르면 첫 말풍선의 방향을 유지한다.
        float dx = second.Anchor.x - first.Anchor.x;
        if (Mathf.Abs(dx) > 8f) firstSide = dx < 0 ? 1 : -1;
        else if (firstSide == 0) firstSide = side;
        var left = firstSide < 0 ? first : second;
        var right = firstSide < 0 ? second : first;
        float space = Mathf.Min(left.Anchor.x - bounds.xMin, bounds.xMax - right.Anchor.x);
        float scale = Mathf.Clamp((space - CardGap) / size.x, MinCardScale, 0.94f);
        size *= scale;
        left.ArrangeCard(CardCenter(left.Anchor, bounds, size, -1), scale, dt, pointer, strength);
        right.ArrangeCard(CardCenter(right.Anchor, bounds, size, 1), scale, dt, pointer, strength);
    }

    private static Vector2 CardCenter(Vector2 plant, Rect bounds, Vector2 size, int side)
    {
        Vector2 half = size * 0.5f;
        return new Vector2(
            Mathf.Clamp(plant.x + side * (CardGap + half.x), bounds.xMin + half.x, bounds.xMax - half.x),
            Mathf.Clamp(plant.y, bounds.yMin + half.y, bounds.yMax - half.y));
    }

    // 두 캔버스가 같은 기준 해상도를 쓴다. 양끝 말풍선 바깥에 버튼과 호버 확대 여백을 확보한다.
    internal Vector2 BreedButtonPosition(Vector2 point, Rect bounds, float width)
    {
        float gap = width * 0.5f + 7f;
        float left = point.x - PlantTraitPanel.HalfWidth;
        float right = point.x + PlantTraitPanel.HalfWidth;
        if (first.Visible && second.Visible)
        {
            left = Mathf.Min(Mathf.Min(first.Left, second.Left), Mathf.Min(first.Anchor.x, second.Anchor.x) - PlantRadius);
            right = Mathf.Max(Mathf.Max(first.Right, second.Right), Mathf.Max(first.Anchor.x, second.Anchor.x) + PlantRadius);
        }
        float rightLimit = bounds.xMax - (point.y < bounds.center.y ? 72f : 5f);
        float leftLimit = bounds.xMin + (point.y < bounds.yMin + 130f ? 78f : 5f);
        bool fitsRight = right + gap + width * 0.5f < rightLimit;
        bool fitsLeft = left - gap - width * 0.5f > leftLimit;
        bool useRight = !fitsLeft || (fitsRight && point.x >= (left + right) * 0.5f - 1f);
        point.x = useRight ? right + gap : left - gap;
        // 두 말풍선 사이로 버튼을 옮길 때는 식물이 차지하는 폭도 제외한다.
        if (first.Visible && second.Visible && (!fitsRight || !fitsLeft))
        {
            float innerRight = Mathf.Min(second.Left, second.Anchor.x - PlantRadius);
            float innerLeft = Mathf.Max(second.Right, second.Anchor.x + PlantRadius);
            if (!fitsRight && innerRight - Mathf.Max(first.Right, first.Anchor.x + PlantRadius) > gap * 2f)
                point.x = innerRight - gap;
            else if (!fitsLeft && Mathf.Min(first.Left, first.Anchor.x - PlantRadius) - innerLeft > gap * 2f)
                point.x = innerLeft + gap;
        }
        point.x = Mathf.Clamp(point.x, bounds.xMin + gap, bounds.xMax - gap);
        point.y = Mathf.Clamp(point.y, bounds.yMin + gap, bounds.yMax - 62f - gap);
        return point;
    }

    public void SetWaveHighlight(Wave wave)
    {
        int slot = wave.WaveType switch
        {
            WaveType.Drought => (int)TraitType.HeavyRain,
            WaveType.Heat => (int)TraitType.Cold,
            _ => (int)wave.WaveType
        };
        first.HighlightWave(slot, wave.WaveType);
        second.HighlightWave(slot, wave.WaveType);
    }

    public bool CheckFenceIsShowingMe(int gridNum) =>
        (first.Plant != null && first.Plant.gridIndex == gridNum) ||
        (second.Plant != null && second.Plant.gridIndex == gridNum);
}

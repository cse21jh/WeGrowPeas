using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>식물 한 개의 형질 여섯 개와 맛을 표시한다. 선택이 바뀌어도 같은 UI를 재사용한다.</summary>
internal sealed class PlantTraitPanel
{
    private const float Diameter = 44f;
    private const float RowSpacing = 49f;
    private const float HalfHeight = RowSpacing + Diameter / 2f;
    internal const float HalfWidth = 56f + Diameter / 2f;
    internal const float OuterWidth = 90f + 26f + Diameter / 2f;
    private const float TopBar = 62f;
    private const float Stagger = 0.05f;
    private const float PopDuration = 0.26f;
    private const float ExitDuration = 0.085f;
    private const float GlideDuration = 0.21f;
    private const float GapTolerance = 0.075f;
    private const float RectangleMotionScale = 0.5f;

    // 개별 표시에서는 맛 점수가 흰 말풍선 밖의 어두운 밭 위에 온다.
    private static readonly string CardMax = FenceElementController.SecondaryText($"/{TasteRules.Max}", 75);
    private static readonly string FieldMax = FenceElementController.SecondaryText($"/{TasteRules.Max}", 75, "#C4C0BC");

    // 식물의 왼쪽 꼬투리와 오른쪽 꼬투리를 위부터 한 줄씩 읽는다.
    private static readonly TraitType[] RectangleOrder =
    {
        TraitType.Wind,         TraitType.Cold,
        TraitType.Pest,         TraitType.HeavyRain,
        TraitType.NaturalDeath, TraitType.Flood
    };

    private readonly RectTransform root;
    private readonly CanvasGroup group;
    private readonly FenceElementController[] elements;
    private readonly TraitBubbleGraphic[] bubbles;
    private readonly Vector2[] layoutOffsets;
    private readonly float[] popScales;
    private readonly TraitBubbleMotion motion;
    private readonly TextMeshProUGUI taste;
    private readonly RectTransform tasteRoot;
    private readonly RectTransform tasteStar;
    private TraitCardGraphic card;
    private TraitBubbleStyle style;
    private Collider body;
    private bool entering;
    private float popTime;
    private float glideTime;
    private Vector2 glideFrom;
    private bool exiting;
    private float exitTime;
    private float exitScale;
    private float exitAlpha;
    private Vector2 inset;

    public Plant Plant { get; private set; }
    public bool HasTarget => !ReferenceEquals(Plant, null);
    public bool Visible => Plant != null && !exiting && group.alpha > 0f;
    public bool Active => root.gameObject.activeSelf;
    private bool Grouped => style != TraitBubbleStyle.Separate;
    internal float Scale => root.localScale.x;
    public Vector2 Anchor { get; private set; }
    public float Left { get; private set; }
    public float Right { get; private set; }

    public PlantTraitPanel(Transform parent, FenceElementController[] slots, List<RectTransform> targets, bool copy)
    {
        var obj = new GameObject(copy ? "SecondPlantTraits" : "PlantTraits", typeof(RectTransform), typeof(CanvasGroup));
        root = (RectTransform)obj.transform;
        root.SetParent(parent, false);
        group = obj.GetComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;
        obj.SetActive(false);

        elements = new FenceElementController[slots.Length];
        bubbles = new TraitBubbleGraphic[slots.Length];
        layoutOffsets = new Vector2[slots.Length];
        popScales = new float[slots.Length];
        motion = new TraitBubbleMotion(slots.Length);
        for (int i = 0; i < slots.Length; i++)
        {
            var element = copy ? Object.Instantiate(slots[i], root) : slots[i];
            elements[i] = element;
            var rect = (RectTransform)element.transform;
            if (!copy) rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.localScale = Vector3.one;
            rect.sizeDelta = Vector2.one * Diameter;
            targets.Add(rect);

            var bubble = element.gameObject.AddComponent<TraitBubbleGraphic>();
            bubble.color = new Color(1f, 1f, 1f, 0.78f);
            bubble.raycastTarget = false;
            bubbles[i] = bubble;
            // 씬에서는 숨긴 슬롯을 비활성 패널 아래로 옮긴 뒤에만 켠다.
            element.gameObject.SetActive(true);
        }

        tasteRoot = (RectTransform)new GameObject("Taste", typeof(RectTransform)).transform;
        tasteRoot.SetParent(root, false);
        taste = elements[0].CreateTasteLabel(tasteRoot, out tasteStar);
        PlaceTaste();
    }

    public void Show(Plant plant, bool refresh, FenceUIManager.HoverTransition transition)
    {
        if (ReferenceEquals(plant, Plant))
        {
            if (refresh && plant != null && !exiting) Bind();
            return;
        }

        bool glide = transition != FenceUIManager.HoverTransition.PopAgain;
        Plant = plant;
        body = plant != null ? plant.GetComponent<Collider>() : null;
        if (Active && group.alpha > 0f && (plant == null || !glide))
        {
            // 재등장 중에 대상을 여러 번 바꿔도 마지막 식물만 바인딩한다.
            if (!exiting)
            {
                exiting = true;
                exitTime = glide ? -GapTolerance : 0f;
                exitScale = root.localScale.x;
                exitAlpha = group.alpha;
            }
            return;
        }
        Begin(glide && Active && group.alpha > 0f);
    }

    private void Begin(bool glide)
    {
        exiting = false;
        root.gameObject.SetActive(Plant != null);
        if (Plant == null) return;
        entering = !glide;
        glideFrom = root.localPosition;
        glideTime = glide ? 0f : GlideDuration;
        if (!glide)
        {
            group.alpha = popTime = 0f;
            motion.Reset();
        }
        Bind();
    }

    private void Bind()
    {
        UpdateTaste();
        var traits = Plant.GetGeneticTrait();
        var faces = Plant.GetPairData_TraitFace();
        for (int i = 0; i < elements.Length; i++)
        {
            // 가뭄/더위가 목록 중간에 있어도 뒤의 형질이 누락되지 않도록 슬롯별로 찾는다.
            var trait = new GeneticTrait { traitType = TraitType.None };
            foreach (var candidate in traits)
            {
                if ((int)candidate.traitType != i) continue;
                trait = candidate;
                break;
            }
            elements[i].SetElement(Plant.Kind, trait, faces);
        }
        RefreshFog();
    }

    public void RefreshFog()
    {
        if (Plant == null || exiting) return;
        bool fogged = CurseManager.Instance != null && CurseManager.Instance.IsFogged(Plant.gridIndex);
        foreach (var element in elements) element.ShowResistance(Plant, fogged);
    }

    public void HighlightWave(int slot, WaveType wave)
    {
        for (int i = 0; i < elements.Length; i++)
            elements[i].SetLightActive(i == slot, wave);
    }

    public bool Project(Camera worldCamera, Camera uiCamera, RectTransform canvas, float dt)
    {
        if (exiting)
        {
            // 타일 사이의 짧은 빈틈을 지나갈 때는 현재 위치와 등장 순서를 잠시 보존한다.
            exitTime += dt;
            float fade = Mathf.SmoothStep(0f, 1f, exitTime / ExitDuration);
            group.alpha = exitAlpha * (1f - fade);
            root.localScale = Vector3.one * (exitScale * (1f - 0.32f * fade));
            if (fade < 1f && worldCamera != null) return false;
            Begin(false);
        }
        if (Plant == null) return false;
        if (worldCamera != null)
        {
            Vector3 screen = worldCamera.WorldToScreenPoint(body != null ? body.bounds.center : Plant.transform.position);
            if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, uiCamera, out var point)
                && canvas.rect.Contains(point))
            {
                Anchor = point;
                return true;
            }
        }
        motion.Reset();
        group.alpha = 0f;
        return false;
    }

    private static Vector2 Center(Vector2 point, Rect bounds, float scale, int side)
    {
        float left = (side < 0 ? OuterWidth : HalfWidth) * scale + 3f;
        float right = (side > 0 ? OuterWidth : HalfWidth) * scale + 3f;
        float height = HalfHeight * scale + 3f;
        return new Vector2(
            Mathf.Clamp(point.x, bounds.xMin + left, bounds.xMax - right),
            Mathf.Clamp(point.y, bounds.yMin + height, bounds.yMax - TopBar - height));
    }

    internal static float AvailableScale(Vector2 a, Vector2 b, Rect bounds)
    {
        // 화면 끝에서 두 묶음이 안쪽으로 밀리는 거리까지 고려한다.
        Vector2 gap = Center(a, bounds, 1f, 0) - Center(b, bounds, 1f, 0);
        return Mathf.Max(Mathf.Abs(gap.x) / (HalfWidth * 2f + 8f), Mathf.Abs(gap.y) / (HalfHeight * 2f + 8f));
    }

    internal void SetStyle(TraitBubbleStyle next)
    {
        if (style == next) return;
        style = next;
        if (Grouped && card == null)
        {
            card = new GameObject("Trait card", typeof(RectTransform), typeof(TraitCardGraphic)).GetComponent<TraitCardGraphic>();
            card.rectTransform.SetParent(root, false);
            card.rectTransform.SetAsFirstSibling();
            card.color = bubbles[0].color;
            card.raycastTarget = false;
        }
        if (card != null) card.gameObject.SetActive(Grouped);
        if (Grouped) card.rectTransform.sizeDelta = TraitCardGraphic.Size(style);
        foreach (var bubble in bubbles) bubble.enabled = !Grouped;

        PlaceTaste();
        if (Plant != null) UpdateTaste();
        motion.Reset();
        entering = true;
        glideTime = GlideDuration;
        inset = Vector2.zero;
    }

    private void UpdateTaste() => taste.text = $"{Plant.GetTaste()}<space=0.5>{(Grouped ? CardMax : FieldMax)}";

    private void PlaceTaste()
    {
        bool round = style == TraitBubbleStyle.Circle;
        tasteStar.anchoredPosition = round ? new Vector2(0f, 7f) : new Vector2(-12f, 0f);
        taste.rectTransform.anchoredPosition = round ? new Vector2(0f, -7f) : new Vector2(7.5f, 0f);
    }

    internal void ArrangeCard(Vector2 center, float scale, float dt, Vector2 pointer, float strength)
    {
        float t = entering ? 1f : 1f - Mathf.Exp(-19f * dt);
        entering = false;
        popTime += dt;
        var position = Vector2.Lerp(root.localPosition, center, t);
        root.localPosition = position;
        float size = Mathf.Lerp(root.localScale.x, scale, t);
        root.localScale = Vector3.one * size;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt / 0.065f);
        bool round = style == TraitBubbleStyle.Circle;
        card.rectTransform.localScale = Vector3.one * PopScale(popTime);
        float half = card.rectTransform.sizeDelta.x * size * 0.5f;
        Left = position.x - half;
        Right = position.x + half;

        for (int slot = 0; slot < bubbles.Length; slot++)
        {
            // 형질 인덱스를 보존해 웨이브 강조와 저항력은 원래 형질을 따라간다.
            int i = round ? slot : (int)RectangleOrder[slot];
            int column = slot % 2 == 0 ? -1 : 1;
            int row = 1 - slot / 2;
            layoutOffsets[i] = round
                ? new Vector2(column * (row == 0 ? 46f : 23f), row * 40f)
                : new Vector2(column * 23f, row * 42f + 12f);
            popScales[i] = PopScale(popTime - 0.045f - slot * 0.03f);
        }
        // 직사각형은 긴 변의 움직임이 눈에 띄어 테두리와 내용물의 진폭을 함께 줄인다.
        if (style == TraitBubbleStyle.Rectangle) strength *= RectangleMotionScale;
        if (strength > 0f) motion.Advance(position, size, layoutOffsets, popScales, pointer, dt);
        else motion.Reset();
        // 각 형질의 등장과 이동에서 생긴 흔들림을 모아 바깥 말풍선 하나에 전달한다.
        Vector2 stretch = Vector2.zero, ripple = Vector2.zero;
        for (int i = 0; i < bubbles.Length; i++)
        {
            var rect = bubbles[i].rectTransform;
            Vector2 wobble = motion.Sample(i, 1f, out var oval, out var wave);
            stretch += oval;
            ripple += wave;
            rect.anchoredPosition = layoutOffsets[i] + wobble * (0.35f * strength);
            rect.localScale = Vector3.one * popScales[i];
        }
        card.SetShape(style, Anchor - position, stretch / bubbles.Length, ripple / bubbles.Length, strength);
        tasteRoot.anchoredPosition = round ? Vector2.zero : new Vector2(0f, -64.5f);
        tasteRoot.localScale = Vector3.one * (round ? 1.05f : 1.2f) * PopScale(popTime - 0.1f);
    }

    // side가 0이면 식물을 감싸고, -1/+1이면 두 부모의 바깥쪽에 두 열을 배치한다.
    public void Arrange(Rect bounds, int side, float scale, bool stacked, float dt, Vector2 pointer, float strength)
    {
        float t = entering ? 1f : 1f - Mathf.Exp(-19f * dt);
        entering = false;
        float size = Mathf.Lerp(root.localScale.x, scale, t);
        var targetInset = Center(Anchor, bounds, size, side) - Anchor;
        inset = Vector2.Lerp(inset, targetInset, t);
        var center = Anchor + inset;
        popTime += dt;
        glideTime = Mathf.Min(GlideDuration, glideTime + dt);
        float remaining = 1f - glideTime / GlideDuration;
        var position = Vector2.Lerp(center, glideFrom, remaining * remaining * remaining);
        root.localPosition = position;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt / 0.065f);
        root.localScale = Vector3.one * size;

        Left = float.PositiveInfinity;
        Right = float.NegativeInfinity;
        float topInset = Mathf.Clamp(Anchor.y - center.y, 0f, 10f);
        for (int i = 0; i < bubbles.Length; i++)
        {
            int column = i % 2 == 0 ? -1 : 1;
            int row = 1 - i / 2;
            float targetX = side == 0
                ? column * (row == 0 ? 56f : 46f + (row > 0 ? topInset : 0f))
                : side * (row == 0 ? 90f : 82f) + column * 26f;
            var target = new Vector2(targetX, row * RowSpacing);
            Vector2 offset = Vector2.Lerp(layoutOffsets[i], target, t);
            if ((offset - target).sqrMagnitude < 0.001f) offset = target;
            layoutOffsets[i] = offset;
            popScales[i] = PopScale(popTime - i * Stagger);
        }

        if (strength > 0f) motion.Advance(position, size, layoutOffsets, popScales, pointer, dt);
        else motion.Reset();
        // 가까운 두 부모를 나란히 표시할 때는 간격에 맞춰 흔들림을 줄인다.
        if (side != 0) strength *= 0.55f;
        for (int i = 0; i < bubbles.Length; i++)
        {
            var rect = bubbles[i].rectTransform;
            float pop = popScales[i];
            Vector2 wobble = motion.Sample(i, strength, out var stretch, out var ripple);
            Vector2 offset = layoutOffsets[i] + wobble;
            rect.localScale = Vector3.one * pop;
            rect.anchoredPosition = offset + Vector2.up * (7f * (pop - 1f));
            bubbles[i].SetShape(Anchor - center - rect.anchoredPosition * size, stretch, ripple);
            Left = Mathf.Min(Left, position.x + (offset.x - Diameter / 2f) * size);
            Right = Mathf.Max(Right, position.x + (offset.x + Diameter / 2f) * size);
        }

        // 세로로 붙거나 화면 가장자리에 밀린 경우 맛 표시도 각 묶음 아래로 옮긴다.
        bool belowGroup = stacked || (side != 0 && Mathf.Abs(targetInset.x) > 3f);
        var tasteOffset = belowGroup ? new Vector2(side * 82f, -82f) : new Vector2(0f, -43f);
        if (belowGroup && center.y + tasteOffset.y * size < bounds.yMin + 10f)
            tasteOffset.y = 82f;
        tasteOffset.y = Mathf.Max(tasteOffset.y, (bounds.yMin + 10f - center.y) / size);
        tasteRoot.anchoredPosition = Vector2.Lerp(tasteRoot.anchoredPosition, tasteOffset, t);
        tasteRoot.localScale = Vector3.one * PopScale(popTime - 2f * Stagger);
    }

    private static float PopScale(float elapsed)
    {
        // 처음엔 빠르게 커졌다가 약 10% 넘겨 튄 뒤 원래 크기에 안착한다.
        if (elapsed <= 0f) return 0f;
        float x = Mathf.Clamp01(elapsed / PopDuration) - 1f;
        return 1f + x * x * (2.7f * x + 1.7f);
    }
}

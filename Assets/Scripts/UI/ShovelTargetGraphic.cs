using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>발밑 표시는 식물 뒤에, 파내기 문구는 HUD에서 삽 바로 아래에 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ShovelTargetGraphic : MaskableGraphic
{
    private const float Stagger = 0.09f;
    private const float PopDuration = 0.24f;
    private const float DegreesPerSecond = 50f;
    private const int DashCount = 16;
    private const int SegmentsPerDash = 8;
    private const int Segments = DashCount * SegmentsPerDash;
    private const float DiscRadius = 62f;
    private const float DashInner = DiscRadius + 5.5f;
    private const float DashOuter = DashInner + 10.5f;
    private const float Feather = 1.5f;
    private const float CoinSize = 14f;

    private RectTransform ground;
    private TextMeshProUGUI caption;
    private TextMeshProUGUI amount;
    private RectTransform coin;
    private int displayedGold = -1;
    private float refreshGoldIn;
    private Plant target;
    private float elapsed;
    private float angle;
    private float discScale;
    private float ringScale;

    internal static ShovelTargetGraphic Create(RectTransform shovel, TMP_FontAsset font, Material outline, Sprite coinSprite)
    {
        var world = new GameObject("Shovel Ground", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        world.renderMode = RenderMode.WorldSpace;
        world.sortingLayerName = "Shadow";
        world.sortingOrder = 10;
        var graphic = new GameObject("Dig Ring", typeof(RectTransform), typeof(ShovelTargetGraphic))
            .GetComponent<ShovelTargetGraphic>();
        graphic.ground = (RectTransform)world.transform;
        graphic.ground.sizeDelta = Vector2.one * 180f;
        graphic.rectTransform.SetParent(graphic.ground, false);
        graphic.rectTransform.sizeDelta = graphic.ground.sizeDelta;
        graphic.raycastTarget = false;

        var title = CreateText("Dig Caption", shovel.parent, font, outline, 14f);
        title.rectTransform.SetSiblingIndex(shovel.GetSiblingIndex());
        title.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -6f);
        graphic.caption = title;

        // 예상 수입도 문구와 함께 회전하고 같은 타이밍으로 팝업한다.
        var amount = CreateText("Dig Amount", title.transform, font, outline, title.fontSize * 0.6f);
        amount.color = new Color32(255, 224, 105, 255);
        amount.rectTransform.anchoredPosition = new Vector2(-CoinSize * 0.5f, -12.5f);
        graphic.amount = amount;
        var icon = new GameObject("Dig Coin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.rectTransform.SetParent(amount.transform, false);
        icon.rectTransform.sizeDelta = Vector2.one * CoinSize;
        icon.sprite = coinSprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        graphic.coin = icon.rectTransform;
        return graphic;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, Material outline, float size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(96f, 24f);
        label.font = font;
        label.fontSharedMaterial = outline;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private void UpdateGold(PlantState plant)
    {
        int gold = plant.Field?.PreviewShovelGold(plant) ?? plant.GetSellingPrice();
        if (gold == displayedGold) return;
        displayedGold = gold;
        amount.gameObject.SetActive(gold > 0);
        if (gold <= 0) return;
        amount.text = gold.ToString();
        coin.anchoredPosition = Vector2.right * ((amount.preferredWidth + CoinSize) * 0.5f);
    }

    internal void Show(Plant plant, Bounds bounds, Camera camera, Camera uiCamera)
    {
        if (target != plant)
        {
            target = plant;
            elapsed = 0f;
            refreshGoldIn = 0f;
            ground.gameObject.SetActive(true);
            caption.gameObject.SetActive(true);
            caption.text = Loc.T("game.hud.dig_up");
        }

        float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        // 대상이 바뀌면 즉시, 같은 식물의 판매가 변동은 짧은 주기로 확인한다.
        refreshGoldIn -= dt;
        if (refreshGoldIn <= 0f)
        {
            UpdateGold(plant.State);
            refreshGoldIn = 0.15f;
        }
        if (elapsed < 2f * Stagger + PopDuration)
        {
            elapsed += dt;
            discScale = Pop(elapsed);
            ringScale = Pop(elapsed - Stagger);
            caption.rectTransform.localScale = Vector3.one * Pop(elapsed - 2f * Stagger);
            SetVerticesDirty();
        }

        float radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.y) + 0.04f, 0.55f, 0.73f);
        ground.position = bounds.center + Vector3.down * 0.09f;
        ground.localScale = Vector3.one * (radius / DiscRadius);
        angle = Mathf.Repeat(angle - DegreesPerSecond * dt, 360f);
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

        var screenPoint = camera.WorldToScreenPoint(ground.position + Vector3.down * (radius * 0.9f));
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)caption.rectTransform.parent, screenPoint, uiCamera, out var point))
            caption.rectTransform.anchoredPosition = point;
    }

    internal void Hide()
    {
        if (!ground.gameObject.activeSelf) return;
        target = null;
        ground.gameObject.SetActive(false);
        caption.gameObject.SetActive(false);
    }

    internal void Dispose()
    {
        if (caption != null) Destroy(caption.gameObject);
        Destroy(ground.gameObject);
    }

    private static float Pop(float time)
    {
        if (time <= 0f) return 0f;
        float t = Mathf.Clamp01(time / PopDuration) - 1f;
        return 1f + t * t * (2.7f * t + 1.7f);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Color32 red = new(255, 34, 29, 120);
        Color32 dash = new(red.r, red.g, red.b, 180);
        Color32 clear = new(red.r, red.g, red.b, 0);
        float step = 2f * Mathf.PI / Segments;
        float radius = DiscRadius * discScale;
        Vector2 a = Vector2.right;
        for (int i = 0; i < Segments; i++)
        {
            float radians = (i + 1) * step;
            Vector2 b = new(Mathf.Cos(radians), Mathf.Sin(radians));
            Band(mesh, a, b, 0f, radius - discScale, red, red);
            Band(mesh, a, b, radius - discScale, radius, red, clear);
            if (ringScale > 0f && i % SegmentsPerDash < 5)
            {
                // 회전할 때 경계가 깜빡이지 않도록 점선 양쪽의 불투명도를 낮춘다.
                Vector2 u = a * ringScale, v = b * ringScale;
                Band(mesh, u, v, DashInner, DashInner + Feather, clear, dash);
                Band(mesh, u, v, DashInner + Feather, DashOuter - Feather, dash, dash);
                Band(mesh, u, v, DashOuter - Feather, DashOuter, dash, clear);
            }
            a = b;
        }
    }

    private static void Band(VertexHelper mesh, Vector2 a, Vector2 b, float inner, float outer,
        Color32 inside, Color32 outside)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(a * inner, inside, Vector2.zero);
        mesh.AddVert(b * inner, inside, Vector2.zero);
        mesh.AddVert(b * outer, outside, Vector2.zero);
        mesh.AddVert(a * outer, outside, Vector2.zero);
        if (inner > 0f) mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}

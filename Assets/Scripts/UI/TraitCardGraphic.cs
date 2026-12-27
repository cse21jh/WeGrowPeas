using UnityEngine;
using UnityEngine.UI;

/// <summary>한 식물의 여섯 형질과 맛을 담는 말풍선. 꼬리와 몸통은 같은 반투명 면이다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TraitCardGraphic : MaskableGraphic
{
    private const int Segments = 160;
    private const float Corner = 15f;
    private const float Tail = 12f;
    private bool circle;
    private float angle;
    private Vector2 stretch, ripple;
    private readonly Vector2[] contour = new Vector2[Segments];

    internal static Vector2 Size(TraitBubbleStyle style) =>
        style == TraitBubbleStyle.Circle ? new Vector2(144, 144) : new Vector2(104, 162);

    internal void SetShape(TraitBubbleStyle style, Vector2 toPlant, Vector2 oval, Vector2 wave, float strength)
    {
        bool round = style == TraitBubbleStyle.Circle;
        float next = Mathf.Atan2(toPlant.y, toPlant.x);
        // 빠른 이동도 설정한 만큼 줄어들도록 감쇠 후 배율을 적용한다.
        float amplitude = oval.magnitude + wave.magnitude;
        float gain = 5f * strength / Mathf.Sqrt(0.04f * 0.04f + amplitude * amplitude);
        if (gain * amplitude > 6f) gain = 6f / amplitude;
        oval *= gain;
        wave *= gain;
        if (circle == round && Mathf.Approximately(angle, next) && stretch == oval && ripple == wave) return;
        circle = round;
        angle = next;
        stretch = oval;
        ripple = wave;
        SetVerticesDirty();
    }

    // 광선이 직선 가장자리 대신 둥근 모서리를 지날 때만 원과의 교점을 구한다.
    private static float BoxRadius(Vector2 direction, Vector2 half)
    {
        var d = new Vector2(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
        float distance = Mathf.Min(half.x / Mathf.Max(0.0001f, d.x), half.y / Mathf.Max(0.0001f, d.y));
        Vector2 corner = half - Vector2.one * Corner;
        if (distance * d.x <= corner.x || distance * d.y <= corner.y) return distance;
        float projection = Vector2.Dot(d, corner);
        return projection + Mathf.Sqrt(Mathf.Max(0f, Corner * Corner - corner.sqrMagnitude + projection * projection));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var half = rectTransform.rect.size * 0.5f;
        float aa = Mathf.Clamp(1f / canvas.scaleFactor, 0.3f, 1.2f);
        Color32 fill = color;
        mesh.AddVert(Vector3.zero, fill, Vector2.zero);
        for (int i = 0; i < Segments; i++)
        {
            float a = angle + i * (2f * Mathf.PI / Segments);
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float radius = circle ? half.x : BoxRadius(dir, half);
            int step = Mathf.Min(i, Segments - i);
            float tip = step switch { 0 => 1f, 1 => 0.91f, 2 => 0.64f, 3 => 0.34f, 4 => 0.1f, _ => 0f };
            float displacement = TraitBubbleGraphic.Deformation(dir, stretch, ripple);
            // 하단의 맛 점수와 유전자 아이콘 쪽으로는 덜 오므린다.
            if (displacement < 0f && dir.y < 0f) displacement *= 1f - 0.65f * dir.y * dir.y;
            contour[i] = dir * (radius + displacement + Tail * tip);
        }

        // 양옆 선분을 같은 거리만큼 안쪽으로 평행 이동한 교점을 사용한다.
        // 중심 방향으로 줄이면 직사각형의 모서리 부근과 꼬리에서 선이 얇아진다.
        Vector2 previous = Normal(contour[Segments - 1], contour[0]);
        for (int i = 0; i < Segments; i++)
        {
            Vector2 point = contour[i];
            Vector2 next = Normal(point, contour[(i + 1) % Segments]);
            Vector2 miter = (previous + next) / (1f + Vector2.Dot(previous, next));
            float depth = Mathf.Max(0f, -point.normalized.y) * 3.5f;
            TraitBubbleGraphic.AddEdge(mesh, point, miter, depth, aa, fill);
            previous = next;
        }
        TraitBubbleGraphic.ConnectRings(mesh, 0, Segments, TraitBubbleGraphic.Rings);
    }

    private static Vector2 Normal(Vector2 a, Vector2 b) => new Vector2(b.y - a.y, a.x - b.x).normalized;
}

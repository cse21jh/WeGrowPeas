using UnityEngine;
using UnityEngine.UI;

/// <summary>원과 꼬리를 한 면으로 그려 반투명한 경계가 겹치지 않게 한다.</summary>
public sealed class TraitBubbleGraphic : MaskableGraphic
{
    private const int Segments = 96;
    internal const int Rings = 6;
    internal const float OutlineWidth = 2.1f;
    internal const float ShadowDepth = 0.12f;
    // 교배 버튼의 Base_wood 스프라이트 외곽선과 같은 색.
    internal static readonly Color32 Outline = new(37, 18, 16, 255);
    private float angle;
    private Vector2 stretch;
    private Vector2 ripple;

    public void SetShape(Vector2 direction, Vector2 oval, Vector2 wave)
    {
        float next = Mathf.Atan2(direction.y, direction.x);
        if (Mathf.Approximately(angle, next) && stretch == oval && ripple == wave) return;
        angle = next;
        stretch = oval;
        ripple = wave;
        SetVerticesDirty();
    }

    // 두 갈래의 늘어남과 세 갈래의 잔물결을 외곽선에만 적용한다.
    internal static float Deformation(Vector2 dir, Vector2 stretch, Vector2 ripple)
    {
        float cos2 = dir.x * dir.x - dir.y * dir.y;
        float sin2 = 2f * dir.x * dir.y;
        return stretch.x * cos2 + stretch.y * sin2
            + ripple.x * (cos2 * dir.x - sin2 * dir.y) + ripple.y * (sin2 * dir.x + cos2 * dir.y);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * 0.5f;
        float feather = Mathf.Clamp(1f / canvas.scaleFactor, 0.25f, 1f);
        Color32 fill = color;
        mesh.AddVert(Vector3.zero, fill, Vector2.zero);
        for (int i = 0; i < Segments; i++)
        {
            float a = angle + i * (2f * Mathf.PI / Segments);
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
            // 꼬리 끝은 둥글게, 양옆은 원에 자연스럽게 이어지도록 한다.
            int distance = Mathf.Min(i, Segments - i);
            float tail = distance switch { 0 => 5.8f, 1 => 5.25f, 2 => 3.7f, 3 => 2.1f, 4 => 0.65f, _ => 0f };
            float shape = Deformation(dir, stretch, ripple);
            // 아래쪽 유전자 아이콘과 위아래 말풍선 사이의 여백을 지키면서 부드럽게 변형을 제한한다.
            float limit = shape < 0f ? 0.14f + 0.085f * Mathf.Min(dir.y, 0f) : 0.185f - 0.08f * dir.y * dir.y;
            float deformation = shape * limit / Mathf.Sqrt(limit * limit + shape * shape);
            // 굵어진 선이 아래쪽 유전자 아이콘을 덮지 않도록 일부는 바깥으로 그린다.
            float edgeRadius = radius * (1f + deformation) + tail + 0.5f;
            float depth = Mathf.Max(0f, -dir.y) * edgeRadius * ShadowDepth;
            AddEdge(mesh, dir * edgeRadius, dir, depth, feather, fill);
        }
        ConnectRings(mesh, 0, Segments, Rings);
    }

    // 여러 형질을 모은 말풍선에도 같은 그림자와 외곽선을 사용한다.
    internal static void AddEdge(VertexHelper mesh, Vector3 outer, Vector3 normal, float depth, float feather, Color32 fill)
    {
        Vector3 inner = outer - normal * OutlineWidth;
        Color32 bottom = depth > 0f ? new Color32(231, 210, 194, fill.a) : fill;
        Color32 clear = Outline;
        clear.a = 0;
        mesh.AddVert(inner - normal * (depth + feather), fill, Vector2.zero);
        mesh.AddVert(inner - normal * depth, bottom, Vector2.zero);
        mesh.AddVert(inner, bottom, Vector2.zero);
        mesh.AddVert(inner + normal * feather, Outline, Vector2.zero);
        mesh.AddVert(outer, Outline, Vector2.zero);
        mesh.AddVert(outer + normal * feather, clear, Vector2.zero);
    }

    internal static void ConnectRings(VertexHelper mesh, int center, int segments, int rings)
    {
        for (int i = 0; i < segments; i++)
        {
            int a = center + 1 + rings * i;
            int b = center + 1 + rings * ((i + 1) % segments);
            mesh.AddTriangle(center, b, a);
            for (int ring = 1; ring < rings; ring++, a++, b++)
            {
                mesh.AddTriangle(a, b, b + 1);
                mesh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}

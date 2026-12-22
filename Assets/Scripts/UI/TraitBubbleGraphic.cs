using UnityEngine;
using UnityEngine.UI;

/// <summary>원과 꼬리를 한 면으로 그려 반투명한 경계가 겹치지 않게 한다.</summary>
public sealed class TraitBubbleGraphic : MaskableGraphic
{
    private const int Segments = 96;
    private const int Rings = 6;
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

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * 0.5f;
        float feather = Mathf.Clamp(1f / canvas.scaleFactor, 0.25f, 1f);
        Color32 fill = color;
        Color32 shade = new(231, 210, 194, fill.a);
        Color32 edge = Outline;
        edge.a = 0;
        mesh.AddVert(Vector3.zero, fill, Vector2.zero);
        for (int i = 0; i < Segments; i++)
        {
            float a = angle + i * (2f * Mathf.PI / Segments);
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
            // 꼬리 끝은 둥글게, 양옆은 원에 자연스럽게 이어지도록 한다.
            int distance = Mathf.Min(i, Segments - i);
            float tail = distance switch { 0 => 5.8f, 1 => 5.25f, 2 => 3.7f, 3 => 2.1f, 4 => 0.65f, _ => 0f };
            // 두 갈래의 늘어남과 세 갈래의 잔물결을 외곽선에만 적용한다. 글자와 아이콘은 변형하지 않는다.
            float cos2 = dir.x * dir.x - dir.y * dir.y;
            float sin2 = 2f * dir.x * dir.y;
            float shape = stretch.x * cos2 + stretch.y * sin2
                + ripple.x * (cos2 * dir.x - sin2 * dir.y) + ripple.y * (sin2 * dir.x + cos2 * dir.y);
            // 아래쪽 유전자 아이콘과 위아래 말풍선 사이의 여백을 지키면서 부드럽게 변형을 제한한다.
            float limit = shape < 0f ? 0.14f + 0.085f * Mathf.Min(dir.y, 0f) : 0.185f - 0.08f * dir.y * dir.y;
            float deformation = shape * limit / Mathf.Sqrt(limit * limit + shape * shape);
            // 굵어진 선이 아래쪽 유전자 아이콘을 덮지 않도록 일부는 바깥으로 그린다.
            float edgeRadius = radius * (1f + deformation) + tail + 0.5f;
            float inner = edgeRadius - OutlineWidth;
            float depth = Mathf.Max(0f, -dir.y) * edgeRadius * ShadowDepth;
            Color32 bottom = depth > 0f ? shade : fill;
            mesh.AddVert(dir * (inner - depth - feather), fill, Vector2.zero);
            mesh.AddVert(dir * (inner - depth), bottom, Vector2.zero);
            mesh.AddVert(dir * inner, bottom, Vector2.zero);
            mesh.AddVert(dir * (inner + feather), Outline, Vector2.zero);
            mesh.AddVert(dir * edgeRadius, Outline, Vector2.zero);
            mesh.AddVert(dir * (edgeRadius + feather), edge, Vector2.zero);
        }

        for (int i = 0; i < Segments; i++)
        {
            int a = 1 + Rings * i;
            int b = 1 + Rings * ((i + 1) % Segments);
            mesh.AddTriangle(0, b, a);
            for (int ring = 1; ring < Rings; ring++, a++, b++)
            {
                mesh.AddTriangle(a, b, b + 1);
                mesh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}

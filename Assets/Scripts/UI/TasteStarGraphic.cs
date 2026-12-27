using UnityEngine;
using UnityEngine.UI;

/// <summary>맛 점수 옆의 네 갈래 별. 네 개의 곡선과 주황색 테두리를 직접 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TasteStarGraphic : MaskableGraphic
{
    private const int Steps = 10;
    private const float HalfTipAngle = 84f * Mathf.Deg2Rad;
    private static readonly Color32 Yellow = new(255, 218, 32, 255);
    private static readonly Color32 Orange = new(232, 112, 14, 255);
    private static readonly Color32 Shadow = new(255, 165, 19, 255);
    private static readonly Color32 Highlight = new(255, 251, 190, 255);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
        if (radius <= 0f) return;
        float stroke = radius * 0.18f;
        float rounding = radius * 0.08f;
        float arm = radius - stroke - rounding;
        float feather = Mathf.Min(1f / canvas.scaleFactor, stroke * 0.75f);
        var clear = Orange;
        clear.a = 0;
        mesh.AddVert(Vector3.zero, Yellow, Vector2.zero);

        float cos = Mathf.Cos(HalfTipAngle), sin = Mathf.Sin(HalfTipAngle);
        Vector2 axis = Vector2.right;
        for (int side = 0; side < 4; side++)
        {
            Vector2 next = Vector2.Perpendicular(axis);
            // 끝을 원호로 감싸고, 양 끝의 접선이 만나는 점을 옆면 곡선의 제어점으로 쓴다.
            for (int i = 0; i <= Steps; i++)
            {
                float angle = HalfTipAngle * (2f * i / Steps - 1f);
                Vector2 normal = axis * Mathf.Cos(angle) + next * Mathf.Sin(angle);
                AddStroke(axis * arm + normal * rounding, normal);
            }

            Vector2 start = axis * arm + (axis * cos + next * sin) * rounding;
            Vector2 end = next * arm + (next * cos + axis * sin) * rounding;
            Vector2 control = (axis + next) * ((arm * cos + rounding) / (cos + sin));
            for (int i = 1; i < Steps; i++)
            {
                float t = i / (float)Steps;
                Vector2 a = Vector2.Lerp(start, control, t);
                Vector2 b = Vector2.Lerp(control, end, t);
                AddStroke(Vector2.Lerp(a, b, t), Vector2.Perpendicular(a - b).normalized);
            }
            axis = next;
        }
        TraitBubbleGraphic.ConnectRings(mesh, 0, 8 * Steps, 6);
        AddHighlight(mesh, radius, feather);

        void AddStroke(Vector2 point, Vector2 normal)
        {
            // 아래와 오른쪽에만 한 단계의 짙은 노란색을 남긴다.
            Vector2 ray = point.normalized;
            float depth = 0.28f * Mathf.Max(0f, 0.4f * point.x - 0.92f * point.y);
            Color32 rim = depth > 0f ? Shadow : Yellow;
            mesh.AddVert(point - ray * (depth + Mathf.Min(feather, depth)), Yellow, Vector2.zero);
            mesh.AddVert(point - ray * depth, rim, Vector2.zero);
            mesh.AddVert(point, rim, Vector2.zero);
            mesh.AddVert(point + normal * feather, Orange, Vector2.zero);
            mesh.AddVert(point + normal * stroke, Orange, Vector2.zero);
            mesh.AddVert(point + normal * (stroke + feather), clear, Vector2.zero);
        }
    }

    private static void AddHighlight(VertexHelper mesh, float radius, float feather)
    {
        const int segments = 20;
        int center = mesh.currentVertCount;
        Vector2 origin = new Vector2(-0.13f, 0.18f) * radius;
        var clear = Highlight;
        clear.a = 0;
        mesh.AddVert(origin, Highlight, Vector2.zero);
        for (int i = 0; i < segments; i++)
        {
            float angle = i * (Mathf.PI * 2f / segments);
            float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
            Vector2 point = origin + new Vector2(x * 0.125f - y * 0.055f, x * 0.125f + y * 0.055f) * radius;
            Vector2 normal = new Vector2(x - y, x + y).normalized;
            mesh.AddVert(point, Highlight, Vector2.zero);
            mesh.AddVert(point + normal * feather, clear, Vector2.zero);
        }
        TraitBubbleGraphic.ConnectRings(mesh, center, segments, 2);
    }
}

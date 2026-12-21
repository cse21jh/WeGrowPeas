using UnityEngine;

/// <summary>두 식물의 말풍선이 커서가 향하는 칸을 비우고 서로 밀어내도록 한다. 좌표는 모두 캔버스 기준이다.</summary>
internal sealed class TraitBubbleClearance
{
    private const float CursorRadius = 26f;
    private const float NextCell = 60f;
    private const float LookAheadSeconds = 0.065f;
    private const float MaxLead = 24f;

    private struct Slot
    {
        public PlantTraitPanel panel;
        public TraitBubbleGraphic bubble;
        public Vector2 home, point, shift, stretch, ripple, path;
        public float scale, radius, reach;
    }

    private readonly Slot[] slots;
    private int count;
    private Vector2 cursor;
    private Vector2 lead;

    public TraitBubbleClearance(int capacity) => slots = new Slot[capacity];

    public void Begin(Vector2 pointer, float dt)
    {
        Vector2 travel = pointer - cursor;
        // 새로 나타나거나 포인터가 순간 이동할 때는 이전 경로를 이어 쓰지 않는다.
        lead = count > 0 && dt > 0f && travel.sqrMagnitude < 100f * 100f
            ? Vector2.ClampMagnitude(travel * (LookAheadSeconds / dt), MaxLead)
            : Vector2.zero;
        cursor = pointer;
        count = 0;
    }

    public void Add(PlantTraitPanel panel, TraitBubbleGraphic bubble, Vector2 origin, float scale,
        float radius, Vector2 stretch, Vector2 ripple)
    {
        ref Slot s = ref slots[count++];
        if (s.bubble != bubble || radius < 1f) s.shift = Vector2.zero;
        s.panel = panel;
        s.bubble = bubble;
        s.home = origin + bubble.rectTransform.anchoredPosition * scale;
        s.radius = radius;
        s.scale = scale;
        s.stretch = stretch;
        s.ripple = ripple;
        // 식물의 가장자리로 향하기 시작하면 커서가 도착하기 전에 다음 칸까지 길을 연다.
        Vector2 fromPlant = cursor - panel.Anchor;
        float distance = fromPlant.magnitude;
        s.path = fromPlant.normalized * Mathf.Max(0f, NextCell - distance);
        s.reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 24f, distance));
    }

    private static void MakeRoom(ref Slot s, Vector2 start, Vector2 path, float gap)
    {
        Vector2 delta = s.point - start;
        if (path.sqrMagnitude > 0.001f)
            delta -= path * Mathf.Clamp01(Vector2.Dot(delta, path) / path.sqrMagnitude);
        if (delta.sqrMagnitude >= gap * gap) return;

        // 정면 충돌은 진행 방향의 옆으로 보낸다. 이미 비키는 쪽을 유지해 방향 반전을 막는다.
        float length = delta.magnitude;
        Vector2 normal = length > 0.01f ? delta / length : (s.home - s.panel.Anchor).normalized;
        if (length < 5f && path.sqrMagnitude > 1f)
        {
            Vector2 side = Vector2.Perpendicular(path).normalized;
            float cross = Vector2.Dot(delta, side);
            if (Mathf.Abs(cross) < 1f) cross = -side.y;
            if (cross < 0f) side = -side;
            normal = (side + path.normalized * 0.55f).normalized;
        }
        s.point += normal * (gap - length);
    }

    public void Resolve(Rect bounds, float dt)
    {
        float push = 1f - Mathf.Exp(-52f * dt);
        float release = 1f - (1f - Mathf.Exp(-10f * dt)) / Mathf.Max(push, 0.0001f);
        // 배치가 바뀌어도 이전 회피 위치가 식물 반대편에 갇히지 않도록
        // 다음 충돌 계산은 새 자리의 말풍선 반경 안에서 시작한다.
        for (int i = 0; i < count; i++)
        {
            ref Slot s = ref slots[i];
            s.point = s.home + Vector2.ClampMagnitude(s.shift * release, s.radius);
        }

        // 비켜난 자리에 다른 말풍선이 있으면 나누어 이동한다. 기본 등장 애니메이션은 그대로 둔다.
        for (int pass = 0; pass < 4; pass++)
        for (int i = 0; i < count; i++)
        {
            ref Slot s = ref slots[i];
            if (s.radius < 1f) continue;
            float gap = CursorRadius + s.radius;
            if (s.reach > 0f && s.path.sqrMagnitude > 0.01f)
                MakeRoom(ref s, cursor, s.path, gap * s.reach);
            MakeRoom(ref s, cursor, lead, gap);
            for (int j = i + 1; j < count; j++)
            {
                ref Slot other = ref slots[j];
                if (other.radius < 1f || (s.point == s.home && other.point == other.home)) continue;
                Vector2 separation = s.point - other.point;
                float min = s.radius + other.radius + 2f;
                if (separation.sqrMagnitude >= min * min) continue;
                Vector2 correction = separation.normalized * ((min - separation.magnitude) * 0.5f);
                s.point += correction;
                other.point -= correction;
            }
            if (s.point == s.home) continue;
            // 비켜난 말풍선이 선택한 식물이나 별 옆 맛 수치를 가리지 않도록 한다.
            MakeRoom(ref s, s.panel.Anchor, Vector2.zero, s.radius + 23f);
            Vector2 halfLabel = Vector2.right * (12f * s.scale);
            MakeRoom(ref s, s.panel.TastePosition - halfLabel, halfLabel * 2f, s.radius + 9f * s.scale);
            float margin = s.radius + 3f;
            s.point.x = Mathf.Clamp(s.point.x, bounds.xMin + margin, bounds.xMax - margin);
            s.point.y = Mathf.Clamp(s.point.y, bounds.yMin + margin, bounds.yMax - PlantTraitPanel.TopBar - margin);
        }

        for (int i = 0; i < count; i++)
        {
            ref Slot s = ref slots[i];
            s.shift = Vector2.Lerp(s.shift, s.point - s.home, push);
            if (s.shift.sqrMagnitude < 0.001f) s.shift = Vector2.zero;
            s.bubble.rectTransform.anchoredPosition += s.shift / s.scale;
            Vector2 actual = s.home + s.shift;
            s.bubble.SetShape(s.panel.Anchor - actual, s.stretch, s.ripple);
            s.panel.IncludeBubble(actual.x, s.radius);
        }
        for (int i = count; i < slots.Length; i++) slots[i] = default;
    }
}

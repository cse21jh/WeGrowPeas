using UnityEngine;

/// <summary>한 식물의 말풍선이 움직이거나 부풀 때 가까운 말풍선에 힘을 전달한다.</summary>
internal sealed class TraitBubbleMotion
{
    private struct Drop
    {
        public Vector2 center;
        public float pop, growth;
        public Vector2 offset, velocity;
        public Vector2 stretch, stretchVelocity;
    }

    private readonly Drop[] drops;
    private Vector2 lastPointer;
    private bool initialized;

    public TraitBubbleMotion(int count) => drops = new Drop[count];

    public void Reset() => initialized = false;

    // 축의 양끝이 같이 늘어나게 방향각의 두 배를 사용한다.
    private static Vector2 Axis(Vector2 n) => new(n.x * n.x - n.y * n.y, 2f * n.x * n.y);

    public void Advance(Vector2 origin, float scale, Vector2[] offsets, float[] pops, Vector2 pointer, float dt)
    {
        Vector2 swipe = initialized ? pointer - lastPointer : Vector2.zero;
        lastPointer = pointer;
        dt = Mathf.Min(dt, 0.066f);
        for (int i = 0; i < drops.Length; i++)
        {
            ref Drop d = ref drops[i];
            Vector2 center = origin + offsets[i] * scale;
            if (!initialized) d = new Drop { center = center };

            // 위치가 갑자기 바뀌어도 한 프레임에 과도한 힘이 들어가지 않도록 제한한다.
            Vector2 travel = Vector2.ClampMagnitude((center - d.center) / scale, 650f * dt);
            d.center = center;
            d.growth = pops[i] - d.pop;
            d.pop = pops[i];
            if (d.pop <= 0f) continue;

            d.offset -= travel * (0.16f + i * 0.022f);
            d.stretch += Axis(travel.normalized) * (travel.magnitude * 0.008f);
            d.stretch.x += d.growth * 0.1f;
            if (swipe.sqrMagnitude > 0f)
            {
                Vector2 away = center - pointer;
                float push = Mathf.Clamp01(1f - away.magnitude / (86f * scale)) * Mathf.Min(swipe.magnitude, 22f);
                Vector2 normal = away.normalized;
                d.velocity += (2.2f * normal + 0.7f * swipe.normalized) * push;
                d.stretch -= Axis(normal) * (push * 0.011f);
            }
        }
        initialized = true;

        // 등장할 때의 압력과 이동할 때의 변위를 양쪽에 전달한다. 순서와 무관하게 같은 시점의 값을 쓴다.
        for (int i = 0; i < drops.Length; i++)
        for (int j = i + 1; j < drops.Length; j++)
        {
            ref Drop a = ref drops[i];
            ref Drop b = ref drops[j];
            if (a.pop <= 0f || b.pop <= 0f) continue;
            Vector2 delta = offsets[j] - offsets[i];
            float weight = Mathf.Clamp01((100f - delta.magnitude) / 52f);
            if (weight == 0f) continue;
            Vector2 pressure = delta.normalized * (weight * 33f);
            Vector2 coupling = (b.offset - a.offset) * (weight * 115f * dt);
            a.velocity += coupling - pressure * b.growth;
            b.velocity -= coupling - pressure * a.growth;
        }

        // 프레임이 길어지면 적분만 잘게 나눠서 잔떨림과 발산을 막는다.
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 120f));
        float h = dt / steps;
        for (int i = 0; i < drops.Length; i++)
        {
            ref Drop d = ref drops[i];
            for (int step = 0; step < steps; step++)
            {
                d.velocity -= (460f * d.offset + 13f * d.velocity) * h;
                d.offset += d.velocity * h;
                d.stretchVelocity -= (620f * d.stretch + 12f * d.stretchVelocity) * h;
                d.stretch += d.stretchVelocity * h;
            }
            if (d.offset.sqrMagnitude < 0.0001f && d.velocity.sqrMagnitude < 0.04f)
                d.offset = d.velocity = Vector2.zero;
            if (d.stretch.sqrMagnitude < 0.000001f && d.stretchVelocity.sqrMagnitude < 0.0004f)
                d.stretch = d.stretchVelocity = Vector2.zero;
        }
    }

    public Vector2 Sample(int index, float strength, out Vector2 stretch, out Vector2 ripple)
    {
        ref Drop d = ref drops[index];
        stretch = Vector2.ClampMagnitude(d.stretch * strength, 0.14f);
        ripple = Vector2.ClampMagnitude(d.velocity * (strength * 0.00065f), 0.045f);
        Vector2 offset = d.offset * strength;
        return new Vector2(Mathf.Clamp(offset.x, -6f, 6f), Mathf.Clamp(offset.y, -2.5f, 2.5f));
    }
}

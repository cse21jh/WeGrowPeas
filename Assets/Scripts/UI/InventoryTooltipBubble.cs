using UnityEngine;
using UnityEngine.UI;

/// <summary>기존 Image 색으로 꼬리와 본문을 한 면에 그리고, 칸이 바뀌면 같은 말풍선을 이동한다.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectMask2D))]
public sealed class InventoryTooltipBubble : BaseMeshEffect
{
    public const float TailHeight = 12f;
    private const float Radius = 15f, TailHalf = 14f;
    private const float TailTime = .095f, BodyStart = .05f, BodyTime = .235f;
    private const float FollowTime = .032f, ResizeTime = .023f;
    private const int ArcSteps = 10;
    private readonly Vector2[] contour = new Vector2[4 * (ArcSteps + 1) + 11];
    private int points;
    private float tailX, tail, body, openedAt;
    private Vector2 position, target, velocity;
    private float targetX, xVelocity, height, targetHeight, heightVelocity;
    private RectMask2D textClip;
    public bool Expanded => body >= 1f;
    private bool moving;

    public void Aim(Vector2 anchor, float x, float newHeight, bool entering)
    {
        var panel = graphic.rectTransform;
        target = anchor;
        targetX = Mathf.Clamp(x, panel.rect.xMin + Radius + TailHalf, panel.rect.xMax - Radius - TailHalf);
        targetHeight = newHeight;
        if (entering)
        {
            if (!textClip) textClip = GetComponent<RectMask2D>();
            openedAt = Time.unscaledTime;
            body = tail = 0;
            SnapToTarget();
            AlignContent();
        }
        else moving = true;
    }

    private void SnapToTarget()
    {
        position = target;
        tailX = targetX;
        height = targetHeight;
        velocity = Vector2.zero;
        heightVelocity = xVelocity = 0;
        moving = false;
    }

    private void AlignContent()
    {
        // 제목은 위쪽 여백을 유지하고, 하단에 아직 공간이 없는 내용만 잠시 자른다.
        var panel = graphic.rectTransform;
        float offset = (height - targetHeight) * panel.localScale.y;
        panel.anchoredPosition = position + Vector2.up * offset;
        var padding = new Vector4(0, Mathf.Max(0, -offset), 0, 0);
        if (textClip.padding != padding) textClip.padding = padding;
    }

    public void Tick(float now)
    {
        if (Expanded && !moving) return;
        if (!Expanded)
        {
            float age = now - openedAt;
            tail = Mathf.SmoothStep(0, 1, age / TailTime);
            float t = Mathf.Clamp01((age - BodyStart) / BodyTime);
            // 시작과 끝 모두 속도가 0이고, 마무리 구간에서 더 천천히 감속한다.
            body = Mathf.Clamp01(t * t * (6f - 8f * t + 3f * t * t));
        }
        if (moving)
        {
            // 연속 호버 시 매번 정지 상태로 돌아가지 않도록 속도도 이어받는다.
            float dt = Time.unscaledDeltaTime;
            position = Vector2.SmoothDamp(position, target, ref velocity, FollowTime, Mathf.Infinity, dt);
            tailX = Mathf.SmoothDamp(tailX, targetX, ref xVelocity, FollowTime, Mathf.Infinity, dt);
            height = Mathf.SmoothDamp(height, targetHeight, ref heightVelocity, ResizeTime, Mathf.Infinity, dt);
            if ((target - position).sqrMagnitude < .01f && Mathf.Abs(targetX - tailX) < .1f &&
                Mathf.Abs(targetHeight - height) < .1f) SnapToTarget();
            AlignContent();
        }
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        if (tail <= 0) return;

        // 꼬리 끝은 아이템 위에 고정한다. 본문은 꼬리 밑변에서 좌우와 위로 자란다.
        Rect rect = graphic.rectTransform.rect;
        float bottom = rect.yMax - height - TailHeight * (1 - tail);
        float left = Mathf.Lerp(tailX - TailHalf * tail, rect.xMin, body);
        float right = Mathf.Lerp(tailX + TailHalf * tail, rect.xMax, body);
        float drawnHeight = Mathf.Lerp(1.5f * tail, height, body);
        float top = bottom + drawnHeight;
        float radius = Mathf.Min(Radius * body, drawnHeight * .5f);
        Vector2 origin = new Vector2(tailX, bottom);
        points = 0;
        // 양 끝의 오목한 부분과 꼬리 끝을 살짝 둥글게 한다.
        TailPoint(-TailHalf, 0);
        TailPoint(-11, -1);
        TailPoint(-9, -2.8f);
        TailPoint(-2.4f, -10.8f);
        TailPoint(-1.25f, -11.7f);
        TailPoint(0, -TailHeight);
        TailPoint(1.25f, -11.7f);
        TailPoint(2.4f, -10.8f);
        TailPoint(9, -2.8f);
        TailPoint(11, -1);
        TailPoint(TailHalf, 0);

        if (radius > .01f)
        {
            Arc(right - radius, bottom + radius, radius, -1);
            Arc(right - radius, top - radius, radius, 0);
            Arc(left + radius, top - radius, radius, 1);
            Arc(left + radius, bottom + radius, radius, 2);
        }
        else
        {
            contour[points++] = new Vector2(right, top);
            contour[points++] = new Vector2(left, top);
        }

        // 한 메시의 경계에만 1픽셀 정도의 안티앨리어싱을 적용한다.
        float feather = 1f / Mathf.Max(.5f, graphic.canvas.scaleFactor * transform.localScale.x);
        Color32 fill = graphic.color;
        Color32 clear = fill;
        clear.a = 0;
        mesh.AddVert(origin, fill, Vector2.zero);
        Vector2 previous = Normal(contour[points - 1], contour[0]);
        for (int i = 0; i < points; i++)
        {
            Vector2 point = contour[i];
            Vector2 next = Normal(point, contour[(i + 1) % points]);
            Vector2 normal = (previous + next).normalized;
            mesh.AddVert(point, fill, Vector2.zero);
            mesh.AddVert(point + normal * feather, clear, Vector2.zero);
            previous = next;
        }
        TraitBubbleGraphic.ConnectRings(mesh, 0, points, 2);

        void TailPoint(float x, float y) => contour[points++] = origin + new Vector2(x, y) * tail;
    }

    private void Arc(float x, float y, float radius, int quadrant)
    {
        for (int i = 0; i <= ArcSteps; i++)
        {
            float a = (quadrant + (float)i / ArcSteps) * Mathf.PI * .5f;
            contour[points++] = new Vector2(x + radius * Mathf.Cos(a), y + radius * Mathf.Sin(a));
        }
    }

    private static Vector2 Normal(Vector2 a, Vector2 b) => new Vector2(b.y - a.y, a.x - b.x).normalized;
}

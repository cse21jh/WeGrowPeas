using UnityEngine;
using UnityEngine.UI;

internal enum TimerEdgeEffect { None, Melt, Crumble, Devour }

// Detached drops, dust and crumbs can travel below the board without being
// cut off by the remaining-time silhouette.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WaveTimerParticles : MaskableGraphic
{
    private const float ArtWidth = 1243f, ArtHeight = 110f;
    private static readonly int CutCount = Shader.PropertyToID("_CutCount");
    private static readonly int Cuts = Shader.PropertyToID("_Cuts");
    private static readonly int Details = Shader.PropertyToID("_CutDetails");
    private static readonly int PestEdge = Shader.PropertyToID("_PestEdge");
    private DroughtTimerChips chips;
    private PestTimerRoach roach;
    private Material fill;
    private int seed;
    private float width, elapsed, duration;
    private VertexHelper mesh;
    private Rect bounds;

    internal void Initialize(TimerEdgeEffect effect, Material fillMaterial, Texture2D atlas)
    {
        raycastTarget = false;
        if (effect == TimerEdgeEffect.Crumble)
        {
            chips = new DroughtTimerChips();
            fill = fillMaterial;
            seed = System.Environment.TickCount & 0xffff;
        }
        else if (effect == TimerEdgeEffect.Devour)
        {
            fill = fillMaterial;
            roach = PestTimerRoach.Create(rectTransform, atlas);
        }
    }

    internal void SetStill(float fraction)
    {
        if (roach != null && fraction > 0f)
        {
            width = PestTimerRoach.Travel * Mathf.Clamp01(fraction);
            fill.SetFloat(PestEdge, roach.Pose(width, 0f, 0f));
            SetVerticesDirty();
        }
        else ClearEdge();
    }

    private void ClearEdge()
    {
        if (width <= 0f) return;
        width = 0f;
        if (chips != null) fill.SetFloat(CutCount, 0);
        if (roach != null)
        {
            roach.Hide();
            fill.SetFloat(PestEdge, 0f);
        }
        SetVerticesDirty();
    }

    internal void Sample(float fraction, float seconds)
    {
        if (seconds <= 0f || fraction <= 0f || fraction >= 1f)
        {
            SetStill(fraction);
            return;
        }
        if (width == 0f) ++seed;
        duration = seconds;
        width = fraction * (roach ? PestTimerRoach.Travel : ArtWidth);
        elapsed = (1f - fraction) * seconds;
        if (roach != null)
            fill.SetFloat(PestEdge, roach.Pose(width, elapsed, PestTimerRoach.Travel / duration));
        if (chips != null)
        {
            int n = chips.Sample(width, elapsed, duration, seed);
            fill.SetFloat(CutCount, n);
            if (n > 0)
            {
                fill.SetVectorArray(Cuts, chips.Cuts);
                fill.SetVectorArray(Details, chips.Details);
            }
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (width <= 0f) return;
        bounds = rectTransform.rect;
        mesh = vh;
        if (roach != null) roach.DrawForeground(this);
        else if (chips != null) chips.Draw(this);
        else IceTimerDrops.Draw(this, width, elapsed, duration);
        mesh = null;
    }

    // Coordinates from Art/WaveFill/Motion use a top-left origin.
    internal static Vector3 Position(Rect bounds, float x, float y) =>
        new(bounds.xMin + x * bounds.width / ArtWidth, bounds.yMax - y * bounds.height / ArtHeight, 0f);

    internal int Vertex(float x, float y, Color32 tint)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(Position(bounds, x, y), tint, Vector2.zero);
        return index;
    }

    internal void Triangle(int a, int b, int c) => mesh.AddTriangle(a, b, c);
}

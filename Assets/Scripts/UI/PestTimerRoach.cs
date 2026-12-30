using UnityEngine;
using UnityEngine.UI;

// The game's normal sprite sheet supplies the legs, body and antennae.
// Pausing breeding freezes the walk, the bite and any crumbs in flight.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PestTimerRoach : MaskableGraphic
{
    private const float Fps = 12f, Period = 4f / Fps, Release = .46f;
    private const float Sheet = 1030f, Cell = 256f, Stride = 258f;
    // The shell covers the full 110-unit track. Its legs can cross the rim.
    // Leave the original right-hand seconds clear at the start.
    private const float LastX = 80f, Scale = 1.16f;
    internal const float Travel = 916f - LastX;
    private RoachSpineRig gait;
    private Spine.Bone[] legs;
    private Texture2D sheet;
    private float width, time, speed, y, weight, mouthful, shut;
    private Vector2 center, right, down;
    private int cycle, frame;

    public override Texture mainTexture => sheet;

    internal static PestTimerRoach Create(RectTransform foreground, Texture2D atlas)
    {
        var obj = new GameObject("Roach", typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = foreground.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(foreground.parent, false);
        rect.SetSiblingIndex(foreground.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var graphic = obj.AddComponent<PestTimerRoach>();
        graphic.raycastTarget = false;
        graphic.sheet = atlas;
        graphic.gait = RoachSpineRig.Create();
        if (graphic.gait != null)
        {
            var rig = graphic.gait;
            graphic.legs = new[] {
                rig.FindBone("rear-l"), rig.FindBone("rear-r"),
                rig.FindBone("mid-l"), rig.FindBone("mid-r"),
                rig.FindBone("front-l"), rig.FindBone("front-r")
            };
        }
        graphic.SetMaterialDirty();
        return graphic;
    }

    internal void Hide()
    {
        width = 0f;
        SetVerticesDirty();
    }

    private static float Ease(float x) => Mathf.SmoothStep(0f, 1f, x);
    private static float Height(float seconds) =>
        55f + 2.6f * Mathf.Sin(4.1f * seconds) + .9f * Mathf.Sin(9.1f * seconds);

    internal float Pose(float remainingWidth, float elapsed, float artUnitsPerSecond)
    {
        width = remainingWidth;
        time = elapsed;
        speed = artUnitsPerSecond;
        frame = Mathf.FloorToInt(time * Fps) % 4;
        cycle = Mathf.FloorToInt(time / Period);
        float phase = time / Period - cycle;
        float lunge = Ease((phase - .08f) / .31f) * Ease((.88f - phase) / .39f);
        shut = Ease((phase - .26f) / .2f) * Ease((.86f - phase) / .21f);
        y = Height(time);
        weight = Ease(width / Mathf.Max(8f, .22f * speed));

        // Keep the fill cut under the widest part of the shell even during a bite.
        float tilt = (55f - y) * .010f;
        right = new Vector2(-Mathf.Sin(tilt), Mathf.Cos(tilt)) * Scale;
        down = new Vector2(-right.y, right.x);
        center = new Vector2(LastX + width - 6f * lunge, y - Scale);
        gait?.Sample("Walk", time);
        SetVerticesDirty();

        float reach = Ease((MouthX - 5f) / 35f);
        mouthful = reach * Ease((phase - .12f) / .18f) * Ease((.59f - phase) / .17f);
        // A negative cut hides the last peas before the insect starts fading.
        return weight < 1f ? -1f : center.x;
    }

    private float MouthX => center.x + down.x * 83f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!sheet || width <= 0f) return;
        var rect = rectTransform.rect;
        var tint = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * weight));

        // Cell 5 contains six separate feet. Each follows its own Walk bone
        // while the timer keeps the original artwork and 12 fps antennae.
        if (legs == null) Layer(5 + frame);
        else
        {
            LegPair(0, 70, 98);
            LegPair(2, 103, 135);
            LegPair(4, 137, 168);
        }
        Layer(0);
        Layer(9 + frame);

        void LegPair(int index, float top, float bottom)
        {
            Layer(5, 46, top, 94, bottom, legs[index]);
            Layer(5, 169, top, 216, bottom, legs[index + 1]);
        }

        void Layer(int cell, float x0 = 0, float y0 = 0, float x1 = Cell, float y1 = Cell, Spine.Bone bone = null)
        {
            float u = ((cell % 4) * Stride + x0) / Sheet;
            float v = 1f - ((cell / 4) * Stride + y0) / Sheet;
            float du = (x1 - x0) / Sheet;
            float dv = (y1 - y0) / Sheet;
            var dx = right;
            var dy = down;
            var a = center + right * (x0 - Cell * .5f) + down * (y0 - Cell * .5f);
            if (bone != null)
            {
                // Convert Spine's Y-up, one-unit skeleton to 256 px sheet space.
                dx = right * bone.A - down * bone.C;
                dy = down * bone.D - right * bone.B;
                a = center + Cell * (right * bone.WorldX - down * bone.WorldY)
                    + dx * (x0 - Cell * (.5f + bone.Data.X))
                    + dy * (y0 - Cell * (.5f - bone.Data.Y));
            }
            var b = a + dx * (x1 - x0);
            var d = a + dy * (y1 - y0);
            var c = b + dy * (y1 - y0);
            int start = vh.currentVertCount;
            vh.AddVert(WaveTimerParticles.Position(rect, a.x, a.y), tint, new Vector2(u, v));
            vh.AddVert(WaveTimerParticles.Position(rect, b.x, b.y), tint, new Vector2(u + du, v));
            vh.AddVert(WaveTimerParticles.Position(rect, c.x, c.y), tint, new Vector2(u + du, v - dv));
            vh.AddVert(WaveTimerParticles.Position(rect, d.x, d.y), tint, new Vector2(u, v - dv));
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }

    internal void DrawForeground(WaveTimerParticles g)
    {
        // White eyes share the sprite transform but use the untextured mesh.
        float blink = 1f - .77f * Ease(1f - Mathf.Abs(Mathf.Repeat(time, 2.4f) - 1.43f) / .08f);
        var white = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * weight));
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = center + right * (2.75f + 14f * side) + down * 50f;
            for (int i = 0; i < 16; ++i)
            {
                float a = i * (Mathf.PI / 8f);
                var p = eye + 8f * (right * Mathf.Cos(a) + down * (Mathf.Sin(a) * blink));
                int v = g.Vertex(p.x, p.y, white);
                if (i >= 2) g.Triangle(v - i, v - 1, v);
            }
        }
        if (mouthful > 0f)
            Crumb(g, MouthX - 14f + 15f * shut, y, 65f * shut, .96f * mouthful, weight);

        // Only every second or third bite sheds anything. Detached crumbs
        // keep the position of their bite as the insect moves on.
        for (int i = Mathf.Max(0, cycle - 2); i <= cycle; ++i)
        {
            if (i % 5 != 1 && i % 5 != 3) continue;
            float birth = (i + Release) * Period;
            float age = time - birth;
            float origin = LastX + width + speed * age - Scale * 83f - 8f;
            if (origin < 4f) continue;
            Drop(g, age, origin, Height(birth), .56f, 25f + 20f * Mathf.Sin(i * 2f), 380f);
            if (i % 5 == 3)
                Drop(g, age - .06f, origin - 3f, Height(birth), .35f, -18f, -460f);
        }
    }

    private void Drop(WaveTimerParticles g, float t, float x, float h, float size, float vx, float spin)
    {
        if (t < 0f || t >= .5f) return;
        float opacity = weight * Ease((.5f - t) / .18f);
        float zoom = size * (.65f + .35f * opacity);
        Crumb(g, x + vx * t, h + 13f + t * (82f + 630f * t), t * spin, zoom, opacity);
    }

    private static readonly Vector2[] Flake =
    {
        new(-12f, -2f), new(-2f, -12f), new(12f, -5f), new(11f, 6f), new(0f, 13f), new(-9f, 8f)
    };

    private static void Crumb(WaveTimerParticles g, float x, float y, float angle, float size, float opacity)
    {
        float a = angle * Mathf.Deg2Rad;
        var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size;
        var v = new Vector2(-u.y, u.x);
        byte alpha = (byte)Mathf.RoundToInt(opacity * 255f);
        var edge = new Color32(49, 69, 25, alpha);
        var light = new Color32(211, 232, 117, alpha);
        var dark = new Color32(134, 168, 55, alpha);
        for (int i = 0; i < Flake.Length; i++)
        {
            var p = u * Flake[i].x + v * Flake[i].y;
            int outer = g.Vertex(x + p.x, y + p.y, edge);
            if (i >= 2) g.Triangle(outer - 2 * i, outer - 2, outer);
            int inner = g.Vertex(x + p.x * .68f, y + p.y * .68f, i < 3 ? light : dark);
            if (i >= 2) g.Triangle(inner - 2 * i, inner - 2, inner);
        }
    }
}

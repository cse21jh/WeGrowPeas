using UnityEngine;

// Coordinates and release times match melt() in Art/WaveFill/Motion/WaveFill.js.
internal static class IceTimerDrops
{
    private const float FullWidth = 1243f;
    private const float Period = 3.06f;
    private const float GrowTime = .64f;
    private const float FallTime = .57f;

    public static void Draw(WaveTimerParticles g, float width, float elapsed, float duration)
    {
        if (duration <= 0f) return;
        DrawDrop(g, width, elapsed, duration, .73f, 1f, 40f, 96f);
        DrawDrop(g, width, elapsed, duration, 1.90f, .91f, 56f, 96f);
        DrawDrop(g, width, elapsed, duration, 2.61f, .73f, 32f, 91f);
    }

    private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, t);

    private static void DrawDrop(WaveTimerParticles g, float width, float elapsed, float duration,
        float phase, float size, float anchor, float y)
    {
        float release = Mathf.Floor((elapsed - phase + GrowTime) / Period) * Period + phase;
        float age = elapsed - release;
        if (release < 0f || release >= duration || age >= FallTime) return;

        // The neck follows the ice. Once released the drop is independent of its moving edge.
        float releaseWidth = FullWidth * (1f - release / duration);
        float strength = Smooth((FullWidth - releaseWidth) / 70f) * Smooth((releaseWidth - 100f) / 63f);
        if (strength <= .01f) return;
        if (age < 0f)
        {
            float growth = Mathf.Clamp01(1f + age / GrowTime);
            float swell = Smooth(growth * 1.4f);
            float pinch = Smooth((growth - .65f) / .35f);
            float height = (9f * swell + 18f * growth + 19f * Mathf.Pow(growth, 6f)) * size;
            float throat = (10f * swell * (1f - pinch) + 1.1f) * size;
            Film(g, width - anchor, y, 12f * size * (.54f + .46f * swell), height, throat,
                .83f * strength * Smooth(growth / .3f));
            return;
        }

        float t = age / FallTime;
        float damping = Mathf.Exp(-age * 7f);
        float wobble = Mathf.Sin(age * 42f) * damping;
        float sx = size * (1f - .27f * Mathf.Exp(-age * 26f) + .105f * wobble);
        float sy = size * (1f + .42f * Mathf.Exp(-age * 21f) - .08f * wobble + .24f * t * t);
        float x = releaseWidth - anchor - 7f * (1f - damping);
        float dropY = y + 34f * size + 42f * age + 650f * age * age;
        if (age < .22f)
        {
            float height = Mathf.Min(14f * (1f - Smooth(age / .22f)), dropY - 13f * sy - y);
            Film(g, width - anchor, y, 6f * size, height, 3f, .72f * strength * (1f - age / .22f));
        }

        float alpha = strength * (.8f - .11f * t) * (1f - Smooth((t - .62f) / .38f));
        if (alpha < .002f) return;
        var drop = new Strip(g, x, dropY, alpha, new Vector2(0f, -13f * sy));
        drop.Cubic(new Vector2(3f * sx, -13f * sy), new Vector2(12f * sx, -6f * sy), new Vector2(12f * sx, sy));
        drop.Bottom(16f * sy);
    }

    private static void Film(WaveTimerParticles g, float x, float y, float radius, float height,
        float neck, float alpha)
    {
        if (height < .05f || alpha <= .01f) return;
        // Keep the short, forming meniscus from doubling back over itself.
        radius = Mathf.Min(radius, height * .85f);
        float b = height - radius;
        var film = new Strip(g, x, y, alpha, new Vector2(2f * radius + 3f, 0f));
        film.Cubic(new Vector2(.76f * radius, Mathf.Min(2f, .3f * b)),
            new Vector2(neck, .33f * b), new Vector2(neck, .64f * b));
        film.Cubic(new Vector2(neck, .85f * b), new Vector2(radius, .79f * b),
            new Vector2(radius, height - .9f * radius));
        film.Bottom(height + .34f * radius);
    }

    // One horizontal strip per curve step. Mirroring the half-width gives the
    // translucent shape a single layer of triangles, even through a narrow neck.
    private struct Strip
    {
        private readonly WaveTimerParticles mesh;
        private readonly float x, y;
        private readonly Color32 tint;
        private Vector2 point;
        private int left, right;

        public Strip(WaveTimerParticles g, float x, float y, float alpha, Vector2 start)
        {
            mesh = g;
            this.x = x;
            this.y = y;
            tint = new Color32(0x83, 0xD0, 0xEF, (byte)Mathf.RoundToInt(255f * alpha));
            point = start;
            left = g.Vertex(x - start.x, y + start.y, tint);
            right = start.x == 0f ? left : g.Vertex(x + start.x, y + start.y, tint);
        }

        public void Bottom(float controlY)
        {
            Vector2 control = new Vector2(point.x, controlY);
            Cubic(control, new Vector2(-point.x, controlY), new Vector2(-point.x, point.y), .5f);
        }

        public void Cubic(Vector2 a, Vector2 b, Vector2 end, float limit = 1f)
        {
            const int steps = 6;
            Vector2 start = point;
            for (int i = 1; i <= steps; ++i)
            {
                float t = limit * i / steps, u = 1f - t;
                point = u * u * u * start + 3f * u * u * t * a + 3f * u * t * t * b + t * t * t * end;
                int nextLeft = mesh.Vertex(x - point.x, y + point.y, tint);
                int nextRight = point.x < .0001f ? nextLeft : mesh.Vertex(x + point.x, y + point.y, tint);
                if (left != right) mesh.Triangle(left, right, nextLeft);
                if (nextLeft != nextRight) mesh.Triangle(right, nextRight, nextLeft);
                left = nextLeft;
                right = nextRight;
            }
        }
    }
}

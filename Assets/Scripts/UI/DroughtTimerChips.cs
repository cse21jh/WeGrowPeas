using UnityEngine;

/// <summary>One deterministic fracture timeline drives both the bar's silhouette and its debris.</summary>
internal sealed class DroughtTimerChips
{
    private const float ArtWidth = 1243f;
    private const float ArtHeight = 110f;

    private struct Fracture
    {
        public uint key;
        public float birth, age, y, up, down, depth;
        public float origin, size, strength;

        // Match the independent random lanes in WaveFill.js without touching
        // gameplay's random state. Rebuilding a frame reproduces the same chips.
        public float Noise(int lane)
        {
            unchecked
            {
                uint h = key ^ (uint)(lane + 31) * 0x61c88647u;
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return ((h ^ (h >> 16)) >> 8) * (1f / 16777216f);
            }
        }
    }

    // Twelve recent events and the first hairline crack of the next one.
    private const int Capacity = 13;
    private readonly Fracture[] fractures = new Fracture[Capacity];
    public readonly Vector4[] Cuts = new Vector4[Capacity];
    public readonly Vector4[] Details = new Vector4[Capacity];
    private int count;

    private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, t);

    public int Sample(float width, float elapsed, float duration, int seed)
    {
        count = 0;
        if (duration <= 0f || elapsed <= 0f || width <= 0f) return 0;

        float speed = ArtWidth / duration;
        float step = .187f + .194f * Mathf.Clamp01((duration - 9f) / 30f);
        float relax = Smooth((width - 130f) / 85f);
        int now = Mathf.FloorToInt(elapsed / step);
        for (int i = Mathf.Max(0, now - Capacity + 2); i <= now + 1; ++i)
        {
            Fracture f = default;
            f.key = unchecked((uint)(i + 91) * 0x1f123bb5u ^ (uint)(seed + 17) * 0x5e2d58d1u);
            f.birth = (i + .78f + .57f * f.Noise(0)) * step;
            f.age = elapsed - f.birth;
            float travel = f.age * speed;
            if (f.age < -.15f || (travel > 70f && f.age > 1f)) continue;

            float x = ArtWidth - f.birth * speed;
            float strength = Smooth((ArtWidth - x) / 65f) * Smooth((x - 130f) / 100f);
            if (strength < .012f) continue;
            f.strength = strength;
            int lane = (i * 2 + (int)(2 * f.Noise(1)) + seed % 5 + 5) % 5;
            f.y = 19f + lane * 18f + (f.Noise(7) - .5f) * 12f;
            f.up = Mathf.Min(f.y - 2f, 14f + 14f * f.Noise(8));
            f.down = Mathf.Min(108f - f.y, 13f + 16f * f.Noise(9));
            f.depth = (17f + 13f * f.Noise(10) + 11f * Mathf.Clamp01((speed - 48f) / 90f)) * strength;

            // Spawn on the surface as it was at fracture time. Nearby cuts
            // may already have removed part of this piece.
            float previous = PreviousLoss(f.y, f.birth, speed);
            f.origin = x + Mathf.Sqrt(f.y * (ArtHeight - f.y)) - 55f - previous;
            f.size = Mathf.Clamp01((f.depth - previous) / 22f);
            fractures[count++] = f;
        }

        int active = 0;
        float intensity = Smooth((ArtWidth - width) / 65f) * Smooth((width - 130f) / 100f);
        for (int i = 0; i < count && intensity > .001f; ++i)
        {
            Fracture f = fractures[i];
            float travel = Mathf.Max(0f, f.age * speed);
            if (travel >= f.depth || (f.age < 0f && f.size < .08f)) continue;
            float depth = f.depth * Smooth(f.age / .046f);
            float edge = width + Mathf.Sqrt(f.y * (ArtHeight - f.y)) - 55f;
            float loss = PreviousLoss(f.y, elapsed, speed);
            bool forming = f.age < 0f;
            float scale = forming ? Smooth(1f + f.age / .15f) : 1f;
            float alpha = forming ? -f.strength * scale
                : intensity * Smooth(f.age / .055f) * (1f - Smooth(travel / f.depth));
            float x = edge - (forming ? loss + 11f : loss * relax + 10f);
            // Subtract travel *after* evaluating each slanted facet. This
            // keeps the fracture fixed in the earth as its sides disappear.
            Cuts[active] = new Vector4(f.y, f.up, f.down, depth * relax);
            Details[active++] = new Vector4(travel * relax, x, scale, alpha);
        }
        return active;
    }

    private float PreviousLoss(float y, float time, float speed)
    {
        float loss = 0f;
        for (int i = 0; i < count; ++i)
        {
            Fracture f = fractures[i];
            float age = time - f.birth;
            if (age <= 0f) continue;
            float u = Mathf.Abs(y - f.y) / (y < f.y ? f.up : f.down);
            if (u >= 1f || age * speed >= f.depth) continue;
            float hinge = y < f.y ? .27f : .43f;
            float profile = u < hinge ? 1f - u * .25f : (1f - u) * (1f - .25f * hinge) / (1f - hinge);
            loss = Mathf.Max(loss, f.depth * profile * Smooth(age / .046f) - age * speed);
        }
        return loss;
    }

    public void Draw(WaveTimerParticles g)
    {
        // Keep the dust behind all solid fragments, including older ones.
        for (int i = 0; i < count; ++i)
            if (fractures[i].size >= .08f && fractures[i].age < .89f) DrawDust(g, fractures[i]);
        for (int i = 0; i < count; ++i)
            if (fractures[i].size >= .08f && fractures[i].age < .86f) DrawChips(g, fractures[i]);
    }

    private static void DrawDust(WaveTimerParticles g, Fracture f)
    {
        for (int q = 0; q < 6; ++q)
        {
            int lane = 30 + q * 7;
            float t = f.age - .067f * f.Noise(lane);
            float life = .35f + .47f * f.Noise(lane + 1);
            if (t < 0f || t >= life) continue;
            float age = t / life;
            float size = (2.2f + 4.6f * f.Noise(lane + 2)) * f.size * (1f - age * age);
            float x = f.origin + t * (18f + 131f * f.Noise(lane + 3));
            float y = f.y + (f.Noise(lane + 4) - .5f) * 16f + t * (-80f + 144f * f.Noise(lane + 5))
                      + t * t * (105f + 210f * f.Noise(lane + 6));
            float fade = .85f * (1f - Smooth((age - .38f) / .62f));
            var pose = new Pose(x, y, t * (151f + 47f * q), size, size, fade);
            if (q % 3 == 0) pose.Polygon(g, RoundGrain, 0xE2B17B);
            else pose.Polygon(g, Grain, q % 2 == 1 ? 0xEBC08F : 0xB78350);
        }
    }

    private static void DrawChips(WaveTimerParticles g, Fracture f)
    {
        int side = f.y < 50f ? -1 : 1;
        int pieces = f.Noise(12) < .62f ? 1 : 2;
        for (int j = 0; j < pieces; ++j)
        {
            float t = f.age - .035f * j;
            float life = .61f + .19f * f.Noise(13 + j);
            if (t < 0f || t >= life) continue;
            float fade = 1f - Smooth((t / life - .64f) / .36f);
            float x = f.origin - 6f * f.size + t * (28f + 55f * f.Noise(15 + j) + j * 39f);
            float y = f.y + j * 10f * side + t * (-42f + 68f * f.Noise(17 + j) + side * 26f - 48f * j)
                      + t * t * (435f + 125f * f.Noise(19 + j));
            float scale = f.size * (j == 1 ? .46f : .81f + .31f * f.Noise(21))
                          * Smooth(.46f + t / .057f) * (.6f + .4f * fade);
            float angle = side * 19f + (f.Noise(22 + j) > .48f ? 1f : -1f) * t * (190f + 270f * f.Noise(24 + j));
            var pose = new Pose(x, y, angle, scale, scale * (.86f + .36f * f.Noise(27 + j)), fade);
            if (j == 1 || f.Noise(26) < .35f)
            {
                pose.Polygon(g, Flake, 0xC79768, .18f);
                pose.Polygon(g, FlakeShade, 0x84533B);
            }
            else
            {
                pose.Polygon(g, Chunk, 0xD3A57C, .19f);
                pose.Polygon(g, ChunkShade, 0x925D40);
                pose.Polygon(g, ChunkLight, 0xF2CA94);
            }
        }
    }

    // These contours are in the original timer's downward-positive coordinates.
    // Start each fan at a vertex that can see all its other vertices.
    private static readonly Vector2[] Chunk = { new(-11,-8), new(2,-15), new(12,-5), new(9,8), new(-2,14), new(-12,6) };
    private static readonly Vector2[] ChunkShade = { new(2,4), new(10,-3), new(7,7), new(-2,11), new(-10,5), new(-10,0) };
    private static readonly Vector2[] ChunkLight = { new(1,-8), new(-9,-8), new(1,-12), new(6,-6) };
    private static readonly Vector2[] Flake = { new(-13,-7), new(-3,-13), new(11,-3), new(5,11), new(-6,7) };
    private static readonly Vector2[] FlakeShade = { new(-10,-3), new(7,0), new(4,8), new(-5,5) };
    private static readonly Vector2[] Grain = { new(-1,-.55f), new(.1f,-1), new(1,.15f), new(.45f,1), new(-.72f,.74f) };
    private static readonly Vector2[] RoundGrain = { new(1,0), new(.707f,.707f), new(0,1), new(-.707f,.707f),
        new(-1,0), new(-.707f,-.707f), new(0,-1), new(.707f,-.707f) };

    private readonly struct Pose
    {
        private readonly Vector2 center, right, down;
        private readonly byte alpha;

        public Pose(float x, float y, float degrees, float sx, float sy, float fade)
        {
            center = new Vector2(x, y);
            float angle = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            right = new Vector2(c, s) * sx;
            down = new Vector2(-s, c) * sy;
            alpha = (byte)Mathf.RoundToInt(255f * fade);
        }

        public void Polygon(WaveTimerParticles g, Vector2[] points, int rgb, float border = 0f)
        {
            if (alpha == 0) return;
            var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
            var ink = new Color32(37, 19, 16, alpha);
            int first = 0;
            // A ring, rather than a filled underlay, keeps the fading ink and
            // the face at the same opacity.
            for (int i = 0; i < points.Length; ++i)
            {
                Vector2 d = right * points[i].x + down * points[i].y;
                Vector2 p = center + d * (1f - border);
                int v = g.Vertex(p.x, p.y, color);
                if (i == 0) first = v;
                if (border <= 0f) continue;
                g.Vertex(p.x, p.y, ink);
                p = center + d * (1f + border);
                g.Vertex(p.x, p.y, ink);
            }
            int stride = border > 0f ? 3 : 1;
            for (int i = 0; i < points.Length; ++i)
            {
                int a = first + stride * i, b = first + stride * ((i + 1) % points.Length);
                if (i > 0 && b != first) g.Triangle(first, a, b);
                if (border <= 0f) continue;
                g.Triangle(a + 1, a + 2, b + 2);
                g.Triangle(a + 1, b + 2, b + 1);
            }
        }
    }
}

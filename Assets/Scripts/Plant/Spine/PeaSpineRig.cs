using System;
using System.Collections.Generic;
using Spine;

namespace WeGrowPeas.SpineTest
{
    // The same six faces can occupy any of the six pea holders. Only skeleton
    // instances are mutable. SkeletonData, animations and attachments are shared.
    public sealed class PeaSpineRig
    {
        public const int Count = 6;
        private static readonly string[] Roles = { "natural", "pest", "wind", "flood", "rain", "cold" };
        private static readonly int[] Faces = { 1, 2, 5, 3, 1, 8 };
        private readonly int[] occupant = new int[Count];
        private readonly bool[] used = new bool[Count];
        private readonly TraitType[] shown = new TraitType[Count];
        private readonly List<Slot>[] parts = new List<Slot>[Count];
        private readonly TransformConstraint[] mounts = new TransformConstraint[Count];
        private readonly Bone[] seats = new Bone[Count];
        private readonly Animation idle;
        private readonly Animation snow;
        private readonly PeaFaceAim[] faces = new PeaFaceAim[Count];
        // Attention belongs to the physical seat even when a trait swap moves a mesh.
        private readonly Gaze[] gaze = new Gaze[Count];
        private readonly Bone[] swings = new Bone[2];
        private readonly PodMotion[] brush = new PodMotion[2];
        private bool hadPointer;
        private float previousX, previousY;
        public Skeleton Skeleton { get; }
        public TraitType VisualAt(int index) => shown[index];
        public int FaceAt(int index) =>
            shown[index] == TraitType.Heat || shown[index] == TraitType.Drought ? 1 : Faces[occupant[index]];

        public PeaSpineRig(SkeletonData data)
        {
            Skeleton = new Skeleton(data);
            idle = data.FindAnimation("Idle");
            snow = data.FindAnimation("Weather/Snow");
            swings[0] = Skeleton.FindBone("left-swing");
            swings[1] = Skeleton.FindBone("right-swing");
            for (int i = 0; i < Count; i++)
            {
                faces[i] = new PeaFaceAim(Skeleton, Roles[i]);
                parts[i] = new List<Slot>();
                seats[i] = Skeleton.FindBone("seat-" + i);
                mounts[i] = Skeleton.FindTransformConstraint("place-" + Roles[i]);
            }
            foreach (Slot slot in Skeleton.Slots)
            {
                string key = slot.Data.Name;
                int role = key.StartsWith("zap-", StringComparison.Ordinal) ? 1 :
                    Array.IndexOf(Roles, key.Split('-')[0]);
                if (role >= 0) parts[role].Add(slot);
            }
        }

        internal static TraitType VisualFor(GeneticTrait t) => t.traitType switch
        {
            TraitType.HeavyRain => t.genetics == 0 ? TraitType.Drought :
                t.genetics == 1 ? TraitType.FD : TraitType.HeavyRain,
            TraitType.Cold => t.genetics == 0 ? TraitType.Heat :
                t.genetics == 1 ? TraitType.CH : TraitType.Cold,
            _ => t.traitType
        };

        public void SetTraits(IReadOnlyList<GeneticTrait> traits)
        {
            Array.Clear(used, 0, Count);
            for (int i = 0; i < Count; i++)
            {
                occupant[i] = -1;
                shown[i] = TraitType.None;
            }
            // Plant.SetTrait completes complementary records. Keep original list
            // indices like StemController, even for sparse or reordered lists.
            for (int i = 0; i < traits.Count; i++)
            {
                var t = traits[i];
                int role = (int)t.traitType;
                if (role < 0 || role >= Count || used[role]) continue;
                int seat = i < Count ? i : Array.IndexOf(occupant, -1);
                if (seat < 0) break;
                occupant[seat] = role;
                used[role] = true;
                shown[seat] = VisualFor(t);
            }
            // Use the remaining expressions on the unadorned green peas.
            for (int i = 0; i < Count; i++)
                if (occupant[i] < 0 && !used[i]) { occupant[i] = i; used[i] = true; }
            for (int i = 0; i < Count; i++)
            {
                if (occupant[i] < 0)
                {
                    int free = Array.IndexOf(used, false);
                    occupant[i] = free;
                    used[free] = true;
                }
                mounts[occupant[i]].Target = seats[i];
            }
            Skeleton.UpdateCache();
        }

        public void Dress(bool gold)
        {
            Skeleton.SetSlotsToSetupPose();
            for (int i = 0; i < Count; i++)
            {
                switch (shown[i])
                {
                    case TraitType.None: Select("Plain-" + Roles[occupant[i]]); break;
                    case TraitType.Drought: Select("Drought"); break;
                    case TraitType.FD: Select("FD"); break;
                    case TraitType.Heat: Select("Heat"); break;
                    case TraitType.CH: Select("CH"); break;
                }
            }
            if (gold) Select("Gold");
            // Keep whole layers together behind the correct pod lip.
            var order = Skeleton.DrawOrder;
            order.Clear();
            order.Add(Skeleton.FindSlot("contact"));
            order.Add(Skeleton.FindSlot("stake"));
            for (int side = 0; side < 2; ++side)
            {
                order.Add(Skeleton.FindSlot(side == 0 ? "left-rear" : "right-rear"));
                for (int i = 2; i >= 0; --i)
                    foreach (var part in parts[occupant[3 * side + i]]) order.Add(part);
                order.Add(Skeleton.FindSlot(side == 0 ? "left-lip" : "right-lip"));
            }
            order.Add(Skeleton.FindSlot("crown"));
        }

        // Only weather changes sample this clip. Idle and gaze leave the six body meshes alone.
        internal void SetSnow(float amount)
        {
            float time = amount * snow.Duration;
            snow.Apply(Skeleton, time, time, false, null, 1, MixBlend.Replace, MixDirection.In);
        }

        private void Select(string variant) =>
            Skeleton.Data.FindAnimation("Traits/" + variant).Apply(Skeleton, 0, 0, false, null, 1,
                MixBlend.Replace, MixDirection.In);

        public void Pose(float time, float x, float y)
        {
            hadPointer = false;
            Array.Clear(brush, 0, brush.Length);
            idle.Apply(Skeleton, time, time, true, null, 1, MixBlend.Replace, MixDirection.In);
            for (int i = 0; i < Count; ++i)
            {
                gaze[i] = new Gaze { X = x, Y = y };
                faces[i].Apply(x, y);
            }
            Skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
        }

        // Pointer coordinates are in Spine units. Manual directions are normalized.
        internal void PoseInteractive(float time, float dt, bool pointer, float x, float y)
        {
            idle.Apply(Skeleton, time, time, true, null, 1, MixBlend.Replace, MixDirection.In);
            // Hit-test the resting pose. Moving the pod cannot move its own
            // hover area out from under a stationary pointer and cause chatter.
            if (pointer) Skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
            float dx = x - previousX, dy = y - previousY;
            float length2 = dx * dx + dy * dy;
            bool swept = pointer && hadPointer && dt > 0 && length2 > .01f;
            bool bent = false;
            for (int side = 0; side < 2; ++side)
            {
                float hit = 0, hover = 0, push = side == 0 ? -1 : 1;
                if (pointer)
                {
                    // Three beans and the narrower neck up to the hook.
                    for (int k = 0; k < 4; ++k)
                    {
                        var seat = seats[side * 3 + Math.Min(k, 2)];
                        float wx = seat.WorldX, wy = seat.WorldY, radius = 175f;
                        if (k == 3)
                        {
                            wx = (wx + swings[side].WorldX) * .5f;
                            wy = (wy + swings[side].WorldY) * .5f;
                            radius = 100f;
                        }
                        float sx = wx - x, sy = wy - y;
                        float proximity = 1f - (sx * sx + sy * sy) / (radius * radius);
                        if (proximity > hover)
                        {
                            hover = proximity;
                            push = Math.Abs(sx) > 15f ? Math.Sign(sx) : (side == 0 ? -1 : 1);
                        }
                        if (!swept) continue;
                        // Include the entire pointer segment even on low frame rates.
                        float t = Math.Clamp(-(sx * dx + sy * dy) / length2, 0f, 1f);
                        sx += t * dx;
                        sy += t * dy;
                        hit = Math.Max(hit, 1f - (sx * sx + sy * sy) / (radius * radius));
                    }
                }
                float impulse = (dx + (side == 0 ? -.46f : .46f) * dy) * .56f * hit * hit;
                float angle = brush[side].Step(impulse, hover, push, dt);
                swings[side].Rotation += angle;
                bent |= angle != 0;
            }
            hadPointer = pointer;
            previousX = x;
            previousY = y;
            // Read the current breathing pose before rotating the faces. The pivots
            // are upstream of the aim bones, so the gaze cannot move its own origin.
            if (pointer && bent) Skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
            bool changed = false;
            for (int i = 0; i < Count; ++i)
            {
                var face = faces[occupant[i]];
                if (gaze[i].Step(pointer ? face.Pivot : null, x, y, dt) || dt == 0)
                {
                    face.Apply(gaze[i].X, gaze[i].Y);
                    changed = true;
                }
            }
            if (!pointer || changed) Skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
        }

        private struct PodMotion
        {
            private float angle, velocity, direction;

            public float Step(float impulse, float hover, float push, float dt)
            {
                if (hover == 0) direction = 0;
                else if (direction == 0) direction = Math.Abs(impulse) > .5f ? Math.Sign(impulse) : push;
                float amount = Math.Min(1f, hover * 1.8f);
                float target = direction * 5.8f * amount * amount * (3f - 2f * amount);
                if (impulse == 0 && velocity == 0 && angle == target) return angle;
                velocity = Math.Clamp(velocity + impulse, -110f, 110f);
                // Spring about the held angle, returning to Idle only on release.
                const float drag = 7.4f, frequency = 14f;
                float decay = MathF.Exp(-drag * dt);
                float sine = MathF.Sin(frequency * dt), cosine = MathF.Cos(frequency * dt);
                float offset = angle - target;
                float b = (velocity + drag * offset) / frequency;
                float next = decay * (offset * cosine + b * sine);
                velocity = decay * frequency * (b * cosine - offset * sine) - drag * next;
                angle = Math.Clamp(target + next, -8.5f, 8.5f);
                if (Math.Abs(angle - target) < .001f && Math.Abs(velocity) < .01f)
                {
                    angle = target;
                    velocity = 0;
                }
                return angle;
            }
        }

        private struct Gaze
        {
            // Gaze reaches much farther than the physical brush against a pod.
            private const float Enter = 1005f, Exit = 1125f;
            public float X, Y;
            private float vx, vy, elapsed;
            private bool watching;

            public bool Step(Bone pivot, float x, float y, float dt)
            {
                if (pivot != null)
                {
                    pivot.WorldToLocal(x, y, out x, out y);
                    float d2 = x * x + y * y;
                    float radius = watching ? Exit : Enter;
                    if (d2 <= radius * radius)
                    {
                        elapsed += dt;
                        watching |= elapsed >= .025f + .34f * MathF.Sqrt(d2) / Enter;
                    }
                    else
                    {
                        watching = false;
                        elapsed = 0;
                    }
                    if (watching)
                    {
                        float edge = Math.Clamp((Exit - MathF.Sqrt(d2)) / 240f, 0f, 1f);
                        float strength = edge * edge * (3f - 2f * edge) / MathF.Sqrt(d2 + 60f * 60f);
                        x *= strength;
                        y *= strength;
                    }
                    else x = y = 0;
                }
                else
                {
                    watching = false;
                    elapsed = 0;
                }
                if (X == x && Y == y && vx == 0 && vy == 0) return false;
                float speed = watching || x != 0 || y != 0 ? 22f : 13f;
                float decay = MathF.Exp(-speed * dt);
                Ease(ref X, ref vx, x, speed, decay, dt);
                Ease(ref Y, ref vy, y, speed, decay, dt);
                return true;
            }

            // Exact critically damped response, independent of the display frame rate.
            private static void Ease(ref float value, ref float velocity, float goal, float speed, float decay, float dt)
            {
                float offset = value - goal;
                float step = (velocity + speed * offset) * dt;
                value = goal + (offset + step) * decay;
                velocity = (velocity - speed * step) * decay;
                if (Math.Abs(value - goal) < .00005f && Math.Abs(velocity) < .001f)
                {
                    value = goal;
                    velocity = 0;
                }
            }
        }
    }
}

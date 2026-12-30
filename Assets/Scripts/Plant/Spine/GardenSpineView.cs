using Spine;
using UnityEngine;
using Animation = Spine.Animation;

namespace WeGrowPeas.SpineTest
{
    // The skeleton owns the visual parts. Gameplay events only start a clip or change attachments.
    public sealed class GardenSpineView : PlantSpineView
    {
        [SerializeField] private PlantKind kind;
        [SerializeField] private ParticleSystem waterParticle;
        private SprinklerSpray spray;
        private Animation idle, action, snow;
        private Bone brush;
        private float actionTime = -1f;
        private float lean, velocity;
        private Bone[] faces;
        private Vector2[] gaze;

        internal void Prepare()
        {
            if (Skeleton != null) return;
            Setup("GardenSpine/" + kind + ".", Vector3.zero, 50);
            Rebuild();
        }

        protected override Skeleton Bind(SkeletonData data)
        {
            var skeleton = new Skeleton(data);
            idle = data.FindAnimation("Idle");
            action = data.FindAnimation("Action");
            snow = data.FindAnimation("Weather/Snow");
            brush = skeleton.FindBone("brush");
            int count = kind switch
            {
                PlantKind.Nepenthes => 1,
                PlantKind.ChiliPepper => 2,
                _ => 0
            };
            faces = new Bone[count];
            gaze = new Vector2[count];
            for (int i = 0; i < count; i++) faces[i] = skeleton.FindBone("look-" + i);
            return skeleton;
        }

        public void PlayAction()
        {
            actionTime = 0;
            if (waterParticle && Skeleton != null)
            {
                spray ??= new SprinklerSpray(Skeleton, transform, waterParticle, Unit);
                spray.Begin();
            }
        }

        private void Sample(Animation clip, float t) =>
            clip.Apply(Skeleton, t, t, false, null, 1, MixBlend.Replace, MixDirection.In);

        protected override void SampleSnow(float amount) => Sample(snow, amount * snow.Duration);

        protected override void Pose(float seconds, float dt)
        {
            Sample(idle, seconds);
            if (actionTime >= 0)
            {
                actionTime = Mathf.Min(actionTime + Time.deltaTime, action.Duration);
                Sample(action, actionTime);
                if (actionTime >= action.Duration) actionTime = -1;
            }

            Vector2 pointer = default;
            bool hover = Application.isFocused && TryPointer(Camera.main, Input.mousePosition, out pointer);
            float influence = hover ? 1f - Mathf.SmoothStep(0, 1, pointer.magnitude / 690f) : 0;
            float bend = kind == PlantKind.Sprinkler ? .4f : kind == PlantKind.MoneyTree ? 2.2f : 4.2f;
            float target = influence * bend * Mathf.Clamp(pointer.x / 170f, -1, 1);
            // Damped spring, evaluated in local space about the fixed soil contact.
            float decay = Mathf.Exp(-12f * dt);
            float error = lean - target;
            float sine = Mathf.Sin(17f * dt), cosine = Mathf.Cos(17f * dt);
            float impulse = (velocity + 12f * error) / 17f;
            lean = target + decay * (error * cosine + impulse * sine);
            velocity = decay * (velocity * cosine - (12f * impulse + 17f * error) * sine);
            float floodBend = kind switch
            {
                PlantKind.Sprinkler => 8f,
                PlantKind.MoneyTree => 14f,
                PlantKind.Nepenthes => 21f,
                PlantKind.ChiliPepper => 26f,
                _ => 23f
            };
            brush.Rotation = lean + FloodLean(floodBend);

            if (faces.Length > 0)
            {
                Skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
                for (int i = 0; i < faces.Length; i++)
                {
                    Bone b = faces[i];
                    Vector2 delta = pointer - new Vector2(b.WorldX, b.WorldY);
                    float distance = delta.magnitude;
                    float weight = hover ? Mathf.SmoothStep(0, 1, (1110f - distance) / 370f) : 0;
                    float speed = Mathf.Lerp(18, 5, distance / 1110f);
                    gaze[i] = Vector2.Lerp(gaze[i], delta * (weight / (distance + 50f)), 1f - Mathf.Exp(-speed * dt));
                    float travel = kind == PlantKind.Nepenthes ? 41 : 24;
                    b.X = b.Data.X + gaze[i].x * travel;
                    b.Y = b.Data.Y + gaze[i].y * travel * .55f;
                    b.ScaleX = 1 - .12f * Mathf.Abs(gaze[i].x);
                }
            }
            Skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
            spray?.Step(Time.deltaTime);
        }
    }
}

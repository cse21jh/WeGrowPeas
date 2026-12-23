using Spine;
using UnityEngine;

namespace WeGrowPeas.SpineTest
{
    // Follow the deformed nozzle until release, then solve each flight in world space.
    internal sealed class SprinklerSpray
    {
        private const float Gravity = 9.81f;
        private const float Height = .59f; // nozzle above the soil in the garden view
        private const float Interval = 1f / 54f;
        private const float Shutoff = 1.78f;
        private const int Capacity = 128;
        private readonly Slot[] plates = new Slot[3];
        private readonly Vector2[] previous = new Vector2[9];
        private readonly Vector2[] ports = new Vector2[9];
        private readonly Drop[] drops = new Drop[Capacity];
        private readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[Capacity];
        private readonly System.Random random;
        private readonly float[] vertices;
        private readonly Transform stem;
        private readonly ParticleSystem water;
        private readonly Bone rotor;
        private readonly float unit;
        private int count, sequence;
        private float time, next;

        private struct Drop
        {
            public Vector2 origin, drift;
            public float speed, diameter, age, flight;
            public bool splash;
        }

        public SprinklerSpray(Skeleton skeleton, Transform stem, ParticleSystem water, float unit)
        {
            this.stem = stem;
            this.water = water;
            this.unit = unit;
            random = new System.Random(stem.GetInstanceID());
            rotor = skeleton.FindBone("rotor");
            for (int i = 0; i < plates.Length; i++)
                plates[i] = skeleton.FindSlot("nozzle-" + i + "-plate");
            vertices = new float[((MeshAttachment)plates[0].Attachment).WorldVerticesLength];
        }

        public void Begin()
        {
            time = 0;
            next = .055f;
            sequence = 0;
            SamplePorts();
            // Unity batches the billboards. Only one clock advances their positions.
            if (!water.isPaused)
            {
                water.Play(false);
                water.Pause(false);
            }
        }

        private void SamplePorts()
        {
            // project-head.cjs builds two reversed columns. The three holes on
            // plate.svg lie on the middle row at x = 351, 404, 457 of 508.
            for (int arm = 0; arm < plates.Length; arm++)
            {
                var slot = plates[arm];
                var mesh = (MeshAttachment)slot.Attachment;
                mesh.ComputeWorldVertices(slot, vertices);
                int tip = vertices.Length / 4 - 1;
                int baseIndex = vertices.Length - 2 - tip;
                var a = new Vector2(vertices[baseIndex], vertices[baseIndex + 1]);
                var b = new Vector2(vertices[tip], vertices[tip + 1]);
                for (int i = 0; i < 3; i++)
                    ports[arm * 3 + i] = Vector2.Lerp(a, b, (351 + 53 * i) / 508f) * unit;
            }
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private void Launch(int port, float dt, float age)
        {
            Vector2 motion = (ports[port] - previous[port]) / dt;
            Vector2 source = ports[port] - motion * age;
            Vector2 radial = source - unit * new Vector2(rotor.WorldX, rotor.WorldY);
            // Recover the ground direction before projecting it back onto the tilted field.
            radial.y /= .55f;
            radial.Normalize();
            radial.y *= .55f;
            Vector2 velocity = radial * Range(.68f, 1.22f) + .25f * motion;
            float pressure = Mathf.SmoothStep(.72f, 1, next / .2f)
                * Mathf.SmoothStep(.6f, 1, (Shutoff - next) / .22f);
            Emit(stem.TransformPoint(source), stem.TransformVector(velocity * pressure),
                Range(2.45f, 3.55f) * pressure, Range(.18f, .265f), age, false);
        }

        private void Emit(Vector2 point, Vector2 drift, float speed, float size, float age, bool splash)
        {
            if (count >= Capacity) return;
            float height = splash ? 0 : Height;
            drops[count++] = new Drop
            {
                origin = point, drift = drift, speed = speed, diameter = size, age = age,
                flight = (speed + Mathf.Sqrt(speed * speed + 2 * Gravity * height)) / Gravity,
                splash = splash
            };
        }

        public void Step(float dt)
        {
            if (dt <= 0 || (count == 0 && next >= Shutoff)) return;
            time += dt;
            for (int i = 0; i < count; i++) drops[i].age += dt;
            if (next < Shutoff)
            {
                System.Array.Copy(ports, previous, ports.Length);
                SamplePorts();
                while (next < Shutoff && next <= time)
                {
                    int arm = sequence % 3;
                    Launch(3 * arm + (sequence / 3 + arm) % 3, dt, time - next);
                    sequence++;
                    next += Interval;
                }
            }

            for (int i = 0; i < count; i++)
            {
                var d = drops[i];
                float t = d.age;
                if (t >= d.flight)
                {
                    drops[i--] = drops[--count];
                    if (!d.splash)
                    {
                        Vector2 hit = d.origin + d.drift * d.flight - Vector2.up * Height;
                        for (int sign = -1; sign <= 1; sign += 2)
                            Emit(hit, .18f * d.drift + Vector2.right * sign * Range(.28f, .67f),
                                Range(.49f, .91f), d.diameter * Range(.38f, .55f), t - d.flight, true);
                    }
                    continue;
                }
                Vector2 point = d.origin + d.drift * t + Vector2.up * ((d.speed - .5f * Gravity * t) * t);
                Vector2 v = d.drift + Vector2.up * (d.speed - Gravity * t);
                float stretch = Mathf.SmoothStep(.66f, 1.17f, v.magnitude / 3.7f);
                float fade = Mathf.Clamp01((d.flight - t) / (d.splash ? .11f : .035f));
                float size = d.diameter * (d.splash ? Mathf.Sqrt(fade) : 1f);
                particles[i] = new ParticleSystem.Particle
                {
                    position = new Vector3(point.x, point.y, stem.position.z),
                    rotation = Mathf.Atan2(-v.x, -v.y) * Mathf.Rad2Deg,
                    startSize3D = new Vector3(size / Mathf.Sqrt(stretch), size * stretch, size),
                    startColor = new Color(1, 1, 1, fade), startLifetime = d.flight,
                    remainingLifetime = d.flight - t
                };
            }
            water.SetParticles(particles, count);
            if (count == 0 && next >= Shutoff)
                water.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}

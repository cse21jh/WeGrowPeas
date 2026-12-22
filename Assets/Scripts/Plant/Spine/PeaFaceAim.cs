using System;
using System.Collections.Generic;
using Spine;

namespace WeGrowPeas.SpineTest
{
    /// <summary>Sample only this pea's tracks in the shared spherical aim clips.</summary>
    public sealed class PeaFaceAim
    {
        public const float MaxYaw = 32f;
        public const float MaxPitch = 16f;
        // The end of AimArc is authored at 40 degrees, including headroom for diagonals.
        private const double ArcLimit = 40 * Math.PI / 180.0;
        private readonly Timeline[] bearing;
        private readonly Timeline[] arc;
        private readonly float bearingDuration, arcDuration;
        internal readonly Bone Pivot;
        public Skeleton Skeleton { get; }

        public PeaFaceAim(Skeleton skeleton, string role)
        {
            Skeleton = skeleton ?? throw new ArgumentNullException(nameof(skeleton));
            Pivot = skeleton.FindBone(role + "-pivot");
            bearing = Tracks("AimBearing", role + "-", out bearingDuration);
            arc = Tracks("AimArc", role + "-", out arcDuration);
        }

        private Timeline[] Tracks(string name, string prefix, out float duration)
        {
            var clip = Skeleton.Data.FindAnimation(name);
            var tracks = new List<Timeline>(2);
            foreach (Timeline track in clip.Timelines)
                if (track is IBoneTimeline bone &&
                    Skeleton.Bones.Items[bone.BoneIndex].Data.Name.StartsWith(prefix, StringComparison.Ordinal))
                    tracks.Add(track);
            if (tracks.Count == 0 || Pivot == null)
                throw new InvalidOperationException($"Missing PeaIdle face controls for {prefix} in {name}");
            duration = clip.Duration;
            return tracks.ToArray();
        }

        /// <summary>Call after AnimationState.Apply, before updating world transforms. +X right, +Y up.</summary>
        public void Apply(float x, float y)
        {
            double yaw = Math.Max(-1f, Math.Min(1f, x)) * MaxYaw * Math.PI / 180.0;
            double pitch = Math.Max(-1f, Math.Min(1f, y)) * MaxPitch * Math.PI / 180.0;
            double nx = Math.Sin(yaw) * Math.Cos(pitch);
            double ny = Math.Sin(pitch);
            double nz = Math.Cos(yaw) * Math.Cos(pitch);
            double radius = Math.Sqrt(nx * nx + ny * ny);
            double azimuth = radius > 0 ? Math.Atan2(ny, nx) : 0;
            // Sample directly. Smoothing happens in Cartesian coordinates before this step,
            // so crossing the -180/+180 seam never causes the face to spin.
            Sample(bearing, bearingDuration * (0.5 + azimuth / (2 * Math.PI)));
            Sample(arc, arcDuration * Math.Atan2(radius, nz) / ArcLimit);
        }

        private void Sample(Timeline[] tracks, double time)
        {
            float t = (float)time;
            foreach (Timeline track in tracks)
                track.Apply(Skeleton, t, t, null, 1f, MixBlend.Replace, MixDirection.In);
        }
    }
}

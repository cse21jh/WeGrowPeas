using System;
using Spine;

namespace WeGrowPeas.SpineTest
{
    /// <summary>One shared spherical look direction for all six face meshes.</summary>
    public sealed class PeaFaceAim
    {
        public const float MaxYaw = 32f;
        public const float MaxPitch = 16f;
        // The end of AimArc is authored at 40 degrees, including headroom for diagonals.
        private const double ArcLimit = 40 * Math.PI / 180.0;
        private readonly Animation bearing;
        private readonly Animation arc;
        public Skeleton Skeleton { get; }

        public PeaFaceAim(Skeleton skeleton)
        {
            Skeleton = skeleton ?? throw new ArgumentNullException(nameof(skeleton));
            bearing = skeleton.Data.FindAnimation("AimBearing");
            arc = skeleton.Data.FindAnimation("AimArc");
            if (bearing == null || arc == null)
                throw new ArgumentException("PeaIdle needs AimBearing and AimArc.", nameof(skeleton));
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
            Sample(bearing, 0.5 + azimuth / (2 * Math.PI));
            Sample(arc, Math.Atan2(radius, nz) / ArcLimit);
        }

        private void Sample(Animation clip, double normalized)
        {
            float t = (float)(normalized * clip.Duration);
            clip.Apply(Skeleton, t, t, false, null, 1f, MixBlend.Replace, MixDirection.In);
        }
    }
}

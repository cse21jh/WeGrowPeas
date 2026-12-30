using System.Collections.Generic;
using Spine;
using UnityEngine;

namespace WeGrowPeas.SpineTest
{
    public sealed class PeaSpineView : PlantSpineView
    {
        private PeaSpineRig rig;
        private Transform target;
        private Vector2 aim;
        private bool followMouse = true;

        public void SetTarget(Transform value) { followMouse = false; target = value; aim = Vector2.zero; }
        public void SetLook(Vector2 value) { followMouse = false; target = null; aim = value; }
        public void FollowMouse() { followMouse = true; target = null; aim = Vector2.zero; }

        protected override Skeleton Bind(SkeletonData data)
        {
            rig = new PeaSpineRig(data);
            return rig.Skeleton;
        }

        protected override void SampleSnow(float amount) => rig.SetSnow(amount);

        internal void SetTraits(List<GeneticTrait> traits)
        {
            if (rig == null) Setup("PeaSpine/PeaIdle.", new Vector3(-.015f, -.488f, 0), 1);
            rig.SetTraits(traits);
        }

        internal List<Vector2> GetTraitFaces()
        {
            var faces = new List<Vector2>(PeaSpineRig.Count);
            if (rig != null)
                for (int i = 0; i < PeaSpineRig.Count; i++)
                    faces.Add(new Vector2((int)rig.VisualAt(i), rig.FaceAt(i)));
            return faces;
        }

        internal void Dress(bool gold)
        {
            if (rig == null) return; // Golden soil may be applied before SetTraits.
            rig.Dress(gold);
            if (SnowAmount > 0f) rig.SetSnow(SnowAmount);
            if (HasShadow) rig.Skeleton.FindSlot("contact").Attachment = null;
            Rebuild();
        }

        protected override void Pose(float seconds, float dt)
        {
            Vector2 desired = aim;
            bool pointer = followMouse && Application.isFocused &&
                TryPointer(Camera.main, Input.mousePosition, out desired);
            if (!pointer)
            {
                if (target != null)
                {
                    Vector3 local = transform.InverseTransformPoint(target.position);
                    desired = new Vector2(local.x / .52f, local.y / .42f);
                }
                desired.x = Mathf.Clamp(desired.x, -1, 1);
                desired.y = Mathf.Clamp(desired.y, -1, 1);
            }
            // The pea's root sits at the stake. Its two hanging pods retain their own swing.
            var root = Skeleton.RootBone;
            root.Rotation = root.Data.Rotation + FloodLean(23f);
            rig.PoseInteractive(seconds, dt, pointer, desired.x, desired.y);
        }
    }
}

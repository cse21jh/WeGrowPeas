using Spine;
using Spine.Unity;
using UnityEngine;

namespace WeGrowPeas.SpineTest
{
    [DisallowMultipleComponent, RequireComponent(typeof(SkeletonAnimation))]
    public sealed class PeaLookTarget : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.01f)] private float followSeconds = 0.095f;
        [SerializeField, Min(0.01f)] private float returnSeconds = 0.19f;
        private SkeletonAnimation actor;
        private PeaFaceAim aim;
        private Bone left, right;
        private Vector2 manual, current, velocity;

        public void SetTarget(Transform value)
        {
            target = value;
            manual = Vector2.zero;
        }

        public void ClearTarget() => SetTarget(null);

        // In the skeleton's local axes. Positive X faces right and positive Y looks up.
        public void SetLook(Vector2 direction)
        {
            target = null;
            manual = new Vector2(Mathf.Clamp(direction.x, -1, 1), Mathf.Clamp(direction.y, -1, 1));
        }

        private void OnEnable()
        {
            actor = GetComponent<SkeletonAnimation>();
            actor.UpdateLocal += Pose;
        }

        private void OnDisable()
        {
            if (actor != null) actor.UpdateLocal -= Pose;
            aim?.Apply(0, 0);
            aim = null;
            current = velocity = Vector2.zero;
        }

        private void Pose(ISkeletonAnimation animated)
        {
            Skeleton skeleton = actor.Skeleton;
            if (skeleton == null) return;
            if (aim == null || aim.Skeleton != skeleton)
            {
                left = skeleton.FindBone("pest");
                right = skeleton.FindBone("rain");
                if (left == null || right == null || skeleton.Data.FindAnimation("AimArc") == null
                    || skeleton.Data.FindAnimation("AimBearing") == null)
                {
                    Debug.LogError("PeaLookTarget needs the PeaIdle skeleton with the two spherical aim controls.", this);
                    enabled = false;
                    return;
                }
                aim = new PeaFaceAim(skeleton);
            }

            Vector2 desired = manual;
            if (target != null && target.gameObject.activeInHierarchy)
            {
                // The previous frame’s middle peas are in the skeleton renderer's local plane.
                Vector2 a = new Vector2(left.WorldX, left.WorldY);
                Vector2 b = new Vector2(right.WorldX, right.WorldY);
                Vector2 delta = (Vector2)transform.InverseTransformPoint(target.position) - (a + b) * 0.5f;
                float radius = Mathf.Max(0.0001f, (b - a).magnitude * 0.65f);
                desired = Vector2.ClampMagnitude(delta / radius, 1);
                desired.x *= Mathf.Sign(skeleton.ScaleX);
                desired.y *= Mathf.Sign(skeleton.ScaleY);
            }
            float duration = desired == Vector2.zero ? returnSeconds : followSeconds;
            current = Vector2.SmoothDamp(current, desired, ref velocity, duration);
            aim.Apply(current.x, current.y);
        }
    }
}

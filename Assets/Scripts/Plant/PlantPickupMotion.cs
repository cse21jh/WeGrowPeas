using UnityEngine;

// Animate the stem independently of the soil, collider and hold UI. The plant
// root only starts following the cursor after the hold has completed.
internal sealed class PlantPickupMotion
{
    private readonly Transform plant, stem;
    private readonly Vector3 rest, scale, anchor, stemAnchor;
    private readonly Quaternion rotation;
    private Vector3 pressPoint, followVelocity, landingOffset;
    private Vector2 reach;
    private float tilt, stretch, startTilt, startStretch, impact, elapsed;

    public Vector3 Origin { get; private set; }
    public Vector3 RootPosition => stem.TransformPoint(stemAnchor);
    private bool moved;

    public PlantPickupMotion(Transform plant, Transform stem, Vector2 groundAnchor)
    {
        this.plant = plant;
        this.stem = stem;
        rest = stem.localPosition;
        scale = stem.localScale;
        rotation = stem.localRotation;
        anchor = groundAnchor;
        stemAnchor = stem.InverseTransformPoint(plant.TransformPoint(anchor));
    }

    public void Begin(Vector3 pointer)
    {
        Origin = plant.position;
        pressPoint = pointer;
        reach = Vector2.zero;
        followVelocity = Vector3.zero;
        moved = false;
    }

    private Vector2 PointerDelta(Vector3 pointer) => plant.InverseTransformVector(pointer - pressPoint);

    private static bool PastTapRadius(Vector2 delta) => delta.sqrMagnitude > .1f * .1f;
    public bool IsTap(Vector3 pointer) => !moved && !PastTapRadius(PointerDelta(pointer));

    public void Pull(Vector3 pointer, float progress, float dt)
    {
        moved |= PastTapRadius(PointerDelta(pointer));
        // An off-centre press should lean towards the cursor even if it stays still.
        Vector2 target = plant.InverseTransformPoint(pointer) - rest;
        float height = Mathf.Max(.1f, rest.y - anchor.y);
        target = Vector2.ClampMagnitude(target / height, 1f);
        reach = Vector2.Lerp(reach, target, 1f - Mathf.Exp(-18f * dt));
        float tension = .55f * Mathf.SmoothStep(0, 1, progress / .6f) + .45f * progress;
        float length = .09f + .14f * reach.y + .055f * Mathf.Abs(reach.x);
        Pose(Vector3.zero, -22f * reach.x * tension, length * tension);
    }

    public void Lift()
    {
        startTilt = tilt;
        startStretch = stretch;
        elapsed = 0;
        plant.position = Origin + Vector3.back * .1f;
    }

    public void Follow(Vector3 pointer, float dt)
    {
        elapsed += dt;
        // Ease into cursor tracking so an off-center grab still pops upward.
        var goal = Vector3.Lerp(Origin, pointer, Mathf.SmoothStep(0, 1, elapsed / .105f));
        goal.z = Origin.z - .1f;
        plant.position = Vector3.SmoothDamp(plant.position, goal, ref followVelocity,
            .085f, Mathf.Infinity, dt);

        float recoil = Mathf.Sin(19f * elapsed) * Mathf.Exp(-12f * elapsed);
        float tension = Mathf.Exp(-16f * elapsed);
        var lift = Vector3.up * (.045f * (1f - tension) + .5f * recoil);
        Pose(lift, startTilt * tension, startStretch * tension + .12f * recoil);
    }

    // The grid has already decided where this plant belongs. Preserve the
    // visible position at release, then settle onto that exact spot.
    public void Land(Vector3 visibleRoot, float strength)
    {
        landingOffset = plant.InverseTransformPoint(visibleRoot) - anchor;
        landingOffset.z = 0;
        startTilt = tilt;
        startStretch = stretch;
        impact = strength;
        elapsed = 0;
        Settle(0);
    }

    public bool Settle(float dt)
    {
        elapsed += dt;
        float t = Mathf.Clamp01(elapsed / .23f);
        if (t >= 1)
        {
            ResetPose();
            return true;
        }
        float remaining = 1f - Mathf.SmoothStep(0, 1, t / .58f);
        float squash = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.26f, 1f, t));
        squash *= squash * impact;
        Pose(landingOffset * remaining, startTilt * remaining, startStretch * remaining - .085f * squash);
        return false;
    }

    private void Pose(Vector3 offset, float angle, float amount)
    {
        tilt = angle;
        stretch = amount;
        // Compensate for the sprite's centre pivot so the root stays on the soil.
        var turn = Quaternion.AngleAxis(angle, Vector3.forward) * rotation;
        var size = new Vector3(scale.x * (1f - .7f * amount), scale.y * (1f + amount), scale.z);
        stem.localScale = size;
        stem.SetLocalPositionAndRotation(anchor + offset - turn * Vector3.Scale(stemAnchor, size), turn);
    }

    public void ResetPose()
    {
        tilt = stretch = 0;
        stem.SetLocalPositionAndRotation(rest, rotation);
        stem.localScale = scale;
    }
}

using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

/// <summary>One additive camera correction shared by the garden and its overlay cameras.</summary>
[DisallowMultipleComponent]
public sealed class FloodCameraShake : CinemachineExtension
{
    public Vector3 Offset { get; set; }

    private Vector3 previousOffset;
    private bool attached;
    private bool createdForFlood;

    public static FloodCameraShake[] Attach()
    {
        var result = new List<FloodCameraShake>(4);
        foreach (var controller in FindObjectsByType<VcamController>(FindObjectsSortMode.None))
        {
            var camera = controller.Vcam;
            if (!camera || !camera.isActiveAndEnabled) continue;

            if (!camera.TryGetComponent<FloodCameraShake>(out var shake))
            {
                shake = camera.gameObject.AddComponent<FloodCameraShake>();
                shake.createdForFlood = true;
            }
            if (shake.attached || !shake.enabled) continue;

            shake.previousOffset = shake.Offset;
            shake.Offset = Vector3.zero;
            shake.attached = true;
            result.Add(shake);
        }
        return result.ToArray();
    }

    public void Release()
    {
        if (!attached) return;
        Offset = previousOffset;
        previousOffset = Vector3.zero;
        attached = false;
        if (createdForFlood)
        {
            enabled = false;
            Destroy(this);
        }
    }

    // Vary the phase slowly to keep the rumble irregular without randomizing each camera.
    public static Vector3 Sample(float age, float amplitude)
    {
        float t = age * (2f * Mathf.PI);
        float x = Mathf.Sin(10.6f * t + .56f * Mathf.Sin(1.7f * t));
        float y = Mathf.Sin(11.5f * t + .43f * Mathf.Sin(2.1f * t) + 1.2f);
        return new Vector3(.8f * x, .6f * y, 0f) * amplitude;
    }

    protected override void PostPipelineStageCallback(
        CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
        ref CameraState state, float deltaTime)
    {
        if (stage == CinemachineCore.Stage.Noise && deltaTime >= 0f)
            state.PositionCorrection += previousOffset + Offset;
    }
}

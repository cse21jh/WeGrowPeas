using System.Collections.Generic;
using UnityEngine;
using WeGrowPeas.SpineTest;

/// <summary>
/// Attach to an always active object beside FloodEffect. One continuous surface
/// covers both soil and lawn and stays alive after the wave has left the camera.
/// </summary>
[DisallowMultipleComponent, DefaultExecutionOrder(-50)]
public sealed class GardenFloodWake : MonoBehaviour
{
    [SerializeField] private SpriteRenderer flood;
    [SerializeField] private Transform grassRoot;
    [SerializeField] private SpriteRenderer garden;
    [SerializeField] private Material puddles;
    [SerializeField, Min(.1f)] private float drySeconds = 6f;

    [SerializeField, Range(0, .12f)] private float shakeDistance = .065f;
    private FloodCameraShake[] cameras = System.Array.Empty<FloodCameraShake>();
    private PlantSpineView[] plants = System.Array.Empty<PlantSpineView>();

    private static readonly int Wake = Shader.PropertyToID("_FloodWake");
    private static readonly int Tail = Shader.PropertyToID("_Tail");
    private static readonly int Dry = Shader.PropertyToID("_Dry");
    private static readonly int Age = Shader.PropertyToID("_Age");
    private static readonly int Seed = Shader.PropertyToID("_Seed");

    private MaterialPropertyBlock block;
    private readonly List<MeshRenderer> grass = new List<MeshRenderer>();
    private SpriteRenderer pools;
    private int cycle;
    private bool sweeping, hasWake;
    private float front, tail, age, elapsed;

    public void Bind(SpriteRenderer source, Transform patches, SpriteRenderer ground, Material water)
    {
        ClearWake();
        flood = source;
        grassRoot = patches;
        garden = ground;
        puddles = water;
    }

    private void BeginWake()
    {
        block ??= new MaterialPropertyBlock();
        age = elapsed = 0;
        hasWake = true;
        cameras = FloodCameraShake.Attach();
        plants = FindObjectsByType<PlantSpineView>(FindObjectsSortMode.None);
        grass.Clear();
        if (grassRoot) grassRoot.GetComponentsInChildren(true, grass);
        if (!garden || !garden.sprite || !puddles || !flood.sprite) return;
        if (!pools)
        {
            var obj = new GameObject("Flood puddles");
            pools = obj.AddComponent<SpriteRenderer>();
        }
        pools.gameObject.layer = garden.gameObject.layer;
        pools.transform.SetParent(garden.transform, false);
        pools.sprite = flood.sprite; // Same full-rect UVs as the flood.
        pools.sharedMaterial = puddles;
        pools.sortingLayerID = garden.sortingLayerID;
        pools.sortingOrder = garden.sortingOrder + 3;
        Vector3 groundSize = garden.sprite.bounds.size;
        Vector3 sourceSize = pools.sprite.bounds.size;
        pools.transform.localScale = new Vector3(groundSize.x / sourceSize.x, groundSize.y / sourceSize.y, 1);
        pools.enabled = true;
        cycle++;
    }

    private void LateUpdate()
    {
        bool flowing = flood && flood.enabled && flood.gameObject.activeInHierarchy;
        if (!flowing && !hasWake) return;
        if (flowing && !sweeping) BeginWake();
        if (flowing)
        {
            Bounds bounds = flood.bounds;
            front = bounds.min.x + 1.56f;
            // Slow the final draining film while the main flood keeps its full speed.
            float back = bounds.max.x - 6f;
            tail = Mathf.Max(back, 8.5f + .48f * (back - 8.5f));
            DriveWaveMotion();
        }
        else
        {
            // Skipping never wets the part of the garden the leading edge did not reach.
            if (sweeping) ReleaseMotion();
            tail = front;
            elapsed += Time.deltaTime;
        }
        sweeping = flowing;
        age += Time.deltaTime;
        float dry = Mathf.Clamp01(elapsed / Mathf.Max(.1f, drySeconds));
        if (dry >= 1)
        {
            ClearWake();
            return;
        }
        SetGrass(new Vector4(front, dry, 1, 0));
        if (pools && pools.enabled)
        {
            block.Clear();
            block.SetFloat(Tail, tail);
            block.SetFloat(Dry, dry);
            block.SetFloat(Age, age);
            block.SetFloat(Seed, (cycle * 7.137f) % 71f);
            pools.SetPropertyBlock(block);
        }
    }

    private void DriveWaveMotion()
    {
        // The foam leads. A thin layer of water clings to the ground behind it.
        float entry = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10f, 2f, front));
        float exit = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-9.5f, 1f, tail));
        float hit = Mathf.Exp(-front * front / 31f);
        Vector3 shift = FloodCameraShake.Sample(age, shakeDistance * entry * exit * (.66f + .34f * hit));
        foreach (var lens in cameras)
            if (lens) lens.Offset = shift;

        foreach (var plant in plants)
        {
            if (!plant || !plant.isActiveAndEnabled) continue;
            Vector3 pos = plant.transform.position;
            float phase = pos.y * 1.9f + pos.x * 2.3f;
            float arrived = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.5f, 4.8f, pos.x - front));
            float force = .86f + .075f * Mathf.Sin(age * 12f + phase) + .052f * Mathf.Sin(age * 19f - phase);
            float release = Mathf.Clamp01((pos.x - tail + .45f) / 7f);
            float bend = force * (1 - Mathf.SmoothStep(0, 1, release * 1.7f));
            float spring = Mathf.Clamp01((release - .4f) / .6f);
            bend -= .115f * Mathf.Sin(Mathf.PI * spring);
            plant.SetFloodLean(arrived * bend);
        }
    }

    private void ReleaseMotion()
    {
        foreach (var lens in cameras)
            if (lens) lens.Release();
        foreach (var plant in plants)
            if (plant) plant.SetFloodLean(0);
        cameras = System.Array.Empty<FloodCameraShake>();
        plants = System.Array.Empty<PlantSpineView>();
    }

    private void SetGrass(Vector4 state)
    {
        foreach (MeshRenderer patch in grass)
        {
            if (!patch) continue;
            patch.GetPropertyBlock(block);
            block.SetVector(Wake, state);
            patch.SetPropertyBlock(block);
        }
    }

    private void ClearWake()
    {
        if (sweeping) ReleaseMotion();
        if (hasWake) SetGrass(Vector4.zero);
        if (pools) pools.enabled = false;
        sweeping = hasWake = false;
    }

    private void OnDisable() => ClearWake();

    private void OnDestroy()
    {
        if (pools) Destroy(pools.gameObject);
    }
}

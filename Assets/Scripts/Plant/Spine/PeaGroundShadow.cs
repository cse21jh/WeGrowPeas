using UnityEngine;
using UnityEngine.Rendering;

namespace WeGrowPeas.SpineTest
{
    // Rasterize the same animated vertices into one small alpha mask. Blurring
    // the merged silhouette avoids dark seams between beans and overlapping pods.
    internal sealed class PeaGroundShadow
    {
        // Drift, ground depth, width and opacity relative to midday.
        private static readonly Vector4 Day = new Vector4(.32f, .30f, 1f, 1f);
        private static readonly Vector4 Dusk = new Vector4(.64f, .41f, 1.03f, .88f);
        private static readonly Vector4 Night = new Vector4(-.14f, .17f, .82f, .58f);
        private static readonly int Projection = Shader.PropertyToID("_Projection");
        private readonly WaveManager waves;
        private float previousNight = -1f;
        private readonly CommandBuffer commands = new CommandBuffer { name = "Pea silhouette" };
        private readonly RenderTexture mask;
        private readonly GameObject ground;
        private readonly Transform stem;
        private Quaternion lastRotation;
        private Vector3 lastScale;
        private readonly Material material;
        private readonly Mesh mesh;
        private readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        private float dissolve = -1;

        public PeaGroundShadow(Transform plant, Vector3 stake, Mesh source, Material shared)
        {
            stem = plant;
            material = shared;
            mesh = source;
            if (GameManager.Instance) waves = GameManager.Instance.waveManager;
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8)
                ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
            mask = new RenderTexture(144, 48, 0, format, RenderTextureReadWrite.Linear)
            {
                name = "Pea silhouette", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            mask.Create();
            // Taller crops need room for the low-angle silhouette at dusk.
            var footprint = plant.parent && plant.parent.TryGetComponent<MovablePlant>(out _)
                ? new Vector4(.08f, -.19f, 1.8f, .60f)
                : new Vector4(.28f, -.28f, 2.58f, .85f);
            material.SetVector("_Stake", stake);
            material.SetVector("_Footprint", footprint);
            ground = new GameObject("Pea shadow", typeof(MeshFilter), typeof(MeshRenderer), typeof(SortingGroup));
            ground.layer = plant.gameObject.layer;
            ground.transform.SetParent(plant, false);
            ground.transform.localPosition = stake + new Vector3(footprint.x, footprint.y);
            ground.transform.localScale = new Vector3(footprint.z, footprint.w, 1);
            // Keep the shadow on the soil while the stem stretches and pops up.
            if (plant.parent && plant.parent.TryGetComponent<MovablePlant>(out _))
                ground.transform.SetParent(plant.parent, true);
            ground.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var group = ground.GetComponent<SortingGroup>();
            group.sortAtRoot = true;
            group.sortingLayerName = "Shadow";
            var renderer = ground.GetComponent<MeshRenderer>();
            renderer.sortingLayerID = group.sortingLayerID;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            props.SetTexture("_Silhouette", mask);
            renderer.SetPropertyBlock(props);
            props.Clear();
        }

        public void Update(float value)
        {
            float night = waves ? waves.NightBlend : 0;
            if (night != previousNight)
            {
                previousNight = night;
                const float sunset = .45f;
                material.SetVector(Projection, night < sunset
                    ? Vector4.Lerp(Day, Dusk, Mathf.SmoothStep(0, 1, night / sunset))
                    : Vector4.Lerp(Dusk, Night, Mathf.SmoothStep(0, 1, (night - sunset) / (1 - sunset))));
            }
            var rotation = stem.localRotation;
            var scale = stem.localScale;
            if (dissolve != value || !mask.IsCreated() || rotation != lastRotation || scale != lastScale)
            {
                if (!mask.IsCreated()) mask.Create();
                lastRotation = rotation;
                lastScale = scale;
                dissolve = value;
                props.SetFloat(ShaderProps.DissolveAmount, value);
                commands.Clear();
                commands.SetRenderTarget(mask);
                commands.ClearRenderTarget(false, true, Color.clear);
                // Project the stretch and lean around the stake, without lifting the shadow.
                commands.DrawMesh(mesh, Matrix4x4.TRS(Vector3.zero, rotation, scale), material, 0, 1, props);
            }
            Graphics.ExecuteCommandBuffer(commands);
        }

        public void Dispose()
        {
            if (ground) Object.Destroy(ground);
            commands.Release();
            mask.Release();
            Object.Destroy(mask);
        }
    }
}

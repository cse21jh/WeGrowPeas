using System;
using System.Collections.Generic;
using System.IO;
using Spine;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WeGrowPeas.SpineTest
{
    // One material and one immutable skeleton definition for the field.
    // The atlas stores premultiplied sRGB values. PeaSpine.shader handles conversion.
    internal sealed class PlantSpineAssets : TextureLoader
    {
        private readonly string path;
        private static readonly Dictionary<string, PlantSpineAssets> cache = new();
        private readonly Texture2D texture;
        private int users;
        public readonly Material Material;
        public readonly Material Ground;
        public readonly SkeletonData Data;

        private PlantSpineAssets(string key)
        {
            path = key;
            var shader = Resources.Load<Shader>("PeaSpine/PeaSpine");
            var shadowShader = Resources.Load<Shader>("PeaSpine/PeaGroundShadow");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Unavailable PeaSpine shader");
            var atlas = new Atlas(new StringReader(Resources.Load<TextAsset>(path + "atlas").text), "", this);
            if (atlas.Pages.Count != 1) throw new InvalidDataException("Plant needs a single atlas page");
            atlas.FlipV();
            using (var stream = new MemoryStream(Resources.Load<TextAsset>(path + "skel").bytes))
                Data = new SkeletonBinary(atlas).ReadSkeletonData(stream);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true)
            {
                name = "Plant", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            if (!texture.LoadImage(Resources.Load<TextAsset>(path + "png").bytes, true))
            {
                Object.Destroy(texture);
                throw new InvalidDataException("Invalid Plant atlas image");
            }
            Material = new Material(shader) { name = "Plant", mainTexture = texture };
            if (shadowShader && shadowShader.isSupported)
                Ground = new Material(shadowShader) { name = "Pea shadow", mainTexture = texture };
        }

        public static PlantSpineAssets Acquire(string key)
        {
            if (!cache.TryGetValue(key, out var assets) || !assets.Material)
                cache[key] = assets = new PlantSpineAssets(key);
            ++assets.users;
            return assets;
        }

        public void Release()
        {
            if (--users != 0) return;
            Object.Destroy(Material);
            if (Ground) Object.Destroy(Ground);
            Object.Destroy(texture);
            cache.Remove(path);
        }

        // Page dimensions are already recorded in the Spine atlas.
        void TextureLoader.Load(AtlasPage page, string path) { }
        void TextureLoader.Unload(object textureObject) { }
    }

    // One dynamic mesh and one PMA atlas page per rig. Rebuild UVs only on outfit changes.
    [DisallowMultipleComponent]
    public abstract class PlantSpineView : MonoBehaviour
    {
        protected const float Unit = .001f;
        protected Vector3 Origin { get; private set; }
        protected Skeleton Skeleton { get; private set; }
        protected bool HasShadow => ground != null;
        protected abstract Skeleton Bind(SkeletonData data);
        protected abstract void Pose(float seconds, float dt);
        protected abstract void SampleSnow(float amount);
        protected float SnowAmount => snowAmount;
        private PlantSpineAssets assets;
        private static readonly int[] Quad = { 0, 1, 2, 2, 3, 0 };
        private Tween snowTween;
        private float snowAmount;
        internal Color Tint { get; set; } = Color.white;
        private Mesh mesh;
        private MeshRenderer display;
        private PeaGroundShadow ground;
        private MaterialPropertyBlock properties;
        private float[] buffer;
        private Vector3[] positions;
        private Color32[] colors;
        private float seconds;
        private float dissolve;
        private float floodPressure;

        // Positive pressure pushes the upper stem to world left. A small negative
        // value lets it spring past upright as the water releases it.
        public void SetFloodLean(float pressure) => floodPressure = Mathf.Clamp(pressure, -.15f, 1f);

        protected float FloodLean(float degrees)
        {
            if (floodPressure == 0f) return 0f;
            float facing = Mathf.Sign(transform.TransformVector(Vector3.right).x);
            return degrees * floodPressure * facing;
        }

        protected void OnDisable() => floodPressure = 0f;

        protected void Setup(string key, Vector3 origin, int order)
        {
            if (assets != null) return;
            Origin = origin;
            assets = PlantSpineAssets.Acquire(key);
            Skeleton = Bind(assets.Data);
            // Don't advance game RNG for a cosmetic phase offset.
            seconds = (uint)GetInstanceID() % 6400 * .001f;
            mesh = new Mesh { name = Skeleton.Data.Name ?? key };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            display = gameObject.AddComponent<MeshRenderer>();
            display.sharedMaterial = assets.Material;
            display.sortingLayerName = "Plant";
            display.sortingOrder = order;
            display.shadowCastingMode = ShadowCastingMode.Off;
            display.receiveShadows = false;
            var brush = Skeleton.FindBone("brush");
            var stake = brush == null ? Origin : new Vector3(brush.X, brush.Y, 0) * Unit;
            if (assets.Ground) ground = new PeaGroundShadow(transform, stake, mesh, assets.Ground);
            properties = new MaterialPropertyBlock();
            SetDissolve(dissolve);
        }

        internal void SetDissolve(float value)
        {
            // Appear can start before the first traits are assigned.
            dissolve = value;
            if (!display) return;
            properties.SetFloat(ShaderProps.DissolveAmount, value);
            display.SetPropertyBlock(properties);
        }

        internal void SetSnow(bool visible, float duration, Ease ease)
        {
            snowTween?.Kill();
            float targetAmount = visible ? 1f : 0f;
            if (duration <= 0f || Mathf.Approximately(snowAmount, targetAmount))
            {
                SetSnowAmount(targetAmount);
                return;
            }
            snowTween = DOTween.To(() => snowAmount, SetSnowAmount, targetAmount, duration)
                .SetEase(ease).SetLink(gameObject)
                .OnKill(() => snowTween = null);
        }

        private void SetSnowAmount(float value)
        {
            snowAmount = Mathf.Clamp01(value);
            if (Skeleton != null) SampleSnow(snowAmount);
        }

        protected void Rebuild()
        {
            var uv = new List<Vector3>(1024);
            var indices = new List<int>(4096);
            int max = 8;
            foreach (Slot slot in Skeleton.DrawOrder)
            {
                if (slot.Attachment == null) continue;
                var region = slot.Attachment as RegionAttachment;
                var sheet = slot.Attachment as MeshAttachment;
                float gold = slot.Attachment.Name.StartsWith("gold-", StringComparison.Ordinal)
                    || slot.Data.Name == "crown" ? 1f : 0f;
                float[] coords = region != null ? region.UVs : sheet.UVs;
                max = Math.Max(max, coords.Length);
                foreach (int index in region != null ? Quad : sheet.Triangles)
                    indices.Add(uv.Count + index);
                for (int j = 0; j < coords.Length; j += 2)
                    uv.Add(new Vector3(coords[j], coords[j + 1], gold));
            }
            positions = new Vector3[uv.Count];
            colors = new Color32[uv.Count];
            buffer = new float[max];
            mesh.Clear();
            RenderPose();
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2.2f, 2.3f, .1f));
            ground?.Update(dissolve);
        }

        protected void LateUpdate()
        {
            if (positions == null) return;
            seconds = (seconds + Time.deltaTime) % 6.4f;
            RenderPose(Mathf.Min(Time.deltaTime, .05f));
            ground?.Update(dissolve);
        }

        // Project once per plant. The rig tests the distance to each moving pivot.
        protected bool TryPointer(Camera camera, Vector2 screen, out Vector2 point)
        {
            point = default;
            if (!camera || !camera.pixelRect.Contains(screen)) return false;
            var ray = camera.ScreenPointToRay(screen);
            var plane = new Plane(transform.forward, transform.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            point = (transform.InverseTransformPoint(ray.GetPoint(distance)) - Origin) / Unit;
            return true;
        }

        private void RenderPose(float dt = 0)
        {
            Pose(seconds, dt);
            int cursor = 0;
            var tint = Tint;
            foreach (Slot slot in Skeleton.DrawOrder)
            {
                int n;
                if (slot.Attachment is RegionAttachment r)
                {
                    r.ComputeWorldVertices(slot, buffer, 0);
                    n = 8;
                }
                else if (slot.Attachment is MeshAttachment m)
                {
                    n = m.WorldVerticesLength;
                    if (slot.A <= 0f)
                    {
                        // Collapse hidden meshes without rebuilding indices for each weather change.
                        Array.Clear(positions, cursor, n / 2);
                        cursor += n / 2;
                        continue;
                    }
                    m.ComputeWorldVertices(slot, buffer);
                }
                else continue;
                Color32 color = new Color(tint.r, tint.g, tint.b, slot.A * tint.a);
                for (int j = 0; j < n; j += 2)
                {
                    positions[cursor] = Origin + new Vector3(buffer[j], buffer[j + 1], 0) * Unit;
                    colors[cursor++] = color;
                }
            }
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
        }

        protected void OnDestroy()
        {
            ground?.Dispose();
            if (mesh) Destroy(mesh);
            assets?.Release();
        }
    }
}

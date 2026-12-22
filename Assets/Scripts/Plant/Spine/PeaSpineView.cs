using System;
using System.Collections.Generic;
using System.IO;
using Spine;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WeGrowPeas.SpineTest
{
    // One material and one immutable skeleton definition for the field.
    // The atlas stores premultiplied sRGB values. PeaSpine.shader handles conversion.
    internal sealed class PeaSpineAssets : TextureLoader
    {
        private const string Path = "PeaSpine/PeaIdle.";
        private static PeaSpineAssets shared;
        private readonly Texture2D texture;
        private int users;
        public readonly Material Material;
        public readonly Material Ground;
        public readonly SkeletonData Data;

        private PeaSpineAssets()
        {
            var shader = Resources.Load<Shader>("PeaSpine/PeaSpine");
            var shadowShader = Resources.Load<Shader>("PeaSpine/PeaGroundShadow");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Unavailable PeaSpine shader");
            var atlas = new Atlas(new StringReader(Resources.Load<TextAsset>(Path + "atlas").text), "", this);
            if (atlas.Pages.Count != 1) throw new InvalidDataException("PeaIdle needs a single atlas page");
            atlas.FlipV();
            using (var stream = new MemoryStream(Resources.Load<TextAsset>(Path + "skel").bytes))
                Data = new SkeletonBinary(atlas).ReadSkeletonData(stream);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true)
            {
                name = "PeaIdle", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            if (!texture.LoadImage(Resources.Load<TextAsset>(Path + "png").bytes, true))
            {
                Object.Destroy(texture);
                throw new InvalidDataException("Invalid PeaIdle atlas image");
            }
            Material = new Material(shader) { name = "PeaIdle", mainTexture = texture };
            if (shadowShader && shadowShader.isSupported)
                Ground = new Material(shadowShader) { name = "Pea shadow", mainTexture = texture };
        }

        public static PeaSpineAssets Acquire()
        {
            if (shared == null || !shared.Material) shared = new PeaSpineAssets();
            ++shared.users;
            return shared;
        }

        public void Release()
        {
            if (--users != 0) return;
            Object.Destroy(Material);
            if (Ground) Object.Destroy(Ground);
            Object.Destroy(texture);
            shared = null;
        }

        // Page dimensions are already recorded in the Spine atlas.
        void TextureLoader.Load(AtlasPage page, string path) { }
        void TextureLoader.Unload(object textureObject) { }
    }

    // PeaIdle has one atlas page and uses only region and weighted mesh attachments.
    // Topology and UVs change only when traits change. No per-frame list construction.
    [DisallowMultipleComponent]
    public sealed class PeaSpineView : MonoBehaviour
    {
        private static readonly int[] Quad = { 0, 1, 2, 2, 3, 0 };
        private static readonly Vector3 Origin = new Vector3(-.015f, -.488f, 0);
        private const float Unit = .001f;
        private PeaSpineAssets assets;
        private PeaSpineRig rig;
        private PeaSpriteController[] holders;
        private SpriteRenderer stem;
        private Mesh mesh;
        private MeshRenderer display;
        private PeaGroundShadow ground;
        private MaterialPropertyBlock properties;
        private float[] buffer;
        private Vector3[] positions;
        private Color32[] colors;
        private float seconds;
        private float dissolve = -1;
        private Transform target;
        private Vector2 aim;
        private bool followMouse = true;

        public void SetTarget(Transform value) { followMouse = false; target = value; aim = Vector2.zero; }
        public void SetLook(Vector2 value) { followMouse = false; target = null; aim = value; }
        public void FollowMouse() { followMouse = true; target = null; aim = Vector2.zero; }

        internal void Initialize(SpriteRenderer source, PeaSpriteController[] sprites)
        {
            assets = PeaSpineAssets.Acquire();
            rig = new PeaSpineRig(assets.Data);
            stem = source;
            holders = sprites;
            // Don't advance game RNG for a cosmetic phase offset.
            seconds = (uint)GetInstanceID() % 6400 * .001f;
            var go = new GameObject("PeaIdle", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            display = go.GetComponent<MeshRenderer>();
            display.sharedMaterial = assets.Material;
            display.sortingLayerID = stem.sortingLayerID;
            display.sortingOrder = stem.sortingOrder + 1;
            display.shadowCastingMode = ShadowCastingMode.Off;
            display.receiveShadows = false;
            mesh = new Mesh { name = "PeaIdle" };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (assets.Ground) ground = new PeaGroundShadow(transform, Origin, mesh, assets.Ground);
            properties = new MaterialPropertyBlock();
            var shadow = transform.parent ? transform.parent.Find("shadow") : null;
            if (shadow && shadow.TryGetComponent(out SpriteRenderer oldShadow)) oldShadow.forceRenderingOff = true;
        }

        internal void SetTraits(List<GeneticTrait> traits)
        {
            rig.SetTraits(traits);
            for (int i = 0; i < holders.Length; i++)
                holders[i].ShowSpineTrait(rig.VisualAt(i), rig.FaceAt(i));
        }

        internal void Dress(bool gold)
        {
            rig.Dress(gold);
            if (ground != null) rig.Skeleton.FindSlot("contact").Attachment = null;
            var uv = new List<Vector2>(1024);
            var indices = new List<int>(4096);
            int max = 8;
            foreach (Slot slot in rig.Skeleton.DrawOrder)
            {
                if (slot.Attachment == null) continue;
                var region = slot.Attachment as RegionAttachment;
                var sheet = slot.Attachment as MeshAttachment;
                float[] coords = region != null ? region.UVs : sheet.UVs;
                max = Math.Max(max, coords.Length);
                foreach (int index in region != null ? Quad : sheet.Triangles)
                    indices.Add(uv.Count + index);
                for (int j = 0; j < coords.Length; j += 2)
                    uv.Add(new Vector2(coords[j], coords[j + 1]));
            }
            positions = new Vector3[uv.Count];
            colors = new Color32[uv.Count];
            buffer = new float[max];
            mesh.Clear();
            RenderPose();
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1.4f, 1.5f, .1f));
            ground?.Update(dissolve);
        }

        private void LateUpdate()
        {
            if (positions == null) return;
            seconds = (seconds + Time.deltaTime) % 6.4f;
            RenderPose(Mathf.Min(Time.deltaTime, .05f));
            ground?.Update(dissolve);
        }

        // Project once per plant. The rig tests the distance to each moving pivot.
        private bool TryPointer(Camera camera, Vector2 screen, out Vector2 point)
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
            rig.PoseInteractive(seconds, dt, pointer, desired.x, desired.y);
            int cursor = 0;
            var tint = stem.color;
            foreach (Slot slot in rig.Skeleton.DrawOrder)
            {
                int n;
                if (slot.Attachment is RegionAttachment r)
                {
                    r.ComputeWorldVertices(slot, buffer, 0);
                    n = 8;
                }
                else if (slot.Attachment is MeshAttachment m)
                {
                    m.ComputeWorldVertices(slot, buffer);
                    n = m.WorldVerticesLength;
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
            // Retain the original wind and snow effect transforms on each holder.
            for (int i = 0; i < holders.Length; ++i)
            {
                Bone seat = rig.Seat(i);
                var pos = Origin + new Vector3(seat.WorldX, seat.WorldY, 0) * Unit;
                var at = transform.TransformPoint(pos);
                var holder = holders[i].transform;
                at.z = holder.position.z;
                holder.position = at;
            }
            var material = stem.sharedMaterial;
            float value = material && material.HasFloat(ShaderProps.DissolveAmount)
                ? material.GetFloat(ShaderProps.DissolveAmount) : 0f;
            if (value != dissolve)
            {
                dissolve = value;
                properties.SetFloat(ShaderProps.DissolveAmount, value);
                display.SetPropertyBlock(properties);
            }
        }

        private void OnDestroy()
        {
            ground?.Dispose();
            if (mesh) Destroy(mesh);
            assets?.Release();
        }
    }
}

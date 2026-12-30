using System;
using System.IO;
using Spine;
using UnityEngine;

// One immutable atlas and one skeleton definition, with an independent pose
// per insect. The 256-unit setup pose matches the original roach sprite.
internal sealed class RoachSpineRig : TextureLoader
{
    private const string Path = "RoachSpine/Roach";
    private static SkeletonData data;
    private static Texture2D texture;
    public Texture2D Texture => texture;

    private Skeleton skeleton;
    private Slot body;
    private Spine.Animation animation;
    private Vector3[] positions;
    private Vector2[] uv;
    private Color32[] colors;
    private RegionAttachment[] displayed;
    public float CatchDuration => data.FindAnimation("Catch").Duration;
    // The HUD reuses Walk with the leg cutouts from the original sprite sheet.
    public Bone FindBone(string name) => skeleton.FindBone(name);
    private readonly float[] quad = new float[8];

    public static RoachSpineRig Create()
    {
        var rig = new RoachSpineRig();
        try
        {
            if (data == null || !texture)
            {
                texture = Resources.Load<Texture2D>(Path);
                var atlasText = Resources.Load<TextAsset>(Path + ".atlas");
                var binary = Resources.Load<TextAsset>(Path + ".skel");
                if (!texture || !atlasText || !binary)
                    throw new InvalidDataException("Missing RoachSpine asset");
                var atlas = new Atlas(new StringReader(atlasText.text), "", rig);
                atlas.FlipV();
                using var stream = new MemoryStream(binary.bytes);
                var reader = new SkeletonBinary(atlas) { Scale = 1f / 256f };
                data = reader.ReadSkeletonData(stream);
            }
            rig.skeleton = new Skeleton(data);
            rig.body = rig.skeleton.FindSlot("body");
            rig.positions = new Vector3[rig.skeleton.DrawOrder.Count * 4];
            rig.uv = new Vector2[rig.positions.Length];
            rig.colors = new Color32[rig.positions.Length];
            rig.displayed = new RegionAttachment[rig.skeleton.DrawOrder.Count];
            return rig;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Keeping the original roach sprites. " + e.Message);
            return null;
        }
    }

    void TextureLoader.Load(AtlasPage page, string path) { }
    void TextureLoader.Unload(object textureObject) { }

    public void Sample(string clip, float seconds, string shell = "body")
    {
        if (animation == null || animation.Name != clip)
        {
            animation = data.FindAnimation(clip);
            skeleton.SetToSetupPose();
        }
        animation.Apply(skeleton, seconds, seconds, clip != "Catch", null, 1f,
            MixBlend.Replace, MixDirection.In);
        // Changing clips resets the setup pose, including the selected shell.
        if (body.Attachment.Name != shell) skeleton.SetAttachment("body", shell);
        skeleton.UpdateWorldTransform(Skeleton.Physics.Pose);
    }

    public void WriteMesh(Mesh mesh, Color32 shellTint)
    {
        int index = 0;
        bool initialize = mesh.vertexCount == 0;
        bool updateUV = initialize, updateColors = initialize;
        foreach (var slot in skeleton.DrawOrder)
        {
            var region = (RegionAttachment)slot.Attachment;
            region.ComputeWorldVertices(slot, quad, 0);
            // Catch swaps both eyes and fades every slot in the Spine clip.
            // Both camera passes read this same mesh.
            if (displayed[index / 4] != region || initialize)
            {
                displayed[index / 4] = region;
                for (int i = 0; i < 4; i++)
                    uv[index + i] = new Vector2(region.UVs[2 * i], region.UVs[2 * i + 1]);
                updateUV = true;
            }
            var tint = slot == body ? shellTint : new Color32(255, 255, 255, 255);
            tint.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(slot.A) * 255f);
            var old = colors[index];
            if (initialize || old.a != tint.a || old.r != tint.r || old.g != tint.g || old.b != tint.b)
            {
                for (int i = 0; i < 4; i++) colors[index + i] = tint;
                updateColors = true;
            }
            for (int i = 0; i < 8; i += 2)
                positions[index++] = new Vector3(quad[i], quad[i + 1], 0f);
        }
        mesh.vertices = positions;
        if (updateUV) mesh.uv = uv;
        if (updateColors) mesh.colors32 = colors;
        if (!initialize) return;

        var triangles = new int[skeleton.DrawOrder.Count * 6];
        int triangle = 0;
        for (int vertex = 0; vertex < positions.Length; vertex += 4)
        {
            triangles[triangle++] = vertex;
            triangles[triangle++] = vertex + 1;
            triangles[triangle++] = vertex + 2;
            triangles[triangle++] = vertex + 2;
            triangles[triangle++] = vertex + 3;
            triangles[triangle++] = vertex;
        }
        mesh.triangles = triangles;
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(1.6f, 1.6f, .05f));
    }
}

using UnityEngine;
using UnityEngine.Rendering;

// The field and outline cameras render different layers of the same insect.
// Both passes sample a single skeleton and use the same deformed vertices.
internal sealed class RoachSpineView
{
    private static Shader spineShader;
    private readonly SpriteRenderer mainBody, armor;
    private readonly bool rainbow;
    private readonly RoachSpineRig rig;
    private readonly Mesh mesh;
    private readonly MeshRenderer outline, main;
    private string shell;
    private Color tint = Color.white;
    private bool eating;
    private float seconds;
    private Vector2 previousPosition;

    public bool IsVisible => main && main.enabled && main.gameObject.activeInHierarchy;

    public static RoachSpineView TryCreate(Transform root)
    {
        var outline = root.Find("RoachSprite/roach_body")?.GetComponent<SpriteRenderer>();
        var main = root.Find("RoachSprite_Main/roach_body")?.GetComponent<SpriteRenderer>();
        if (!IsRoach(outline) || !IsRoach(main)) return null;
        if (!spineShader) spineShader = Resources.Load<Shader>("PeaSpine/PeaSpine");
        if (!spineShader || !spineShader.isSupported) return null;
        var rig = RoachSpineRig.Create();
        if (rig == null || !rig.Texture) return null;
        return new RoachSpineView(outline, main, rig);
    }

    private static bool IsRoach(SpriteRenderer body) =>
        body && body.sprite && body.sharedMaterial &&
        (body.sprite.name == "roach_0" || body.sprite.name == "whiteroach_body");

    private RoachSpineView(SpriteRenderer outlineBody, SpriteRenderer mainBody, RoachSpineRig rig)
    {
        this.mainBody = mainBody;
        this.rig = rig;
        armor = mainBody.transform.parent.Find("metal_body")?.GetComponent<SpriteRenderer>();
        rainbow = mainBody.sprite.name == "whiteroach_body";
        shell = CurrentShell();
        if (rainbow) tint = mainBody.color;
        previousPosition = mainBody.transform.position;
        mesh = new Mesh { name = "Roach pose" };
        mesh.MarkDynamic();
        Draw("Walk", 0f);
        outline = BindPass(outlineBody);
        main = BindPass(mainBody);
    }

    private string CurrentShell() => armor && armor.gameObject.activeSelf ? "metal" : rainbow ? "rainbow" : "body";

    private MeshRenderer BindPass(SpriteRenderer body)
    {
        var go = new GameObject("Roach Spine", typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = body.gameObject.layer;
        // ReviveBug toggles the two body objects. Keep a single mesh alive
        // beside them for the entire armor break and recovery interval.
        go.transform.SetParent(armor ? body.transform.parent : body.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var pass = go.GetComponent<MeshRenderer>();
        // Keep the per-insect material instance cached by Bug for the dawn
        // dissolve. The same lit PMA pass is used by the garden Spine models.
        var material = body.material;
        material.shader = spineShader;
        material.mainTexture = rig.Texture;
        pass.sharedMaterial = material;
        pass.sortingLayerID = body.sortingLayerID;
        pass.sortingOrder = body.sortingOrder;
        pass.shadowCastingMode = ShadowCastingMode.Off;
        pass.receiveShadows = false;

        foreach (Transform part in body.transform.parent)
        {
            if (part != body.transform && part.name != "metal_body" && part.name != "roach_leg" &&
                part.name != "roach_eye" && part.name != "roach_antenna") continue;
            if (part.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            if (part.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
        }
        return pass;
    }

    public void Tick(float dt, bool isEating, bool frozen)
    {
        Vector2 current = mainBody.transform.position;
        float distance = Vector2.Distance(current, previousPosition);
        previousPosition = current;
        // The existing controllers still own armor state and rainbow timing.
        // A hit freezes the legs, but has to reveal the brown shell immediately.
        var nextShell = CurrentShell();
        var nextTint = rainbow ? mainBody.color : Color.white;
        bool changed = nextShell != shell || nextTint != tint;
        shell = nextShell;
        tint = nextTint;
        // Stop stepping while waiting for a warning or a stationary tutorial.
        // The standard 2.5 units/s walk is the reference tempo. Cap jumps on spawn.
        if (frozen || dt <= 0f || (!isEating && !eating && distance < .00001f))
        {
            if (changed) Draw(eating ? "Eat" : "Walk", seconds);
            return;
        }
        float advance = isEating ? dt : Mathf.Min(distance / 2.5f, dt * 1.45f);
        seconds = eating == isEating ? seconds + advance : 0f;
        eating = isEating;
        Draw(eating ? "Eat" : "Walk", seconds);
    }

    public void Catch(float elapsed)
    {
        if (!main.enabled) return;
        if (elapsed < rig.CatchDuration) Draw("Catch", elapsed);
        else main.enabled = outline.enabled = false;
    }

    private void Draw(string clip, float time)
    {
        rig.Sample(clip, time, shell);
        rig.WriteMesh(mesh, tint);
    }

    public void Release()
    {
        if (mesh) Object.Destroy(mesh);
    }
}

using System.Collections;
using System.Collections.Generic;
using WeGrowPeas.SpineTest;
using UnityEngine;

public class StemController : MonoBehaviour
{
    [SerializeField] private PeaSpineView spinePea;
    [SerializeField] private bool isGold;

    // Existing PeanutStem prefab bindings. Pea uses its own Spine view.
    [Header("Peanut")]
    [SerializeField] private PeanutSpriteController[] peanutSprites;
    [SerializeField] private Animator[] peaAnimators;
    [SerializeField] private float maxStartDelay = .1f;
    [SerializeField] private GameObject electricEffectPrefab;
    [SerializeField] private SpriteRenderer stem;
    [SerializeField] private SpriteRenderer[] back;
    [SerializeField] private GameObject goldCrown;
    [SerializeField] private Sprite[] normalSprites;
    [SerializeField] private Sprite[] goldSprites;

    private void Start()
    {
        if (!spinePea && peaAnimators != null) StartCoroutine(StartPods());
    }

    private IEnumerator StartPods()
    {
        foreach (var animator in peaAnimators)
        {
            yield return new WaitForSeconds(Random.Range(0f, maxStartDelay));
            if (animator) animator.SetTrigger(AnimParams.Start);
        }
    }

    public void SetTraits(List<GeneticTrait> traits)
    {
        if (spinePea) spinePea.SetTraits(traits);
        else if (peanutSprites != null) SetPeanutTraits(traits);
        SetGold(CheckGold(traits));
    }

    private void SetPeanutTraits(List<GeneticTrait> traits)
    {
        // A save can list Heat/Drought first, with their display records beyond seat six.
        int overflow = peanutSprites.Length;
        for (int i = 0; i < peanutSprites.Length; i++)
        {
            int index = i;
            if (i < traits.Count && (int)traits[i].traitType >= (int)TraitType.Drought)
            {
                while (overflow < traits.Count && (int)traits[overflow].traitType >= (int)TraitType.Drought)
                    overflow++;
                index = overflow++;
            }
            var type = index < traits.Count ? PeaSpineRig.VisualFor(traits[index]) : TraitType.None;
            peanutSprites[i].SetPeanutSprite((int)type, electricEffectPrefab);
        }
    }

    internal List<Vector2> GetTraitFaces()
    {
        if (spinePea) return spinePea.GetTraitFaces();
        var faces = new List<Vector2>();
        if (peanutSprites != null)
            foreach (var kernel in peanutSprites) faces.Add(kernel.pairData_TraitFace);
        return faces;
    }

    /// <summary>
    /// 황금 여부를 다시 판정해 표시용 값에 넣는다. 판정 기준은 <see cref="PlantState.AreTraitsGold"/> 한 곳에 있고,
    /// 규칙 계산은 PlantState.IsGold를 본다. 여기서는 황금이 됐을 때의 해금과 업적만 더한다.
    /// </summary>
    public bool CheckGold(List<GeneticTrait> traits)
    {
        isGold = PlantState.AreTraitsGold(traits);
        if (isGold)
        {
            FindAnyObjectByType<FirstGoldManager>().SetFirstGold();
            UnlockGrants.GrantEventUnlocks(UnlockManager.Ids.GoldenPlantCreated);
            AchievementHooks.OnGoldenPlant(GetComponentInParent<Plant>()); // 황금 비료 해금
        }
        return isGold;
    }

    public void SetGold(bool value)
    {
        isGold = value;
        if (spinePea) spinePea.Dress(value);
        else if (stem)
        {
            var sprites = value ? goldSprites : normalSprites;
            stem.sprite = sprites[0];
            for (int i = 0; i < back.Length; i++) back[i].sprite = sprites[i + 1];
            goldCrown.SetActive(value);
        }
    }

    public bool IsGold() => isGold;
}

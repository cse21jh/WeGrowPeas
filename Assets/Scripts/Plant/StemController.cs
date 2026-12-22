using System.Collections;
using System.Collections.Generic;
//using Unity.Android.Types;
using UnityEngine;
using static UnityEngine.ParticleSystem;


public class StemController : MonoBehaviour
{
    [SerializeField] private PeaSpriteController[] peaSprites;
    [SerializeField] private PeanutSpriteController[] peanutSprites;
    [SerializeField] private Animator[] peaAnimators;
    [SerializeField] private float maxStartDelay = 0.1f; // 애니메이션 시작 지연 시간
    [SerializeField] private GameObject electricEffectPrefab;

    [SerializeField] private bool isDebugMode = false;

    [Space(10)]
    [Header("Gold Effect")]
    [SerializeField] private bool isGold = false;
    [SerializeField] private SpriteRenderer stem;
    [SerializeField] private SpriteRenderer left_back;
    [SerializeField] private SpriteRenderer left_front;
    [SerializeField] private SpriteRenderer right_back;
    [SerializeField] private SpriteRenderer right_front;
    [SerializeField] private GameObject goldCrown;
    [SerializeField] private Sprite[] normalSprites;    // 0: stem, 1: left_back, 2: left_front, 3: right_back, 4: right_front
    [SerializeField] private Sprite[] goldSprites;      // 0: stem, 1: left_back, 2: left_front, 3: right_back, 4: right_front

    [SerializeField] private SpriteRenderer[] back;
    [SerializeField] private SpriteRenderer[] front;


    private WeGrowPeas.SpineTest.PeaSpineView spinePea;

    private bool TryDressPea(List<GeneticTrait> traits)
    {
        // Keep the original path for unrelated plants and nonstandard prefabs.
        if (peaSprites == null || peaSprites.Length != WeGrowPeas.SpineTest.PeaSpineRig.Count || !stem)
            return false;
        if (!spinePea)
        {
            spinePea = gameObject.AddComponent<WeGrowPeas.SpineTest.PeaSpineView>();
            try
            {
                spinePea.Initialize(stem, peaSprites);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
                Destroy(spinePea);
                spinePea = null;
                return false;
            }
            StopAllCoroutines();
            foreach (var animator in peaAnimators)
                if (animator) animator.enabled = false;
            stem.forceRenderingOff = true;
            foreach (var layer in back) layer.forceRenderingOff = true;
            foreach (var layer in front) layer.forceRenderingOff = true;
        }
        spinePea.SetTraits(traits);
        return true;
    }

    private void Start()
    {
        if (spinePea) return;
        StartCoroutine(StartPodAnim());
    }

    private IEnumerator StartPodAnim()
    {
        for(int i = 0; i < peaAnimators.Length; i++)
        {
            if (peaAnimators[i] != null)
            {
                float rand = Random.Range(0f, maxStartDelay);
                //Debug.Log($"Animator {i} start delay: {rand} seconds");
                yield return new WaitForSeconds(rand);
                peaAnimators[i].SetTrigger(AnimParams.Start);
            }
        }
    }


    public void SetTraits(List<GeneticTrait> traits, PlayablePlantType type = PlayablePlantType.Pea)
    {
        switch (type)
        {
            case PlayablePlantType.Pea:
                if (TryDressPea(traits)) break;
                for (int i = 0; i < traits.Count; i += 1)
                {
                    if ((int)traits[i].traitType >= (int)TraitType.Drought)
                        continue; // 가뭄, 더위는 폭우, 추위 판단 할 때 같이

                    if (traits[i].traitType == TraitType.HeavyRain) // 홍수는 유전자 개수 따라서 스프라이트 다르게
                    {
                        switch(traits[i].genetics)
                        {
                            case 0:
                                peaSprites[i].SetPeaSprite((int)TraitType.Drought);
                                break;
                            case 1:
                                peaSprites[i].SetPeaSprite((int)TraitType.FD);
                                break;
                            case 2:
                                peaSprites[i].SetPeaSprite((int)traits[i].traitType);
                                break;
                        }
                        continue;
                    }

                    if (traits[i].traitType == TraitType.Cold) // 추위는 유전자 개수 따라서 스프라이트 다르게
                    {
                        switch (traits[i].genetics)
                        {
                            case 0:
                                peaSprites[i].SetPeaSprite((int)TraitType.Heat);
                                break;
                            case 1:
                                peaSprites[i].SetPeaSprite((int)TraitType.CH);
                                break;
                            case 2:
                                peaSprites[i].SetPeaSprite((int)traits[i].traitType);
                                break;
                        }
                        continue;
                    }

                    peaSprites[i].SetPeaSprite((int)traits[i].traitType);

                    if (traits[i].traitType == TraitType.Pest)
                    {
                        GameObject effect = Instantiate(electricEffectPrefab, peaSprites[i].transform.position, Quaternion.identity);
                        effect.transform.SetParent(peaSprites[i].transform);
                        effect.transform.localPosition = Vector3.zero;
                        SpriteRenderer sr = effect.GetComponent<SpriteRenderer>();
                        sr.sortingOrder = peaSprites[i].GetComponent<SpriteRenderer>().sortingOrder + 2;
                    }
                }

                break;
            case PlayablePlantType.Peanut:
                for (int i = 0; i < traits.Count; i += 1)
                {
                    if ((int)traits[i].traitType >= (int)TraitType.Drought)
                        continue; // 가뭄, 더위는 폭우, 추위 판단 할 때 같이

                    if (traits[i].traitType == TraitType.HeavyRain) // 홍수는 유전자 개수 따라서 스프라이트 다르게
                    {
                        switch (traits[i].genetics)
                        {
                            case 0:
                                peanutSprites[i].SetPeanutSprite((int)TraitType.Drought);
                                break;
                            case 1:
                                peanutSprites[i].SetPeanutSprite((int)TraitType.None + 1);
                                break;
                            case 2:
                                peanutSprites[i].SetPeanutSprite((int)traits[i].traitType);
                                break;
                        }
                        continue;
                    }

                    if (traits[i].traitType == TraitType.Cold) // 추위는 유전자 개수 따라서 스프라이트 다르게
                    {
                        switch (traits[i].genetics)
                        {
                            case 0:
                                peanutSprites[i].SetPeanutSprite((int)TraitType.Heat);
                                break;
                            case 1:
                                peanutSprites[i].SetPeanutSprite((int)TraitType.None + 2);
                                break;
                            case 2:
                                peanutSprites[i].SetPeanutSprite((int)traits[i].traitType);
                                break;
                        }
                        continue;
                    }
                    peanutSprites[i].SetPeanutSprite((int)traits[i].traitType);

                    if (traits[i].traitType == TraitType.Pest)
                    {
                        GameObject effect = Instantiate(electricEffectPrefab, peanutSprites[i].transform.position, Quaternion.identity);
                        effect.transform.SetParent(peanutSprites[i].transform);
                        effect.transform.localPosition = Vector3.zero;
                        SpriteRenderer sr = effect.GetComponent<SpriteRenderer>();
                        sr.sortingOrder = peanutSprites[i].GetComponent<SpriteRenderer>().sortingOrder + 2;
                    }
                }

                break;
            default:
                Debug.LogError("Unknown PlantType");
                break;
        }
        SetGold(CheckGold(traits));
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

    public void SetGold(bool isG)
    {
        if (spinePea)
        {
            isGold = isG;
            goldCrown.SetActive(isG);
            spinePea.Dress(isG);
            return;
        }
        if (isG)
        {
            stem.sprite = goldSprites[0];
            for(int i = 0; i < back.Length; i++)
            {
                back[i].sprite = goldSprites[i + 1];
            }
            for(int i = 0; i < front.Length; i++)
            {
                front[i].sprite = goldSprites[i + 3];
            }
            //left_back.sprite = goldSprites[1];
            //left_front.sprite = goldSprites[2];
            //right_back.sprite = goldSprites[3];
            //right_front.sprite = goldSprites[4];
            goldCrown.SetActive(true);
            isGold = true;
        }
        else
        {
            stem.sprite = normalSprites[0];
            for (int i = 0; i < back.Length; i++)
            {
                back[i].sprite = normalSprites[i + 1];
            }
            for (int i = 0; i < front.Length; i++)
            {
                front[i].sprite = normalSprites[i + 3];
            }
            //left_back.sprite = normalSprites[1];
            //left_front.sprite = normalSprites[2];
            //right_back.sprite = normalSprites[3];
            //right_front.sprite = normalSprites[4];
            goldCrown.SetActive(false);
            isGold = false;
        }
    }

    public bool IsGold()
    {
        return isGold;
    }
}

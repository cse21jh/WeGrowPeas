using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FenceElementController : MonoBehaviour
{
    [SerializeField] private GameObject highlight;
    [SerializeField] private GameObject[] peas;
    [SerializeField] private GameObject[] peanuts;
    [SerializeField] private ParticleSystem fogEffect;
    [SerializeField] private TextMeshProUGUI surviveProbability;
    [SerializeField] private Image[] dnaImages;
    [SerializeField] private Sprite[] dnaSprites;
    [SerializeField] private Image star;

    private GeneticTrait trait;
    private bool waveSlot;
    private WaveType wave;

    internal TextMeshProUGUI CreateTasteLabel(RectTransform parent)
    {
        var icon = new GameObject("TasteStar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(parent, false);
        icon.sprite = star.sprite;
        icon.rectTransform.sizeDelta = Vector2.one * 17f;
        icon.rectTransform.anchoredPosition = new Vector2(-10f, 0f);
        icon.raycastTarget = false;

        var label = Instantiate(surviveProbability, parent);
        label.name = "Taste";
        label.rectTransform.anchoredPosition = new Vector2(5f, 0f);
        label.fontSize = 10f;
        label.raycastTarget = false;
        return label;
    }

    public void SetLightActive(bool active, WaveType type)
    {
        waveSlot = active;
        wave = type;
        RefreshHighlight();
    }

    private void RefreshHighlight()
    {
        bool matches = wave switch
        {
            WaveType.Drought or WaveType.Heat => trait.genetics < 2,
            WaveType.HeavyRain or WaveType.Cold => trait.genetics > 0,
            _ => true
        };
        highlight.SetActive(waveSlot && trait.traitType != TraitType.None && matches);
    }

    // 프리팹의 얼굴 순서는 TraitType의 순서와 다르다.
    private static int IconIndex(GeneticTrait value, bool peanut) => value.traitType switch
    {
        TraitType.NaturalDeath => 1,
        TraitType.Wind => 2,
        TraitType.Flood => 3,
        TraitType.Pest => 4,
        TraitType.Cold when !peanut => value.genetics switch { 0 => 8, 1 => 10, _ => 5 },
        TraitType.HeavyRain when !peanut => value.genetics switch { 0 => 7, 1 => 9, _ => 6 },
        TraitType.Cold => 5,
        TraitType.HeavyRain => 6,
        _ => 0
    };

    internal void SetElement(PlantKind kind, GeneticTrait value, List<Vector2> faces)
    {
        trait = value;
        bool peanut = kind == PlantKind.Peanut;
        int index = IconIndex(trait, peanut);
        var icon = (peanut ? peanuts : peas)[index];
        foreach (var pea in peas) pea.SetActive(pea == icon);
        foreach (var nut in peanuts) nut.SetActive(nut == icon);
        bool paired = trait.traitType is TraitType.HeavyRain or TraitType.Cold;
        var portrait = (RectTransform)icon.transform.parent;
        portrait.anchoredPosition = new Vector2(0f, paired ? 10.7f : 6.3f);
        portrait.localScale = Vector3.one * (peanut ? 0.6f : 0.66f) * (paired ? 0.78f : 1f);
        RefreshHighlight();

        for (int i = 0; i < dnaImages.Length; i++)
            dnaImages[i].sprite = dnaSprites[i < trait.genetics ? 1 : 0];

        var faceType = index switch
        {
            7 => TraitType.Drought,
            8 => TraitType.Heat,
            9 => TraitType.FD,
            10 => TraitType.CH,
            _ => trait.traitType
        };
        for (int i = 0; i < faces.Count; i++)
        {
            var pair = faces[i];
            if ((int)pair.x != (int)faceType || pair.y < 0) continue;
            var face = icon.GetComponentInChildren<AnimDelayController>();
            if (face != null && face.TryGetComponent(out Animator animator))
            {
                animator.Rebind();
                animator.SetInteger(AnimParams.FaceIndex, (int)pair.y);
                animator.SetTrigger(AnimParams.Start);
                faces.RemoveAt(i);
            }
            break;
        }
    }

    internal void ShowResistance(Plant plant, bool fogged)
    {
        string Percent(TraitType type) => fogged ? "??%" : $"{plant.GetResistanceValue((int)type) * 100f:F0}%";
        var paired = trait.traitType switch
        {
            TraitType.HeavyRain => TraitType.Drought,
            TraitType.Cold => TraitType.Heat,
            _ => TraitType.None
        };
        bool dual = paired != TraitType.None;
        // 두 수치를 가로로 줄이면 100%일 때 알아보기 어려워 같은 순서로 위아래에 표시한다.
        surviveProbability.fontSize = dual ? 9.25f : 11.5f;
        surviveProbability.lineSpacing = dual ? -34f : 0f;
        surviveProbability.rectTransform.anchoredPosition = new Vector2(0f, dual ? -1.4f : -4.5f);
        surviveProbability.text = dual
            ? $"{Percent(trait.traitType)}\n{Percent(paired)}"
            : Percent(trait.traitType);

        if (fogged) fogEffect?.Play(true);
        else fogEffect?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}

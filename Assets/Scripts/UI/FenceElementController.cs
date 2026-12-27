using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FenceElementController : MonoBehaviour
{
    private const string SecondaryMaterial = "PeaTraitSecondary";
    [SerializeField] private GameObject highlight;
    [SerializeField] private GameObject[] peas;
    [SerializeField] private GameObject[] peanuts;
    [SerializeField] private ParticleSystem fogEffect;
    [SerializeField] private TextMeshProUGUI surviveProbability;
    [SerializeField] private Image[] dnaImages;
    [SerializeField] private Sprite[] dnaSprites;

    private GeneticTrait trait;
    private RectTransform portrait;
    private bool waveSlot;
    private WaveType wave;

    internal TextMeshProUGUI CreateTasteLabel(RectTransform parent, out RectTransform starRect)
    {
        // 같은 써라운드 폰트의 기본 재질에는 외곽선이 없다. 회색 글자에만 적용한다.
        int key = TMP_TextUtilities.GetHashCode(SecondaryMaterial);
        if (!MaterialReferenceManager.TryGetMaterial(key, out _))
            MaterialReferenceManager.AddFontMaterial(key, surviveProbability.font.material);

        var icon = new GameObject("TasteStar", typeof(RectTransform), typeof(TasteStarGraphic)).GetComponent<TasteStarGraphic>();
        icon.transform.SetParent(parent, false);
        starRect = icon.rectTransform;
        starRect.sizeDelta = Vector2.one * 14f;
        icon.raycastTarget = false;

        var label = Instantiate(surviveProbability, parent);
        label.name = "Taste";
        label.fontSize = 11f;
        label.richText = true;
        label.raycastTarget = false;
        return label;
    }

    internal static string SecondaryText(string text, int percent, string color = "#797979") =>
        $"<material={SecondaryMaterial}><size={percent}%><b><color={color}>{text}</color></b></size></material>";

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
        portrait = (RectTransform)icon.transform.parent;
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
        var paired = trait.traitType switch
        {
            TraitType.HeavyRain => TraitType.Drought,
            TraitType.Cold => TraitType.Heat,
            _ => TraitType.None
        };
        bool dual = paired != TraitType.None;
        bool mutedTop = false;
        surviveProbability.text = fogged
            ? (dual ? "??%\n??%" : "??%")
            : ResistanceText(plant, trait.traitType, paired, out mutedTop);

        // 외곽선 없는 회색 수치가 윗줄이면 얼굴과 겹치지 않도록 여백을 둔다.
        float portraitScale = plant.Kind == PlantKind.Peanut ? 0.6f : 0.66f;
        portrait.anchoredPosition = new Vector2(0f, mutedTop ? 12.2f : dual ? 10.7f : 6.3f);
        portrait.localScale = Vector3.one * portraitScale * (mutedTop ? 0.65f : dual ? 0.78f : 1f);
        // 두 수치를 가로로 줄이면 100%일 때 알아보기 어려워 같은 순서로 위아래에 표시한다.
        surviveProbability.fontSize = dual ? 9.5f : 11.5f;
        surviveProbability.lineSpacing = mutedTop ? -29f : dual ? -26f : 0f;
        surviveProbability.rectTransform.anchoredPosition = new Vector2(0f, mutedTop ? -1.7f : dual ? -1f : -4.5f);

        if (fogged) fogEffect?.Play(true);
        else fogEffect?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static string ResistanceText(Plant plant, TraitType first, TraitType second, out bool mutedTop)
    {
        mutedTop = false;
        float a = plant.GetResistanceValue((int)first) * 100f;
        string top = $"{a:F0}%";
        if (second == TraitType.None) return top;

        float b = plant.GetResistanceValue((int)second) * 100f;
        string bottom = $"{b:F0}%";
        // 반올림한 표시값이 같을 때는 양쪽을 같은 크기로 유지한다.
        if (top != bottom)
        {
            mutedTop = a < b;
            if (mutedTop) top = SecondaryText(top, 73);
            else bottom = SecondaryText(bottom, 73);
        }
        return $"{top}\n{bottom}";
    }
}

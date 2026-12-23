using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;


public class Peanut : MovablePlant
{
    [SerializeField] private SpriteRenderer[] snowRenderers;
    private Tween snowTween;
    private float melt = 1.2f;

    public override PlantKind Kind => PlantKind.Peanut;

    public override void ShowSnow(float duration, Ease ease) => SetSnow(-.2f, duration, ease);
    public override void HideSnow(float duration, Ease ease) => SetSnow(1.2f, duration, ease);

    private void SetSnow(float target, float duration, Ease ease)
    {
        snowTween?.Kill();
        if (duration <= 0)
        {
            ApplyMelt(target);
            return;
        }
        snowTween = DOTween.To(() => melt, ApplyMelt, target, duration)
            .SetEase(ease).SetTarget(this).SetLink(gameObject);
    }

    private void ApplyMelt(float value)
    {
        melt = value;
        foreach (var sr in snowRenderers)
            if (sr) sr.material.SetFloat(ShaderProps.MeltStrength, value);
    }

    public override void Init(int gridIndex, Grid grid)
    {
        speciesname = PlantIds.Peanut;
        base.Init(gridIndex, grid);
        plantID = 1;
    }

    public override void SetTrait(List<GeneticTrait> newTraits)
    {
        base.SetTrait(newTraits);
        if (!stemController) stemController = GetComponentInChildren<StemController>();
        if (stemController) stemController.SetTraits(newTraits);
    }

    public override void MakeSelectedSprite()
    {
        base.MakeSelectedSprite();
        FenceUIManager.Instance.ToggleOn(plantID, this);
    }

    public override void MakeDefaultSprite()
    {
        base.MakeDefaultSprite();
        FenceUIManager.Instance.ToggleOff(plantID, this);
    }

    protected void OnMouseEnter()
    {

        FenceUIManager.Instance.SetFenceElements(plantID, this);
        priceSign.gameObject.SetActive(true);
        priceSign.SetPrice(GetSellingPrice());
    }

    protected void OnMouseExit()
    {
        FenceUIManager.Instance.HideFenceElements();
        if(!grid.Upgrades.showingAllPrice)
            priceSign.gameObject.SetActive(false);
    }
}

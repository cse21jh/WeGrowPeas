using System.Collections.Generic;
using UnityEngine;

public class Pea : MovablePlant
{
    public override PlantKind Kind => PlantKind.Pea;

    public override void Init(int gridIndex, Grid grid)
    {
        speciesname = PlantIds.Pea;
        base.Init(gridIndex, grid);
        plantID = 0;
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
        //if (ClickRouter.Instance.IsBlockedByUI) return;

        //UIPlantStat.Instance.ShowInfo(speciesname, traits, this);
        FenceUIManager.Instance.SetFenceElements(plantID, this);
        priceSign.gameObject.SetActive(true);
        priceSign.SetPrice(GetSellingPrice());
    }

    protected void OnMouseExit()
    {
        //UIPlantStat.Instance.HideInfo();
        FenceUIManager.Instance.HideFenceElements();
        if (!grid.Upgrades.showingAllPrice)
            priceSign.gameObject.SetActive(false);
    }


}

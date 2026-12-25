using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(PlantCurseManager))]
public abstract class MovablePlant : Plant
{
    private static readonly HashSet<MovablePlant> activePlants = new HashSet<MovablePlant>();
    public static bool IsAnyPlantHeldOrDragged => activePlants.Count > 0;

    private enum Grab { Idle, SelectOnly, Pulling, Dragging, Settling }
    private Grab grab;
    private PlantPickupMotion pickup;
    private float holdTime;
    private const float HoldDuration = .2f;
    private const float TapDuration = .25f;

    //옮기기 게이지
    [SerializeField] private Image holdGaugeImage;
    [SerializeField] private GameObject holdGaugeCanvasObj;
    [SerializeField] private ParticleSystem pickupDustPrefab;
    [Tooltip("식물 오브젝트 기준으로 뿌리가 흙에 닿는 지점")]
    [SerializeField] private Vector2 pickupAnchor;

    // 스카우터, 골드 스카우터 표시
    [SerializeField] private ScouterShowController scouter;
    [SerializeField] private bool hasGoldScouter;
    [SerializeField] private bool hasResistanceScouter;
    //[SerializeField] private GameObject resistanceScouterImage;
    //[SerializeField] private GameObject goldScouterImage;

    [SerializeField] private ParticleSystem waterParticle;

    // 뿌리를 내리면 옮길 수 없다. 값은 State에 있다.
    private bool isReallyMovable { get => !State.IsRooted; set => State.IsRooted = !value; }

    [SerializeField] private GameObject iceEffect;

    public override bool IsMovable => isReallyMovable;

    /// <summary>땅에서 뽑혀 손에 들려 있는가. 내려놓기 전까지 밭에서는 원래 칸에 있는 것으로 친다.</summary>
    public bool IsLifted => grab == Grab.Dragging;

    /// <summary>지금까지 눌린 횟수. 옮길 수 없는 식물도 센다. (강화 더위의 불 끄기)</summary>
    public int PressCount { get; private set; }

    public override void Init(int gridIndex, Grid grid)
    {
        base.Init(gridIndex, grid);
        if (isOnGoldenSoil())
            stemController.SetGold(true);
        if (holdGaugeCanvasObj) holdGaugeCanvasObj.SetActive(false);
        if (GameManager.Instance)
            CheckResistanceScouterImage(GameManager.Instance.enemyController.CurrentWave.WaveType);
    }

    // 식물은 낮 자유시간과 밤에 옮길 수 있다
    private bool InteractionBlocked => !grid || isDying || isFrozen || grid.isDraggingShovel ||
        !grid.IsFarmTime || (ClickRouter.Instance && ClickRouter.Instance.IsBlockedByUI);

    // 누르는 순간과 탭으로 고를 때만 묻는다. 이미 끌고 있는 식물은 열린 폰 위를 지나가도 놓치지 않는다.
    private bool PressBlocked => (ClickRouter.Instance && !ClickRouter.Instance.CanPressFarm) ||
        grid.Breeder.IsPointerOverBreedButton();

    private void OnMouseDown()
    {
        if (!isActiveAndEnabled || grab == Grab.Pulling || grab == Grab.Dragging) return;
        if (InteractionBlocked || PressBlocked) return;
        PressCount++;
        if (grab == Grab.Settling) pickup.ResetPose();
        // Rooted plants can still be selected as parents.
        grab = Grab.SelectOnly;
        if (!CanMove() || !stemController || !holdGaugeImage || !holdGaugeCanvasObj || !Camera.main) return;

        pickup ??= new PlantPickupMotion(transform, stemController.transform, pickupAnchor);
        pickup.Begin(PointerOnPlane(Camera.main, transform.position));
        grab = Grab.Pulling;
        activePlants.Add(this);
        holdTime = 0f;
        holdGaugeImage.fillAmount = 0f;
        holdGaugeCanvasObj.SetActive(true);
        holdGaugeImage.enabled = !FenceUIManager.Instance ||
            !FenceUIManager.Instance.ShowHoldGauge(this, holdGaugeImage);
    }

    private static Vector3 PointerOnPlane(Camera camera, Vector3 origin)
    {
        Vector3 screen = Input.mousePosition;
        screen.z = camera.WorldToScreenPoint(origin).z;
        return camera.ScreenToWorldPoint(screen);
    }

    protected void Update()
    {
        if (grab == Grab.Idle) return;
        if (grab == Grab.Settling)
        {
            if (pickup.Settle(Time.deltaTime)) grab = Grab.Idle;
            return;
        }
        if (InteractionBlocked || !Camera.main || (grab != Grab.SelectOnly && !CanMove()))
        {
            CancelGrab();
            return;
        }
        if (grab == Grab.SelectOnly) return;

        float dt = Time.deltaTime;
        holdTime += dt;
        var pointer = PointerOnPlane(Camera.main, pickup.Origin);
        if (grab == Grab.Pulling)
        {
            float progress = Mathf.Clamp01(holdTime / HoldDuration);
            holdGaugeImage.fillAmount = progress;
            pickup.Pull(pointer, progress, dt);
            if (progress < 1f) return;
            grab = Grab.Dragging;
            // 뽑히는 순간 원래 칸에서 한 번만 재생한다. 뿌리 위치는 프리팹마다 다르다.
            if (pickupDustPrefab)
                Instantiate(pickupDustPrefab, pickup.RootPosition,
                    Quaternion.identity, grid.GetSoilTransform(gridIndex));
            pickup.Lift();
        }
        else
        {
            // Let the burst start at the planted pose before the first airborne frame.
            pickup.Follow(pointer, dt);
        }

        if (holdGaugeCanvasObj.activeSelf && holdTime >= HoldDuration + .06f)
            holdGaugeCanvasObj.SetActive(false);
        // Only the artwork trails the pointer. Highlight and drop use the same raw hit.
        grid.Highlighter.HighlightHoveredTile(grid.GetGridIndexFromPosition(Input.mousePosition));
    }

    private void OnMouseUp()
    {
        if (grab == Grab.Idle || grab == Grab.Settling) return;
        if (InteractionBlocked || !Camera.main || (grab != Grab.SelectOnly && !CanMove()))
        {
            CancelGrab();
            return;
        }

        if (grab == Grab.Dragging)
        {
            Vector3 visible = pickup.RootPosition;
            bool placed = grid.TryPlacePlant(this, Input.mousePosition);
            SettleAtCurrentCell(visible);
            FenceUIManager.Instance.SetFenceElements(plantID, this);
            if (placed) TryRootByDawn();
            return;
        }

        bool tap = grab == Grab.SelectOnly ||
            (holdTime <= TapDuration && pickup.IsTap(PointerOnPlane(Camera.main, pickup.Origin)));
        CancelGrab();
        if (tap && !PressBlocked)
            grid.Breeder.RequestBreedSelect(gameObject);
    }

    private void SettleAtCurrentCell(Vector3 visible)
    {
        float strength = Mathf.SmoothStep(0, 1, holdTime / HoldDuration);
        pickup.Land(visible, strength);
        grab = Grab.Settling;
        activePlants.Remove(this);
        holdGaugeImage.fillAmount = 0f;
        holdGaugeCanvasObj.SetActive(false);
    }

    private void CancelGrab()
    {
        if (grab == Grab.SelectOnly) grab = Grab.Idle;
        if (grab != Grab.Pulling && grab != Grab.Dragging) return;
        Vector3 visible = pickup.RootPosition;
        if (grab == Grab.Dragging)
        {
            if (grid) grid.Highlighter.ClearHoverHighlight();
            transform.position = pickup.Origin;
        }
        SettleAtCurrentCell(visible);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelGrab();
    }

    public override bool Die(DeathCause cause = DeathCause.Generic, Bug killer = null)
    {
        HideGoldScouterImage();
        HideResistanceScouterImage();
        return base.Die(cause, killer);
    }

    public void SetMovable(bool value, PlantValueChangeReason reason = PlantValueChangeReason.None)
    {
        int previousSellingPrice = GetSellingPrice();
        isReallyMovable = value;
        RefreshSellingPriceAndNotify(previousSellingPrice, reason);
    }

    // 새벽: 등장/이동 시 확률로 뿌리를 내려 이동 불가가 됨
    private void TryRootByDawn()
    {
        int previousSellingPrice = GetSellingPrice();
        if (State.TryRootByDawn())
            RefreshSellingPriceAndNotify(previousSellingPrice, PlantValueChangeReason.Rooted); // TODO: 뿌리 시각효과
    }

    /// <summary>심기면서 뿌리를 내렸을 때.</summary>
    public void OnRootedWhenPlanted(int previousSellingPrice)
        => RefreshSellingPriceAndNotify(previousSellingPrice, PlantValueChangeReason.Rooted);

    public void CheckResistanceScouterImage(WaveType wave)
    {
        if (!grid.Scouter.HasResistanceScouter || !grid.Scouter.IsScouterOn)
            return;
        if (GetResistanceValue((int)wave) <= 0.5f)
        {
            ShowResistanceScouterImage();
        }
        else
        {
            HideResistanceScouterImage();
        }
    }

    public void ShowGoldScouterImage()
    {
        //goldScouterImage.SetActive(true);
        hasGoldScouter = true;
        SetScouter();
    }

    public void HideGoldScouterImage()
    {
        //goldScouterImage.SetActive(false);
        hasGoldScouter = false;
        SetScouter();
    }

    public void ShowResistanceScouterImage()
    {
        //resistanceScouterImage.SetActive(true);
        hasResistanceScouter = true;
        SetScouter();
    }

    public void HideResistanceScouterImage()
    {
        //resistanceScouterImage.SetActive(false);
        hasResistanceScouter = false;
        SetScouter();
    }

    private void SetScouter()
    {
        scouter.SetScouter(hasGoldScouter, hasResistanceScouter);
    }

    public void PlayWaterParticle()
    {
        waterParticle.Play();
    }

    public void SetIceEffect(bool val)
    {
        iceEffect.SetActive(val);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (grab == Grab.Dragging)
        {
            transform.position = pickup.Origin;
            if (grid && grid.isActiveAndEnabled) grid.Highlighter.ClearHoverHighlight();
        }
        if (grab != Grab.Idle && stemController) pickup?.ResetPose();
        if (holdGaugeCanvasObj) holdGaugeCanvasObj.SetActive(false);
        grab = Grab.Idle;
        activePlants.Remove(this);
    }
}

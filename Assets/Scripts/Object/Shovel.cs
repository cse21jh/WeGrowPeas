using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class Shovel : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private Grid grid;
    [SerializeField] protected EconomyManager economyManager;
    [SerializeField] private RectTransform shovelRectTransform;
    [SerializeField] private TMP_FontAsset digFont;
    [SerializeField] private Material digMaterial;
    [SerializeField] private Sprite digCoin;

    private bool isDragging;
    private bool previousCursorVisible;
    private Vector2 initialPos;
    private Vector2 initialSize;
    private ShovelTargetGraphic targetGraphic;

    public bool IsEnabled { get; set; } = true;
    internal RectTransform HandleRect => shovelRectTransform;
    private bool CanUse => IsEnabled && GameManager.Instance?.Tutorial?.CanUseShovel != false
                           && (ClickRouter.Instance == null || !ClickRouter.Instance.IsBlockedByUI);

    void Start()
    {
        initialPos = shovelRectTransform.anchoredPosition;
        initialSize = shovelRectTransform.sizeDelta;
    }

    void Update()
    {
        if (!CanUse)
        {
            if (isDragging) ResetShovel();
            return;
        }

        if (GameInput.GetDown(GameAction.Shovel))
        {
            if (isDragging) ResetShovel();
            else PickUp();
        }

        if (isDragging) UpdateDrag(Input.mousePosition);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanUse) return;

        Vector2 point = eventData?.position ?? (Vector2)Input.mousePosition;
        if (isDragging)
        {
            TryDestroyUnderMouse(point);
        }
        else
        {
            PickUp();
            UpdateDrag(point);
        }
    }

    private void PickUp()
    {
        isDragging = grid.isDraggingShovel = true;
        grid.Upgrades.ShowAllPriceSign();
        // 삽날의 피벗을 클릭 지점으로 쓰고, 들고 있는 동안에만 아이콘을 줄인다.
        shovelRectTransform.sizeDelta = Vector2.one * 52f;
        previousCursorVisible = Cursor.visible;
        if (CursorManager.Instance != null) CursorManager.Instance.SetToolCursorActive(true);
        else Cursor.visible = false;
    }

    private void UpdateDrag(Vector2 point)
    {
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)canvas.transform, point, uiCamera, out var localPos))
        {
            shovelRectTransform.localPosition = localPos;
        }

        var camera = Camera.main;
        var plant = FindPlant(camera, point, out var hit);
        if (plant == null)
        {
            if (targetGraphic != null) targetGraphic.Hide();
            return;
        }

        if (targetGraphic == null)
            targetGraphic = ShovelTargetGraphic.Create(shovelRectTransform, digFont, digMaterial, digCoin);
        targetGraphic.Show(plant, hit.bounds, camera, uiCamera);
    }

    // 미리보기와 실제 클릭 모두 맨 앞에 맞은 콜라이더를 기준으로 판정한다.
    private static Plant FindPlant(Camera camera, Vector2 point, out Collider hit)
    {
        hit = null;
        if (camera == null || !Physics.Raycast(camera.ScreenPointToRay(point), out RaycastHit result)) return null;
        hit = result.collider;
        return hit.TryGetComponent<Plant>(out var plant) && !plant.isDying ? plant : null;
    }

    /// <summary>식물을 판다. 페트병이 막으면 페트병만 사라진다.</summary>
    public void Sell(Plant plant)
    {
        // Die()가 그리드에서 식물을 제거하고 사망 보너스를 지급하므로,
        // 판매 연출에 필요한 값은 호출 전에 스냅샷으로 보관한다.
        int sellingPrice = plant.GetSellingPrice();
        int goldBeforeSale = economyManager.GetGold();
        Vector3 feedbackWorldOrigin = plant.transform.position;

        SoundManager.Instance.PlayEffect(SoundIds.Shovel);
        if(plant.Die(DeathCause.Shovel)) // false라면 페트병 제거
        {
            economyManager.AddSellCount(plant.State);
            AchievementHooks.OnPlantSold(sellingPrice);
            economyManager.AddGold(sellingPrice);
            grid.Upgrades.TryUpdateMostExpensivePlant(sellingPrice);
            grid.Soil.HealNeighborsBySell(plant.gridIndex); // 특수(순환): 주변 저항 회복

            // Die() 내부의 사망 보너스까지 포함해 실제 잔액 변화량과 연출 금액을 일치시킨다.
            int totalEarned = economyManager.GetGold() - goldBeforeSale;
            if (totalEarned > 0)
            {
                GameEvents.RaiseGoldFeedback(new GoldFeedbackData(
                    totalEarned,
                    economyManager.GetGold(),
                    GoldFeedbackReason.PlantSale,
                    feedbackWorldOrigin));
            }

            GameEvents.RaisePeaSold(plant);
        }
    }

    private void TryDestroyUnderMouse(Vector2 point)
    {
        var plant = FindPlant(Camera.main, point, out var hit);
        if (hit != null)
        {
            // 1) 식물 제거
            if (plant != null)
            {
                if (targetGraphic != null) targetGraphic.Hide();
                Sell(plant);
                return;
            }

            // 2) 비료 마커 제거
            FertilizerMarker fertMarker = hit.GetComponent<FertilizerMarker>();
            if (fertMarker != null && fertMarker.IsOn)
            {
                SoundManager.Instance.PlayEffect(SoundIds.Shovel);

                int col = fertMarker.transform.parent.GetSiblingIndex();

                grid.Soil.RemoveFertilizerAt(col);

                return;
            }

            // 3) 황금 비료 제거
            // 토양에서 위치를 가져와서 황금 비료가 있는지 확인
            Soil soil = hit.GetComponent<Soil>();
            if (soil != null)
            {
                int idx = soil.GridIndex;
                if (grid.Soil.HasGoldSoil(idx))
                {
                    // 식물이 있는 경우 제거 불가
                    if (!grid.Board.Plants.ContainsKey(idx))
                    {
                        SoundManager.Instance.PlayEffect(SoundIds.Shovel);
                        grid.Soil.RemoveGoldSoil(idx);
                        return;
                    }
                }
            }
        }

        // 4) 맨땅 클릭
        ResetShovel();
    }

    private void ResetShovel()
    {
        isDragging = false;
        if (targetGraphic != null) targetGraphic.Hide();
        if (CursorManager.Instance != null) CursorManager.Instance.SetToolCursorActive(false);
        else Cursor.visible = previousCursorVisible;
        if (grid != null)
        {
            grid.isDraggingShovel = false;
            grid.Upgrades.HideAllPriceSign();
        }
        shovelRectTransform.anchoredPosition = initialPos;
        shovelRectTransform.sizeDelta = initialSize;
    }

    private void OnDisable()
    {
        if (isDragging) ResetShovel();
    }

    private void OnDestroy()
    {
        if (targetGraphic != null) targetGraphic.Dispose();
    }
}

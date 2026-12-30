using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClickRouter : MonoBehaviour
{
    public static ClickRouter Instance { get; private set; }

    public bool IsBlockedByUI { get; set; } = false;

    /// <summary>
    /// 지금 누른 클릭이 밭(식물, 벌레)에 닿아도 되는가.
    /// UI가 입력을 막거나 열린 폰 또는 인벤토리 위를 누르면 밭에 전달하지 않는다.
    /// </summary>
    public bool CanPressFarm
        => !IsBlockedByUI && !OwnedItemsBar.IsPointerOverBar()
            && !(PhoneManager.Instance != null && PhoneManager.Instance.IsPointerOverPhone);

    private void Awake()
    {
        Instance = this;
    }
}

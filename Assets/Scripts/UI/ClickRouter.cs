using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClickRouter : MonoBehaviour
{
    public static ClickRouter Instance { get; private set; }

    public bool IsBlockedByUI { get; set; } = false;

    /// <summary>
    /// 지금 누른 클릭이 밭(식물, 벌레)에 닿아도 되는가.
    /// UI가 밭 입력을 막고 있거나, 열려 있는 폰 위를 누른 것이면 아니다.
    /// </summary>
    public bool CanPressFarm
        => !IsBlockedByUI && !(PhoneManager.Instance != null && PhoneManager.Instance.IsPointerOverPhone);

    private void Awake()
    {
        Instance = this;
    }
}

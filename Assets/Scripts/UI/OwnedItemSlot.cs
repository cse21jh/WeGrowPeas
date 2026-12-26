using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>하단 보유 아이템 줄(<see cref="OwnedItemsBar"/>)의 아이콘 칸 하나. 씬의 견본을 복제해 쓴다.</summary>
public class OwnedItemSlot : MonoBehaviour
{
    [SerializeField] private Image icon;
    [Tooltip("2개 이상 샀을 때 ×N을 띄운다. 비워 두면 표시하지 않는다.")]
    [SerializeField] private TMP_Text countText;
    [Tooltip("아이콘이 없는 아이템의 색")]
    [SerializeField] private Color missingIconColor = new Color(1f, 1f, 1f, 0.2f);

    private Color iconColor = Color.white;
    private bool colorRead;

    public void Bind(ItemData item, int count)
    {
        if (!colorRead && icon != null)
        {
            iconColor = icon.color;
            colorRead = true;
        }

        if (icon != null)
        {
            icon.sprite = item.Icon;
            icon.preserveAspect = true;
            icon.color = item.Icon != null ? iconColor : missingIconColor;
        }

        if (countText != null)
        {
            countText.gameObject.SetActive(count > 1);
            countText.text = $"×{count}";
        }
    }
}

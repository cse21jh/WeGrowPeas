using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>음각은 항상 남기고, 초상화와 우측 하단 수치만 바꾼다.</summary>
public class OwnedItemSlot : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countText;

    private Outline highlight;
    private float visibility = 1f;

    public void Bind(ItemData item, int? number)
    {
        Sprite sprite = item != null ? item.Icon : null;
        icon.enabled = sprite != null;
        bool needsFit = icon.sprite != sprite || countText.gameObject.activeSelf != number.HasValue;
        icon.sprite = sprite;
        if (sprite != null && needsFit) FitPortrait(sprite, number.HasValue);
        countText.gameObject.SetActive(number.HasValue);
        if (number.HasValue) countText.text = number.Value.ToString();
        SetVisibility(visibility);
    }

    // 원본 PNG의 투명 여백이 제각각이므로 스프라이트 메시 기준으로 정렬한다.
    private void FitPortrait(Sprite sprite, bool hasNumber)
    {
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (var v in sprite.vertices)
        {
            min = Vector2.Min(min, v);
            max = Vector2.Max(max, v);
        }
        var size = (max - min) * sprite.pixelsPerUnit;
        var center = (min + max) * (.5f * sprite.pixelsPerUnit) + sprite.pivot;
        float scale = (hasNumber ? 64f : 68f) / Mathf.Max(1, size.x, size.y);
        RectTransform rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = sprite.rect.size * scale;
        rect.anchoredPosition = (sprite.rect.size * .5f - center) * scale
            + (hasNumber ? new Vector2(-4, 0) : new Vector2(0, -3));
    }

    public void SetVisibility(float alpha)
    {
        visibility = alpha;
        icon.canvasRenderer.SetAlpha(alpha);
        countText.alpha = alpha;
    }

    public void SetPulse(float strength)
    {
        if (highlight == null)
        {
            highlight = gameObject.AddComponent<Outline>();
            highlight.effectDistance = new Vector2(3, -3);
        }
        highlight.effectColor = new Color(1, .84f, .46f, strength);
        highlight.enabled = strength > 0;
        icon.rectTransform.localScale = Vector3.one * (1 + strength * .085f);
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BreedTimerController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Slider breedTimerSlider;

    // Keep the illustration at a fixed scale. Only the leading edge moves.
    [SerializeField] private Image flowingFill;
    [SerializeField] private GameObject sharedFrame;
    [SerializeField] private TimerEdgeEffect edgeEffect;
    [SerializeField] private Texture2D pestAtlas;
    private WaveTimerParticles particles;
    internal bool HasFlowingFill => flowingFill != null;
    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private Material flowMaterial;
    private bool restoreFrame;

    [SerializeField] private WaveTextBoxController waveTextBox;

    [SerializeField] private float smoothTime = 0.1f;

    [SerializeField] private float targetFillAmount = 1f;

    public bool isLocked = false;
    internal int WavePreviewCount { get; private set; }

    private void OnEnable()
    {
        if (!flowingFill) return;
        if (!flowMaterial)
        {
            flowMaterial = new Material(flowingFill.material);
            flowingFill.material = flowMaterial;
        }
        flowMaterial.SetFloat(FillId, breedTimerSlider.normalizedValue);
        if (edgeEffect != TimerEdgeEffect.None && !particles)
        {
            var overlay = new GameObject("Timer Edge", typeof(RectTransform), typeof(CanvasRenderer));
            overlay.layer = flowingFill.gameObject.layer;
            var rect = (RectTransform)overlay.transform;
            rect.SetParent(flowingFill.rectTransform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            particles = overlay.AddComponent<WaveTimerParticles>();
            particles.Initialize(edgeEffect, flowMaterial, pestAtlas);
        }
        restoreFrame = sharedFrame && sharedFrame.activeSelf;
        if (restoreFrame) sharedFrame.SetActive(false);
    }

    private void OnDisable()
    {
        if (restoreFrame && sharedFrame) sharedFrame.SetActive(true);
        restoreFrame = false;
    }

    private void OnDestroy()
    {
        if (flowMaterial) Destroy(flowMaterial);
    }

    public void SetFill(float fillAmount)
    {
        if (HasFlowingFill) SetFillImmediately(fillAmount);
        else targetFillAmount = fillAmount;
    }

    public void SetFillImmediately(float fillAmount)
    {
        if (particles) particles.SetStill(fillAmount);
        ApplyFill(fillAmount);
    }

    internal void SetCountdown(float remaining, float duration)
    {
        float fraction = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        if (!HasFlowingFill)
        {
            SetFill(fraction);
            return;
        }
        ApplyFill(fraction);
        if (particles) particles.Sample(fraction, duration);
    }

    private void ApplyFill(float fillAmount)
    {
        breedTimerSlider.value = fillAmount;
        if (HasFlowingFill)
        {
            targetFillAmount = breedTimerSlider.value;
            if (flowMaterial) flowMaterial.SetFloat(FillId, breedTimerSlider.normalizedValue);
        }
    }

    private void FixedUpdate()
    {
        if (breedTimerSlider.value != targetFillAmount)
        {
            breedTimerSlider.value = Mathf.Lerp(breedTimerSlider.value, targetFillAmount, smoothTime);
        }
    }

    public void LockText()
    {
        isLocked = true;
        waveTextBox.ShowWaveTextBox();
    }

    public void ReleaseText()
    {
        isLocked = false;
        waveTextBox.HideWaveTextBox();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isLocked && PhoneManager.Instance?.IsPhonePhase != true) WavePreviewCount++;
        if (!isLocked && waveTextBox.isActiveAndEnabled)
        {
            if (PhoneManager.Instance != null && PhoneManager.Instance.IsPhonePhase)
            {
                PhoneManager.Instance.ShowPhonePhaseText();
            }
            else if (GameManager.Instance != null && GameManager.Instance.enemyController != null)
            {
                GameManager.Instance.enemyController.ShowNextWaveText();
            }
            waveTextBox.ShowWaveTextBox();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 마우스가 버튼을 떠났을 때
        if (!isLocked)
        {
            waveTextBox.HideWaveTextBox();
        }
    }



}

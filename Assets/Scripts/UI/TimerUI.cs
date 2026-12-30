using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TimerUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textTimer;
    private int maxBreedingTime;
    private Coroutine countdownRoutine;
    private string waveText = null;
    private bool alarmIsMandatory;

    [SerializeField] private BreedTimerController breedTimerController;
    internal RectTransform BarRect => breedTimerController != null ? breedTimerController.transform as RectTransform : null;
    internal int WavePreviewCount => breedTimerController != null ? breedTimerController.WavePreviewCount : 0;

    private void OnEnable() => Loc.LanguageChanged += RefreshAlarmText;

    private void OnDisable() => Loc.LanguageChanged -= RefreshAlarmText;

    // 알람이 떠 있으면 알람과, 알람이 꺼질 때 되돌릴 웨이브 문구를 함께 바꾼다.
    private void RefreshAlarmText()
    {
        if (waveText == null || GameManager.Instance == null) return;

        var enemy = GameManager.Instance.enemyController;
        waveText = enemy.NextWaveDescription;
        enemy.SetNextWaveText(GetAlarmText());
    }

    private string GetAlarmText()
        => alarmIsMandatory ? Loc.T("game.hud.check_message") : Loc.T("game.hud.check_phone");

    public void StartBreedingTimer()
    {
        if (countdownRoutine != null)
        {
            maxBreedingTime = (int)GameManager.Instance.grid.Breeder.GetMaxBreedTimer();
            StopCoroutine(countdownRoutine);
        }

        maxBreedingTime = (int)GameManager.Instance.grid.Breeder.GetMaxBreedTimer();
        countdownRoutine = StartCoroutine(BreedingCountdown());
    }

    // 밤에는 제한 시간이 없다. 세지 않고 빈 타임바만 보여 준다.
    public void StartPhoneTimer()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }

        textTimer.text = "";
        textTimer.color = Color.white;
        breedTimerController.SetFill(0f);
    }

    // 세금 압류 유예용 카운트다운(고정 초). 폰 타이머와 동일 UI 재사용.
    public void StartTaxTimer(int seconds)
    {
        if (countdownRoutine != null) StopCoroutine(countdownRoutine);
        maxBreedingTime = seconds;
        countdownRoutine = StartCoroutine(TaxCountdown(seconds));
    }

    private IEnumerator TaxCountdown(int seconds)
    {
        int timeLeft = seconds;
        textTimer.color = Color.red;
        breedTimerController.SetFillImmediately(1f);

        while (timeLeft >= 0)
        {
            if (GameManager.Instance != null && GameManager.Instance.GetGameIsStopped())
            {
                yield return null;
                continue;
            }

            textTimer.text = $"{timeLeft}s";
            breedTimerController.SetFill(seconds > 0 ? timeLeft / (float)seconds : 0f);
            yield return new WaitForSeconds(1f);
            timeLeft--;
        }
    }

    public void StopTimer()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            ShowElapsedTimer();
        }
    }

    private void ShowElapsedTimer()
    {
        bool continuous = breedTimerController.HasFlowingFill;
        textTimer.text = continuous ? "0s" : $"{maxBreedingTime}s";
        breedTimerController.SetFill(0f);
        textTimer.color = continuous ? Color.white : Color.black;
    }

    // 밤이나 세금 압류 유예가 끝났다. 세던 중이면(유예 시간) 멈추고, 타임바는 다 지나간 모양으로 채운다.
    public void StopTimerByPhone()
    {
        if (countdownRoutine != null)
        {
            textTimer.text = $"{maxBreedingTime}s";
            textTimer.color = Color.black;
            StopCoroutine(countdownRoutine);
        }
        breedTimerController.SetFill(1f);
    }

    public void UpdateMaxTimerCount()
    {
        textTimer.text = $"{(int)GameManager.Instance.grid.Breeder.GetMaxBreedTimer()}s";
        breedTimerController.SetFill(1f);
        textTimer.color = breedTimerController.HasFlowingFill ? Color.white : Color.black;
    }

    public void UpdatePhoneMaxTimerCount()
    {
        textTimer.text = "";
        breedTimerController.SetFill(0f);
        textTimer.color = Color.black;
    }

    private IEnumerator BreedingCountdown()
    {
        textTimer.color = Color.white;
        bool continuous = breedTimerController.HasFlowingFill;
        int shownSeconds = -1;
        
        if (GameManager.Instance?.grid != null)
        {
            float currentTimer = GameManager.Instance.grid.Breeder.GetBreedTimer();
            float currentMaxTimer = GameManager.Instance.grid.Breeder.GetMaxBreedTimer();
            if (currentMaxTimer > 0)
                breedTimerController.SetFillImmediately(currentTimer / currentMaxTimer);
            else
                breedTimerController.SetFillImmediately(1f);
        }
        else
        {
            breedTimerController.SetFillImmediately(1f);
        }

        while (GameManager.Instance?.grid != null)
        {
            // A wave switch can activate the bar while paused. Display the
            // frozen clock immediately instead of the prefab's example text.
            if (GameManager.Instance.GetGameIsStopped() && (!continuous || shownSeconds >= 0))
            {
                yield return null;
                continue;
            }

            var breeder = GameManager.Instance.grid.Breeder;
            float remaining = breeder.GetBreedTimer();
            if (remaining <= 0)
            {
                if (continuous) ShowElapsedTimer();
                break;
            }
            float duration = breeder.GetMaxBreedTimer();
            maxBreedingTime = Mathf.CeilToInt(duration);
            int timeLeft = Mathf.CeilToInt(remaining);
            if (timeLeft != shownSeconds)
            {
                shownSeconds = timeLeft;
                textTimer.color = timeLeft > 10 ? Color.white :
                    continuous ? new Color32(255, 171, 133, 255) : Color.red;
                textTimer.text = $"{timeLeft}s";
            }
            breedTimerController.SetCountdown(remaining, duration);
            // The shader needs fractional seconds. Only rebuild the label on a tick.
            yield return continuous ? null : new WaitForSeconds(1f);
        }
    }

    public void ShowPhoneAlarmText(bool isMessengerMandatory = false)
    {
        if (!breedTimerController.isLocked)
        {
            waveText = GameManager.Instance.enemyController.GetNextWaveText();
            breedTimerController.LockText();
        }

        if (waveText != null)
        {
            alarmIsMandatory = isMessengerMandatory;
            GameManager.Instance.enemyController.SetNextWaveText(GetAlarmText());
        }
    }

    public void HidePhoneAlarmText()
    {
        if (waveText != null)
        {
            GameManager.Instance.enemyController.SetNextWaveText(waveText);
            breedTimerController.ReleaseText();
            waveText = null;
        }
    }
}

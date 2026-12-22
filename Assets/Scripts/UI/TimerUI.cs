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

    // Start is called before the first frame update
    void Start()
    {
        
    }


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

    public void StartPhoneTimer()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }

        // 제한 시간이 없는 밤은 세지 않고 빈 타임바만 보여 준다
        if (!HasNightTimeLimit)
        {
            ShowUntimedNight();
            return;
        }

        if (GameManager.Instance != null)
            maxBreedingTime = (int)GameManager.Instance.phoneManager.GetMaxPhoneTimer();
        else
            maxBreedingTime = 30;

        countdownRoutine = StartCoroutine(PhoneCountdown());
    }

    private static bool HasNightTimeLimit
        => GameManager.Instance == null || GameManager.Instance.phoneManager.HasNightTimeLimit;

    private void ShowUntimedNight()
    {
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
            textTimer.text = $"{maxBreedingTime}s";
            breedTimerController.SetFill(0f);                       
            textTimer.color = Color.black;
            StopCoroutine(countdownRoutine);
        }
    }

    public void StopTimerByPhone()
    {
        if (countdownRoutine != null)
        {
            textTimer.text = $"{maxBreedingTime}s";
            breedTimerController.SetFill(1f);
            textTimer.color = Color.black;
            StopCoroutine(countdownRoutine);
        }
        else if (!HasNightTimeLimit)
        {
            // 제한 시간이 없던 밤이 끝났다: 밤이 다 지나간 모양으로 채운다
            breedTimerController.SetFill(1f);
        }
    }

    public void UpdateMaxTimerCount()
    {
        textTimer.text = $"{(int)GameManager.Instance.grid.Breeder.GetMaxBreedTimer()}s";
        breedTimerController.SetFill(1f);
        textTimer.color = Color.black;
    }

    public void UpdatePhoneMaxTimerCount()
    {
        if (!HasNightTimeLimit)
            textTimer.text = "";
        else if (GameManager.Instance != null)
            textTimer.text = $"{(int)GameManager.Instance.phoneManager.GetMaxPhoneTimer()}s";
        else
            textTimer.text = $"30s";
        breedTimerController.SetFill(0f);
        textTimer.color = Color.black;
    }

    private IEnumerator BreedingCountdown()
    {
        textTimer.color = Color.white;
        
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

        while (true)
        {
            if (GameManager.Instance.GetGameIsStopped())
            {
                yield return null;
                continue;
            }

            // Grid의 실제 breedTimer와 동기화
            if (GameManager.Instance?.grid != null)
            {
                float currentTimer = GameManager.Instance.grid.Breeder.GetBreedTimer();
                float currentMaxTimer = GameManager.Instance.grid.Breeder.GetMaxBreedTimer();
                
                if (currentTimer <= 0)
                {
                    break;
                }

                int timeLeft = Mathf.CeilToInt(currentTimer);
                maxBreedingTime = Mathf.CeilToInt(currentMaxTimer);

                if (timeLeft <= 10) textTimer.color = Color.red;
                else textTimer.color = Color.white;

                textTimer.text = $"{timeLeft}s";
                
                // 프로그레스바 계산: 현재 시간 / 최대 시간
                float fillAmount = currentTimer / currentMaxTimer;
                breedTimerController.SetFill(fillAmount);
            }
            else
            {
                break;
            }

            yield return new WaitForSeconds(1f); // 더 부드러운 업데이트를 위해 0.1초마다
        }
    }

    private IEnumerator PhoneCountdown()
    {
        if (GameManager.Instance?.Tutorial != null)
        {
            PhoneManager phone = GameManager.Instance.phoneManager;
            int displayedSeconds = -1;
            while (phone.IsPhonePhase)
            {
                float remaining = Mathf.Max(0f, phone.RemainingPhoneTime);
                int seconds = Mathf.CeilToInt(remaining);
                if (seconds != displayedSeconds)
                {
                    textTimer.color = remaining <= 10f ? Color.red : Color.white;
                    textTimer.text = $"{seconds}s";
                    displayedSeconds = seconds;
                }
                breedTimerController.SetFill(1f - remaining / maxBreedingTime);
                yield return null;
            }
            yield break;
        }

        int timeLeft = maxBreedingTime;
        textTimer.color = Color.white;
        breedTimerController.SetFillImmediately(0f);

        while (timeLeft >= 0)
        {

            if (GameManager.Instance == null)
            {
                yield return null;
                continue;
            }

            if (GameManager.Instance.GetGameIsStopped())
            {
                yield return null;
                continue;
            }

            if (timeLeft <= 10) textTimer.color = Color.red;

            textTimer.text = $"{timeLeft}s";
            yield return new WaitForSeconds(1f);
            timeLeft--;
            breedTimerController.SetFill(1 - (timeLeft / (float)maxBreedingTime));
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

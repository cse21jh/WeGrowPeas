using UnityEngine;

public class WaveTextBoxController : MonoBehaviour
{
    Animator anim;

    private bool requested; // 호버나 알람이 띄워 달라고 했는가
    private bool pinned;
    private bool activeBeforePin;

    private void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void ShowWaveTextBox()
    {
        requested = true;
        Apply();
    }

    public void HideWaveTextBox()
    {
        requested = false;
        Apply();
    }

    /// <summary>
    /// 말풍선을 계속 띄워 둔다. 켜져 있는 동안에는 <see cref="HideWaveTextBox"/>를 불러도 닫히지 않는다.
    /// 강화 웨이브 날에 그 문구를 낮 내내 보여 주는 데 쓴다.
    /// 씬에서 말풍선 오브젝트를 꺼 둔 상태여도 띄워 두는 동안에는 켜고, 끝나면 원래대로 돌려놓는다.
    /// </summary>
    public void SetPinned(bool value)
    {
        if (pinned == value) return;
        pinned = value;

        if (value)
        {
            activeBeforePin = gameObject.activeSelf;
            gameObject.SetActive(true);
        }
        Apply();
        if (!value && !activeBeforePin) gameObject.SetActive(false);
    }

    private void Apply()
    {
        if (isActiveAndEnabled) anim.SetBool(AnimParams.IsShow, requested || pinned);
    }
}

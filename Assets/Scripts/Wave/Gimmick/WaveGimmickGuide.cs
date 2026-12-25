using UnityEngine;

/// <summary>
/// 강화 웨이브를 처음 만난 날, 완두의 필수 메시지로 게임을 멈추고 그 기믹을 설명한다.
/// 메시지는 완두 대화(PeaChat)에서 트리거가 "Gimmick" + 웨이브 이름인 것들이고,
/// 그 메시지가 화면에 떠 있는 동안 대상 조건을 찍은 예시 사진 창(<see cref="WaveGimmickGuidePopup"/>)을 함께 띄운다.
/// 읽은 메시지는 메신저가 기억하므로 웨이브마다 처음 한 번만 멈춘다.
/// </summary>
public sealed class WaveGimmickGuide
{
    private const string TriggerPrefix = "Gimmick";

    private MessengerApp messenger; // 설명 메시지가 떠 있는 동안에만 지켜본다
    private string trigger;
    private WaveType wave;
    private WaveGimmickGuidePopup picture;
    private bool pictureDismissed; // 플레이어가 사진 창을 닫았으면 다음 메시지로 넘겨도 다시 띄우지 않는다

    /// <summary>이 웨이브의 기믹을 아직 설명한 적이 없으면 설명한다.</summary>
    public void Show(WaveType gimmickWave)
    {
        MessengerApp app = PhoneManager.Instance != null ? PhoneManager.Instance.messengerApp : null;
        if (app == null) return;

        Unwatch();
        wave = gimmickWave;
        trigger = TriggerPrefix + gimmickWave;
        pictureDismissed = false;

        messenger = app;
        messenger.OnMandatoryMessageShown += OnMessageShown;
        messenger.OnMandatoryMessagesClosed += OnMessagesClosed;

        messenger.ActivateTrigger(trigger);
        if (!messenger.IsMandatoryPopupOpen) Unwatch(); // 이미 본 설명이라 메시지 창이 뜨지 않았다
        else if (messenger.IsShowingMandatoryMessage(trigger)) ShowPicture(); // 이어하기로 메시지 창이 먼저 떠 있던 경우
    }

    // 메시지 창이 보여 주는 메시지가 바뀔 때마다 온다
    private void OnMessageShown(Chat chat, ChatMessage message)
    {
        if (message.triggerId == trigger) ShowPicture();
        else ClosePicture(); // 같은 창에 묶인 다른 메시지
    }

    private void OnMessagesClosed()
    {
        ClosePicture();
        Unwatch();
    }

    private void Unwatch()
    {
        if (messenger == null) return;
        messenger.OnMandatoryMessageShown -= OnMessageShown;
        messenger.OnMandatoryMessagesClosed -= OnMessagesClosed;
        messenger = null;
    }

    private void ShowPicture()
    {
        if (picture != null || pictureDismissed) return;

        WaveGimmickGuidePopup prefab = Resources.Load<WaveGimmickGuidePopup>(ResourcePaths.WaveGimmickGuidePopupPrefab);
        if (prefab == null || UIManager.Instance == null) return;

        picture = Object.Instantiate(prefab, UIManager.Instance.PopupCanvasParent, false);
        if (!picture.Show(wave))
        {
            ClosePicture();
            return;
        }
        picture.Closed += DismissPicture;
    }

    private void DismissPicture()
    {
        pictureDismissed = true;
        ClosePicture();
    }

    private void ClosePicture()
    {
        if (picture == null) return;
        Object.Destroy(picture.gameObject);
        picture = null;
    }
}

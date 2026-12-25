using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 강화 웨이브의 예시 사진 창. 웨이브마다 대상 조건을 찍은 사진과 설명 한 줄을 바꿔 보여 준다.
/// 사진은 게임 화면을 찍은 임시본이다. 아트가 준비되면 프리팹의 Pages에서 사진만 바꿔 끼우면 된다.
/// </summary>
public class WaveGimmickGuidePopup : MonoBehaviour
{
    [Serializable]
    private struct Page
    {
        public WaveType wave;
        public Sprite picture;
    }

    [SerializeField] private Image picture;
    [SerializeField] private LocalizedText caption;
    [Tooltip("창 제목. 펼친 창과 접은 창에 하나씩 있다.")]
    [SerializeField] private LocalizedText[] titles;
    [SerializeField] private Page[] pages;

    /// <summary>플레이어가 창을 닫았다.</summary>
    public event Action Closed;

    private void Awake()
    {
        foreach (PopupController panel in GetComponentsInChildren<PopupController>(true))
            panel.Closed += () => Closed?.Invoke();
    }

    // 이 창은 씬이 바뀌어도 남는 팝업 캔버스에 붙는다.
    // 설명을 읽는 도중에 정원을 떠나면(메인 메뉴로 나가기 등) 창만 화면에 남으므로, 씬이 내려갈 때 함께 사라진다.
    private void OnEnable() => SceneManager.sceneUnloaded += OnSceneUnloaded;

    private void OnDisable() => SceneManager.sceneUnloaded -= OnSceneUnloaded;

    private void OnSceneUnloaded(Scene scene) => Destroy(gameObject);

    /// <summary>이 웨이브의 사진과 설명으로 바꾼다.</summary>
    /// <returns>이 웨이브의 사진이 없으면 false.</returns>
    public bool Show(WaveType wave)
    {
        foreach (Page page in pages)
        {
            if (page.wave != wave) continue;

            picture.sprite = page.picture;
            // 문구에 {count}가 있는 웨이브만 숫자를 쓴다
            caption.SetKey($"game.wave.{wave}.gimmick_guide", ("count", WaveGimmickRules.GetConditionNumber(wave)));
            foreach (LocalizedText title in titles)
                title.SetKey($"game.wave.{wave}.gimmick_guide_title");
            return true;
        }
        return false;
    }
}

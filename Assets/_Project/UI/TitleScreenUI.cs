using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 시작 전에 표시되는 타이틀 화면.
/// Start 버튼 클릭 시 게임이 시작되고 타이틀이 사라진다.
/// </summary>
public class TitleScreenUI : MonoBehaviour
{
    [SerializeField] private GameObject _titlePanel;
    [SerializeField] private Button _startButton;
    [SerializeField] private Text _titleText;
    [SerializeField] private Text _subtitleText;

    /// <summary>
    /// 타이틀 패널을 켜고, 시작 버튼 이벤트와 제목/부제 문구를 설정한다.
    /// 제목 문구는 GameText에서 가져온다.
    /// </summary>
    private void Start()
    {
        if (_titlePanel != null)
            _titlePanel.SetActive(true);

        if (_startButton != null)
            _startButton.onClick.AddListener(OnStartClicked);

        if (_titleText != null)
            _titleText.text = GameText.Title;

        if (_subtitleText != null)
            _subtitleText.text = GameText.Subtitle;
    }

    /// <summary>
    /// 시작 버튼을 눌렀을 때 타이틀을 숨기고 게임을 시작한다.
    /// </summary>
    private void OnStartClicked()
    {
        if (_titlePanel != null)
            _titlePanel.SetActive(false);

        GameManager.Instance.StartGame();
    }
}
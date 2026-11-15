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

    private void Start()
    {
        if (_titlePanel != null)
            _titlePanel.SetActive(true);

        if (_startButton != null)
            _startButton.onClick.AddListener(OnStartClicked);

        if (_titleText != null)
            _titleText.text = "학원 연합 방위전";

        if (_subtitleText != null)
            _subtitleText.text = "키보토스 랜덤 디펜스";
    }

    private void OnStartClicked()
    {
        if (_titlePanel != null)
            _titlePanel.SetActive(false);

        GameManager.Instance.StartGame();
    }
}
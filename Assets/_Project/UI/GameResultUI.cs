using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 종료 시 결과 화면을 표시한다.
/// Game Over 또는 All Clear 상태에서 통계를 보여준다.
/// </summary>
public class GameResultUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject _resultPanel;

    [Header("Texts")]
    [SerializeField] private Text _resultTitle;
    [SerializeField] private Text _statsText;

    [Header("Button")]
    [SerializeField] private Button _restartButton;

    private void Start()
    {
        if (_resultPanel != null)
            _resultPanel.SetActive(false);

        GameManager.Instance.OnGameOver += ShowGameOver;
        GameManager.Instance.OnVictory += ShowVictory;

        if (_restartButton != null)
            _restartButton.onClick.AddListener(OnRestartClicked);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver -= ShowGameOver;
            GameManager.Instance.OnVictory -= ShowVictory;
        }
    }

    private void ShowGameOver()
    {
        ShowResult("패배", new Color(0.9f, 0.2f, 0.2f));
    }

    private void ShowVictory()
    {
        ShowResult("승리!", new Color(1f, 0.8f, 0.2f));
    }

    /// <summary>
    /// 결과 화면을 표시하고 통계를 채운다.
    /// </summary>
    private void ShowResult(string title, Color titleColor)
    {
        if (_resultPanel != null)
            _resultPanel.SetActive(true);

        if (_resultTitle != null)
        {
            _resultTitle.text = title;
            _resultTitle.color = titleColor;
        }

        if (_statsText != null)
        {
            var gm = GameManager.Instance;

            int minutes = Mathf.FloorToInt(gm.PlayTime / 60f);
            int seconds = Mathf.FloorToInt(gm.PlayTime % 60f);

            _statsText.text =
                $"도달 웨이브: {gm.WavesCleared}\n" +
                $"처치 수: {gm.EnemiesKilled}\n" +
                $"획득 골드: {gm.TotalGoldEarned}\n" +
                $"남은 체력: {gm.CurrentHp} / {gm.MaxHp}\n" +
                $"플레이 시간: {minutes}분 {seconds}초";
        }
    }

    private void OnRestartClicked()
    {
        GameManager.Instance.RestartGame();
    }
}
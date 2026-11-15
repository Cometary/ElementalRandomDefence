using System;
using UnityEngine;

/// <summary>
/// 게임 전체 상태를 관리한다.
/// 플레이어 체력, 골드, 게임 상태, 통계 등 전역 상태.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Player Settings")]
    [SerializeField] private int _maxHp = 20;
    [SerializeField] private int _startGold = 50;

    public int MaxHp => _maxHp;
    public int CurrentHp { get; private set; }
    public int Gold { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsGameStarted { get; private set; }
    public bool IsVictory { get; private set; }

    // 통계
    public int EnemiesKilled { get; private set; }
    public int TotalGoldEarned { get; private set; }
    public int WavesCleared { get; private set; }
    public float PlayTime { get; private set; }

    public event Action<int, int> OnHpChanged;
    public event Action<int> OnGoldChanged;
    public event Action OnGameOver;
    public event Action OnVictory;
    public event Action OnGameStarted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CurrentHp = _maxHp;
        Gold = _startGold;
        IsGameOver = false;
        IsGameStarted = false;
        IsVictory = false;
        Time.timeScale = 0f;
    }

    /// <summary>
    /// 타이틀 화면에서 게임을 시작한다.
    /// </summary>
    public void StartGame()
    {
        IsGameStarted = true;
        Time.timeScale = 1f;

        // 게임 시작 시 커서 잠금
        if (CursorLockManager.Instance != null)
            CursorLockManager.Instance.LockCursor();

        OnGameStarted?.Invoke();
        Debug.Log("[GameManager] 게임 시작!");
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        TotalGoldEarned += amount;
        OnGoldChanged?.Invoke(Gold);
    }

    public bool SpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        OnGoldChanged?.Invoke(Gold);
        return true;
    }

    /// <summary>
    /// 적 처치 수를 증가시킨다.
    /// </summary>
    public void RecordKill()
    {
        EnemiesKilled++;
    }

    /// <summary>
    /// 클리어한 웨이브 수를 기록한다.
    /// </summary>
    public void RecordWaveCleared(int waveNumber)
    {
        WavesCleared = waveNumber;
    }

    public void TakeDamage(int damage)
    {
        if (IsGameOver) return;

        CurrentHp = Mathf.Max(0, CurrentHp - damage);
        OnHpChanged?.Invoke(CurrentHp, _maxHp);

        if (CurrentHp <= 0)
        {
            SetGameOver();
        }
    }

    private void SetGameOver()
    {
        IsGameOver = true;
        Time.timeScale = 0f;

        // 결과 화면 조작을 위해 커서 해제
        if (CursorLockManager.Instance != null)
            CursorLockManager.Instance.ForceUnlock();

        OnGameOver?.Invoke();
        Debug.Log("[GameManager] === GAME OVER ===");
    }

    /// <summary>
    /// 모든 웨이브 클리어 시 호출.
    /// </summary>
    public void SetVictory()
    {
        IsVictory = true;
        Time.timeScale = 0f;
        OnVictory?.Invoke();
        Debug.Log("[GameManager] === VICTORY ===");
    }

    private void Update()
    {
        if (IsGameStarted && !IsGameOver && !IsVictory)
        {
            PlayTime += Time.deltaTime;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
        );
    }
}
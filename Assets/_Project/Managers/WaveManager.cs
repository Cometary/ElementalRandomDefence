using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 무한 웨이브를 진행한다.
/// 웨이브가 오를수록 적의 체력과 방어력이 증가하며,
/// 10웨이브 단위로 추가 보너스가 붙는다.
/// </summary>
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("설정")]
    [SerializeField] private WaveScalingConfig _scaling;
    [SerializeField] private EnemySpawner _enemySpawner;

    [Header("적 풀")]
    [SerializeField] private List<EnemyData> _normalEnemies = new();
    [SerializeField] private List<EnemyData> _bossEnemies = new();

    [Header("기본 스폰 값")]
    [SerializeField] private int _baseEnemyCount = 5;
    [SerializeField] private float _baseSpawnInterval = 1.5f;
    [SerializeField] private float _waveRestTime = 3f;

    public int CurrentWave { get; private set; }
    public bool IsWaveActive { get; private set; }
    public ArmorType CurrentArmorType { get; private set; }

    public event Action<int> OnWaveStart;
    public event Action<int> OnWaveCleared;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        CurrentWave = 0;
        GameManager.Instance.OnGameStarted += OnGameStarted;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStarted -= OnGameStarted;
    }

    private void OnGameStarted()
    {
        StartNextWave();
    }

    public void StartNextWave()
    {
        if (GameManager.Instance.IsGameOver) return;
        if (_normalEnemies.Count == 0)
        {
            Debug.LogError("[WaveManager] 적 풀이 비어있습니다!");
            return;
        }

        CurrentWave++;
        IsWaveActive = true;
        OnWaveStart?.Invoke(CurrentWave);

        StartCoroutine(RunWave(CurrentWave));
    }

    private IEnumerator RunWave(int wave)
    {
        float hpMult = _scaling != null ? _scaling.GetHpMultiplier(wave) : 1f;
        float defense = _scaling != null ? _scaling.GetDefense(wave) : 0f;
        float goldMult = _scaling != null ? _scaling.GetGoldMultiplier(wave) : 1f;
        int count = _scaling != null ? _scaling.GetEnemyCount(wave, _baseEnemyCount) : _baseEnemyCount;
        float interval = _scaling != null ? _scaling.GetSpawnInterval(wave, _baseSpawnInterval) : _baseSpawnInterval;
        bool isBossWave = _scaling != null && _scaling.IsBossWave(wave);
        ArmorType armor = _scaling != null ? _scaling.GetArmorType(wave) : ArmorType.Light;

        CurrentArmorType = armor;

        EnemyData enemyData = SelectEnemyForWave(wave);

        Debug.Log($"[WaveManager] === 웨이브 {wave} === {enemyData.displayName} x{count} " +
                  $"[{ArmorDamageTable.GetArmorName(armor)}] (HP x{hpMult:F2}, 방어 {defense:F0})");

        _enemySpawner.StartSpawn(enemyData, count, interval, hpMult, defense, goldMult, armor);

        yield return new WaitForSeconds(count * interval);

        if (isBossWave && _bossEnemies.Count > 0)
        {
            EnemyData boss = SelectBossForWave(wave);
            float bossHpMult = hpMult * 1.5f;

            Debug.Log($"[WaveManager] 보스 등장: {boss.displayName}");
            _enemySpawner.StartSpawn(boss, 1, 0f, bossHpMult, defense, goldMult, armor);
            yield return new WaitForSeconds(0.5f);
        }

        // 전멸 대기
        yield return new WaitUntil(() =>
            EnemyManager.Instance.AliveCount == 0 ||
            GameManager.Instance.IsGameOver);

        if (GameManager.Instance.IsGameOver) yield break;

        IsWaveActive = false;
        GameManager.Instance.RecordWaveCleared(wave);
        OnWaveCleared?.Invoke(wave);

        // 웨이브 클리어 보너스 골드
        int clearBonus = _scaling != null ? _scaling.GetClearBonus(wave) : 0;
        if (clearBonus > 0)
            GameManager.Instance.AddGold(clearBonus);

        Debug.Log($"[WaveManager] === 웨이브 {wave} 클리어! === (보너스 +{clearBonus}G)");

        yield return new WaitForSeconds(_waveRestTime);
        StartNextWave();
    }

    /// <summary>
    /// 웨이브에 맞는 적 종류를 선택한다.
    /// 후반으로 갈수록 강한 적이 나온다.
    /// </summary>
    private EnemyData SelectEnemyForWave(int wave)
    {
        // 5웨이브마다 다음 적 타입 해금
        int maxIndex = Mathf.Min(wave / 5, _normalEnemies.Count - 1);
        int index = UnityEngine.Random.Range(0, maxIndex + 1);
        return _normalEnemies[index];
    }

    /// <summary>
    /// 웨이브에 맞는 보스를 선택한다.
    /// </summary>
    private EnemyData SelectBossForWave(int wave)
    {
        int index = Mathf.Min((wave / 10), _bossEnemies.Count - 1);
        return _bossEnemies[index];
    }
}
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 활성 적 목록을 관리한다.
/// TargetSelector, UI 등 다른 시스템에서 적 목록을 조회할 때 사용한다.
/// </summary>
public class EnemyManager : MonoBehaviour
{
    private static EnemyManager _instance;

    /// <summary>
    /// 씬에 EnemyManager가 없거나 비활성화되어 있으면 자동으로 하나 만들어 돌려준다.
    /// (설정값이 없는 매니저라 자동 생성해도 동작에 차이가 없다.)
    /// </summary>
    public static EnemyManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<EnemyManager>();

                if (_instance == null)
                {
                    GameObject obj = new GameObject("EnemyManager (자동 생성)");
                    _instance = obj.AddComponent<EnemyManager>();

                    Debug.LogWarning("[EnemyManager] 씬에 활성화된 EnemyManager가 없어 자동으로 만들었습니다. " +
                                     "Hierarchy에 EnemyManager 오브젝트를 두는 것을 권장합니다.");
                }
            }
            return _instance;
        }
    }

    private readonly List<EnemyController> _activeEnemies = new();

    public IReadOnlyList<EnemyController> ActiveEnemies => _activeEnemies;
    public int AliveCount => _activeEnemies.Count;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    public void Register(EnemyController enemy)
    {
        _activeEnemies.Add(enemy);
        enemy.OnDeath += Unregister;
    }

    private void Unregister(EnemyController enemy)
    {
        enemy.OnDeath -= Unregister;
        _activeEnemies.Remove(enemy);
    }

    /// <summary>
    /// center 기준 range 이내의 살아있는 적 목록을 반환한다.
    /// </summary>
    public List<EnemyController> GetEnemiesInRange(Vector3 center, float range)
    {
        var result = new List<EnemyController>();
        float rangeSqr = range * range;

        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            var enemy = _activeEnemies[i];
            if (enemy == null || enemy.IsDead) continue;

            float distSqr = (enemy.transform.position - center).sqrMagnitude;
            if (distSqr <= rangeSqr)
            {
                result.Add(enemy);
            }
        }

        return result;
    }
}
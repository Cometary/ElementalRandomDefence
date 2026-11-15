using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적을 생성한다. EnemyData의 고유 프리팹을 우선 사용하고,
/// 없으면 기본 프리팹을 사용한다.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("기본 프리팹 (EnemyData에 프리팹이 없을 때 사용)")]
    [SerializeField] private EnemyController enemyPrefab;

    [SerializeField] private Transform enemyParent;
    [SerializeField] private List<Transform> waypoints;

    [Header("보스 크기 배율")]
    [SerializeField] private float bossScaleMultiplier = 1.5f;

    /// <summary>
    /// 스케일링과 장갑 타입을 적용하여 적을 스폰한다.
    /// </summary>
    public void StartSpawn(EnemyData data, int count, float interval,
        float hpMultiplier = 1f, float defense = 0f, float goldMultiplier = 1f,
        ArmorType? armorType = null)
    {
        StartCoroutine(SpawnRoutine(data, count, interval,
            hpMultiplier, defense, goldMultiplier, armorType));
    }

    private IEnumerator SpawnRoutine(EnemyData data, int count, float interval,
        float hpMultiplier, float defense, float goldMultiplier, ArmorType? armorType)
    {
        for (int i = 0; i < count; i++)
        {
            EnemyController enemy = CreateEnemy(data);
            if (enemy == null) yield break;

            enemy.Initialize(data, waypoints, hpMultiplier, defense, goldMultiplier, armorType);

            EnemyManager.Instance.Register(enemy);

            yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>
    /// EnemyData의 고유 프리팹이 있으면 사용, 없으면 기본 프리팹 사용.
    /// 필요한 컴포넌트가 없으면 자동으로 추가한다.
    /// </summary>
    private EnemyController CreateEnemy(EnemyData data)
    {
        EnemyController enemy;

        if (data.enemyPrefab != null)
        {
            GameObject obj = Instantiate(data.enemyPrefab, enemyParent);

            enemy = obj.GetComponent<EnemyController>();
            if (enemy == null) enemy = obj.AddComponent<EnemyController>();

            if (obj.GetComponent<StatusEffectHandler>() == null)
                obj.AddComponent<StatusEffectHandler>();

            if (obj.GetComponent<EnemyHealthBar>() == null)
                obj.AddComponent<EnemyHealthBar>();

            // 보스는 크게
            if (data.isBoss)
                obj.transform.localScale *= bossScaleMultiplier;
        }
        else
        {
            if (enemyPrefab == null)
            {
                Debug.LogError("[EnemySpawner] 기본 프리팹이 설정되지 않았습니다!");
                return null;
            }

            enemy = Instantiate(enemyPrefab, enemyParent);

            if (data.isBoss)
                enemy.transform.localScale *= bossScaleMultiplier;
        }

        return enemy;
    }
}
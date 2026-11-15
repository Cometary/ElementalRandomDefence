using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 유닛의 위치, 사거리, 타겟팅 타입을 기반으로 공격 대상을 선택한다.
/// MonoBehaviour가 아닌 순수 클래스. UnitController에서 호출한다.
/// </summary>
public static class TargetSelector
{
    public static EnemyController SelectTarget(
        Vector3 unitPosition,
        float attackRange,
        TargetingType targetingType)
    {
        List<EnemyController> candidates =
            EnemyManager.Instance.GetEnemiesInRange(unitPosition, attackRange);

        if (candidates.Count == 0)
            return null;

        return targetingType switch
        {
            TargetingType.First => GetFirst(candidates),
            TargetingType.HighestHP => GetHighestHP(candidates),
            TargetingType.LowestHP => GetLowestHP(candidates),
            TargetingType.BossFirst => GetBossFirst(candidates),
            TargetingType.UnpoisonedFirst => GetUnpoisonedFirst(candidates),
            _ => GetFirst(candidates)
        };
    }

    /// <summary>
    /// 경로상 가장 앞에 있는 적 (PathProgress가 가장 높은 적)
    /// </summary>
    private static EnemyController GetFirst(List<EnemyController> candidates)
    {
        EnemyController best = candidates[0];
        for (int i = 1; i < candidates.Count; i++)
        {
            if (candidates[i].PathProgress > best.PathProgress)
                best = candidates[i];
        }
        return best;
    }

    private static EnemyController GetHighestHP(List<EnemyController> candidates)
    {
        EnemyController best = candidates[0];
        for (int i = 1; i < candidates.Count; i++)
        {
            if (candidates[i].CurrentHp > best.CurrentHp)
                best = candidates[i];
        }
        return best;
    }

    private static EnemyController GetLowestHP(List<EnemyController> candidates)
    {
        EnemyController best = candidates[0];
        for (int i = 1; i < candidates.Count; i++)
        {
            if (candidates[i].CurrentHp < best.CurrentHp)
                best = candidates[i];
        }
        return best;
    }

    /// <summary>
    /// 보스 우선. 보스가 없으면 First 기준.
    /// </summary>
    private static EnemyController GetBossFirst(List<EnemyController> candidates)
    {
        EnemyController bestBoss = null;

        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i].IsBoss)
            {
                if (bestBoss == null || candidates[i].PathProgress > bestBoss.PathProgress)
                    bestBoss = candidates[i];
            }
        }

        return bestBoss ?? GetFirst(candidates);
    }

    /// <summary>
    /// 중독 안 걸린 적 우선. 모두 중독이면 First 기준.
    /// 상태이상 시스템 구현 전까지는 First와 동일하게 동작한다.
    /// </summary>
    private static EnemyController GetUnpoisonedFirst(List<EnemyController> candidates)
    {
        // 중독 안 걸린 적 중에서 가장 앞에 있는 적
        EnemyController bestUnpoisoned = null;

        for (int i = 0; i < candidates.Count; i++)
        {
            var handler = candidates[i].GetComponent<StatusEffectHandler>();
            bool isPoisoned = handler != null && handler.HasEffect(StatusType.Poison);

            if (!isPoisoned)
            {
                if (bestUnpoisoned == null || candidates[i].PathProgress > bestUnpoisoned.PathProgress)
                    bestUnpoisoned = candidates[i];
            }
        }

        // 모두 중독이면 First 기준
        return bestUnpoisoned ?? GetFirst(candidates);
    }
}
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 공격 타입에 따라 데미지를 판정하고 적용한다.
/// MonoBehaviour가 아닌 순수 클래스. UnitController에서 호출한다.
/// </summary>
public static class AttackResolver
{
    // Splash, Chain 등에서 사용하는 기본 보조 범위
    private const float DefaultSplashRadius = 1.5f;
    private const float DefaultFieldRadius = 2.0f;
    private const int DefaultChainCount = 3;
    private const float DefaultChainRange = 2.0f;

    /// <summary>
    /// 공격을 실행한다. stackCount만큼 개별 판정한다.
    /// </summary>
    public static void Execute(
        AttackType attackType,
        EnemyController mainTarget,
        float damage,
        int stackCount,
        Vector3 unitPosition,
        StatusEffectData statusEffect = null,
        float statusChance = 0f)
    {
        if (mainTarget == null || mainTarget.IsDead)
            return;

        for (int i = 0; i < stackCount; i++)
        {
            if (mainTarget == null || mainTarget.IsDead)
                return;

            switch (attackType)
            {
                case AttackType.Single:
                    ResolveSingle(mainTarget, damage);
                    TryApplyStatus(mainTarget, statusEffect, statusChance);
                    break;

                case AttackType.Splash:
                    ResolveSplash(mainTarget, damage, statusEffect, statusChance);
                    break;

                case AttackType.Chain:
                    ResolveChain(mainTarget, damage, statusEffect, statusChance);
                    break;

                case AttackType.Field:
                    ResolveField(mainTarget.transform.position, damage, statusEffect, statusChance);
                    break;
            }
        }
    }

    private static void TryApplyStatus(
        EnemyController target,
        StatusEffectData data,
        float chance)
    {
        if (data == null || target == null || target.IsDead) return;
        if (Random.value > chance) return;

        var handler = target.GetComponent<StatusEffectHandler>();
        if (handler != null)
        {
            handler.Apply(data);
        }
    }

    /// <summary>
    /// 단일 대상 공격.
    /// </summary>
    private static void ResolveSingle(EnemyController target, float damage)
    {
        target.TakeDamage(damage);
    }

    /// <summary>
    /// 주 대상 + 주변 범위 피해.
    /// 주 대상에게 100% 데미지, 주변 적에게 50% 데미지.
    /// </summary>
    private static void ResolveSplash(EnemyController mainTarget, float damage,
        StatusEffectData statusEffect = null, float statusChance = 0f)
    {
        mainTarget.TakeDamage(damage);
        TryApplyStatus(mainTarget, statusEffect, statusChance);

        List<EnemyController> nearby = EnemyManager.Instance.GetEnemiesInRange(
            mainTarget.transform.position, DefaultSplashRadius);

        for (int i = 0; i < nearby.Count; i++)
        {
            if (nearby[i] != mainTarget && !nearby[i].IsDead)
            {
                nearby[i].TakeDamage(damage * 0.5f);
                TryApplyStatus(nearby[i], statusEffect, statusChance);
            }
        }
    }

    /// <summary>
    /// 대상에서 주변 적으로 전이 공격.
    /// 전이마다 데미지 20% 감소.
    /// </summary>
    private static void ResolveChain(EnemyController mainTarget, float damage,
        StatusEffectData statusEffect = null, float statusChance = 0f)
    {
        mainTarget.TakeDamage(damage);
        TryApplyStatus(mainTarget, statusEffect, statusChance);

        var hit = new HashSet<EnemyController> { mainTarget };
        EnemyController current = mainTarget;
        float chainDamage = damage;

        for (int i = 0; i < DefaultChainCount; i++)
        {
            chainDamage *= 0.8f;

            List<EnemyController> nearby = EnemyManager.Instance.GetEnemiesInRange(
                current.transform.position, DefaultChainRange);

            EnemyController next = null;
            for (int j = 0; j < nearby.Count; j++)
            {
                if (!hit.Contains(nearby[j]) && !nearby[j].IsDead)
                {
                    next = nearby[j];
                    break;
                }
            }

            if (next == null) break;

            next.TakeDamage(chainDamage);
            TryApplyStatus(next, statusEffect, statusChance);
            hit.Add(next);
            current = next;
        }
    }

    /// <summary>
    /// 장판: 공격 대상이 있는 지점을 중심으로 범위 안의 모든 적에게 100% 피해.
    /// 광역(Splash)보다 범위가 넓고 주변 적도 감쇠 없이 맞는 대신, 기본 공격력이 낮다.
    /// (유닛 위치를 중심으로 하면 경로가 유닛에서 멀어 아무도 맞지 않는다.)
    /// 지속 효과는 추후 확장.
    /// </summary>
    private static void ResolveField(Vector3 center, float damage,
        StatusEffectData statusEffect = null, float statusChance = 0f)
    {
        List<EnemyController> enemies = EnemyManager.Instance.GetEnemiesInRange(
            center, DefaultFieldRadius);

        for (int i = 0; i < enemies.Count; i++)
        {
            if (!enemies[i].IsDead)
            {
                enemies[i].TakeDamage(damage);
                TryApplyStatus(enemies[i], statusEffect, statusChance);
            }
        }
    }
}
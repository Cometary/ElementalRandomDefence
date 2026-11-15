using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적 개체에 부착되어 활성 상태이상을 관리한다.
/// 장갑 상성에 따라 피해량이 달라진다.
/// </summary>
public class StatusEffectHandler : MonoBehaviour
{
    private readonly Dictionary<StatusType, StatusEffectInstance> _activeEffects = new();
    private EnemyController _enemy;

    private void Awake()
    {
        _enemy = GetComponent<EnemyController>();
    }

    /// <summary>
    /// 상태이상을 적용한다. 같은 타입이면 스택 증가.
    /// </summary>
    public void Apply(StatusEffectData data)
    {
        if (_enemy.IsDead) return;

        if (_activeEffects.TryGetValue(data.statusType, out var existing))
        {
            existing.AddStack();
        }
        else
        {
            _activeEffects[data.statusType] = new StatusEffectInstance(data);
        }
    }

    public bool HasEffect(StatusType type)
    {
        return _activeEffects.ContainsKey(type);
    }

    /// <summary>
    /// 특정 상태이상의 스택 수를 반환한다.
    /// </summary>
    public int GetStackCount(StatusType type)
    {
        return _activeEffects.TryGetValue(type, out var e) ? e.StackCount : 0;
    }

    private void Update()
    {
        if (_enemy.IsDead || _activeEffects.Count == 0) return;

        var expired = new List<StatusType>();

        foreach (var kvp in _activeEffects)
        {
            StatusEffectInstance effect = kvp.Value;
            effect.RemainingDuration -= Time.deltaTime;

            if (effect.IsExpired)
            {
                expired.Add(kvp.Key);
                continue;
            }

            ProcessEffect(effect);
        }

        for (int i = 0; i < expired.Count; i++)
            _activeEffects.Remove(expired[i]);
    }

    private void ProcessEffect(StatusEffectInstance effect)
    {
        switch (effect.Data.statusType)
        {
            case StatusType.Poison:
            case StatusType.Burn:
                ProcessDamageTick(effect);
                break;
        }
    }

    /// <summary>
    /// 제압 / 화상의 틱 피해를 처리한다.
    /// 장갑 상성이 반영된다. 스택은 지속시간만 늘리고 틱 피해는 늘리지 않는다.
    /// (스택 비례로 하면 시간이 갈수록 피해가 제곱으로 커져서 방어력 체계가 무너진다.)
    /// </summary>
    private void ProcessDamageTick(StatusEffectInstance effect)
    {
        effect.TickTimer += Time.deltaTime;

        if (effect.TickTimer < effect.Data.tickInterval) return;

        effect.TickTimer -= effect.Data.tickInterval;

        // 장갑 상성 배율
        float armorMult = ArmorDamageTable.GetMultiplier(
            effect.Data.statusType, _enemy.ArmorType);

        float damage = effect.Data.damagePerTick * armorMult;
        _enemy.TakeStatusDamage(damage);
    }

    /// <summary>
    /// 이동속도 배율을 반환한다. 1.0 = 정상, 0 = 정지.
    /// </summary>
    public float GetSpeedMultiplier()
    {
        if (_activeEffects.ContainsKey(StatusType.Stun))
            return 0f;

        float multiplier = 1f;

        if (_activeEffects.TryGetValue(StatusType.Slow, out var slow))
        {
            // 감속은 곱연산 중첩, 최대 80%까지
            float reduction = 1f - Mathf.Pow(1f - slow.Data.slowPercent, slow.StackCount);
            multiplier -= Mathf.Min(reduction, 0.8f);
        }

        return Mathf.Max(0.2f, multiplier);
    }

    /// <summary>
    /// 받는 피해 배율을 반환한다. 약화(Corrosion) 효과.
    /// 장갑 상성이 반영된다.
    /// </summary>
    public float GetDamageMultiplier()
    {
        float multiplier = 1f;

        if (_activeEffects.TryGetValue(StatusType.Corrosion, out var cor))
        {
            float armorMult = ArmorDamageTable.GetMultiplier(
                StatusType.Corrosion, _enemy.ArmorType);

            // 스택이 쌓일수록 증가폭이 줄어드는 곱연산(감속과 같은 방식)으로 최대 +100%.
            // 그 위에 장갑 상성 배율이 곱해진다. (특수장갑 최대 +150%)
            float amplify = 1f - Mathf.Pow(1f - cor.Data.damageAmplify, cor.StackCount);
            multiplier += amplify * armorMult;
        }

        return multiplier;
    }

    /// <summary>
    /// 방어력 감소를 적용한 최종 방어력을 반환한다.
    /// 계산 순서: (기본방어력 - 상수감소합계) × 곱연산배율
    /// </summary>
    public float GetEffectiveDefense(float baseDefense)
    {
        if (!_activeEffects.TryGetValue(StatusType.DefenseBreak, out var db))
            return baseDefense;

        // 1. 상수 감소 (합연산)
        float flatTotal = db.Data.defenseFlatReduction * db.StackCount;
        float afterFlat = Mathf.Max(0f, baseDefense - flatTotal);

        // 2. 퍼센트 감소 (곱연산), 최대 90%까지
        float percentMult = Mathf.Pow(1f - db.Data.defensePercentReduction, db.StackCount);
        percentMult = Mathf.Max(0.1f, percentMult);

        return afterFlat * percentMult;
    }
}
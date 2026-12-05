using UnityEngine;

/// <summary>
/// 그리드 슬롯 위에 배치되어 자동으로 적을 공격하는 유닛.
/// TargetSelector로 대상 선택 → 투사체/즉시 공격 실행.
/// 세력 강화가 공격 수치에 반영된다.
/// </summary>
public class UnitController : MonoBehaviour
{
    [Header("Unit Settings")]
    [SerializeField] private UnitData _unitData;
    [SerializeField] private int _stackCount = 1;

    public UnitData UnitData => _unitData;
    public int StackCount => _stackCount;

    public event System.Action<int> OnStackChanged;

    private float _attackCooldown;
    private GridSlot _currentSlot;

    public void Initialize(UnitData data, int stackCount = 1)
    {
        _unitData = data;
        _stackCount = stackCount;
        _attackCooldown = 0f;
        OnStackChanged?.Invoke(_stackCount);
    }

    public void SetSlot(GridSlot slot)
    {
        _currentSlot = slot;
    }

    public void AddStack(int amount)
    {
        _stackCount += amount;
        OnStackChanged?.Invoke(_stackCount);
    }

    /// <summary>
    /// 세력 강화를 포함한 실제 공격력.
    /// </summary>
    public float GetEffectiveDamage()
    {
        float multiplier = SchoolUpgradeManager.Instance != null
            ? SchoolUpgradeManager.Instance.GetDamageMultiplier(_unitData.family) : 1f;
        return _unitData.attackDamage * multiplier;
    }

    /// <summary>
    /// 세력 강화를 포함한 실제 공격속도.
    /// </summary>
    public float GetEffectiveAttackSpeed()
    {
        float multiplier = SchoolUpgradeManager.Instance != null
            ? SchoolUpgradeManager.Instance.GetAttackSpeedMultiplier(_unitData.family) : 1f;
        return _unitData.attackSpeed * multiplier;
    }

    /// <summary>
    /// 실제 사거리.
    /// </summary>
    public float GetEffectiveRange()
    {
        return _unitData.attackRange;
    }

    /// <summary>
    /// 세력 강화를 포함한 실제 상태이상 확률.
    /// </summary>
    public float GetEffectiveStatusChance()
    {
        float bonus = 0f;
        if (SchoolUpgradeManager.Instance != null)
            bonus += SchoolUpgradeManager.Instance.GetStatusChanceBonus(_unitData.family);
        return Mathf.Clamp01(_unitData.statusEffectChance + bonus);
    }

    private void Update()
    {
        if (_unitData == null) return;

        _attackCooldown -= Time.deltaTime;

        if (_attackCooldown <= 0f)
        {
            TryAttack();
        }
    }

    private void TryAttack()
    {
        float range = GetEffectiveRange();
        float damage = GetEffectiveDamage();
        float statusChance = GetEffectiveStatusChance();
        float attackSpeed = GetEffectiveAttackSpeed();

        EnemyController target = TargetSelector.SelectTarget(
            transform.position,
            range,
            _unitData.targetingType
        );

        if (target == null) return;

        // 공격 애니메이션 재생
        var animator = GetComponent<UnitAnimator>();
        if (animator != null) animator.PlayAttack(target.transform);

        if (_unitData.attackType == AttackType.Field)
        {
            AttackResolver.Execute(
                _unitData.attackType,
                target,
                damage,
                _stackCount,
                transform.position,
                _unitData.statusEffect,
                statusChance
            );
        }
        else
        {
            ProjectileManager.Instance.Spawn(
                transform.position + Vector3.up * 0.3f,
                target,
                _unitData.attackType,
                damage,
                _stackCount,
                transform.position,
                _unitData.statusEffect,
                statusChance
            );
        }

        _attackCooldown = 1f / attackSpeed;
    }
}
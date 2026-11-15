using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적 개체. 경로를 따라 이동하고 피해를 받는다.
/// 장갑 타입에 따라 상태이상 효과가 달라진다.
/// </summary>
public class EnemyController : MonoBehaviour
{
    public EnemyData Data { get; private set; }
    public float MaxHp { get; private set; }
    public float CurrentHp { get; private set; }
    public float BaseDefense { get; private set; }
    public ArmorType ArmorType { get; private set; }
    public int GoldReward { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsBoss => Data != null && Data.isBoss;

    /// <summary>경로 진행률 (0~1)</summary>
    public float PathProgress { get; private set; }

    /// <summary>상태이상이 적용된 최종 방어력</summary>
    public float EffectiveDefense
    {
        get
        {
            var handler = GetComponent<StatusEffectHandler>();
            return handler != null ? handler.GetEffectiveDefense(BaseDefense) : BaseDefense;
        }
    }

    public event Action<EnemyController> OnDeath;

    private List<Transform> _waypoints;
    private int _currentIndex;
    private float _totalPathLength;
    private float _distanceTraveled;
    private StatusEffectHandler _statusHandler;

    private void Awake()
    {
        _statusHandler = GetComponent<StatusEffectHandler>();
    }

    /// <summary>
    /// 스케일링 값과 장갑 타입을 적용하여 초기화한다.
    /// </summary>
    public void Initialize(EnemyData data, List<Transform> path,
        float hpMultiplier = 1f, float defense = 0f, float goldMultiplier = 1f,
        ArmorType? overrideArmor = null)
    {
        Data = data;
        MaxHp = data.maxHp * hpMultiplier;
        CurrentHp = MaxHp;
        BaseDefense = data.baseDefense + defense;
        ArmorType = overrideArmor ?? data.armorType;
        GoldReward = Mathf.RoundToInt(data.goldReward * goldMultiplier);
        IsDead = false;

        _waypoints = path;
        transform.position = _waypoints[0].position;
        _currentIndex = 1;

        _totalPathLength = CalculateTotalPathLength();
        _distanceTraveled = 0f;
        PathProgress = 0f;
    }

    private void Update()
    {
        if (IsDead || _waypoints == null || _currentIndex >= _waypoints.Count)
            return;

        float speedMultiplier = _statusHandler != null
            ? _statusHandler.GetSpeedMultiplier() : 1f;

        Transform target = _waypoints[_currentIndex];
        float step = Data.moveSpeed * speedMultiplier * Time.deltaTime;

        Vector3 oldPosition = transform.position;
        transform.position = Vector3.MoveTowards(oldPosition, target.position, step);

        _distanceTraveled += Vector3.Distance(oldPosition, transform.position);
        PathProgress = _totalPathLength > 0f ? _distanceTraveled / _totalPathLength : 0f;

        if (Vector3.Distance(transform.position, target.position) < 0.05f)
        {
            _currentIndex++;
            if (_currentIndex >= _waypoints.Count)
                OnReachEnd();
        }
    }

    /// <summary>
    /// 일반 공격 피해를 받는다. 방어력과 약화가 적용된다.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (IsDead) return;

        float multiplier = _statusHandler != null
            ? _statusHandler.GetDamageMultiplier() : 1f;

        float rawDamage = damage * multiplier;
        float defense = EffectiveDefense;

        // 방어력 적용, 최소 10%는 관통
        float finalDamage = Mathf.Max(rawDamage - defense, rawDamage * 0.1f);

        ApplyDamage(finalDamage);
    }

    /// <summary>
    /// 상태이상 틱 피해를 받는다. 방어력을 무시한다.
    /// (이미 장갑 상성이 적용된 값)
    /// </summary>
    public void TakeStatusDamage(float damage)
    {
        if (IsDead) return;
        ApplyDamage(damage);
    }

    private void ApplyDamage(float amount)
    {
        CurrentHp -= amount;

        if (CurrentHp <= 0f)
        {
            CurrentHp = 0f;
            Die();
        }
    }

    private void Die()
    {
        IsDead = true;
        GameManager.Instance.AddGold(GoldReward);
        GameManager.Instance.RecordKill();
        OnDeath?.Invoke(this);
        Destroy(gameObject);
    }

    private void OnReachEnd()
    {
        int damage = IsBoss ? 3 : 1;
        GameManager.Instance.TakeDamage(damage);

        IsDead = true;
        OnDeath?.Invoke(this);
        Destroy(gameObject);
    }

    private float CalculateTotalPathLength()
    {
        float length = 0f;
        for (int i = 1; i < _waypoints.Count; i++)
        {
            length += Vector3.Distance(
                _waypoints[i - 1].position,
                _waypoints[i].position
            );
        }
        return length;
    }
}
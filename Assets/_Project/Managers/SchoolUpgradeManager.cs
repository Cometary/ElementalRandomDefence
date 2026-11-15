using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 학원(계열)별 강화를 관리한다.
/// 골드를 지불하여 공격력, 공격속도, 상태이상 확률을 올린다.
/// </summary>
public class SchoolUpgradeManager : MonoBehaviour
{
    public static SchoolUpgradeManager Instance { get; private set; }

    /// <summary>강화 종류</summary>
    public enum UpgradeType { Damage, AttackSpeed, StatusChance }

    [Header("비용 설정")]
    [SerializeField] private int _baseCost = 25;
    [SerializeField] private float _costMultiplier = 1.15f;

    [Header("강화 수치 (레벨당)")]
    [Tooltip("레벨당 공격력 증가율 (0.08 = 기본 공격력의 8%)")]
    [SerializeField] private float _damagePercentPerLevel = 0.08f;
    [Tooltip("레벨당 공격속도 증가율 (0.04 = 기본 공속의 4%)")]
    [SerializeField] private float _attackSpeedPercentPerLevel = 0.04f;
    [Tooltip("레벨당 특수효과 확률 증가 (0.03 = +3%p)")]
    [SerializeField] private float _statusChancePerLevel = 0.03f;

    [Header("최대 레벨")]
    [SerializeField] private int _maxLevel = 20;

    // [학원][강화종류] = 레벨
    private readonly Dictionary<UnitFamily, Dictionary<UpgradeType, int>> _levels = new();

    public event Action OnUpgradeChanged;

    public int MaxLevel => _maxLevel;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        InitLevels();
    }

    private void InitLevels()
    {
        foreach (UnitFamily fam in Enum.GetValues(typeof(UnitFamily)))
        {
            _levels[fam] = new Dictionary<UpgradeType, int>
            {
                { UpgradeType.Damage, 0 },
                { UpgradeType.AttackSpeed, 0 },
                { UpgradeType.StatusChance, 0 }
            };
        }
    }

    /// <summary>
    /// 현재 강화 레벨을 반환한다.
    /// </summary>
    public int GetLevel(UnitFamily family, UpgradeType type)
    {
        if (_levels.TryGetValue(family, out var dict) && dict.TryGetValue(type, out int lv))
            return lv;
        return 0;
    }

    /// <summary>
    /// 다음 레벨 강화 비용을 반환한다.
    /// </summary>
    public int GetUpgradeCost(UnitFamily family, UpgradeType type)
    {
        int level = GetLevel(family, type);
        if (level >= _maxLevel) return 0;
        return Mathf.RoundToInt(_baseCost * Mathf.Pow(_costMultiplier, level));
    }

    public bool CanUpgrade(UnitFamily family, UpgradeType type)
    {
        return GetLevel(family, type) < _maxLevel;
    }

    /// <summary>
    /// 골드를 지불하고 강화한다.
    /// </summary>
    public bool TryUpgrade(UnitFamily family, UpgradeType type)
    {
        if (!CanUpgrade(family, type))
        {
            Debug.Log("[강화] 최대 레벨입니다.");
            return false;
        }

        int cost = GetUpgradeCost(family, type);
        if (!GameManager.Instance.SpendGold(cost))
        {
            Debug.Log($"[강화] 골드 부족! 필요: {cost}");
            return false;
        }

        _levels[family][type]++;
        OnUpgradeChanged?.Invoke();

        Debug.Log($"[강화] {family} {GetTypeName(type)} → Lv.{_levels[family][type]}");
        return true;
    }

    /// <summary>
    /// 학원별 공격력 배율을 반환한다. (비율 방식: 고정값을 더하면 방어력 체계가 무너진다)
    /// </summary>
    public float GetDamageMultiplier(UnitFamily family)
    {
        return 1f + GetLevel(family, UpgradeType.Damage) * _damagePercentPerLevel;
    }

    /// <summary>
    /// 학원별 공격속도 배율을 반환한다.
    /// </summary>
    public float GetAttackSpeedMultiplier(UnitFamily family)
    {
        return 1f + GetLevel(family, UpgradeType.AttackSpeed) * _attackSpeedPercentPerLevel;
    }

    /// <summary>
    /// 학원별 상태이상 확률 보너스를 반환한다.
    /// </summary>
    public float GetStatusChanceBonus(UnitFamily family)
    {
        return GetLevel(family, UpgradeType.StatusChance) * _statusChancePerLevel;
    }

    /// <summary>
    /// 현재 레벨에서 얻는 효과를 짧은 문자열로 돌려준다. (예: "+16%")
    /// </summary>
    public string GetEffectText(UnitFamily family, UpgradeType type)
    {
        int level = GetLevel(family, type);
        return type switch
        {
            UpgradeType.Damage => $"+{level * _damagePercentPerLevel * 100f:F0}%",
            UpgradeType.AttackSpeed => $"+{level * _attackSpeedPercentPerLevel * 100f:F0}%",
            UpgradeType.StatusChance => $"+{level * _statusChancePerLevel * 100f:F0}%p",
            _ => ""
        };
    }

    public static string GetTypeName(UpgradeType type) => type switch
    {
        UpgradeType.Damage => "공격력",
        UpgradeType.AttackSpeed => "공격속도",
        UpgradeType.StatusChance => "특수효과",
        _ => type.ToString()
    };
}
using UnityEngine;

[CreateAssetMenu(menuName = "ChemicalDefense/Unit Data")]
public class UnitData : ScriptableObject
{
    public string unitId;
    public string displayName;

    public UnitTier tier;
    public UnitFamily family;
    public AttackType attackType;
    public TargetingType targetingType;

    public float attackDamage;
    public float attackSpeed;
    public float attackRange;

    public bool canEquip;

    [Header("외형")]
    /// <summary>유닛별 고유 프리팹. null이면 기본 프리팹 사용.</summary>
    public GameObject unitPrefab;

    [Header("Status Effect")]
    public StatusEffectData statusEffect;
    [Range(0f, 1f)]
    public float statusEffectChance = 1f;

    // 합성 규칙은 MergeRecipeDatabase에서 관리한다.
    // (Tools → ChemicalDefense → Recipe Editor)
}
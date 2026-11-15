using UnityEngine;

/// <summary>
/// 적의 기본 설정값.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyId;
    public string displayName;

    [Header("기본 능력치")]
    public float maxHp = 100f;
    public float moveSpeed = 2f;
    public float baseDefense = 0f;

    [Header("장갑")]
    public ArmorType armorType = ArmorType.Light;

    [Header("외형")]
    /// <summary>적별 고유 프리팹. null이면 기본 프리팹 사용.</summary>
    public GameObject enemyPrefab;

    [Header("분류")]
    public bool isBoss;

    [Header("보상")]
    public int goldReward = 5;
}
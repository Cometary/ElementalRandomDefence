using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 소환 가능한 전체 유닛 목록과 등급별 확률을 관리한다.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Unit Database")]
public class UnitDatabase : ScriptableObject
{
    [Header("Summon Cost")]
    public int summonCost = 10;

    [Header("Tier Probabilities (합계 100)")]
    public float normalRate = 50f;
    public float rareRate = 30f;
    public float epicRate = 15f;
    public float uniqueRate = 4f;
    public float legendRate = 1f;

    [Header("Unit Pool")]
    public List<UnitData> allUnits = new();

    /// <summary>
    /// 등급별 확률에 따라 랜덤으로 유닛 하나를 뽑는다.
    /// </summary>
    public UnitData GetRandomUnit()
    {
        UnitTier tier = RollTier();
        List<UnitData> pool = GetUnitsOfTier(tier);

        // 해당 등급에 유닛이 없으면 Normal로 대체
        if (pool.Count == 0)
        {
            pool = GetUnitsOfTier(UnitTier.Normal);
            if (pool.Count == 0)
            {
                Debug.LogError("[UnitDatabase] 소환 가능한 유닛이 없습니다!");
                return null;
            }
        }

        return pool[Random.Range(0, pool.Count)];
    }

    private UnitTier RollTier()
    {
        float roll = Random.Range(0f, 100f);
        float cumulative = 0f;

        cumulative += normalRate;
        if (roll < cumulative) return UnitTier.Normal;

        cumulative += rareRate;
        if (roll < cumulative) return UnitTier.Rare;

        cumulative += epicRate;
        if (roll < cumulative) return UnitTier.Epic;

        cumulative += uniqueRate;
        if (roll < cumulative) return UnitTier.Unique;

        return UnitTier.Legend;
    }

    private List<UnitData> GetUnitsOfTier(UnitTier tier)
    {
        var result = new List<UnitData>();
        for (int i = 0; i < allUnits.Count; i++)
        {
            if (allUnits[i].tier == tier)
                result.Add(allUnits[i]);
        }
        return result;
    }
}
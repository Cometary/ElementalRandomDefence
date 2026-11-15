using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전설 유닛 합성 레시피를 정의한다.
/// 핵심 재료 2종(지정된 유일 유닛) + 아무 유일 1종으로 구성.
/// </summary>
[System.Serializable]
public class LegendRecipe
{
    [Header("결과")]
    public UnitData result;

    [Header("핵심 재료 (지정된 유일 유닛 2종)")]
    public UnitData coreIngredient1;
    public UnitData coreIngredient2;

    public bool HasCoreIngredients()
    {
        if (coreIngredient1 == null || coreIngredient2 == null) return false;

        return MergeHelper.CountUnit(coreIngredient1.unitId) >= 1
            && MergeHelper.CountUnit(coreIngredient2.unitId) >= 1;
    }

    /// <summary>
    /// "아무 유일" 슬롯에 사용 가능한 유일 유닛 목록을 반환한다.
    /// MergeRecipeDatabase의 모든 레시피를 훑어 유일 등급 유닛을 찾는다.
    /// </summary>
    public List<UnitData> GetAvailableWildcards(UnitDatabase unitDatabase)
    {
        var result = new List<UnitData>();
        var uniques = CollectAllUniques();

        foreach (var unit in uniques)
        {
            int owned = MergeHelper.CountUnit(unit.unitId);
            if (owned <= 0) continue;

            int reserved = 0;
            if (unit.unitId == coreIngredient1.unitId) reserved++;
            if (unit.unitId == coreIngredient2.unitId) reserved++;

            if (owned > reserved)
                result.Add(unit);
        }

        return result;
    }

    /// <summary>
    /// MergeRecipeDatabase를 통해 도달 가능한 모든 유일 등급 유닛을 수집한다.
    /// </summary>
    private List<UnitData> CollectAllUniques()
    {
        var uniques = new List<UnitData>();
        if (MergeSystem.Instance == null || MergeSystem.Instance.Database == null)
            return uniques;

        var db = MergeSystem.Instance.Database;
        var visited = new HashSet<string>();

        foreach (var recipe in db.recipes)
        {
            if (recipe.result == null || visited.Contains(recipe.result.unitId)) continue;
            visited.Add(recipe.result.unitId);
            if (recipe.result.tier == UnitTier.Unique)
                uniques.Add(recipe.result);

            foreach (var ing in recipe.ingredients)
            {
                if (ing.unit == null || visited.Contains(ing.unit.unitId)) continue;
                visited.Add(ing.unit.unitId);
                if (ing.unit.tier == UnitTier.Unique)
                    uniques.Add(ing.unit);
            }
        }

        return uniques;
    }
}
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 하나의 합성 레시피.
/// 여러 재료(같거나 다른 유닛)를 조합하여 결과 유닛을 만든다.
/// 기존의 "같은 유닛 3개" 방식과 "서로 다른 유닛 조합" 방식을 모두 지원한다.
/// </summary>
[System.Serializable]
public class MergeRecipe
{
    /// <summary>재료 한 종류: 어떤 유닛을, 몇 개.</summary>
    [System.Serializable]
    public class Ingredient
    {
        public UnitData unit;
        public int count = 1;
    }

    public List<Ingredient> ingredients = new();
    public UnitData result;

    /// <summary>
    /// 모든 재료가 충분한지 확인한다.
    /// </summary>
    public bool CanCraft()
    {
        if (result == null || ingredients.Count == 0) return false;

        foreach (var ing in ingredients)
        {
            if (ing.unit == null) return false;
            if (MergeHelper.CountUnit(ing.unit.unitId) < ing.count) return false;
        }
        return true;
    }

    /// <summary>
    /// 레시피 설명 문자열을 생성한다. 예: "H2 x2 + O2 x1 → H2O"
    /// </summary>
    public string GetDescription()
    {
        if (result == null) return "(미설정)";

        var parts = new List<string>();
        foreach (var ing in ingredients)
        {
            if (ing.unit == null) continue;
            parts.Add($"{ing.unit.displayName} x{ing.count}");
        }

        return string.Join(" + ", parts) + $" → {result.displayName}";
    }

    /// <summary>
    /// 이 레시피가 단일 재료(기존 방식과 동일)인지 확인한다.
    /// </summary>
    public bool IsSingleIngredient()
    {
        return ingredients.Count == 1;
    }
}
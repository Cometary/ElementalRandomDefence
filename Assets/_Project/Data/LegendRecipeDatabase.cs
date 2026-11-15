using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모든 전설 합성 레시피를 보관하는 데이터베이스.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Legend Recipe Database")]
public class LegendRecipeDatabase : ScriptableObject
{
    public List<LegendRecipe> recipes = new();

    /// <summary>
    /// 특정 유일 유닛이 핵심 재료로 사용되는 레시피 목록을 반환한다.
    /// </summary>
    public List<LegendRecipe> FindRecipesUsingUnit(string unitId)
    {
        var found = new List<LegendRecipe>();
        foreach (var r in recipes)
        {
            if (r.result == null || r.coreIngredient1 == null || r.coreIngredient2 == null) continue;
            if (r.coreIngredient1.unitId == unitId || r.coreIngredient2.unitId == unitId)
                found.Add(r);
        }
        return found;
    }
}
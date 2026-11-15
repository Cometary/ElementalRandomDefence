using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모든 합성 레시피를 보관하는 데이터베이스.
/// 같은 유닛 조합, 다른 유닛 조합 모두 이 하나의 리스트에서 관리한다.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Merge Recipe Database")]
public class MergeRecipeDatabase : ScriptableObject
{
    public List<MergeRecipe> recipes = new();

    /// <summary>
    /// 특정 유닛이 재료로 사용되는 모든 레시피를 찾는다.
    /// </summary>
    public List<MergeRecipe> FindRecipesUsingUnit(UnitData unit)
    {
        var found = new List<MergeRecipe>();
        foreach (var recipe in recipes)
        {
            foreach (var ing in recipe.ingredients)
            {
                if (ing.unit == unit)
                {
                    found.Add(recipe);
                    break;
                }
            }
        }
        return found;
    }

    /// <summary>
    /// 특정 유닛을 결과로 만드는 레시피를 찾는다.
    /// </summary>
    public MergeRecipe FindRecipeForResult(UnitData result)
    {
        foreach (var recipe in recipes)
        {
            if (recipe.result == result)
                return recipe;
        }
        return null;
    }

    /// <summary>
    /// 특정 유닛이 최종적으로 도달 가능한 모든 유닛(체인 포함)을 수집한다.
    /// </summary>
    public List<UnitData> CollectAllReachableUnits(List<UnitData> startUnits)
    {
        var result = new List<UnitData>();
        var visited = new HashSet<string>();
        var queue = new Queue<UnitData>(startUnits);

        while (queue.Count > 0)
        {
            var unit = queue.Dequeue();
            if (unit == null || visited.Contains(unit.unitId)) continue;

            visited.Add(unit.unitId);
            result.Add(unit);

            // 이 유닛이 재료로 쓰이는 레시피들의 결과물도 추가
            foreach (var recipe in FindRecipesUsingUnit(unit))
            {
                if (recipe.result != null && !visited.Contains(recipe.result.unitId))
                    queue.Enqueue(recipe.result);
            }
        }

        return result;
    }
}
using UnityEngine;

/// <summary>
/// 전설 합성을 실행한다.
/// 핵심 재료 2종 + 와일드카드 유일 1종을 소비하고 전설 유닛을 생성한다.
/// </summary>
public static class LegendMergeSystem
{
    /// <summary>
    /// 전설 합성을 실행한다.
    /// 창고 → 그리드 순으로 재료를 소비하고, 결과를 배치한다.
    /// </summary>
    public static bool Execute(LegendRecipe recipe, UnitData wildcardUnit)
    {
        if (recipe == null || wildcardUnit == null) return false;

        // 재료 충분한지 최종 확인
        if (!CanExecute(recipe, wildcardUnit))
        {
            Debug.Log("[전설합성] 재료가 부족합니다.");
            return false;
        }

        // 핵심 재료 1 소비
        ConsumeUnit(recipe.coreIngredient1.unitId, 1);

        // 핵심 재료 2 소비
        ConsumeUnit(recipe.coreIngredient2.unitId, 1);

        // 와일드카드 소비
        ConsumeUnit(wildcardUnit.unitId, 1);

        // 결과 유닛 배치
        UnitPlacementManager.Instance.PlaceUnit(recipe.result);

        Debug.Log($"[전설합성] 성공! {recipe.coreIngredient1.displayName} + " +
                  $"{recipe.coreIngredient2.displayName} + {wildcardUnit.displayName} " +
                  $"→ {recipe.result.displayName}");

        return true;
    }

    /// <summary>
    /// 특정 와일드카드로 합성 가능한지 확인한다.
    /// 핵심 재료와 와일드카드가 겹칠 경우 보유 수를 고려한다.
    /// </summary>
    public static bool CanExecute(LegendRecipe recipe, UnitData wildcardUnit)
    {
        if (recipe == null || wildcardUnit == null) return false;
        if (recipe.coreIngredient1 == null || recipe.coreIngredient2 == null) return false;

        // 각 유닛별 필요 수량 집계
        var needed = new System.Collections.Generic.Dictionary<string, int>();
        AddNeeded(needed, recipe.coreIngredient1.unitId);
        AddNeeded(needed, recipe.coreIngredient2.unitId);
        AddNeeded(needed, wildcardUnit.unitId);

        // 보유 수량과 비교
        foreach (var kvp in needed)
        {
            if (MergeHelper.CountUnit(kvp.Key) < kvp.Value)
                return false;
        }
        return true;
    }

    /// <summary>
    /// 필요 수량 딕셔너리에 1을 추가한다.
    /// </summary>
    private static void AddNeeded(System.Collections.Generic.Dictionary<string, int> dict, string unitId)
    {
        if (dict.ContainsKey(unitId))
            dict[unitId]++;
        else
            dict[unitId] = 1;
    }

    /// <summary>
    /// 창고 → 그리드 순서로 유닛을 소비한다.
    /// </summary>
    private static void ConsumeUnit(string unitId, int amount)
    {
        // 창고에서 소비
        if (StorageManager.Instance != null)
        {
            var entries = StorageManager.Instance.Entries;
            for (int i = entries.Count - 1; i >= 0 && amount > 0; i--)
            {
                if (entries[i].UnitData.unitId != unitId) continue;
                if (entries[i].StackCount <= amount)
                {
                    amount -= entries[i].StackCount;
                    StorageManager.Instance.TakeAll(i);
                }
                else
                {
                    for (int j = 0; j < amount; j++)
                        StorageManager.Instance.TakeOne(i);
                    amount = 0;
                }
            }
        }

        // 그리드에서 소비
        GridManager grid = GridManager.Instance;
        if (grid == null || amount <= 0) return;

        for (int y = 0; y < grid.Height && amount > 0; y++)
        {
            for (int x = 0; x < grid.Width && amount > 0; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot == null || !slot.IsOccupied) continue;
                if (slot.PlacedUnit.UnitData.unitId != unitId) continue;

                if (slot.PlacedUnit.StackCount <= amount)
                {
                    amount -= slot.PlacedUnit.StackCount;
                    var unit = slot.RemoveUnit();
                    Object.Destroy(unit.gameObject);
                }
                else
                {
                    slot.PlacedUnit.AddStack(-amount);
                    amount = 0;
                }
            }
        }
    }
}
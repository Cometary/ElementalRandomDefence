using System.Collections.Generic;

/// <summary>
/// 유닛 보유 수를 그리드+창고에서 합산하고,
/// 레시피 기반으로 합성 가능 여부를 판정하는 유틸리티.
/// </summary>
public static class MergeHelper
{
    /// <summary>
    /// 특정 unitId의 총 보유 수 (그리드 스택 + 창고 스택).
    /// </summary>
    public static int CountUnit(string unitId)
    {
        int count = 0;

        GridManager grid = GridManager.Instance;
        if (grid != null)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    GridSlot slot = grid.GetSlot(x, y);
                    if (slot != null && slot.IsOccupied &&
                        slot.PlacedUnit.UnitData.unitId == unitId)
                    {
                        count += slot.PlacedUnit.StackCount;
                    }
                }
            }
        }

        if (StorageManager.Instance != null)
        {
            var entries = StorageManager.Instance.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].UnitData.unitId == unitId)
                    count += entries[i].StackCount;
            }
        }

        return count;
    }

    /// <summary>
    /// 레시피의 모든 재료가 충분한지 확인한다.
    /// 여러 슬롯이 같은 유닛을 가리키면 필요량을 합산하여 체크한다.
    /// </summary>
    public static bool CanCraft(MergeRecipe recipe)
    {
        if (recipe == null || recipe.result == null || recipe.ingredients.Count == 0)
            return false;

        var needed = new Dictionary<string, int>();
        foreach (var ing in recipe.ingredients)
        {
            if (ing.unit == null) return false;
            if (!needed.ContainsKey(ing.unit.unitId))
                needed[ing.unit.unitId] = 0;
            needed[ing.unit.unitId] += ing.count;
        }

        foreach (var kvp in needed)
        {
            if (CountUnit(kvp.Key) < kvp.Value) return false;
        }
        return true;
    }

    /// <summary>
    /// 이 유닛이 재료로 쓰이는 레시피 중 하나라도 완성 가능한지 확인한다.
    /// MergeSystem.Instance.Database를 사용한다.
    /// </summary>
    public static bool CanMerge(UnitData sourceUnit)
    {
        if (MergeSystem.Instance == null || MergeSystem.Instance.Database == null || sourceUnit == null)
            return false;

        var recipes = MergeSystem.Instance.Database.FindRecipesUsingUnit(sourceUnit);
        foreach (var r in recipes)
        {
            if (CanCraft(r)) return true;
        }
        return false;
    }
}
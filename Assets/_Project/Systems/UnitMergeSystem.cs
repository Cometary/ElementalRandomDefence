using UnityEngine;

/// <summary>
/// 드래그로 같은 유닛끼리 합쳤을 때의 처리.
/// 합성 가능한 수량이 되면 MergeRecipeDatabase의 단일 재료 레시피를 실행한다.
/// (여러 재료를 조합하는 레시피는 BottomBar/MergeUI에서 처리)
/// </summary>
public static class UnitMergeSystem
{
    /// <summary>
    /// 두 슬롯의 같은 유닛을 합치고, 합성 가능하면 합성한다.
    /// </summary>
    /// <returns>합성이 발생했으면 true</returns>
    public static bool TryMerge(
        GridSlot sourceSlot,
        GridSlot targetSlot,
        UnitController unitPrefab)
    {
        UnitController sourceUnit = sourceSlot.PlacedUnit;
        UnitController targetUnit = targetSlot.PlacedUnit;

        if (sourceUnit == null || targetUnit == null) return false;
        if (sourceUnit.UnitData.unitId != targetUnit.UnitData.unitId) return false;

        int totalStack = sourceUnit.StackCount + targetUnit.StackCount;
        UnitData unitData = sourceUnit.UnitData;

        // 이 유닛 하나만으로 구성된 레시피(같은 유닛 N개 → 결과)를 찾는다
        MergeRecipe recipe = FindSingleIngredientRecipe(unitData);

        if (recipe == null || totalStack < recipe.ingredients[0].count)
        {
            // 합성 불가능 → 단순 스택
            targetUnit.AddStack(sourceUnit.StackCount);
            sourceSlot.RemoveUnit();
            Object.Destroy(sourceUnit.gameObject);
            return false;
        }

        int needed = recipe.ingredients[0].count;
        int leftover = totalStack - needed;

        sourceSlot.RemoveUnit();
        Object.Destroy(sourceUnit.gameObject);
        targetSlot.RemoveUnit();
        Object.Destroy(targetUnit.gameObject);

        UnitController newUnit = Object.Instantiate(unitPrefab);
        newUnit.Initialize(recipe.result, 1);
        targetSlot.PlaceUnit(newUnit);

        Debug.Log($"[Merge] 합성 성공! {recipe.result.displayName} ({recipe.result.tier}) → {targetSlot.name}");

        if (leftover > 0)
        {
            GridSlot emptySlot = FindEmptySlot(sourceSlot);
            if (emptySlot != null)
            {
                UnitController leftoverUnit = Object.Instantiate(unitPrefab);
                leftoverUnit.Initialize(unitData, leftover);
                emptySlot.PlaceUnit(leftoverUnit);
            }
            else
            {
                // 빈 슬롯이 없으면 창고로
                StorageManager.Instance.Store(unitData, leftover);
            }
        }

        return true;
    }

    /// <summary>
    /// 재료가 이 유닛 하나뿐인 레시피를 찾는다. (기존 "같은 유닛 N개" 방식)
    /// </summary>
    private static MergeRecipe FindSingleIngredientRecipe(UnitData unit)
    {
        if (MergeSystem.Instance == null || MergeSystem.Instance.Database == null) return null;

        var recipes = MergeSystem.Instance.Database.FindRecipesUsingUnit(unit);
        foreach (var r in recipes)
        {
            if (r.IsSingleIngredient() && r.ingredients[0].unit == unit)
                return r;
        }
        return null;
    }

    private static GridSlot FindEmptySlot(GridSlot preferredSlot)
    {
        if (!preferredSlot.IsOccupied) return preferredSlot;

        GridManager grid = GridManager.Instance;
        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot.IsAvailable) return slot;
            }
        }
        return null;
    }
}
using UnityEngine;

/// <summary>
/// 합성 시스템의 중심. MergeRecipeDatabase를 보관하고
/// 다른 UI/로직에서 레시피 조회 및 합성 실행에 사용한다.
/// </summary>
public class MergeSystem : MonoBehaviour
{
    public static MergeSystem Instance { get; private set; }

    [SerializeField] private MergeRecipeDatabase _database;
    [SerializeField] private LegendRecipeDatabase _legendDatabase;

    public MergeRecipeDatabase Database => _database;
    public LegendRecipeDatabase LegendDatabase => _legendDatabase;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>
    /// 레시피를 실행한다. 모든 재료를 소비하고 결과를 배치한다.
    /// 창고 우선, 부족하면 그리드에서 소비한다.
    /// </summary>
    public bool Execute(MergeRecipe recipe)
    {
        if (recipe == null || !MergeHelper.CanCraft(recipe)) return false;

        foreach (var ing in recipe.ingredients)
        {
            ConsumeUnit(ing.unit.unitId, ing.count);
        }

        UnitPlacementManager.Instance.PlaceUnit(recipe.result);

        Debug.Log($"[MergeSystem] 합성 성공! {recipe.GetDescription()}");
        return true;
    }

    /// <summary>
    /// 창고 → 그리드 순서로 유닛을 소비한다.
    /// </summary>
    private void ConsumeUnit(string unitId, int amount)
    {
        if (StorageManager.Instance != null)
        {
            var entries = StorageManager.Instance.Entries;
            for (int i = entries.Count - 1; i >= 0 && amount > 0; i--)
            {
                if (entries[i].UnitData.unitId != unitId) continue;

                int available = entries[i].StackCount;
                if (available <= amount)
                {
                    amount -= available;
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

        GridManager grid = GridManager.Instance;
        if (grid == null || amount <= 0) return;

        for (int y = 0; y < grid.Height && amount > 0; y++)
        {
            for (int x = 0; x < grid.Width && amount > 0; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot == null || !slot.IsOccupied) continue;
                if (slot.PlacedUnit.UnitData.unitId != unitId) continue;

                int available = slot.PlacedUnit.StackCount;
                if (available <= amount)
                {
                    amount -= available;
                    UnitController unit = slot.RemoveUnit();
                    Destroy(unit.gameObject);
                }
                else
                {
                    slot.PlacedUnit.AddStack(-amount);
                    amount = 0;
                }
            }
        }
    }

    /// <summary>
    /// 이 유닛이 재료로 들어가는 레시피 개수 (일반 합성 + 에이스의 전설 합성).
    /// </summary>
    public int CountRecipesUsing(UnitData unit)
    {
        if (unit == null) return 0;

        int count = _database != null ? _database.FindRecipesUsingUnit(unit).Count : 0;

        if (_legendDatabase != null && unit.tier == UnitTier.Unique)
            count += _legendDatabase.FindRecipesUsingUnit(unit.unitId).Count;

        return count;
    }

    /// <summary>
    /// 특정 유닛으로 만들 수 있는 레시피 중 하나를 찾는다.
    /// (그 유닛이 재료로 쓰이는 첫 레시피)
    /// </summary>
    public MergeRecipe FindPrimaryRecipe(UnitData sourceUnit)
    {
        if (_database == null || sourceUnit == null) return null;
        var list = _database.FindRecipesUsingUnit(sourceUnit);
        return list.Count > 0 ? list[0] : null;
    }
}
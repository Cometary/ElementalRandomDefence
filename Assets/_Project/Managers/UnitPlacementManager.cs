using UnityEngine;

/// <summary>
/// 창고와 그리드 사이의 유닛 배치를 관리한다.
/// </summary>
public class UnitPlacementManager : MonoBehaviour
{
    public static UnitPlacementManager Instance { get; private set; }

    [SerializeField] private UnitController _unitPrefab;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>
    /// UnitData의 고유 프리팹이 있으면 사용, 없으면 기본 프리팹 사용.
    /// </summary>
    private UnitController CreateUnit(UnitData data, int stackCount)
    {
        if (data.unitPrefab != null)
        {
            GameObject obj = Instantiate(data.unitPrefab);
            UnitController ctrl = obj.GetComponent<UnitController>();
            if (ctrl == null) ctrl = obj.AddComponent<UnitController>();
            ctrl.Initialize(data, stackCount);
            return ctrl;
        }

        UnitController unit = Instantiate(_unitPrefab);
        unit.Initialize(data, stackCount);
        return unit;
    }

    /// <summary>
    /// 합성 결과 등 새로 생긴 유닛 1개를 추가한다.
    /// 같은 유닛이 그리드와 창고에 동시에 존재하지 않도록, 이미 있는 쪽의 스택에 합친다.
    ///   1) 그리드에 있으면 → 그 칸의 스택 +1
    ///   2) 창고에 있으면   → 창고 스택 +1
    ///   3) 어디에도 없으면 → 빈 칸이 있으면 그리드에 새로 배치, 없으면 창고
    /// </summary>
    public bool PlaceUnit(UnitData unitData)
    {
        GridSlot existingSlot = FindSlotWithUnit(unitData.unitId);
        if (existingSlot != null)
        {
            existingSlot.PlacedUnit.AddStack(1);
            return true;
        }

        if (StorageManager.Instance.GetStoredCount(unitData.unitId) > 0)
        {
            StorageManager.Instance.Store(unitData, 1);
            return true;
        }

        GridSlot emptySlot = FindEmptySlot();
        if (emptySlot == null)
        {
            StorageManager.Instance.Store(unitData, 1);
            return true;
        }

        UnitController unit = CreateUnit(unitData, 1);
        emptySlot.PlaceUnit(unit);
        return true;
    }

    /// <summary>
    /// 이미 그리드에 배치된 유닛이면 스택을 1 추가한다.
    /// 배치되어 있지 않으면 false를 반환한다.
    /// </summary>
    public bool AddToPlacedUnit(string unitId)
    {
        GridSlot slot = FindSlotWithUnit(unitId);
        if (slot == null) return false;

        slot.PlacedUnit.AddStack(1);
        StorageManager.Instance.NotifyChanged();
        return true;
    }

    /// <summary>
    /// 창고에서 unitId 유닛의 전체 스택을 그리드에 배치한다.
    /// 스택은 나뉘지 않고 통째로 이동한다.
    /// </summary>
    public bool PlaceFromStorageById(string unitId, UnitController fallbackPrefab)
    {
        int stored = StorageManager.Instance.GetStoredCount(unitId);
        if (stored <= 0)
        {
            Debug.Log("[배치] 창고에 유닛이 없습니다.");
            return false;
        }

        // 같은 유닛이 이미 그리드에 있으면 전체 스택 합류
        GridSlot existingSlot = FindSlotWithUnit(unitId);
        if (existingSlot != null)
        {
            StorageEntry taken = TakeAllById(unitId);
            if (taken == null) return false;
            existingSlot.PlacedUnit.AddStack(taken.StackCount);
            return true;
        }

        // 빈 칸 찾기
        GridSlot emptySlot = FindEmptySlot();
        if (emptySlot == null)
        {
            Debug.Log("[배치] 빈 칸이 없습니다. 칸을 확장하세요.");
            return false;
        }

        StorageEntry entry = TakeAllById(unitId);
        if (entry == null) return false;

        UnitController unit = CreateUnit(entry.UnitData, entry.StackCount);
        emptySlot.PlaceUnit(unit);
        return true;
    }

    /// <summary>
    /// 창고에서 unitId의 전체 스택을 꺼낸다.
    /// </summary>
    private StorageEntry TakeAllById(string unitId)
    {
        var entries = StorageManager.Instance.Entries;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].UnitData.unitId == unitId)
                return StorageManager.Instance.TakeAll(i);
        }
        return null;
    }

    /// <summary>
    /// 그리드에 배치된 유닛의 전체 스택을 창고로 회수한다.
    /// </summary>
    public bool RecallToStorage(string unitId)
    {
        GridSlot slot = FindSlotWithUnit(unitId);
        if (slot == null) return false;

        // 전체 스택을 통째로 창고로.
        // 창고 변경 이벤트가 발생하는 순간 그리드에 같은 유닛이 남아 있지 않도록
        // 그리드에서 먼저 빼고 나서 창고에 넣는다.
        UnitController unit = slot.RemoveUnit();
        UnitData data = unit.UnitData;
        int stack = unit.StackCount;
        Destroy(unit.gameObject);

        StorageManager.Instance.Store(data, stack);

        return true;
    }

    /// <summary>
    /// 슬롯의 유닛 전체를 창고로 보낸다. (드래그로 그리드 밖에 놓았을 때)
    /// </summary>
    public void SendToStorage(GridSlot slot)
    {
        if (!slot.IsOccupied) return;

        // 그리드에서 먼저 빼고 나서 창고에 넣는다. (양쪽에 동시에 보이는 순간을 만들지 않음)
        UnitController unit = slot.RemoveUnit();
        UnitData data = unit.UnitData;
        int stack = unit.StackCount;
        Destroy(unit.gameObject);

        StorageManager.Instance.Store(data, stack);
    }

    /// <summary>
    /// 해당 unitId를 가진 유닛이 배치된 슬롯을 찾는다.
    /// </summary>
    private GridSlot FindSlotWithUnit(string unitId)
    {
        GridManager grid = GridManager.Instance;
        if (grid == null) return null;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot != null && slot.IsOccupied &&
                    slot.PlacedUnit.UnitData.unitId == unitId)
                    return slot;
            }
        }
        return null;
    }

    /// <summary>
    /// 배치 가능한 첫 번째 슬롯을 찾는다. (잠금 해제 + 비어있음)
    /// </summary>
    private GridSlot FindEmptySlot()
    {
        GridManager grid = GridManager.Instance;
        if (grid == null) return null;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot != null && slot.IsAvailable)
                    return slot;
            }
        }
        return null;
    }
}
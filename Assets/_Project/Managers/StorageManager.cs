using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 소환된 모든 유닛을 보관하는 창고.
/// 세력별, 등급별로 정렬되며, 배치된 유닛 수도 추적한다.
/// </summary>
public class StorageManager : MonoBehaviour
{
    public static StorageManager Instance { get; private set; }

    [SerializeField] private int _maxSlots = 100;

    private readonly List<StorageEntry> _entries = new();

    public IReadOnlyList<StorageEntry> Entries => _entries;
    public int MaxSlots => _maxSlots;
    public int UsedSlots => _entries.Count;

    public event Action OnStorageChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>
    /// 유닛을 창고에 보관한다. 같은 유닛은 스택 합산.
    /// </summary>
    public bool Store(UnitData data, int stackCount)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].UnitData.unitId == data.unitId)
            {
                _entries[i].StackCount += stackCount;
                SortEntries();
                OnStorageChanged?.Invoke();
                return true;
            }
        }

        if (_entries.Count >= _maxSlots)
        {
            Debug.LogWarning("[창고] 가득 찼습니다!");
            return false;
        }

        _entries.Add(new StorageEntry(data, stackCount));
        SortEntries();
        OnStorageChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 창고에서 유닛을 1개 꺼낸다.
    /// </summary>
    public StorageEntry TakeOne(int index)
    {
        if (index < 0 || index >= _entries.Count) return null;

        StorageEntry entry = _entries[index];
        UnitData data = entry.UnitData;

        if (entry.StackCount > 1)
        {
            entry.StackCount--;
            OnStorageChanged?.Invoke();
        }
        else
        {
            _entries.RemoveAt(index);
            OnStorageChanged?.Invoke();
        }

        return new StorageEntry(data, 1);
    }

    /// <summary>
    /// unitId로 유닛을 1개 꺼낸다.
    /// </summary>
    public StorageEntry TakeOneById(string unitId)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].UnitData.unitId == unitId)
                return TakeOne(i);
        }
        return null;
    }

    /// <summary>
    /// 특정 인덱스의 전체 스택을 꺼낸다.
    /// </summary>
    public StorageEntry TakeAll(int index)
    {
        if (index < 0 || index >= _entries.Count) return null;

        StorageEntry entry = _entries[index];
        _entries.RemoveAt(index);
        OnStorageChanged?.Invoke();
        return entry;
    }

    /// <summary>
    /// 특정 유닛의 창고 보유 수를 반환한다.
    /// </summary>
    public int GetStoredCount(string unitId)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].UnitData.unitId == unitId)
                return _entries[i].StackCount;
        }
        return 0;
    }

    /// <summary>
    /// 특정 유닛이 그리드에 배치된 수를 반환한다.
    /// </summary>
    public int GetPlacedCount(string unitId)
    {
        GridManager grid = GridManager.Instance;
        if (grid == null) return 0;

        int count = 0;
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
        return count;
    }

    /// <summary>
    /// 세력별 → 등급별 → 이름순으로 정렬한다.
    /// </summary>
    private void SortEntries()
    {
        _entries.Sort((a, b) =>
        {
            int cmp = a.UnitData.family.CompareTo(b.UnitData.family);
            if (cmp != 0) return cmp;

            cmp = a.UnitData.tier.CompareTo(b.UnitData.tier);
            if (cmp != 0) return cmp;

            return string.Compare(a.UnitData.displayName, b.UnitData.displayName);
        });
    }

    /// <summary>
    /// 창고 변경 이벤트를 외부에서 발동시킨다.
    /// (배치/회수 후 UI 갱신용)
    /// </summary>
    public void NotifyChanged()
    {
        OnStorageChanged?.Invoke();
    }
}
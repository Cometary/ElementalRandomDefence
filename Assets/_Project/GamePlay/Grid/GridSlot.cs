using UnityEngine;

/// <summary>
/// 유닛을 배치할 수 있는 그리드 슬롯.
/// 잠금 상태일 때는 유닛을 배치할 수 없다.
/// </summary>
public class GridSlot : MonoBehaviour
{
    [Header("잠금 표시")]
    [SerializeField] private Color _unlockedColor = new Color(0.6f, 0.7f, 0.8f, 1f);
    [SerializeField] private Color _lockedColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);

    public Vector2Int GridPosition { get; private set; }
    public UnitController PlacedUnit { get; private set; }
    public bool IsOccupied => PlacedUnit != null;
    public bool IsLocked { get; private set; }

    /// <summary>배치 가능한 상태인지 (잠금 해제 + 비어있음)</summary>
    public bool IsAvailable => !IsLocked && !IsOccupied;

    private Renderer _renderer;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
    }

    public void Initialize(Vector2Int position)
    {
        GridPosition = position;
        gameObject.name = $"GridSlot_{position.x}_{position.y}";
    }

    /// <summary>
    /// 슬롯의 잠금 상태를 설정한다.
    /// 잠긴 슬롯은 어둡게 표시된다.
    /// </summary>
    public void SetLocked(bool locked)
    {
        IsLocked = locked;

        if (_renderer == null)
            _renderer = GetComponent<Renderer>();

        if (_renderer != null)
        {
            _renderer.material.color = locked ? _lockedColor : _unlockedColor;
        }
    }

    /// <summary>
    /// 이 슬롯에 유닛을 배치한다. 잠긴 슬롯에는 배치 불가.
    /// </summary>
    public bool PlaceUnit(UnitController unit)
    {
        if (IsLocked || IsOccupied) return false;

        PlacedUnit = unit;
        unit.SetSlot(this);
        unit.transform.position = transform.position + Vector3.up * 0.5f;
        unit.transform.SetParent(transform);

        return true;
    }

    /// <summary>
    /// 슬롯 점유 여부와 관계없이 강제 배치한다. Swap 내부에서 사용.
    /// </summary>
    public void ForcePlace(UnitController unit)
    {
        PlacedUnit = unit;
        unit.SetSlot(this);
        unit.transform.position = transform.position + Vector3.up * 0.5f;
        unit.transform.SetParent(transform);
    }

    /// <summary>
    /// 이 슬롯에서 유닛을 제거한다.
    /// </summary>
    public UnitController RemoveUnit()
    {
        if (!IsOccupied) return null;

        UnitController unit = PlacedUnit;
        PlacedUnit = null;
        unit.SetSlot(null);
        unit.transform.SetParent(null);

        return unit;
    }

    /// <summary>
    /// 두 슬롯의 유닛을 교환한다.
    /// </summary>
    public static void SwapUnits(GridSlot slotA, GridSlot slotB)
    {
        if (slotA.IsLocked || slotB.IsLocked) return;

        UnitController unitA = slotA.PlacedUnit;
        UnitController unitB = slotB.PlacedUnit;

        slotA.PlacedUnit = null;
        slotB.PlacedUnit = null;

        if (unitB != null) slotA.ForcePlace(unitB);
        if (unitA != null) slotB.ForcePlace(unitA);
    }
}
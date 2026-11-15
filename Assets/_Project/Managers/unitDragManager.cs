using UnityEngine;

/// <summary>
/// 마우스 드래그로 유닛을 이동, 교환, 스택 합치기 한다.
/// 클릭(드래그 없이)하면 유닛 정보 패널을 표시한다.
/// 
/// 동작 규칙:
/// - 빈 슬롯으로 드롭 → 이동
/// - 같은 unitId 슬롯으로 드롭 → 스택 합치기 / 합성
/// - 다른 유닛 슬롯으로 드롭 → 위치 교환
/// - 그리드 밖에 드롭 → 원래 위치로 복귀
/// - 클릭(이동 없이) → 유닛 정보 패널 표시
/// </summary>
public class UnitDragManager : MonoBehaviour
{
    [SerializeField] private LayerMask _slotLayerMask;
    [SerializeField] private float _dragHeight = 1.5f;
    [SerializeField] private UnitController _unitPrefab;
    [SerializeField] private float _dragThreshold = 5f;

    private Camera _mainCamera;
    private GridSlot _sourceSlot;
    private UnitController _draggedUnit;
    private Vector3 _originalPosition;
    private Vector3 _mouseStartPos;
    private bool _isDragging;
    private bool _hasMoved;

    // 더블클릭 감지 (같은 유닛을 짧은 간격 안에 두 번 누르면 창고로 보관)
    private const float DoubleClickInterval = 0.3f;
    private UnitData _lastClickedUnit;
    private float _lastClickTime;

    private void Start()
    {
        _mainCamera = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance.IsGameOver) return;

        if (Input.GetMouseButtonDown(0))
        {
            TryStartDrag();
        }
        else if (Input.GetMouseButton(0) && _isDragging)
        {
            UpdateDrag();
        }
        else if (Input.GetMouseButtonUp(0) && _isDragging)
        {
            EndDrag();
        }
    }

    private void TryStartDrag()
    {
        // UI(하단 바 버튼 등) 위에서 누른 클릭은 선택 해제나 드래그로 처리하지 않는다.
        // 이걸 막지 않으면 버튼을 누르는 순간 하단 바가 닫혀서 버튼이 동작하지 않는다.
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        // 창고 오브젝트를 클릭한 경우 드래그하지 않음
        Ray checkRay = _mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(checkRay, out RaycastHit checkHit, 200f))
        {
            if (checkHit.collider.GetComponentInParent<StorageClickTarget>() != null)
                return;
        }

        GridSlot slot = RaycastSlot();

        // 빈 곳 클릭 → 정보 숨기기
        if (slot == null || !slot.IsOccupied)
        {
            if (BottomBarUI.Instance != null)
                BottomBarUI.Instance.HideUnitInfo();
            if (UnitInfoPanel.Instance != null)
                UnitInfoPanel.Instance.Hide();
            return;
        }

        // 더블클릭이면 드래그를 시작하지 않고 창고로 보관한다.
        UnitData clickedData = slot.PlacedUnit.UnitData;
        bool isDoubleClick = clickedData == _lastClickedUnit
            && Time.unscaledTime - _lastClickTime <= DoubleClickInterval;

        _lastClickedUnit = isDoubleClick ? null : clickedData;
        _lastClickTime = Time.unscaledTime;

        if (isDoubleClick)
        {
            StoreByDoubleClick(slot);
            return;
        }

        _sourceSlot = slot;
        _draggedUnit = slot.PlacedUnit;
        _originalPosition = _draggedUnit.transform.position;
        _mouseStartPos = Input.mousePosition;
        _isDragging = true;
        _hasMoved = false;

        // 클릭 즉시 우측 정보 패널 + 하단 합성 바 표시
        if (UnitInfoPanel.Instance != null)
            UnitInfoPanel.Instance.Show(_draggedUnit);
        if (BottomBarUI.Instance != null)
            BottomBarUI.Instance.ShowUnitInfo(_draggedUnit);
    }

    private void UpdateDrag()
    {
        // 마우스가 충분히 이동했는지 체크
        if (!_hasMoved)
        {
            float dist = Vector3.Distance(Input.mousePosition, _mouseStartPos);
            if (dist < _dragThreshold) return;
            _hasMoved = true;
            _lastClickedUnit = null; // 끌어서 옮긴 직후의 클릭이 더블클릭으로 잡히지 않게
        }

        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, Vector3.up * _dragHeight);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 point = ray.GetPoint(distance);
            _draggedUnit.transform.position = point;
        }
    }

    private void EndDrag()
    {
        // 이동하지 않았으면 클릭 → 정보 패널만 표시하고 끝
        if (!_hasMoved)
        {
            _isDragging = false;
            _draggedUnit = null;
            _sourceSlot = null;
            return;
        }

        GridSlot targetSlot = RaycastSlot();

        if (targetSlot == _sourceSlot)
        {
            // 같은 슬롯 → 복귀
            ReturnToSource();
        }
        else if (targetSlot == null)
        {
            // 그리드 밖 → 창고로 이동
            SendToStorage();
        }
        else if (!targetSlot.IsOccupied)
        {
            MoveUnit(targetSlot);
        }
        else if (targetSlot.PlacedUnit.UnitData.unitId == _draggedUnit.UnitData.unitId)
        {
            MergeStack(targetSlot);
        }
        else
        {
            SwapUnits(targetSlot);
        }

        _isDragging = false;
        _draggedUnit = null;
        _sourceSlot = null;
    }

    private void ReturnToSource()
    {
        _draggedUnit.transform.position = _originalPosition;
    }

    /// <summary>
    /// 더블클릭으로 유닛을 창고에 보관한다. 하단 바의 [보관] 버튼과 같은 동작을 쓴다.
    /// </summary>
    private void StoreByDoubleClick(GridSlot slot)
    {
        if (BottomBarUI.Instance != null)
        {
            BottomBarUI.Instance.ShowUnitInfo(slot.PlacedUnit); // 선택 상태를 맞춘 뒤
            BottomBarUI.Instance.StoreSelected();
        }
        else
        {
            UnitPlacementManager.Instance.SendToStorage(slot);
        }
    }

    private void SendToStorage()
    {
        UnitPlacementManager.Instance.SendToStorage(_sourceSlot);
    }

    private void MoveUnit(GridSlot targetSlot)
    {
        _sourceSlot.RemoveUnit();
        targetSlot.PlaceUnit(_draggedUnit);
    }

    private void MergeStack(GridSlot targetSlot)
    {
        UnitMergeSystem.TryMerge(_sourceSlot, targetSlot, _unitPrefab);
    }

    private void SwapUnits(GridSlot targetSlot)
    {
        GridSlot.SwapUnits(_sourceSlot, targetSlot);
    }

    private GridSlot RaycastSlot()
    {
        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, _slotLayerMask))
        {
            return hit.collider.GetComponent<GridSlot>();
        }

        return null;
    }
}
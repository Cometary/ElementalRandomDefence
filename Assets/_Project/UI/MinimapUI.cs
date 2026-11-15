using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// RTS 스타일 미니맵.
/// - 맵 전체를 축소 표시
/// - 클릭 시 해당 위치로 카메라 이동
/// - 현재 카메라 시야를 사각형으로 표시
/// - 유닛과 적을 점으로 표시
/// </summary>
public class MinimapUI : MonoBehaviour, IPointerClickHandler, IDragHandler
{
    [Header("참조")]
    [SerializeField] private TopDownCamera _camera;
    [SerializeField] private RectTransform _minimapRect;

    [Header("표시 요소")]
    [SerializeField] private RectTransform _viewIndicator;
    [SerializeField] private RectTransform _markerParent;

    [Header("마커 설정")]
    [SerializeField] private Color _unitColor = new Color(0.3f, 0.8f, 1f);
    [SerializeField] private Color _enemyColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private float _markerSize = 4f;
    [SerializeField] private float _updateInterval = 0.2f;

    [Header("영역 표시")]
    [SerializeField] private Transform _zoneParent;
    [SerializeField] private Vector2 _battleZoneMin = new Vector2(-4f, -4f);
    [SerializeField] private Vector2 _battleZoneMax = new Vector2(10f, 10f);
    [SerializeField] private Color _battleZoneColor = new Color(0.3f, 0.6f, 0.4f, 0.3f);
    [SerializeField] private Vector2 _recipeZoneMin = new Vector2(45f, -25f);
    [SerializeField] private Vector2 _recipeZoneMax = new Vector2(120f, 8f);
    [SerializeField] private Color _recipeZoneColor = new Color(0.7f, 0.5f, 0.2f, 0.3f);
    [SerializeField] private Vector2 _storageZoneMin = new Vector2(-30f, -30f);
    [SerializeField] private Vector2 _storageZoneMax = new Vector2(-3f, 8f);
    [SerializeField] private Color _storageZoneColor = new Color(0.4f, 0.4f, 0.7f, 0.3f);
    [SerializeField] private Font _labelFont;

    private Vector2 _mapMin;
    private Vector2 _mapMax;
    private float _updateTimer;

    private void Start()
    {
        if (_camera != null)
        {
            _mapMin = _camera.MapMinBounds;
            _mapMax = _camera.MapMaxBounds;
        }

        CreateZones();
    }

    /// <summary>
    /// 미니맵에 전투 영역과 조합표 영역을 구분하여 표시한다.
    /// </summary>
    private void CreateZones()
    {
        if (_zoneParent == null) return;

        // 기존 영역 제거
        for (int i = _zoneParent.childCount - 1; i >= 0; i--)
            Destroy(_zoneParent.GetChild(i).gameObject);

        CreateZone("창고", _storageZoneMin, _storageZoneMax, _storageZoneColor);
        CreateZone("전투", _battleZoneMin, _battleZoneMax, _battleZoneColor);
        CreateZone("조합표", _recipeZoneMin, _recipeZoneMax, _recipeZoneColor);
    }

    /// <summary>
    /// 미니맵에 영역 사각형과 라벨을 생성한다.
    /// </summary>
    private void CreateZone(string label, Vector2 worldMin, Vector2 worldMax, Color color)
    {
        // 사각형 배경
        GameObject zone = new GameObject($"Zone_{label}");
        zone.transform.SetParent(_zoneParent, false);

        Image img = zone.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        Vector2 minPoint = WorldToMinimap(new Vector3(worldMin.x, 0, worldMin.y));
        Vector2 maxPoint = WorldToMinimap(new Vector3(worldMax.x, 0, worldMax.y));

        RectTransform rect = zone.GetComponent<RectTransform>();
        rect.anchoredPosition = (minPoint + maxPoint) * 0.5f;
        rect.sizeDelta = new Vector2(
            Mathf.Abs(maxPoint.x - minPoint.x),
            Mathf.Abs(maxPoint.y - minPoint.y)
        );

        // 테두리
        Outline outline = zone.AddComponent<Outline>();
        outline.effectColor = new Color(color.r, color.g, color.b, 0.8f);
        outline.effectDistance = new Vector2(1f, 1f);

        // 라벨
        if (_labelFont == null) return;

        GameObject labelObj = new GameObject($"Label_{label}");
        labelObj.transform.SetParent(zone.transform, false);

        Text text = labelObj.AddComponent<Text>();
        text.text = label;
        text.font = _labelFont;
        text.fontSize = 10;
        text.color = new Color(1f, 1f, 1f, 0.7f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        UpdateViewIndicator();

        _updateTimer += Time.unscaledDeltaTime;
        if (_updateTimer >= _updateInterval)
        {
            _updateTimer = 0f;
            UpdateMarkers();
        }
    }

    /// <summary>
    /// 미니맵 클릭 시 해당 월드 좌표로 카메라 이동.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        JumpToClickedPosition(eventData);
    }

    /// <summary>
    /// 드래그 중에도 카메라가 따라오도록.
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        JumpToClickedPosition(eventData);
    }

    private void JumpToClickedPosition(PointerEventData eventData)
    {
        if (_camera == null || _minimapRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _minimapRect, eventData.position, eventData.pressEventCamera,
            out Vector2 localPoint);

        Vector3 worldPos = MinimapToWorld(localPoint);
        _camera.JumpTo(worldPos);
    }

    /// <summary>
    /// 미니맵 로컬 좌표를 월드 좌표로 변환한다.
    /// </summary>
    private Vector3 MinimapToWorld(Vector2 localPoint)
    {
        Rect rect = _minimapRect.rect;

        // 0~1 범위로 정규화
        float nx = (localPoint.x - rect.xMin) / rect.width;
        float ny = (localPoint.y - rect.yMin) / rect.height;

        float worldX = Mathf.Lerp(_mapMin.x, _mapMax.x, nx);
        float worldZ = Mathf.Lerp(_mapMin.y, _mapMax.y, ny);

        return new Vector3(worldX, 0f, worldZ);
    }

    /// <summary>
    /// 월드 좌표를 미니맵 로컬 좌표로 변환한다.
    /// </summary>
    private Vector2 WorldToMinimap(Vector3 worldPos)
    {
        Rect rect = _minimapRect.rect;

        float nx = Mathf.InverseLerp(_mapMin.x, _mapMax.x, worldPos.x);
        float ny = Mathf.InverseLerp(_mapMin.y, _mapMax.y, worldPos.z);

        float localX = rect.xMin + nx * rect.width;
        float localY = rect.yMin + ny * rect.height;

        return new Vector2(localX, localY);
    }

    /// <summary>
    /// 현재 카메라 시야 위치를 미니맵에 표시한다.
    /// </summary>
    private void UpdateViewIndicator()
    {
        if (_viewIndicator == null || _camera == null) return;

        Vector2 pos = WorldToMinimap(_camera.LookAtCenter);
        _viewIndicator.anchoredPosition = pos;
    }

    /// <summary>
    /// 유닛과 적의 위치를 마커로 표시한다.
    /// </summary>
    private void UpdateMarkers()
    {
        if (_markerParent == null) return;

        // 기존 마커 제거
        for (int i = _markerParent.childCount - 1; i >= 0; i--)
            Destroy(_markerParent.GetChild(i).gameObject);

        // 유닛 마커
        GridManager grid = GridManager.Instance;
        if (grid != null)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    GridSlot slot = grid.GetSlot(x, y);
                    if (slot != null && slot.IsOccupied)
                        CreateMarker(slot.transform.position, _unitColor);
                }
            }
        }

        // 적 마커
        if (EnemyManager.Instance != null)
        {
            var enemies = EnemyManager.Instance.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && !enemies[i].IsDead)
                    CreateMarker(enemies[i].transform.position, _enemyColor);
            }
        }
    }

    private void CreateMarker(Vector3 worldPos, Color color)
    {
        GameObject marker = new GameObject("Marker");
        marker.transform.SetParent(_markerParent, false);

        Image img = marker.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        RectTransform rect = marker.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(_markerSize, _markerSize);
        rect.anchoredPosition = WorldToMinimap(worldPos);
    }
}
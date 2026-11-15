using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 맵 왼쪽 3D 공간에 창고를 표시한다.
/// 학원별(가로) × 등급별(세로)로 유닛을 배치하고,
/// 보유 수를 xN으로 표시한다. 클릭하면 그리드에 배치된다.
/// </summary>
public class StorageDisplay3D : MonoBehaviour
{
    public static StorageDisplay3D Instance { get; private set; }

    [Header("배치 위치")]
    [SerializeField] private Vector3 _origin = new Vector3(-25f, 0f, 0f);
    [SerializeField] private float _columnSpacing = 2.2f;
    [SerializeField] private float _rowSpacing = 2f;

    [Header("바닥 플랫폼")]
    [SerializeField] private bool _createFloor = true;
    [SerializeField] private Color _floorColor = new Color(0.12f, 0.15f, 0.22f);
    [SerializeField] private Color _borderColor = new Color(0.3f, 0.5f, 0.8f);
    [SerializeField] private float _floorPadding = 2f;
    [SerializeField] private int _maxRowsPerColumn = 10;

    [Header("모델")]
    [SerializeField] private float _modelScale = 1f;
    [SerializeField] private UnitController _fallbackPrefab;

    [Header("참조")]
    [SerializeField] private TierColorConfig _tierColors;
    [SerializeField] private Font _labelFont;
    [SerializeField] private LayerMask _slotLayerMask;

    private Transform _root;
    private Camera _mainCamera;

    // 더블클릭 감지 (같은 유닛을 짧은 간격 안에 두 번 누르면 그리드에 배치)
    private const float DoubleClickInterval = 0.3f;
    private string _lastClickedId;
    private float _lastClickTime;

    // 배치된 표시 오브젝트 관리
    private readonly Dictionary<string, GameObject> _displayObjects = new();
    private readonly Dictionary<string, Text> _countLabels = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _mainCamera = Camera.main;

        GameObject rootObj = new GameObject("StorageDisplay3D_Root");
        rootObj.transform.position = _origin;
        _root = rootObj.transform;

        if (StorageManager.Instance != null)
            StorageManager.Instance.OnStorageChanged += RefreshDisplay;

        if (_createFloor) CreateFloor();
        CreateHeaders();
        RefreshDisplay();
    }

    /// <summary>
    /// 창고 영역을 구분하는 바닥 플랫폼과 테두리를 생성한다.
    /// </summary>
    private void CreateFloor()
    {
        var families = GetFamilyOrder();
        float width = (families.Length - 1) * _columnSpacing + _floorPadding * 2f;
        float depth = _maxRowsPerColumn * _rowSpacing + _floorPadding * 2f;

        float centerX = (families.Length - 1) * _columnSpacing * 0.5f;
        float centerZ = -(_maxRowsPerColumn - 1) * _rowSpacing * 0.5f + 1f;

        // 바닥 평면
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "StorageFloor";
        floor.transform.SetParent(_root);
        floor.transform.localPosition = new Vector3(centerX, -0.15f, centerZ);
        floor.transform.localScale = new Vector3(width, 0.2f, depth);

        Collider floorCol = floor.GetComponent<Collider>();
        if (floorCol != null) Destroy(floorCol);

        Renderer rend = floor.GetComponent<Renderer>();
        if (rend != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", _floorColor);
            mat.SetColor("_Color", _floorColor);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.2f);
            rend.material = mat;
        }

        // 테두리 라인
        CreateBorderLine(centerX, centerZ, width, depth);
    }

    /// <summary>
    /// 창고 영역 테두리를 LineRenderer로 그린다.
    /// </summary>
    private void CreateBorderLine(float centerX, float centerZ, float width, float depth)
    {
        GameObject borderObj = new GameObject("StorageBorder");
        borderObj.transform.SetParent(_root);
        borderObj.transform.localPosition = Vector3.zero;

        LineRenderer lr = borderObj.AddComponent<LineRenderer>();

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.SetColor("_BaseColor", _borderColor);
        mat.SetColor("_Color", _borderColor);
        lr.material = mat;

        lr.startWidth = 0.12f;
        lr.endWidth = 0.12f;
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        float halfW = width * 0.5f;
        float halfD = depth * 0.5f;
        float y = 0.05f;

        lr.SetPosition(0, new Vector3(centerX - halfW, y, centerZ - halfD));
        lr.SetPosition(1, new Vector3(centerX + halfW, y, centerZ - halfD));
        lr.SetPosition(2, new Vector3(centerX + halfW, y, centerZ + halfD));
        lr.SetPosition(3, new Vector3(centerX - halfW, y, centerZ + halfD));
    }

    private void OnDestroy()
    {
        if (StorageManager.Instance != null)
            StorageManager.Instance.OnStorageChanged -= RefreshDisplay;
    }

    private void Update()
    {
        HandleClick();
    }

    /// <summary>
    /// 창고 유닛 클릭 시 그리드에 배치한다.
    /// </summary>
    private void HandleClick()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        if (IsPointerOverUI()) return;
        if (_mainCamera == null) return;

        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 200f)) return;

        // 클릭한 오브젝트가 창고 표시물인지 확인
        StorageClickTarget target = hit.collider.GetComponentInParent<StorageClickTarget>();
        if (target == null || target.Data == null) return;

        // 클릭은 '선택'만 한다. 배치는 하단 바의 [배치] 버튼으로 실행한다.
        int count = StorageManager.Instance.GetStoredCount(target.Data.unitId);

        if (UnitInfoPanel.Instance != null)
            UnitInfoPanel.Instance.ShowData(target.Data, count);

        if (BottomBarUI.Instance != null)
            BottomBarUI.Instance.ShowUnitInfo(target.Data);

        // 더블클릭이면 선택에 그치지 않고 바로 배치한다. ([배치] 버튼과 같은 동작)
        bool isDoubleClick = target.UnitId == _lastClickedId
            && Time.unscaledTime - _lastClickTime <= DoubleClickInterval;

        _lastClickedId = isDoubleClick ? null : target.UnitId;
        _lastClickTime = Time.unscaledTime;

        if (isDoubleClick && BottomBarUI.Instance != null)
            BottomBarUI.Instance.PlaceSelected();
    }

    /// <summary>
    /// 학원 이름 헤더를 생성한다.
    /// </summary>
    private void CreateHeaders()
    {
        var families = GetFamilyOrder();

        for (int i = 0; i < families.Length; i++)
        {
            Vector3 pos = new Vector3(i * _columnSpacing, 0.3f, _rowSpacing * 0.8f);
            CreateLabel(GetFamilyName(families[i]), pos,
                        GetFamilyColor(families[i]), 32, _root, true, false);
        }
    }

    /// <summary>
    /// 창고 내용에 맞춰 3D 표시를 갱신한다.
    /// </summary>
    private void RefreshDisplay()
    {
        var entries = StorageManager.Instance.Entries;
        var families = GetFamilyOrder();

        // 현재 창고에 있는 unitId 집합
        var currentIds = new HashSet<string>();
        foreach (var e in entries) currentIds.Add(e.UnitData.unitId);

        // 창고에서 사라진 유닛 표시 제거
        var toRemove = new List<string>();
        foreach (var kvp in _displayObjects)
        {
            if (!currentIds.Contains(kvp.Key))
            {
                Destroy(kvp.Value);
                toRemove.Add(kvp.Key);
            }
        }
        foreach (var id in toRemove)
        {
            _displayObjects.Remove(id);
            _countLabels.Remove(id);
        }

        // 학원별 세로 인덱스 추적
        var rowIndex = new Dictionary<UnitFamily, int>();
        foreach (var f in families) rowIndex[f] = 0;

        foreach (var entry in entries)
        {
            UnitFamily fam = entry.UnitData.family;
            int colIndex = System.Array.IndexOf(families, fam);
            if (colIndex < 0) continue;

            int row = rowIndex[fam];
            rowIndex[fam]++;

            Vector3 pos = new Vector3(
                colIndex * _columnSpacing,
                0f,
                -row * _rowSpacing
            );

            string unitId = entry.UnitData.unitId;

            // 신규 생성 또는 위치 갱신
            if (!_displayObjects.ContainsKey(unitId))
            {
                CreateUnitDisplay(entry.UnitData, pos);
            }
            else
            {
                _displayObjects[unitId].transform.localPosition = pos;
            }

            // 수량 라벨 갱신
            UpdateCountLabel(entry);
        }
    }

    /// <summary>
    /// 창고 유닛 하나의 3D 표시를 생성한다.
    /// </summary>
    private void CreateUnitDisplay(UnitData data, Vector3 localPos)
    {
        GameObject container = new GameObject($"Storage_{data.displayName}");
        container.transform.SetParent(_root);
        container.transform.localPosition = localPos;
        container.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // 클릭 식별용 컴포넌트
        var clickTarget = container.AddComponent<StorageClickTarget>();
        clickTarget.UnitId = data.unitId;
        clickTarget.Data = data;

        // 모델 생성
        GameObject model;
        if (data.unitPrefab != null)
            model = Instantiate(data.unitPrefab, container.transform);
        else if (_fallbackPrefab != null)
            model = Instantiate(_fallbackPrefab.gameObject, container.transform);
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            model.transform.SetParent(container.transform);
        }

        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale *= _modelScale;

        // 전투 컴포넌트 제거
        DestroyComponent<UnitController>(model);
        DestroyComponent<UnitAnimator>(model);
        DestroyComponent<UnitVisual>(model);

        // 클릭 감지용 콜라이더 추가 (기존 콜라이더 제거 후)
        foreach (var col in model.GetComponentsInChildren<Collider>())
            Destroy(col);

        BoxCollider box = container.AddComponent<BoxCollider>();
        box.size = new Vector3(1.5f, 2f, 1.5f);
        box.center = new Vector3(0f, 1f, 0f);

        // 이름 + 수량 라벨 (캐릭터 앞쪽 바닥에 배치)
        Text label = CreateLabel($"{data.displayName}",
            new Vector3(0f, 0.1f, -0.9f),
            _tierColors != null ? _tierColors.GetColor(data.tier) : Color.white,
            28, container.transform);

        _displayObjects[data.unitId] = container;
        _countLabels[data.unitId] = label;
    }

    /// <summary>
    /// 수량 라벨을 갱신한다.
    /// </summary>
    private void UpdateCountLabel(StorageEntry entry)
    {
        if (!_countLabels.TryGetValue(entry.UnitData.unitId, out Text label)) return;
        if (label == null) return;

        label.text = $"{entry.UnitData.displayName} x{entry.StackCount}";
    }

    /// <summary>
    /// 월드 스페이스 텍스트 라벨을 생성한다.
    /// 어두운 반투명 배경을 넣어 가시성을 높인다.
    /// </summary>
    private Text CreateLabel(string text, Vector3 localPos, Color color, int fontSize,
        Transform parent, bool withBackground = true, bool flipY = true)
    {
        GameObject canvasObj = new GameObject($"Label_{text}");
        canvasObj.transform.SetParent(parent);
        canvasObj.transform.localPosition = localPos;
        // 부모가 180도 회전된 경우 flipY로 보정
        canvasObj.transform.localRotation = Quaternion.Euler(90f, flipY ? 180f : 0f, 0f);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 10;

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(300f, 60f);
        canvasRect.localScale = Vector3.one * 0.006f;

        // 배경
        if (withBackground)
        {
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(canvasObj.transform, false);

            Image bg = bgObj.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.75f);
            bg.raycastTarget = false;

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(-10f, -4f);
            bgRect.offsetMax = new Vector2(10f, 4f);
        }

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);

        Text label = textObj.AddComponent<Text>();
        label.text = text;
        label.font = _labelFont;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;

        // 외곽선으로 가독성 강화
        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, 2f);

        RectTransform textRect = label.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return label;
    }

    private void DestroyComponent<T>(GameObject obj) where T : Component
    {
        T comp = obj.GetComponent<T>();
        if (comp != null) Destroy(comp);
    }

    private bool IsPointerOverUI()
    {
        return UnityEngine.EventSystems.EventSystem.current != null &&
               UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
    }

    private UnitFamily[] GetFamilyOrder() => new[] {
        UnitFamily.Metal, UnitFamily.Salt, UnitFamily.Water,
        UnitFamily.Organic, UnitFamily.Acid, UnitFamily.Gas
    };

    private string GetFamilyName(UnitFamily f) => f switch
    {
        UnitFamily.Metal => "아비도스",
        UnitFamily.Salt => "백귀야행",
        UnitFamily.Water => "트리니티",
        UnitFamily.Organic => "게헨나",
        UnitFamily.Acid => "밀레니엄",
        UnitFamily.Gas => "기타",
        _ => f.ToString()
    };

    private Color GetFamilyColor(UnitFamily f) => f switch
    {
        UnitFamily.Metal => new Color(0.9f, 0.8f, 0.4f),
        UnitFamily.Salt => new Color(0.8f, 0.5f, 0.9f),
        UnitFamily.Water => new Color(0.4f, 0.7f, 1f),
        UnitFamily.Organic => new Color(1f, 0.5f, 0.5f),
        UnitFamily.Acid => new Color(0.4f, 0.9f, 0.9f),
        UnitFamily.Gas => new Color(0.8f, 0.8f, 0.8f),
        _ => Color.white
    };
}

/// <summary>
/// 창고 표시 오브젝트의 클릭 식별용 컴포넌트.
/// </summary>
public class StorageClickTarget : MonoBehaviour
{
    public string UnitId;
    public UnitData Data;
}
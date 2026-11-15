using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 하단 바.
/// - 바 안: 선택한 유닛 이름, 합성 가능 개수, [배치] [보관] 버튼
/// - 바 위: 그 유닛이 재료로 들어가는 모든 합성 레시피를 세로 블록으로 쌓아 올린다.
///   합성 가능한 블록이 맨 아래(바에 가장 가까운 곳)에 온다.
/// 유닛은 그리드(전투 칸)나 창고에서 클릭해 선택한다.
/// 기존에 연결한 필드를 그대로 사용하며, 합성 버튼은 모든 버튼의 견본으로 쓰이고 실행 시 숨겨진다.
/// </summary>
public class BottomBarUI : MonoBehaviour
{
    public static BottomBarUI Instance { get; private set; }

    [Header("합성 정보 그룹")]
    [SerializeField] private GameObject _mergeInfoGroup;
    [Tooltip("머리말 (예: '세리카 / 합성 가능 1/4')")]
    [SerializeField] private Text _recipeText;
    [Tooltip("모든 버튼의 견본. 실행 시 숨겨지고 복제되어 쓰인다.")]
    [SerializeField] private Button _mergeButton;
    [Tooltip("기존 연결 유지용 (사용하지 않음)")]
    [SerializeField] private Text _mergeButtonText;

    [Header("크기")]
    [SerializeField] private float _headerWidth = 150f;
    [SerializeField] private float _actionButtonWidth = 90f;
    [SerializeField] private float _blockWidth = 360f;
    [SerializeField] private float _blockHeight = 54f;
    [SerializeField] private int _blockFontSize = 12;
    [Tooltip("레시피 블록 묶음이 하단 바 위로 떨어지는 간격")]
    [SerializeField] private float _stackGap = 6f;

    private static readonly Color CraftableColor = new Color(0.15f, 0.42f, 0.22f);
    private static readonly Color BlockedColor = new Color(0.28f, 0.14f, 0.14f);
    private static readonly Color PlaceColor = new Color(0.15f, 0.3f, 0.5f);
    private static readonly Color StoreColor = new Color(0.45f, 0.32f, 0.12f);
    private const string OkHex = "#7CFF9A";
    private const string MissHex = "#FF7070";

    /// <summary>레시피 블록 하나 (일반 레시피 또는 전설 레시피).</summary>
    private class Entry
    {
        public bool craftable;
        public UnitTier tier;
        public string name;
        public string label;
        public System.Action onClick;
    }

    private UnitData _currentData;
    private RectTransform _stackRoot;
    private Button _placeButton;
    private Button _storeButton;
    private readonly List<GameObject> _spawned = new();
    private bool _initialized;
    private bool _isCrafting;
    private float _messageTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        Initialize();
        if (_mergeInfoGroup != null)
            _mergeInfoGroup.SetActive(false);
    }

    private void Update()
    {
        if (_messageTimer <= 0f) return;

        _messageTimer -= Time.unscaledDeltaTime;
        if (_messageTimer <= 0f && _currentData != null)
            Rebuild(); // 안내 문구를 지우고 원래 머리말로 되돌림
    }

    private void OnDestroy()
    {
        if (StorageManager.Instance != null)
            StorageManager.Instance.OnStorageChanged -= OnHoldingsChanged;
    }

    // ==================== 초기화 ====================

    /// <summary>
    /// 견본 버튼 숨김, 레이아웃 보정, 버튼/블록 영역 생성, 수량 변화 구독을 한 번만 수행한다.
    /// </summary>
    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        if (_mergeButton == null || _mergeInfoGroup == null)
        {
            Debug.LogError("[BottomBar] Merge Info Group / Merge Button이 연결되지 않았습니다.");
            return;
        }

        _mergeButton.gameObject.SetActive(false);

        EnsureLayout();

        _placeButton = CreateActionButton("배치", PlaceColor, OnPlaceClicked);
        _storeButton = CreateActionButton("보관", StoreColor, OnStoreClicked);
        CreateStackRoot();

        if (StorageManager.Instance != null)
            StorageManager.Instance.OnStorageChanged += OnHoldingsChanged;
    }

    /// <summary>
    /// 그룹의 가로 레이아웃을 보정한다. 없으면 추가하고, 있으면 버튼이 늘어나지 않게 맞춘다.
    /// </summary>
    private void EnsureLayout()
    {
        HorizontalLayoutGroup layout = _mergeInfoGroup.GetComponent<HorizontalLayoutGroup>();

        if (layout == null && _mergeInfoGroup.GetComponent<LayoutGroup>() == null)
            layout = _mergeInfoGroup.AddComponent<HorizontalLayoutGroup>();

        if (layout != null)
        {
            layout.spacing = 8f;
            layout.padding = new RectOffset(8, 8, 4, 4);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
        }

        if (_recipeText != null)
        {
            _recipeText.alignment = TextAnchor.MiddleLeft;
            _recipeText.fontSize = 13;
            _recipeText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetWidth(_recipeText.gameObject, _headerWidth);
        }
    }

    /// <summary>
    /// 견본을 복제해 바 안에 들어갈 [배치] [보관] 버튼을 만든다.
    /// </summary>
    private Button CreateActionButton(string label, Color color, System.Action onClick)
    {
        Button button = Instantiate(_mergeButton, _mergeButton.transform.parent);
        button.gameObject.name = $"Action_{label}";
        button.gameObject.SetActive(true);

        Image image = button.GetComponent<Image>();
        if (image != null) image.color = color;

        Text text = button.GetComponentInChildren<Text>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = 15;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
        }

        SetWidth(button.gameObject, _actionButtonWidth);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick());
        return button;
    }

    /// <summary>
    /// 하단 바 위쪽으로 블록이 쌓이는 영역을 만든다.
    /// 그룹의 왼쪽 위 모서리를 기준점으로 삼아 위로 자라며, 가로 레이아웃에서는 제외된다.
    /// </summary>
    private void CreateStackRoot()
    {
        GameObject obj = new GameObject("RecipeStack", typeof(RectTransform));
        obj.transform.SetParent(_mergeInfoGroup.transform, false);

        LayoutElement ignore = obj.AddComponent<LayoutElement>();
        ignore.ignoreLayout = true;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(0f, _stackGap);
        rect.sizeDelta = new Vector2(_blockWidth, 0f);

        VerticalLayoutGroup vertical = obj.AddComponent<VerticalLayoutGroup>();
        vertical.spacing = 4f;
        vertical.childAlignment = TextAnchor.LowerLeft;
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;

        ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _stackRoot = rect;
    }

    private void SetWidth(GameObject obj, float width)
    {
        LayoutElement le = obj.GetComponent<LayoutElement>();
        if (le == null) le = obj.AddComponent<LayoutElement>();
        le.minWidth = width;
        le.preferredWidth = width;
    }

    // ==================== 외부 호출 ====================

    /// <summary>
    /// 그리드의 유닛을 선택했을 때 호출된다. (UnitDragManager)
    /// </summary>
    public void ShowUnitInfo(UnitController unit)
    {
        if (unit == null || unit.UnitData == null)
        {
            HideUnitInfo();
            return;
        }

        ShowUnitInfo(unit.UnitData);
    }

    /// <summary>
    /// 창고의 유닛을 선택했을 때 호출된다. (StorageDisplay3D)
    /// </summary>
    public void ShowUnitInfo(UnitData data)
    {
        if (data == null)
        {
            HideUnitInfo();
            return;
        }

        Initialize();
        _messageTimer = 0f;
        _currentData = data;
        Rebuild();
    }

    public void HideUnitInfo()
    {
        _currentData = null;
        _messageTimer = 0f;
        ClearSpawned();
        if (_mergeInfoGroup != null)
            _mergeInfoGroup.SetActive(false);
    }

    /// <summary>
    /// 소환/합성/배치로 보유 수량이 바뀌면 열려 있는 목록을 갱신한다.
    /// </summary>
    private void OnHoldingsChanged()
    {
        if (_isCrafting || _currentData == null) return;
        Rebuild();
    }

    // ==================== 목록 구성 ====================

    private void Rebuild()
    {
        ClearSpawned();

        if (_currentData == null || MergeSystem.Instance == null || _stackRoot == null)
        {
            if (_mergeInfoGroup != null) _mergeInfoGroup.SetActive(false);
            return;
        }

        _mergeInfoGroup.SetActive(true);

        var entries = new List<Entry>();
        CollectNormalEntries(entries);
        CollectLegendEntries(entries);

        // 위에서 아래로: 합성 불가 → 합성 가능 순서로 쌓여서 바와 가장 가까운 곳에 합성 가능한 블록이 온다.
        // (세로 레이아웃이 아래 정렬이라 정렬 결과의 앞쪽이 위에 놓인다.)
        entries.Sort((a, b) =>
        {
            if (a.craftable != b.craftable) return a.craftable ? 1 : -1;
            if (a.tier != b.tier) return a.tier.CompareTo(b.tier);
            return string.Compare(b.name, a.name, System.StringComparison.Ordinal);
        });

        int craftableCount = 0;
        foreach (var e in entries)
            if (e.craftable) craftableCount++;

        UpdateHeader(entries.Count, craftableCount);
        UpdateActionButtons();

        foreach (var e in entries)
            SpawnBlock(e);
    }

    /// <summary>
    /// 이 유닛이 재료로 들어가는 일반 합성 레시피를 수집한다.
    /// </summary>
    private void CollectNormalEntries(List<Entry> entries)
    {
        var db = MergeSystem.Instance.Database;
        if (db == null) return;

        foreach (var recipe in db.FindRecipesUsingUnit(_currentData))
        {
            if (recipe.result == null) continue;

            MergeRecipe r = recipe;
            entries.Add(new Entry
            {
                craftable = MergeHelper.CanCraft(r),
                tier = r.result.tier,
                name = r.result.displayName,
                label = $"<b>{r.result.displayName}</b> [{TierName(r.result.tier)}]\n{BuildIngredientLine(r)}",
                onClick = () => CraftNormal(r)
            });
        }
    }

    /// <summary>
    /// 에이스 유닛이 핵심 재료로 들어가는 전설 합성 레시피를 수집한다.
    /// </summary>
    private void CollectLegendEntries(List<Entry> entries)
    {
        var legendDb = MergeSystem.Instance.LegendDatabase;
        if (legendDb == null || _currentData.tier != UnitTier.Unique) return;

        foreach (var lr in legendDb.FindRecipesUsingUnit(_currentData.unitId))
        {
            LegendRecipe recipe = lr;
            UnitData wildcard = PickWildcard(recipe);

            bool craftable = wildcard != null
                && recipe.HasCoreIngredients()
                && LegendMergeSystem.CanExecute(recipe, wildcard);

            entries.Add(new Entry
            {
                craftable = craftable,
                tier = recipe.result.tier,
                name = recipe.result.displayName,
                label = $"<b>★ {recipe.result.displayName}</b> [{TierName(recipe.result.tier)}]\n{BuildLegendLine(recipe, wildcard)}",
                onClick = () => CraftLegend(recipe, wildcard)
            });
        }
    }

    /// <summary>
    /// 재료별 보유/필요 수량 한 줄. 부족한 재료는 빨간색이다.
    /// 같은 유닛이 여러 슬롯에 있으면 합산해서 표시한다. (CanCraft와 같은 기준)
    /// </summary>
    private string BuildIngredientLine(MergeRecipe recipe)
    {
        var needs = new Dictionary<UnitData, int>();
        var order = new List<UnitData>();

        foreach (var ing in recipe.ingredients)
        {
            if (ing.unit == null) continue;
            if (!needs.ContainsKey(ing.unit))
            {
                needs[ing.unit] = 0;
                order.Add(ing.unit);
            }
            needs[ing.unit] += ing.count;
        }

        var parts = new List<string>();
        foreach (var unit in order)
        {
            int owned = MergeHelper.CountUnit(unit.unitId);
            string hex = owned >= needs[unit] ? OkHex : MissHex;
            parts.Add($"<color={hex}>{unit.displayName} {owned}/{needs[unit]}</color>");
        }

        return string.Join("  ", parts);
    }

    private string BuildLegendLine(LegendRecipe recipe, UnitData wildcard)
    {
        string core1 = ColoredCount(recipe.coreIngredient1);
        string core2 = ColoredCount(recipe.coreIngredient2);

        string wild = wildcard != null
            ? $"<color={OkHex}>+{wildcard.displayName}</color>"
            : $"<color={MissHex}>+여분 에이스 없음</color>";

        return $"{core1}  {core2}  {wild}";
    }

    private string ColoredCount(UnitData unit)
    {
        int owned = MergeHelper.CountUnit(unit.unitId);
        string hex = owned >= 1 ? OkHex : MissHex;
        return $"<color={hex}>{unit.displayName} {owned}/1</color>";
    }

    /// <summary>
    /// 전설 합성의 '아무 에이스' 슬롯에 쓸 유닛을 고른다.
    /// 핵심 재료로 예약된 몫을 뺀 여분이 가장 많은 에이스를 자동으로 선택한다.
    /// </summary>
    private UnitData PickWildcard(LegendRecipe recipe)
    {
        UnitData best = null;
        int bestSurplus = -1;

        foreach (var candidate in recipe.GetAvailableWildcards(null))
        {
            int reserved = 0;
            if (candidate.unitId == recipe.coreIngredient1.unitId) reserved++;
            if (candidate.unitId == recipe.coreIngredient2.unitId) reserved++;

            int surplus = MergeHelper.CountUnit(candidate.unitId) - reserved;
            if (surplus > bestSurplus)
            {
                best = candidate;
                bestSurplus = surplus;
            }
        }

        return best;
    }

    private void UpdateHeader(int total, int craftable)
    {
        if (_recipeText == null) return;

        string unitName = _currentData.displayName;

        if (_messageTimer > 0f) return; // 안내 문구 표시 중에는 덮어쓰지 않음

        if (total == 0)
        {
            _recipeText.text = $"{unitName}\n최종 등급 (재료로 쓰이지 않음)";
            _recipeText.color = new Color(0.7f, 0.7f, 0.7f);
            return;
        }

        _recipeText.text = $"{unitName}\n합성 가능 {craftable}/{total}";
        _recipeText.color = craftable > 0 ? new Color(0.4f, 1f, 0.5f) : Color.white;
    }

    /// <summary>
    /// [배치]는 창고에 있을 때, [보관]은 그리드에 있을 때 누를 수 있다.
    /// </summary>
    private void UpdateActionButtons()
    {
        int stored = StorageManager.Instance != null
            ? StorageManager.Instance.GetStoredCount(_currentData.unitId) : 0;
        bool onGrid = FindPlacedUnit(_currentData) != null;

        if (_placeButton != null) _placeButton.interactable = stored > 0;
        if (_storeButton != null) _storeButton.interactable = onGrid;
    }

    // ==================== 블록 생성 ====================

    private void SpawnBlock(Entry entry)
    {
        Button button = Instantiate(_mergeButton, _stackRoot);
        button.gameObject.name = $"Recipe_{entry.name}";
        button.gameObject.SetActive(true);
        _spawned.Add(button.gameObject);

        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = entry.craftable ? CraftableColor : BlockedColor;

        Text text = button.GetComponentInChildren<Text>(true);
        if (text != null)
        {
            text.supportRichText = true;
            text.text = entry.label;
            text.fontSize = _blockFontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        LayoutElement le = button.GetComponent<LayoutElement>();
        if (le == null) le = button.gameObject.AddComponent<LayoutElement>();
        le.minHeight = _blockHeight;
        le.preferredHeight = _blockHeight;

        System.Action click = entry.onClick;
        button.onClick.RemoveAllListeners();
        button.interactable = entry.craftable;
        button.onClick.AddListener(() => click());
    }

    private void ClearSpawned()
    {
        foreach (var obj in _spawned)
            if (obj != null) Destroy(obj);
        _spawned.Clear();
    }

    // ==================== 배치 / 보관 ====================

    /// <summary>
    /// 현재 선택한 유닛을 창고에서 그리드로 배치한다. ([배치] 버튼과 같은 동작, 더블클릭에서도 호출)
    /// 창고에 없으면 아무것도 하지 않는다.
    /// </summary>
    public void PlaceSelected()
    {
        if (_currentData == null || StorageManager.Instance == null) return;
        if (StorageManager.Instance.GetStoredCount(_currentData.unitId) <= 0) return;

        OnPlaceClicked();
    }

    /// <summary>
    /// 현재 선택한 유닛을 그리드에서 창고로 보관한다. ([보관] 버튼과 같은 동작, 더블클릭에서도 호출)
    /// 그리드에 없으면 아무것도 하지 않는다.
    /// </summary>
    public void StoreSelected()
    {
        if (_currentData == null) return;
        if (FindPlacedUnit(_currentData) == null) return;

        OnStoreClicked();
    }

    private void OnPlaceClicked()
    {
        if (_currentData == null) return;

        bool placed = UnitPlacementManager.Instance.PlaceFromStorageById(_currentData.unitId, null);

        if (!placed)
        {
            ShowMessage("빈 칸이 없습니다\n칸을 확장하세요");
            return;
        }

        RefreshAfterChange();
    }

    private void OnStoreClicked()
    {
        if (_currentData == null) return;

        UnitPlacementManager.Instance.RecallToStorage(_currentData.unitId);
        RefreshAfterChange();
    }

    /// <summary>
    /// 머리말 자리에 안내 문구를 잠깐 보여준다.
    /// </summary>
    private void ShowMessage(string message)
    {
        if (_recipeText == null) return;

        _recipeText.text = message;
        _recipeText.color = new Color(1f, 0.55f, 0.4f);
        _messageTimer = 2f;
    }

    // ==================== 합성 실행 ====================

    private void CraftNormal(MergeRecipe recipe)
    {
        if (_isCrafting) return;
        Debug.Log($"[BottomBar] 합성 시도: {recipe.GetDescription()}");

        _isCrafting = true;
        bool success = MergeSystem.Instance.Execute(recipe);
        _isCrafting = false;

        AfterCraft(success);
    }

    private void CraftLegend(LegendRecipe recipe, UnitData wildcard)
    {
        if (_isCrafting || wildcard == null) return;
        Debug.Log($"[BottomBar] 전설 합성 시도: {recipe.result.displayName} (와일드카드: {wildcard.displayName})");

        _isCrafting = true;
        bool success = LegendMergeSystem.Execute(recipe, wildcard);
        _isCrafting = false;

        AfterCraft(success);
    }

    private void AfterCraft(bool success)
    {
        if (!success)
        {
            Rebuild();
            return;
        }

        RefreshAfterChange();
    }

    /// <summary>
    /// 배치/보관/합성 후 처리. 선택했던 유닛이 아직 어딘가에 있으면 정보를 갱신하고, 없으면 닫는다.
    /// </summary>
    private void RefreshAfterChange()
    {
        if (_currentData == null) return;

        if (MergeHelper.CountUnit(_currentData.unitId) <= 0)
        {
            HideUnitInfo();
            if (UnitInfoPanel.Instance != null)
                UnitInfoPanel.Instance.Hide();
            return;
        }

        if (UnitInfoPanel.Instance != null)
        {
            UnitController placed = FindPlacedUnit(_currentData);
            if (placed != null)
                UnitInfoPanel.Instance.Show(placed);
            else
                UnitInfoPanel.Instance.ShowData(_currentData,
                    StorageManager.Instance.GetStoredCount(_currentData.unitId));
        }

        Rebuild();
    }

    /// <summary>
    /// 그리드에 배치된 해당 유닛을 찾는다. (소비 직후에도 슬롯 기준이라 정확하다)
    /// </summary>
    private UnitController FindPlacedUnit(UnitData data)
    {
        GridManager grid = GridManager.Instance;
        if (grid == null || data == null) return null;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot != null && slot.IsOccupied && slot.PlacedUnit.UnitData == data)
                    return slot.PlacedUnit;
            }
        }
        return null;
    }

    private static string TierName(UnitTier tier) => tier switch
    {
        UnitTier.Normal => "연습생",
        UnitTier.Rare => "정규",
        UnitTier.Epic => "정예",
        UnitTier.Unique => "에이스",
        UnitTier.Legend => "전설",
        _ => tier.ToString()
    };
}
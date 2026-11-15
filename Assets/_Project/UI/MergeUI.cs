using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 합성 정보 패널.
/// 이종 합성(서로 다른 재료 조합)을 지원한다.
/// - 선택한 유닛이 재료로 쓰이는 레시피 표시
/// - 각 재료의 보유/필요 수량 표시, 부족하면 빨간색
/// - 재료 부족 시 클릭하면 그 재료의 레시피로 이동 (재귀 탐색)
/// - 합성 가능하면 원클릭 합성
/// </summary>
public class MergeUI : MonoBehaviour
{
    public static MergeUI Instance { get; private set; }

    [Header("패널")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _contentParent;
    [SerializeField] private Button _slotButtonPrefab;

    [Header("참조")]
    [SerializeField] private TierColorConfig _tierColors;

    private UnitData _currentUnit;
    private bool _isBookMode;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (_panel != null) _panel.SetActive(false);
    }

    public void ShowForUnit(UnitData unitData)
    {
        _currentUnit = unitData;
        _isBookMode = false;
        if (_panel != null) _panel.SetActive(true);
        RefreshUnitView();
    }

    public void ShowRecipeBook()
    {
        _currentUnit = null;
        _isBookMode = true;
        if (_panel != null) _panel.SetActive(true);
        RefreshBookView();
    }

    public void Hide()
    {
        if (_panel != null) _panel.SetActive(false);
    }

    // ==================== 유닛별 뷰 ====================

    private void RefreshUnitView()
    {
        ClearContent();
        if (_currentUnit == null || MergeSystem.Instance == null) return;

        AddLabel($"[ {_currentUnit.displayName} ]  ({GetTierName(_currentUnit.tier)})", Color.white, 16);

        var db = MergeSystem.Instance.Database;
        if (db == null)
        {
            AddLabel("MergeRecipeDatabase가 연결되지 않았습니다.", Color.red, 13);
            return;
        }

        // 1. 이 유닛을 재료로 쓰는 레시피들 (내가 만드는 것)
        var recipesUsingThis = db.FindRecipesUsingUnit(_currentUnit);
        if (recipesUsingThis.Count > 0)
        {
            AddLabel("▼ 이 유닛으로 만들 수 있는 것", new Color(0.5f, 0.8f, 1f), 14);
            foreach (var recipe in recipesUsingThis)
                AddRecipeEntry(recipe);
        }

        // 2. 이 유닛을 결과로 만드는 레시피 (나를 만드는 방법)
        var recipeForThis = db.FindRecipeForResult(_currentUnit);
        if (recipeForThis != null)
        {
            AddLabel("", Color.clear, 4);
            AddLabel("▼ 이 유닛을 만드는 방법", new Color(1f, 0.8f, 0.5f), 14);
            AddRecipeEntry(recipeForThis);
        }

        if (recipesUsingThis.Count == 0 && recipeForThis == null)
        {
            AddLabel("합성과 관련 없는 유닛입니다.", new Color(0.6f, 0.6f, 0.6f), 13);
        }

        // 3. 전설 레시피 (유일 등급인 경우)
        if (_currentUnit.tier == UnitTier.Unique && MergeSystem.Instance.LegendDatabase != null)
        {
            var legendRecipes = MergeSystem.Instance.LegendDatabase.FindRecipesUsingUnit(_currentUnit.unitId);
            if (legendRecipes.Count > 0)
            {
                AddLabel("", Color.clear, 4);
                AddLabel("▼ 전설 훈련 (핵심 재료)", new Color(1f, 0.5f, 0.5f), 14);
                foreach (var lr in legendRecipes)
                    AddLegendRecipeEntry(lr);
            }
        }

        AddLabel("", Color.clear, 4);
        AddButton("전체 훈련 목록 보기", new Color(0.3f, 0.3f, 0.4f), Color.white, ShowRecipeBook);
    }

    /// <summary>
    /// 레시피 한 줄: 재료들 + 결과, 합성 가능하면 버튼으로 즉시 실행.
    /// </summary>
    private void AddRecipeEntry(MergeRecipe recipe)
    {
        bool canCraft = MergeHelper.CanCraft(recipe);

        var lines = new List<string>();

        foreach (var ing in recipe.ingredients)
        {
            if (ing.unit == null) continue;
            int owned = MergeHelper.CountUnit(ing.unit.unitId);

            lines.Add($"{ing.unit.displayName} x{ing.count} (보유:{owned})");
        }

        string ingredientText = string.Join("\n  + ", lines);
        string resultTier = GetTierName(recipe.result.tier);
        string text = $"  {ingredientText}\n  → {recipe.result.displayName} ({resultTier})";

        if (canCraft)
        {
            AddButton(text, new Color(0.1f, 0.3f, 0.15f), new Color(0.3f, 1f, 0.5f),
                () => ExecuteMerge(recipe));
        }
        else
        {
            // 부족한 재료 각각을 클릭 가능하게
            AddLabel(text, new Color(1f, 0.4f, 0.4f), 13);

            foreach (var ing in recipe.ingredients)
            {
                if (ing.unit == null) continue;
                int owned = MergeHelper.CountUnit(ing.unit.unitId);
                if (owned < ing.count)
                {
                    var target = ing.unit;
                    AddButton($"    ▸ {target.displayName} 확인하기",
                        new Color(0.3f, 0.1f, 0.1f), new Color(1f, 0.5f, 0.5f),
                        () => ShowForUnit(target));
                }
            }
        }
    }

    // ==================== 전체 합성표 뷰 ====================

    private void RefreshBookView()
    {
        ClearContent();
        AddLabel("전체 훈련 목록", Color.white, 16);

        if (MergeSystem.Instance == null || MergeSystem.Instance.Database == null)
        {
            AddLabel("MergeRecipeDatabase가 없습니다.", Color.red, 13);
            return;
        }

        var db = MergeSystem.Instance.Database;

        // 결과 유닛의 학원별로 그룹핑
        var byFamily = new Dictionary<UnitFamily, List<MergeRecipe>>();
        foreach (var recipe in db.recipes)
        {
            if (recipe.result == null) continue;
            var fam = recipe.result.family;
            if (!byFamily.ContainsKey(fam)) byFamily[fam] = new List<MergeRecipe>();
            byFamily[fam].Add(recipe);
        }

        foreach (var kvp in byFamily)
        {
            AddLabel($"── {GetFamilyName(kvp.Key)} ──", new Color(0.5f, 0.8f, 1f), 14);

            kvp.Value.Sort((a, b) => a.result.tier.CompareTo(b.result.tier));

            foreach (var recipe in kvp.Value)
                AddRecipeEntry(recipe);
        }

        // 전설
        if (MergeSystem.Instance.LegendDatabase != null &&
            MergeSystem.Instance.LegendDatabase.recipes.Count > 0)
        {
            AddLabel("", Color.clear, 4);
            AddLabel("── ★ 전설 훈련 ──", new Color(1f, 0.5f, 0.5f), 14);
            foreach (var lr in MergeSystem.Instance.LegendDatabase.recipes)
                AddLegendRecipeEntry(lr);
        }

        AddLabel("", Color.clear, 4);
        if (_currentUnit != null)
        {
            var backUnit = _currentUnit;
            AddButton("← 유닛 정보로 돌아가기", new Color(0.2f, 0.2f, 0.3f), Color.white,
                () => ShowForUnit(backUnit));
        }
    }

    // ==================== 전설 합성 ====================

    private void AddLegendRecipeEntry(LegendRecipe recipe)
    {
        bool hasCore1 = MergeHelper.CountUnit(recipe.coreIngredient1.unitId) >= 1;
        bool hasCore2 = MergeHelper.CountUnit(recipe.coreIngredient2.unitId) >= 1;
        var wildcards = recipe.GetAvailableWildcards(FindAnyUnitDatabase());
        bool hasCores = hasCore1 && hasCore2;

        string c1Status = hasCore1 ? "보유" : "부족";
        string c2Status = hasCore2 ? "보유" : "부족";

        string text = $"★ {recipe.result.displayName} (전설)\n" +
                       $"  {recipe.coreIngredient1.displayName}({c1Status}) + " +
                       $"{recipe.coreIngredient2.displayName}({c2Status}) + 아무 에이스";

        if (hasCores && wildcards.Count > 0)
        {
            AddLabel(text, new Color(0.3f, 1f, 0.5f), 13);
            AddLabel("  와일드카드 선택:", new Color(0.8f, 0.8f, 0.5f), 12);

            foreach (var wc in wildcards)
            {
                var wcCapture = wc;
                var recipeCapture = recipe;
                int owned = MergeHelper.CountUnit(wc.unitId);
                string wcText = $"    {wc.displayName} ({GetFamilyName(wc.family)}) 보유:{owned}";

                AddButton(wcText, new Color(0.1f, 0.3f, 0.15f), new Color(0.3f, 1f, 0.5f), () =>
                {
                    ExecuteLegendMerge(recipeCapture, wcCapture);
                });
            }
        }
        else
        {
            Color textColor = new Color(1f, 0.3f, 0.3f);
            AddLabel(text, textColor, 13);

            if (!hasCore1)
            {
                var core1 = recipe.coreIngredient1;
                AddButton($"  ▸ {core1.displayName} 확인", new Color(0.3f, 0.1f, 0.1f), textColor,
                    () => ShowForUnit(core1));
            }
            if (!hasCore2)
            {
                var core2 = recipe.coreIngredient2;
                AddButton($"  ▸ {core2.displayName} 확인", new Color(0.3f, 0.1f, 0.1f), textColor,
                    () => ShowForUnit(core2));
            }
            if (hasCores && wildcards.Count == 0)
            {
                AddLabel("  (와일드카드용 여분 에이스가 없습니다)", new Color(1f, 0.5f, 0.3f), 12);
            }
        }
    }

    private void ExecuteLegendMerge(LegendRecipe recipe, UnitData wildcard)
    {
        bool success = LegendMergeSystem.Execute(recipe, wildcard);
        if (success)
        {
            if (_isBookMode) RefreshBookView();
            else if (_currentUnit != null) RefreshUnitView();
        }
    }

    /// <summary>
    /// LegendRecipe의 와일드카드 탐색용 임시 UnitDatabase 대체.
    /// MergeRecipeDatabase에서 모든 유닛을 수집하여 사용한다.
    /// </summary>
    private UnitDatabase _cachedUnitDb;
    private UnitDatabase FindAnyUnitDatabase()
    {
        if (_cachedUnitDb != null) return _cachedUnitDb;
#if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:UnitDatabase");
        if (guids.Length > 0)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
            _cachedUnitDb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnitDatabase>(path);
        }
#endif
        return _cachedUnitDb;
    }

    // ==================== 합성 실행 ====================

    private void ExecuteMerge(MergeRecipe recipe)
    {
        if (!MergeHelper.CanCraft(recipe))
        {
            Debug.Log("[MergeUI] 재료가 부족합니다.");
            return;
        }

        bool success = MergeSystem.Instance.Execute(recipe);
        if (!success) return;

        if (_isBookMode) RefreshBookView();
        else if (_currentUnit != null) RefreshUnitView();
    }

    // ==================== UI 헬퍼 ====================

    private void ClearContent()
    {
        for (int i = _contentParent.childCount - 1; i >= 0; i--)
            Destroy(_contentParent.GetChild(i).gameObject);
    }

    private void AddLabel(string text, Color color, int fontSize)
    {
        GameObject obj = new GameObject("Label");
        obj.transform.SetParent(_contentParent, false);

        Text label = obj.AddComponent<Text>();
        label.text = text;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAnchor.MiddleLeft;

        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.minHeight = fontSize + 8;
        le.preferredHeight = fontSize + 8;
    }

    private void AddButton(string text, Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick)
    {
        Button btn = Instantiate(_slotButtonPrefab, _contentParent);
        btn.gameObject.SetActive(true);

        Image btnImage = btn.GetComponent<Image>();
        if (btnImage != null) btnImage.color = bgColor;

        Text btnText = btn.GetComponentInChildren<Text>();
        if (btnText != null)
        {
            btnText.text = text;
            btnText.fontSize = 13;
            btnText.color = textColor;
            btnText.alignment = TextAnchor.MiddleLeft;
        }

        LayoutElement le = btn.gameObject.GetComponent<LayoutElement>();
        if (le == null) le = btn.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 50;
        le.preferredHeight = 50;

        btn.onClick.AddListener(onClick);
    }

    private string GetTierName(UnitTier tier) => tier switch
    {
        UnitTier.Normal => "연습생",
        UnitTier.Rare => "정규",
        UnitTier.Epic => "정예",
        UnitTier.Unique => "에이스",
        UnitTier.Legend => "전설",
        _ => tier.ToString()
    };

    private string GetFamilyName(UnitFamily family) => family switch
    {
        UnitFamily.Water => "트리니티",
        UnitFamily.Salt => "백귀야행",
        UnitFamily.Gas => "기타 학원",
        UnitFamily.Acid => "밀레니엄",
        UnitFamily.Metal => "아비도스",
        UnitFamily.Organic => "게헨나",
        _ => family.ToString()
    };
}
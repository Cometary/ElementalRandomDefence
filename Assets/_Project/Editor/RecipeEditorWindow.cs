#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// <summary>
/// MergeRecipeDatabase의 레시피를 표 형태로 편집하는 에디터 창.
/// 각 레시피는 여러 재료(같거나 다른 유닛)를 조합하여 하나의 결과를 만든다.
/// Tools → ChemicalDefense → Recipe Editor
/// </summary>
public class RecipeEditorWindow : EditorWindow
{
    private MergeRecipeDatabase _database;
    private LegendRecipeDatabase _legendDB;
    private Vector2 _scrollPos;
    private string _searchFilter = "";
    private bool _showLegend = true;

    [MenuItem("Tools/ChemicalDefense/Recipe Editor")]
    public static void ShowWindow()
    {
        var window = GetWindow<RecipeEditorWindow>("합성표 편집기");
        window.minSize = new Vector2(750, 450);
        window.LoadDatabases();
    }

    private void LoadDatabases()
    {
        string[] guids = AssetDatabase.FindAssets("t:MergeRecipeDatabase");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            _database = AssetDatabase.LoadAssetAtPath<MergeRecipeDatabase>(path);
        }

        string[] legendGuids = AssetDatabase.FindAssets("t:LegendRecipeDatabase");
        if (legendGuids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(legendGuids[0]);
            _legendDB = AssetDatabase.LoadAssetAtPath<LegendRecipeDatabase>(path);
        }
    }

    private void OnGUI()
    {
        DrawToolbar();

        if (_database == null)
        {
            EditorGUILayout.HelpBox(
                "MergeRecipeDatabase 에셋이 없습니다.\n" +
                "Project 창에서 우클릭 → Create → ChemicalDefense → Merge Recipe Database 로 생성한 뒤 새로고침 하세요.",
                MessageType.Warning);
            return;
        }

        EditorGUILayout.Space(4);

        if (GUILayout.Button("+ 새 레시피 추가", GUILayout.Height(28)))
        {
            _database.recipes.Add(new MergeRecipe());
            EditorUtility.SetDirty(_database);
        }

        EditorGUILayout.Space(4);

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

        int removeIndex = -1;

        for (int i = 0; i < _database.recipes.Count; i++)
        {
            var recipe = _database.recipes[i];
            if (!PassesFilter(recipe)) continue;

            bool shouldRemove = DrawRecipeCard(recipe, i);
            if (shouldRemove) removeIndex = i;
        }

        if (removeIndex >= 0)
        {
            _database.recipes.RemoveAt(removeIndex);
            EditorUtility.SetDirty(_database);
        }

        EditorGUILayout.EndScrollView();

        DrawLegendSection();
        DrawFooter();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("새로고침", EditorStyles.toolbarButton, GUILayout.Width(70)))
            LoadDatabases();

        if (GUILayout.Button("저장", EditorStyles.toolbarButton, GUILayout.Width(60)))
            SaveAll();

        GUILayout.FlexibleSpace();

        GUILayout.Label("검색:", GUILayout.Width(40));
        _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField, GUILayout.Width(150));

        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 레시피 한 개를 카드 형태로 그린다.
    /// 재료 슬롯을 자유롭게 추가/제거할 수 있다.
    /// </summary>
    /// <returns>true면 이 레시피를 삭제해야 함</returns>
    private bool DrawRecipeCard(MergeRecipe recipe, int index)
    {
        bool remove = false;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        // 헤더: 결과 유닛 + 삭제 버튼
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label($"레시피 #{index + 1}", EditorStyles.boldLabel, GUILayout.Width(80));

        GUILayout.Label("결과:", GUILayout.Width(40));
        var newResult = (UnitData)EditorGUILayout.ObjectField(
            recipe.result, typeof(UnitData), false, GUILayout.Width(200));
        if (newResult != recipe.result)
        {
            recipe.result = newResult;
            EditorUtility.SetDirty(_database);
        }

        if (recipe.result != null)
            GUILayout.Label($"{recipe.result.displayName} [{GetTierName(recipe.result.tier)}]", EditorStyles.boldLabel, GUILayout.Width(170));

        GUILayout.FlexibleSpace();

        GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
        if (GUILayout.Button("레시피 삭제", GUILayout.Width(90)))
            remove = true;
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndHorizontal();

        // 재료 목록
        EditorGUILayout.Space(2);
        int removeIngredientIndex = -1;

        for (int i = 0; i < recipe.ingredients.Count; i++)
        {
            var ing = recipe.ingredients[i];
            EditorGUILayout.BeginHorizontal();

            GUILayout.Space(20);
            GUILayout.Label(i == 0 ? "재료:" : "    +", GUILayout.Width(40));

            var newUnit = (UnitData)EditorGUILayout.ObjectField(
                ing.unit, typeof(UnitData), false, GUILayout.Width(180));
            if (newUnit != ing.unit)
            {
                ing.unit = newUnit;
                EditorUtility.SetDirty(_database);
            }

            GUILayout.Label("x", GUILayout.Width(12));

            EditorGUI.BeginChangeCheck();
            int newCount = EditorGUILayout.IntField(ing.count, GUILayout.Width(40));
            if (EditorGUI.EndChangeCheck())
            {
                ing.count = Mathf.Max(1, newCount);
                EditorUtility.SetDirty(_database);
            }

            if (ing.unit != null)
            {
                int owned = Application.isPlaying ? MergeHelper.CountUnit(ing.unit.unitId) : 0;
                string ownedText = Application.isPlaying ? $"(보유: {owned})" : "";
                GUILayout.Label($"{ing.unit.displayName} [{GetTierName(ing.unit.tier)}] {ownedText}", GUILayout.Width(200));
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("－", GUILayout.Width(24)))
                removeIngredientIndex = i;

            EditorGUILayout.EndHorizontal();
        }

        if (removeIngredientIndex >= 0)
        {
            recipe.ingredients.RemoveAt(removeIngredientIndex);
            EditorUtility.SetDirty(_database);
        }

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(20);
        if (GUILayout.Button("+ 재료 추가", GUILayout.Width(100)))
        {
            recipe.ingredients.Add(new MergeRecipe.Ingredient());
            EditorUtility.SetDirty(_database);
        }
        EditorGUILayout.EndHorizontal();

        // 미리보기 설명
        EditorGUILayout.Space(2);
        EditorGUILayout.LabelField("  → " + recipe.GetDescription(), EditorStyles.miniLabel);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4);

        return remove;
    }

    /// <summary>
    /// 전설 합성 레시피 편집 섹션 (핵심 재료 2종 + 아무 에이스 구조는 유지).
    /// </summary>
    private void DrawLegendSection()
    {
        EditorGUILayout.Space(6);
        _showLegend = EditorGUILayout.Foldout(_showLegend, "⚡ 전설 합성 레시피", true);
        if (!_showLegend) return;

        if (_legendDB == null)
        {
            EditorGUILayout.HelpBox("LegendRecipeDatabase 에셋을 찾을 수 없습니다.", MessageType.Warning);
            return;
        }

        foreach (var recipe in _legendDB.recipes)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            var newResult = (UnitData)EditorGUILayout.ObjectField(
                "결과", recipe.result, typeof(UnitData), false, GUILayout.Width(220));
            if (newResult != recipe.result)
            {
                recipe.result = newResult;
                EditorUtility.SetDirty(_legendDB);
            }

            GUILayout.Label("=", GUILayout.Width(15));

            var newCore1 = (UnitData)EditorGUILayout.ObjectField(
                recipe.coreIngredient1, typeof(UnitData), false, GUILayout.Width(150));
            if (newCore1 != recipe.coreIngredient1)
            {
                recipe.coreIngredient1 = newCore1;
                EditorUtility.SetDirty(_legendDB);
            }

            GUILayout.Label("+", GUILayout.Width(15));

            var newCore2 = (UnitData)EditorGUILayout.ObjectField(
                recipe.coreIngredient2, typeof(UnitData), false, GUILayout.Width(150));
            if (newCore2 != recipe.coreIngredient2)
            {
                recipe.coreIngredient2 = newCore2;
                EditorUtility.SetDirty(_legendDB);
            }

            GUILayout.Label("+ 아무 에이스", GUILayout.Width(90));

            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawFooter()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "· [+ 새 레시피 추가]로 레시피를 만들고, [+ 재료 추가]로 재료 슬롯을 늘리세요.\n" +
            "· 재료는 서로 다른 유닛을 자유롭게 조합할 수 있습니다. (예: H2 x2 + O2 x1 → H2O)\n" +
            "· 기존처럼 같은 유닛 3개로 만들려면 재료를 1개만 넣고 개수를 3으로 하면 됩니다.\n" +
            "· 수정 후 반드시 [저장] 버튼을 눌러주세요.",
            MessageType.Info);
    }

    private bool PassesFilter(MergeRecipe recipe)
    {
        if (string.IsNullOrEmpty(_searchFilter)) return true;

        if (recipe.result != null && recipe.result.displayName.Contains(_searchFilter))
            return true;

        foreach (var ing in recipe.ingredients)
        {
            if (ing.unit != null && ing.unit.displayName.Contains(_searchFilter))
                return true;
        }
        return false;
    }

    private void SaveAll()
    {
        if (_database != null) EditorUtility.SetDirty(_database);
        if (_legendDB != null) EditorUtility.SetDirty(_legendDB);

        AssetDatabase.SaveAssets();
        Debug.Log("[합성표 편집기] 저장 완료!");
    }

    private string GetTierName(UnitTier t) => t switch
    {
        UnitTier.Normal => "연습생",
        UnitTier.Rare => "정규",
        UnitTier.Epic => "정예",
        UnitTier.Unique => "에이스",
        UnitTier.Legend => "전설",
        _ => t.ToString()
    };
}
#endif
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// <summary>
/// 모든 UnitData 에셋의 프리팹을 한 화면에서 할당하는 에디터 창.
/// Tools → ChemicalDefense → Prefab Linker 메뉴로 열기.
/// </summary>
public class PrefabLinker : EditorWindow
{
    private List<UnitData> _unitDataList = new();
    private Vector2 _scrollPos;

    [MenuItem("Tools/ChemicalDefense/Prefab Linker")]
    public static void ShowWindow()
    {
        var window = GetWindow<PrefabLinker>("프리팹 연결");
        window.minSize = new Vector2(500, 400);
        window.LoadUnitData();
    }

    private void LoadUnitData()
    {
        _unitDataList.Clear();
        string[] guids = AssetDatabase.FindAssets("t:UnitData", new[] { "Assets/_Project/Data/UnitData" });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var data = AssetDatabase.LoadAssetAtPath<UnitData>(path);
            if (data != null)
                _unitDataList.Add(data);
        }

        // 등급 → 이름 순 정렬
        _unitDataList.Sort((a, b) =>
        {
            int tierCompare = a.tier.CompareTo(b.tier);
            if (tierCompare != 0) return tierCompare;
            return string.Compare(a.displayName, b.displayName);
        });
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("새로고침", GUILayout.Width(80)))
            LoadUnitData();
        if (GUILayout.Button("모두 저장", GUILayout.Width(80)))
            SaveAll();
        if (GUILayout.Button("자동 매칭", GUILayout.Width(80)))
            AutoMatch();

        EditorGUILayout.LabelField($"총 {_unitDataList.Count}종", EditorStyles.boldLabel);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

        UnitTier currentTier = (UnitTier)(-1);

        foreach (var data in _unitDataList)
        {
            // 등급별 헤더
            if (data.tier != currentTier)
            {
                currentTier = data.tier;
                EditorGUILayout.Space(8);
                string tierName = currentTier switch
                {
                    UnitTier.Normal => "연습생",
                    UnitTier.Rare => "정규",
                    UnitTier.Epic => "정예",
                    UnitTier.Unique => "에이스",
                    UnitTier.Legend => "전설",
                    _ => currentTier.ToString()
                };
                EditorGUILayout.LabelField($"── {tierName} ──", EditorStyles.boldLabel);
            }

            EditorGUILayout.BeginHorizontal();

            // 유닛 이름 (읽기 전용)
            EditorGUILayout.LabelField(data.displayName, GUILayout.Width(120));

            // 학원 표시
            string family = data.family switch
            {
                UnitFamily.Metal => "아비도스",
                UnitFamily.Salt => "백귀야행",
                UnitFamily.Water => "트리니티",
                UnitFamily.Organic => "게헨나",
                UnitFamily.Acid => "밀레니엄",
                UnitFamily.Gas => "기타",
                _ => "?"
            };
            EditorGUILayout.LabelField(family, GUILayout.Width(70));

            // 프리팹 필드 (드래그로 할당)
            var newPrefab = (GameObject)EditorGUILayout.ObjectField(
                data.unitPrefab, typeof(GameObject), false);

            if (newPrefab != data.unitPrefab)
            {
                data.unitPrefab = newPrefab;
                EditorUtility.SetDirty(data);
            }

            // 상태 표시
            if (data.unitPrefab != null)
                EditorGUILayout.LabelField("✓", GUILayout.Width(20));
            else
                EditorGUILayout.LabelField("✗", GUILayout.Width(20));

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    /// <summary>
    /// 프리팹 이름에 유닛 displayName이 포함되어 있으면 자동 매칭한다.
    /// </summary>
    private void AutoMatch()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Units" });
        var prefabs = new List<(string name, GameObject obj)>();

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (obj != null)
                prefabs.Add((obj.name.ToLower(), obj));
        }

        int matched = 0;
        foreach (var data in _unitDataList)
        {
            if (data.unitPrefab != null) continue; // 이미 할당된 건 건너뛰기

            string searchName = data.displayName.ToLower();

            foreach (var (prefabName, prefabObj) in prefabs)
            {
                if (prefabName.Contains(searchName) || searchName.Contains(prefabName))
                {
                    data.unitPrefab = prefabObj;
                    EditorUtility.SetDirty(data);
                    matched++;
                    break;
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[PrefabLinker] 자동 매칭 완료: {matched}개 연결");
    }

    private void SaveAll()
    {
        foreach (var data in _unitDataList)
            EditorUtility.SetDirty(data);

        AssetDatabase.SaveAssets();
        Debug.Log("[PrefabLinker] 모든 변경사항 저장 완료!");
    }
}
#endif
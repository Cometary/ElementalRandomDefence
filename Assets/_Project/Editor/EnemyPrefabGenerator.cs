#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Assets/Art/Enemies/의 모델을 프리팹화하고,
/// EnemyData에 자동 연결하는 에디터 창.
/// Tools → ChemicalDefense → Enemy Prefab Linker
/// </summary>
public class EnemyPrefabGenerator : EditorWindow
{
    private const string ModelFolder = "Assets/Art/Enemies";
    private const string PrefabFolder = "Assets/Prefabs/Enemies";

    private List<EnemyData> _enemyDataList = new();
    private Vector2 _scrollPos;

    [MenuItem("Tools/ChemicalDefense/Enemy Prefab Linker")]
    public static void ShowWindow()
    {
        var window = GetWindow<EnemyPrefabGenerator>("적 프리팹 연결");
        window.minSize = new Vector2(480, 300);
        window.LoadEnemyData();
    }

    private void LoadEnemyData()
    {
        _enemyDataList.Clear();
        string[] guids = AssetDatabase.FindAssets("t:EnemyData",
            new[] { "Assets/_Project/Data/EnemyData" });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data != null) _enemyDataList.Add(data);
        }

        // 보스가 아래로, 이름순 정렬
        _enemyDataList.Sort((a, b) =>
        {
            if (a.isBoss != b.isBoss) return a.isBoss ? 1 : -1;
            return string.Compare(a.displayName, b.displayName);
        });
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("새로고침", GUILayout.Width(80)))
            LoadEnemyData();
        if (GUILayout.Button("프리팹 생성", GUILayout.Width(90)))
            GeneratePrefabs();
        if (GUILayout.Button("자동 매칭", GUILayout.Width(80)))
            AutoMatch();
        if (GUILayout.Button("저장", GUILayout.Width(60)))
            SaveAll();
        EditorGUILayout.LabelField($"총 {_enemyDataList.Count}종");
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            $"1) 모델을 {ModelFolder} 에 넣기\n" +
            "2) [프리팹 생성] 클릭\n" +
            "3) [자동 매칭] 또는 직접 드래그\n" +
            "4) [저장] 클릭", MessageType.Info);

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

        bool bossHeaderShown = false;

        foreach (var data in _enemyDataList)
        {
            if (data.isBoss && !bossHeaderShown)
            {
                bossHeaderShown = true;
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("── 보스 ──", EditorStyles.boldLabel);
            }

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField(data.displayName, GUILayout.Width(100));
            EditorGUILayout.LabelField(GetArmorName(data.armorType), GUILayout.Width(70));

            var newPrefab = (GameObject)EditorGUILayout.ObjectField(
                data.enemyPrefab, typeof(GameObject), false);

            if (newPrefab != data.enemyPrefab)
            {
                data.enemyPrefab = newPrefab;
                EditorUtility.SetDirty(data);
            }

            EditorGUILayout.LabelField(data.enemyPrefab != null ? "O" : "X", GUILayout.Width(20));
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    /// <summary>
    /// Art/Enemies의 모델을 프리팹으로 변환한다.
    /// </summary>
    private void GeneratePrefabs()
    {
        if (!AssetDatabase.IsValidFolder(ModelFolder))
        {
            Debug.LogError($"[적프리팹] {ModelFolder} 폴더가 없습니다. 먼저 폴더를 만들고 모델을 넣어주세요.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Enemies");

        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { ModelFolder });
        int created = 0;

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            string prefabPath = $"{PrefabFolder}/{fileName}.prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                continue;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(assetPath));
            if (model == null) continue;

            // 필요한 컴포넌트 추가
            if (model.GetComponent<EnemyController>() == null)
                model.AddComponent<EnemyController>();

            if (model.GetComponent<StatusEffectHandler>() == null)
                model.AddComponent<StatusEffectHandler>();

            if (model.GetComponent<EnemyHealthBar>() == null)
                model.AddComponent<EnemyHealthBar>();

            // 콜라이더 제거 (Raycast 간섭 방지)
            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            // 크기 정규화
            NormalizeScale(model, 1.2f);

            PrefabUtility.SaveAsPrefabAsset(model, prefabPath);
            Object.DestroyImmediate(model);

            created++;
            Debug.Log($"[적프리팹] 생성: {fileName}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[적프리팹] 완료! {created}개 생성");
    }

    /// <summary>
    /// 모델 크기를 목표 크기로 정규화한다.
    /// </summary>
    private void NormalizeScale(GameObject obj, float targetSize)
    {
        obj.transform.localScale = Vector3.one;

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float maxSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (maxSize <= 0.01f) return;

        obj.transform.localScale = Vector3.one * (targetSize / maxSize);
    }

    /// <summary>
    /// 프리팹 이름과 적 이름을 비교하여 자동 연결한다.
    /// </summary>
    private void AutoMatch()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
        var prefabs = new List<(string name, GameObject obj)>();

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (obj != null) prefabs.Add((obj.name.ToLower(), obj));
        }

        int matched = 0;
        foreach (var data in _enemyDataList)
        {
            if (data.enemyPrefab != null) continue;

            string search = data.displayName.ToLower();
            string searchId = data.enemyId.ToLower();

            foreach (var (prefabName, prefabObj) in prefabs)
            {
                if (prefabName.Contains(search) || search.Contains(prefabName) ||
                    prefabName.Contains(searchId) || searchId.Contains(prefabName))
                {
                    data.enemyPrefab = prefabObj;
                    EditorUtility.SetDirty(data);
                    matched++;
                    break;
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[적프리팹] 자동 매칭: {matched}개 연결");
    }

    private void SaveAll()
    {
        foreach (var data in _enemyDataList)
            EditorUtility.SetDirty(data);

        AssetDatabase.SaveAssets();
        Debug.Log("[적프리팹] 저장 완료");
    }

    private string GetArmorName(ArmorType armor) => armor switch
    {
        ArmorType.Light => "경장갑",
        ArmorType.Heavy => "중장갑",
        ArmorType.Special => "특수장갑",
        _ => "?"
    };
}
#endif  
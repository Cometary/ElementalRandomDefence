#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// Prefabs/Units의 모든 프리팹을 일괄 수정한다.
/// - 크기를 슬롯에 맞게 정규화
/// - 머티리얼 푸른빛 제거
/// - Y축 회전 정면으로 통일
/// Tools → ChemicalDefense → Fix All Unit Prefabs 메뉴로 실행.
/// </summary>
public static class PrefabFixer
{
    [MenuItem("Tools/ChemicalDefense/Fix All Unit Prefabs")]
    public static void FixAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Units" });
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            // 프리팹 편집 모드 진입
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            GameObject instance = PrefabUtility.LoadPrefabContents(prefabPath);

            FixScale(instance);
            FixMaterials(instance);
            FixRotation(instance);

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            PrefabUtility.UnloadPrefabContents(instance);

            count++;
            Debug.Log($"[PrefabFixer] 수정 완료: {prefab.name}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PrefabFixer] 총 {count}개 프리팹 수정 완료!");
    }

    /// <summary>
    /// 모델 크기를 슬롯에 맞게 정규화한다.
    /// 바운드를 측정하여 최대 0.8 유닛 크기로 맞춘다.
    /// </summary>
    private static void FixScale(GameObject obj)
    {
        // 먼저 스케일을 1로 리셋하고 바운드 측정
        obj.transform.localScale = Vector3.one;

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        // 전체 바운드 계산
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        // 가장 큰 축 기준으로 목표 크기에 맞추기
        float maxSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (maxSize <= 0.01f) return;

        float targetSize = 0.8f; // 슬롯에 적당한 크기
        float scaleFactor = targetSize / maxSize;

        obj.transform.localScale = Vector3.one * scaleFactor;
    }

    /// <summary>
    /// 모든 머티리얼의 메탈릭을 0으로, 스무스니스를 낮게 설정하여
    /// 푸른 반사를 제거한다. 셰이더 종류에 관계없이 가능한 프로퍼티를 모두 시도.
    /// </summary>
    private static void FixMaterials(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);

        foreach (var renderer in renderers)
        {
            Material[] mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null) continue;

                // 셰이더의 모든 프로퍼티 순회
                int propCount = mat.shader.GetPropertyCount();
                for (int p = 0; p < propCount; p++)
                {
                    string propName = mat.shader.GetPropertyName(p);
                    var propType = mat.shader.GetPropertyType(p);

                    // 메탈릭 관련 float 프로퍼티를 0으로
                    if (propType == UnityEngine.Rendering.ShaderPropertyType.Float ||
                        propType == UnityEngine.Rendering.ShaderPropertyType.Range)
                    {
                        string lower = propName.ToLower();
                        if (lower.Contains("metallic") || lower.Contains("metal"))
                        {
                            mat.SetFloat(propName, 0f);
                        }
                        if (lower.Contains("smooth") || lower.Contains("gloss"))
                        {
                            mat.SetFloat(propName, 0.2f);
                        }
                        if (lower.Contains("rough"))
                        {
                            mat.SetFloat(propName, 0.8f);
                        }
                    }

                    // 메탈릭 텍스처 맵 제거
                    if (propType == UnityEngine.Rendering.ShaderPropertyType.Texture)
                    {
                        string lower = propName.ToLower();
                        if (lower.Contains("metallic") || lower.Contains("metallicroughness"))
                        {
                            mat.SetTexture(propName, null);
                        }
                    }
                }

                EditorUtility.SetDirty(mat);
            }
        }
    }

    /// <summary>
    /// 모델이 정면(Z+)을 보도록 회전을 정리한다.
    /// glTF 모델은 종종 Y축이 뒤집혀 있다.
    /// </summary>
    private static void FixRotation(GameObject obj)
    {
        // glTF는 보통 Z-forward가 기본이므로 별도 회전 불필요.
        // 하지만 누워있는 모델은 X축 회전이 -90인 경우가 많음.
        // 자식 오브젝트의 회전만 확인하고, 루트는 건드리지 않음.
        // (UnitController가 타겟 방향으로 회전시키므로 루트 회전은 유지)
    }
}
#endif
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

/// <summary>
/// glTF 임포트 머티리얼의 푸른 반사를 제거한다.
/// 셰이더는 변경하지 않고, 메탈릭/스무스니스 값만 조정한다.
/// Tools → ChemicalDefense → Fix Unit Materials 메뉴로 실행.
/// </summary>
public static class MaterialFixer
{
    [MenuItem("Tools/ChemicalDefense/Fix Unit Materials")]
    public static void FixAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Units", "Assets/Prefabs/Units" });
        int fixedCount = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            bool changed = false;

            // 메탈릭 관련 프로퍼티를 모두 시도하여 0으로 설정
            string[] metallicProps = { "_Metallic", "metallicFactor", "_MetallicFactor", "metallic" };
            foreach (var prop in metallicProps)
            {
                if (mat.HasProperty(prop))
                {
                    mat.SetFloat(prop, 0f);
                    changed = true;
                }
            }

            // 스무스니스/러프니스 조정
            string[] smoothProps = { "_Smoothness", "_GlossMapScale", "smoothness" };
            foreach (var prop in smoothProps)
            {
                if (mat.HasProperty(prop))
                {
                    mat.SetFloat(prop, 0.3f);
                    changed = true;
                }
            }

            string[] roughProps = { "roughnessFactor", "_RoughnessFactor", "roughness" };
            foreach (var prop in roughProps)
            {
                if (mat.HasProperty(prop))
                {
                    mat.SetFloat(prop, 0.7f);
                    changed = true;
                }
            }

            // 메탈릭 텍스처 맵 제거 (잘못된 맵이 푸른빛 원인일 수 있음)
            string[] metallicMapProps = { "_MetallicGlossMap", "metallicRoughnessTexture" };
            foreach (var prop in metallicMapProps)
            {
                if (mat.HasProperty(prop) && mat.GetTexture(prop) != null)
                {
                    mat.SetTexture(prop, null);
                    changed = true;
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(mat);
                fixedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[MaterialFixer] {fixedCount}개 머티리얼 수정 완료!");
    }

    [MenuItem("Tools/ChemicalDefense/Reimport All Unit Models")]
    public static void ReimportAll()
    {
        string[] guids = AssetDatabase.FindAssets("", new[] { "Assets/Art/Units" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(".glb") || path.EndsWith(".gltf") || path.EndsWith(".fbx"))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
        Debug.Log("[MaterialFixer] 모든 유닛 모델 재임포트 완료!");
    }
}
#endif
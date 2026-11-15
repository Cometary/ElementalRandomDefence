#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// glTF 셰이더를 사용하는 머티리얼을 URP Lit으로 변환한다.
/// 베이스 컬러 텍스처를 보존하고 메탈릭을 완전히 제거한다.
/// Tools → ChemicalDefense → Fix Blue Materials 메뉴로 실행.
/// </summary>
public static class BlueMaterialFixer
{
    [MenuItem("Tools/ChemicalDefense/Fix Blue Materials")]
    public static void FixAll()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            Debug.LogError("[BlueFix] URP Lit 셰이더를 찾을 수 없습니다.");
            return;
        }

        // Art/Units와 Prefabs/Units 양쪽 모두 스캔
        string[] guids = AssetDatabase.FindAssets("t:Material",
            new[] { "Assets/Art/Units", "Assets/Prefabs/Units" });

        int fixedCount = 0;
        var processed = new HashSet<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (processed.Contains(path)) continue;
            processed.Add(path);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            // 이미 URP Lit이면 메탈릭만 확인
            if (mat.shader == urpLit)
            {
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.3f);
                mat.SetTexture("_MetallicGlossMap", null);
                EditorUtility.SetDirty(mat);
                continue;
            }

            // glTF 관련 셰이더인지 확인
            string shaderName = mat.shader.name.ToLower();
            if (!shaderName.Contains("gltf") && !shaderName.Contains("pbr"))
                continue;

            // === 기존 텍스처/색상 백업 ===
            Texture baseColorTex = FindTexture(mat,
                "baseColorTexture", "_BaseMap", "_MainTex", "base_color_texture");
            Color baseColor = FindColor(mat,
                "baseColorFactor", "_BaseColor", "_Color", "base_color_factor");
            Texture normalTex = FindTexture(mat,
                "normalTexture", "_BumpMap", "normal_texture");
            Texture emissiveTex = FindTexture(mat,
                "emissiveTexture", "_EmissionMap", "emissive_texture");
            Color emissiveColor = FindColor(mat,
                "emissiveFactor", "_EmissionColor", "emissive_factor");
            Texture occlusionTex = FindTexture(mat,
                "occlusionTexture", "_OcclusionMap", "occlusion_texture");

            // === 셰이더 교체 ===
            mat.shader = urpLit;

            // === 텍스처/색상 복원 ===
            if (baseColorTex != null)
                mat.SetTexture("_BaseMap", baseColorTex);

            if (baseColor != default)
                mat.SetColor("_BaseColor", baseColor);
            else
                mat.SetColor("_BaseColor", Color.white);

            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (emissiveTex != null)
            {
                mat.SetTexture("_EmissionMap", emissiveTex);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissiveColor != default ? emissiveColor : Color.black);
            }

            if (occlusionTex != null)
                mat.SetTexture("_OcclusionMap", occlusionTex);

            // === 메탈릭 완전 제거 ===
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.3f);
            mat.SetTexture("_MetallicGlossMap", null);

            // === 렌더링 설정 ===
            mat.SetFloat("_Surface", 0); // Opaque
            mat.renderQueue = -1; // 기본값

            EditorUtility.SetDirty(mat);
            fixedCount++;
            Debug.Log($"[BlueFix] 변환 완료: {path} (텍스처: {(baseColorTex != null ? "보존" : "없음")})");
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[BlueFix] 총 {fixedCount}개 머티리얼 변환 완료!");
    }

    /// <summary>
    /// 여러 프로퍼티 이름을 시도하여 텍스처를 찾는다.
    /// </summary>
    private static Texture FindTexture(Material mat, params string[] names)
    {
        foreach (string name in names)
        {
            if (mat.HasProperty(name))
            {
                Texture tex = mat.GetTexture(name);
                if (tex != null) return tex;
            }
        }
        return null;
    }

    /// <summary>
    /// 여러 프로퍼티 이름을 시도하여 색상을 찾는다.
    /// </summary>
    private static Color FindColor(Material mat, params string[] names)
    {
        foreach (string name in names)
        {
            if (mat.HasProperty(name))
                return mat.GetColor(name);
        }
        return default;
    }
}
#endif
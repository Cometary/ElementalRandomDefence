#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 밸런스 수치를 에셋과 씬 오브젝트에 한 번에 적용한다.
/// Tools → ChemicalDefense → Apply Balance Preset
/// 적용 결과는 Console에 "항목: 이전값 → 새값" 형태로 출력된다.
/// 적용 후에는 씬을 저장(Cmd+S)해야 씬 오브젝트 값이 남는다.
/// </summary>
public static class BalancePreset
{
    // 적 기본 체력/킬 골드 (enemyId → 체력, 골드)
    private static readonly Dictionary<string, (float hp, int gold)> EnemyValues = new()
    {
        { "enemy_slime",       (40f,   3) },
        { "enemy_golem",       (100f,  5) },
        { "enemy_specter",     (60f,   4) },
        { "enemy_boss_drake",  (480f,  12) },
        { "enemy_boss_dragon", (800f,  18) },
        { "enemy_boss_hydra",  (1200f, 24) },
    };

    // 지속 피해 틱 값 (statusType → 초당 피해). 스택 비례가 없으므로 작게 유지한다.
    private static readonly Dictionary<StatusType, float> TickValues = new()
    {
        { StatusType.Poison, 0.5f },
        { StatusType.Burn,   0.75f },
    };

    [MenuItem("Tools/ChemicalDefense/Apply Balance Preset")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("밸런스 프리셋", "플레이 중에는 적용할 수 없습니다. 플레이를 끄고 다시 실행하세요.", "확인");
            return;
        }

        bool ok = EditorUtility.DisplayDialog(
            "밸런스 프리셋 적용",
            "시작 골드, 소환 비용, 칸 확장 비용, 웨이브 수치, 적 체력/골드를 권장값으로 바꿉니다.\n" +
            "바뀐 내용은 Console에 이전값 → 새값으로 표시됩니다.\n\n계속할까요?",
            "적용", "취소");
        if (!ok) return;

        var log = new List<string>();
        ApplyAssets(log);
        ApplySceneObjects(log);

        AssetDatabase.SaveAssets();
        Debug.Log("[BalancePreset] 적용 결과 (씬은 저장해야 반영이 남습니다)\n" + string.Join("\n", log));
    }

    // ==================== 에셋 ====================

    private static void ApplyAssets(List<string> log)
    {
        // 웨이브 스케일링
        var scaling = FindAsset<WaveScalingConfig>();
        if (scaling != null)
        {
            scaling.hpGrowthPerWave        = Set(log, "체력 성장/웨이브", scaling.hpGrowthPerWave, 1.055f);
            scaling.hpBonusPerTenWaves     = Set(log, "체력 10웨이브 단위 배율", scaling.hpBonusPerTenWaves, 1.3f);
            scaling.defensePerWave         = Set(log, "방어력/웨이브", scaling.defensePerWave, 0.25f);
            scaling.defenseBonusPerTenWaves = Set(log, "방어력 10웨이브 단위 가산", scaling.defenseBonusPerTenWaves, 2f);
            scaling.goldGrowthPerWave      = Set(log, "킬골드 성장/웨이브", scaling.goldGrowthPerWave, 1.03f);
            scaling.goldBonusPerTenWaves   = Set(log, "킬골드 10웨이브 단위 배율", scaling.goldBonusPerTenWaves, 1.1f);
            scaling.clearBonusGold         = Mathf.RoundToInt(Set(log, "웨이브 클리어 보너스", scaling.clearBonusGold, 20f));
            scaling.clearBonusGrowth       = Set(log, "클리어 보너스 성장/웨이브", scaling.clearBonusGrowth, 1.02f);
            EditorUtility.SetDirty(scaling);
        }
        else
        {
            log.Add("[건너뜀] WaveScalingConfig 에셋을 찾지 못했습니다.");
        }

        // 소환 비용
        var unitDb = FindAsset<UnitDatabase>();
        if (unitDb != null)
        {
            unitDb.summonCost = Mathf.RoundToInt(Set(log, "소환 비용", unitDb.summonCost, 10f));
            EditorUtility.SetDirty(unitDb);
        }
        else
        {
            log.Add("[건너뜀] UnitDatabase 에셋을 찾지 못했습니다.");
        }

        // 적 기본 체력 / 킬 골드
        string[] guids = AssetDatabase.FindAssets("t:EnemyData");
        int matched = 0;
        foreach (string guid in guids)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));
            if (enemy == null || !EnemyValues.TryGetValue(enemy.enemyId, out var v)) continue;

            enemy.maxHp = Set(log, $"{enemy.displayName} 체력", enemy.maxHp, v.hp);
            enemy.goldReward = Mathf.RoundToInt(Set(log, $"{enemy.displayName} 킬골드", enemy.goldReward, v.gold));
            EditorUtility.SetDirty(enemy);
            matched++;
        }
        if (matched != EnemyValues.Count)
            log.Add($"[확인 필요] 적 에셋 {matched}/{EnemyValues.Count}개만 찾았습니다.");

        // 상태이상: 제압/화상 틱 피해
        int statusMatched = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:StatusEffectData"))
        {
            var status = AssetDatabase.LoadAssetAtPath<StatusEffectData>(AssetDatabase.GUIDToAssetPath(guid));
            if (status == null || !TickValues.TryGetValue(status.statusType, out float tick)) continue;

            status.damagePerTick = Set(log, $"{status.displayName} 틱 피해", status.damagePerTick, tick);
            EditorUtility.SetDirty(status);
            statusMatched++;
        }
        if (statusMatched != TickValues.Count)
            log.Add($"[확인 필요] 제압/화상 에셋 {statusMatched}/{TickValues.Count}개만 찾았습니다.");
    }

    // ==================== 씬 오브젝트 ====================

    private static void ApplySceneObjects(List<string> log)
    {
        SetSerialized(Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include),
            "_startGold", 50f, "시작 골드", log);

        var expansion = Object.FindFirstObjectByType<GridExpansionManager>(FindObjectsInactive.Include);
        SetSerialized(expansion, "_baseCost", 10f, "칸 확장 시작 비용", log);
        SetSerialized(expansion, "_costMultiplier", 1.12f, "칸 확장 비용 배율", log);

        // 세력 강화: 효과는 비율 방식, 비용은 25G에서 시작해 레벨마다 15%씩
        var upgrade = Object.FindFirstObjectByType<SchoolUpgradeManager>(FindObjectsInactive.Include);
        SetSerialized(upgrade, "_baseCost", 25f, "세력 강화 시작 비용", log);
        SetSerialized(upgrade, "_costMultiplier", 1.15f, "세력 강화 비용 배율", log);
        SetSerialized(upgrade, "_damagePercentPerLevel", 0.08f, "세력 강화 공격력 증가율/레벨", log);
        SetSerialized(upgrade, "_attackSpeedPercentPerLevel", 0.04f, "세력 강화 공속 증가율/레벨", log);
        SetSerialized(upgrade, "_statusChancePerLevel", 0.03f, "세력 강화 특수효과 확률/레벨", log);
    }

    /// <summary>
    /// 씬 오브젝트의 private [SerializeField] 값을 SerializedObject로 바꾼다.
    /// </summary>
    private static void SetSerialized(Object target, string field, float value, string label, List<string> log)
    {
        if (target == null)
        {
            log.Add($"[건너뜀] {label}: 열려 있는 씬에서 오브젝트를 찾지 못했습니다.");
            return;
        }

        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null)
        {
            log.Add($"[건너뜀] {label}: 필드({field})를 찾지 못했습니다.");
            return;
        }

        string oldText;
        if (prop.propertyType == SerializedPropertyType.Integer)
        {
            oldText = prop.intValue.ToString();
            prop.intValue = Mathf.RoundToInt(value);
        }
        else if (prop.propertyType == SerializedPropertyType.Float)
        {
            oldText = prop.floatValue.ToString("0.###");
            prop.floatValue = value;
        }
        else
        {
            log.Add($"[건너뜀] {label}: 숫자 필드가 아닙니다.");
            return;
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);

        if (target is Component component)
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);

        log.Add($"{label}: {oldText} → {value:0.###}");
    }

    // ==================== 도우미 ====================

    private static float Set(List<string> log, string label, float current, float target)
    {
        log.Add($"{label}: {current:0.###} → {target:0.###}");
        return target;
    }

    private static T FindAsset<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
        if (guids.Length == 0) return null;
        return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }
}
#endif
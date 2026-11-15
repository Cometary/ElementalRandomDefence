#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// 유닛 50종, 적 8종, 웨이브 20개, 상태이상 5종, 촉매 6종을 일괄 생성한다.
/// Tools → ChemicalDefense 메뉴에서 실행.
/// </summary>
public static class ContentGenerator
{
    [MenuItem("Tools/ChemicalDefense/Generate All Content")]
    public static void GenerateAll()
    {
        CreateFolders();
        MigrateAssetNames();
        var se = CreateStatusEffects();
        var units = CreateAllUnits(se);
        LinkMergeChains(units);
        CreateMergeRecipeDatabase(units);
        CreateAllEnemies();
        UpdateUnitDatabase(units);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ContentGen] 전체 콘텐츠 생성 완료! (유닛 50종)");
    }

    [MenuItem("Tools/ChemicalDefense/Delete All Generated Content")]
    public static void DeleteAll()
    {
        string[] folders = { "UnitData", "EnemyData", "StatusEffectData" };
        foreach (var f in folders)
        {
            string p = $"Assets/_Project/Data/{f}";
            if (AssetDatabase.IsValidFolder(p)) AssetDatabase.DeleteAsset(p);
        }
        AssetDatabase.Refresh();
        Debug.Log("[ContentGen] 모든 생성 콘텐츠 삭제 완료!");
    }

    static void CreateFolders()
    {
        string[] folders = { "UnitData", "EnemyData", "StatusEffectData" };
        foreach (var f in folders) EnsureFolder($"Assets/_Project/Data/{f}");
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    // ==================== 상태이상 ====================
    static Dictionary<StatusType, StatusEffectData> CreateStatusEffects()
    {
        var d = new Dictionary<StatusType, StatusEffectData>();

        // 상성 관여 3종
        d[StatusType.Poison] = MakeSE("se_poison", "제압", StatusType.Poison, 3, 30, 1, 0.5f, 0, 0, 0, 0, true, false);
        d[StatusType.Burn] = MakeSE("se_burn", "화상", StatusType.Burn, 3, 20, 1, 0.75f, 0, 0, 0, 0, true, false);
        d[StatusType.Corrosion] = MakeSE("se_corrosion", "약화", StatusType.Corrosion, 5, 20, 0, 0, 0, 0.15f, 0, 0, true, false);

        // 유틸리티 3종
        d[StatusType.Slow] = MakeSE("se_slow", "감속", StatusType.Slow, 3, 10, 0, 0, 0.25f, 0, 0, 0, true, false);
        d[StatusType.Stun] = MakeSE("se_stun", "기절", StatusType.Stun, 1, 3, 0, 0, 0, 0, 0, 0, false, true);
        d[StatusType.DefenseBreak] = MakeSE("se_defbreak", "방어력감소", StatusType.DefenseBreak, 4, 20, 0, 0, 0, 0, 5f, 0.2f, true, false);

        return d;
    }

    static StatusEffectData MakeSE(string id, string name, StatusType type,
        float dur, float maxDur, float tickInt, float tickDmg,
        float slow, float amp, float defFlat, float defPct, bool stack, bool stop)
    {
        string path = $"Assets/_Project/Data/StatusEffectData/{id}.asset";
        var e = AssetDatabase.LoadAssetAtPath<StatusEffectData>(path);
        if (e != null) return e;
        var d = ScriptableObject.CreateInstance<StatusEffectData>();
        d.statusType = type; d.displayName = name; d.baseDuration = dur; d.maxDuration = maxDur;
        d.tickInterval = tickInt; d.damagePerTick = tickDmg; d.slowPercent = slow;
        d.damageAmplify = amp; d.defenseFlatReduction = defFlat; d.defensePercentReduction = defPct;
        d.stacksDuration = stack; d.stopsMovement = stop;
        AssetDatabase.CreateAsset(d, path); return d;
    }

    // ==================== 유닛 ====================
    struct U
    {
        public string id, name; public UnitTier tier; public UnitFamily fam;
        public AttackType atk; public TargetingType tgt;
        public float dmg, spd, rng; public bool equip;
        public StatusType? se; public float seChance;
    }

    static UnitData[] CreateAllUnits(Dictionary<StatusType, StatusEffectData> se)
    {
        var defs = new List<U> {
            // ===== 금속 계열 (아비도스) =====
            D("unit_serika","세리카",    UnitTier.Normal,UnitFamily.Metal, AttackType.Single,TargetingType.First, 10,0.8f,11),
            D("unit_ayane","아야네",    UnitTier.Normal,UnitFamily.Metal, AttackType.Single,TargetingType.First, 8,1.0f,12),
            D("unit_nonomi","노노미",    UnitTier.Normal,UnitFamily.Metal, AttackType.Single,TargetingType.LowestHP, 9,0.9f,11),
            D("unit_shiroko","시로코",    UnitTier.Normal,UnitFamily.Metal, AttackType.Single,TargetingType.First, 7,1.1f,13),
            S("unit_shiroko_swim","수영복시로코", UnitTier.Rare,UnitFamily.Metal, AttackType.Single,TargetingType.HighestHP, 20,0.8f,11, StatusType.DefenseBreak,0.3f),
            S("unit_nonomi_swim","수영복노노미",UnitTier.Rare,UnitFamily.Metal, AttackType.Splash,TargetingType.First, 14,1.0f,12, StatusType.DefenseBreak,0.3f),
            S("unit_hoshino","호시노",  UnitTier.Epic,UnitFamily.Metal, AttackType.Single,TargetingType.BossFirst, 35,0.7f,10, StatusType.DefenseBreak,0.5f,true),
            S("unit_shiroko_terror","시로코테러",UnitTier.Epic,UnitFamily.Metal, AttackType.Splash,TargetingType.HighestHP, 28,0.9f,12, StatusType.DefenseBreak,0.5f,true),
            S("unit_hoshino_swim","수영복호시노",UnitTier.Unique,UnitFamily.Metal, AttackType.Single,TargetingType.BossFirst, 70,0.5f,10, StatusType.DefenseBreak,0.8f,true),

            // ===== 염 계열 (백귀야행) =====
            D("unit_izuna","이즈나",    UnitTier.Normal,UnitFamily.Salt, AttackType.Splash,TargetingType.First, 6,1.2f,10),
            D("unit_michiru","미치루",    UnitTier.Normal,UnitFamily.Salt, AttackType.Single,TargetingType.First, 9,1.0f,12),
            D("unit_tsukuyo","츠쿠요",     UnitTier.Normal,UnitFamily.Salt, AttackType.Splash,TargetingType.First, 7,1.1f,11),
            S("unit_kikyou","키쿄",    UnitTier.Rare,UnitFamily.Salt, AttackType.Splash,TargetingType.HighestHP, 16,1.0f,12, StatusType.Stun,0.12f),
            S("unit_renge","렌게",     UnitTier.Rare,UnitFamily.Salt, AttackType.Splash,TargetingType.First, 14,1.1f,11, StatusType.Stun,0.12f),
            S("unit_nagusa","나구사",   UnitTier.Epic,UnitFamily.Salt, AttackType.Chain,TargetingType.First, 28,0.9f,15, StatusType.Stun,0.2f,true),
            S("unit_yukari","유카리",  UnitTier.Epic,UnitFamily.Salt, AttackType.Field,TargetingType.First, 24,0.8f,12, StatusType.Stun,0.2f,true),
            S("unit_nagusa_swim","수영복나구사",UnitTier.Unique,UnitFamily.Salt, AttackType.Field,TargetingType.First, 45,0.6f,12, StatusType.Stun,0.35f,true),

            // ===== 수 계열 (트리니티) =====
            D("unit_koharu","코하루",    UnitTier.Normal,UnitFamily.Water, AttackType.Single,TargetingType.First, 8,1.0f,12),
            D("unit_hifumi","히후미",    UnitTier.Normal,UnitFamily.Water, AttackType.Single,TargetingType.LowestHP, 10,0.8f,14),
            D("unit_hanako","하나코",    UnitTier.Normal,UnitFamily.Water, AttackType.Single,TargetingType.First, 7,1.2f,13),
            S("unit_sakurako","사쿠라코", UnitTier.Rare,UnitFamily.Water, AttackType.Single,TargetingType.First, 18,1.2f,14, StatusType.Poison,0.4f),
            S("unit_mine","미네",     UnitTier.Rare,UnitFamily.Water, AttackType.Splash,TargetingType.HighestHP, 15,1.0f,12, StatusType.Poison,0.4f),
            S("unit_nagisa","나기사",   UnitTier.Epic,UnitFamily.Water, AttackType.Splash,TargetingType.HighestHP, 30,1.0f,13, StatusType.Poison,0.6f,true),
            S("unit_mika","미카",    UnitTier.Unique,UnitFamily.Water, AttackType.Splash,TargetingType.HighestHP, 55,0.8f,14, StatusType.Poison,0.9f,true),

            // ===== 유기물 계열 (게헨나) =====
            D("unit_haruka","하루카",   UnitTier.Normal,UnitFamily.Organic, AttackType.Single,TargetingType.First, 6,1.3f,14),
            D("unit_kayoko","카요코",  UnitTier.Normal,UnitFamily.Organic, AttackType.Chain,TargetingType.First, 5,1.2f,15),
            S("unit_aru","아루", UnitTier.Rare,UnitFamily.Organic, AttackType.Splash,TargetingType.First, 13,1.1f,13, StatusType.Burn,0.4f),
            S("unit_mutsuki","무츠키",UnitTier.Rare,UnitFamily.Organic, AttackType.Chain,TargetingType.First, 14,1.0f,15, StatusType.Burn,0.4f),
            S("unit_ako","아코", UnitTier.Epic,UnitFamily.Organic, AttackType.Field,TargetingType.First, 24,1.0f,14, StatusType.Burn,0.6f,true),
            S("unit_iori","이오리",UnitTier.Epic,UnitFamily.Organic, AttackType.Splash,TargetingType.HighestHP, 26,0.9f,13, StatusType.Burn,0.6f,true),
            S("unit_hina","히나",UnitTier.Unique,UnitFamily.Organic, AttackType.Chain,TargetingType.First, 48,1.2f,16, StatusType.Burn,0.9f,true),

            // ===== 산 계열 (밀레니엄) =====
            D("unit_momoi","모모이",     UnitTier.Normal,UnitFamily.Acid, AttackType.Single,TargetingType.First, 9,0.9f,12),
            D("unit_midori","미도리",     UnitTier.Normal,UnitFamily.Acid, AttackType.Single,TargetingType.LowestHP, 8,1.0f,13),
            D("unit_yuzu","유즈",      UnitTier.Normal,UnitFamily.Acid, AttackType.Single,TargetingType.First, 10,0.8f,11),
            S("unit_rio","리오",UnitTier.Rare,UnitFamily.Acid, AttackType.Chain,TargetingType.First, 17,1.0f,14, StatusType.Corrosion,0.4f),
            S("unit_himari","히마리",    UnitTier.Rare,UnitFamily.Acid, AttackType.Single,TargetingType.HighestHP, 20,0.8f,12, StatusType.Corrosion,0.4f),
            S("unit_key","케이",    UnitTier.Epic,UnitFamily.Acid, AttackType.Splash,TargetingType.HighestHP, 32,0.9f,13, StatusType.Corrosion,0.6f,true),
            S("unit_aris","아리스",UnitTier.Unique,UnitFamily.Acid, AttackType.Splash,TargetingType.BossFirst, 60,0.7f,13, StatusType.Corrosion,0.9f,true),

            // ===== 기 계열 (기타) =====
            D("unit_hiyori","히요리",     UnitTier.Normal,UnitFamily.Gas, AttackType.Single,TargetingType.First, 7,1.1f,13),
            D("unit_atsuko","아츠코",    UnitTier.Normal,UnitFamily.Gas, AttackType.Chain,TargetingType.First, 5,1.3f,15),
            D("unit_misaki","미사키",    UnitTier.Normal,UnitFamily.Gas, AttackType.Single,TargetingType.First, 8,1.0f,14),
            S("unit_misaki_swim","수영복미사키",UnitTier.Rare,UnitFamily.Gas, AttackType.Chain,TargetingType.First, 15,0.9f,16, StatusType.Slow,0.4f),
            S("unit_hiyori_swim","수영복히요리",UnitTier.Rare,UnitFamily.Gas, AttackType.Field,TargetingType.First, 12,1.0f,13, StatusType.Slow,0.4f),
            S("unit_saori_swim","수영복사오리",UnitTier.Epic,UnitFamily.Gas, AttackType.Splash,TargetingType.First, 26,1.1f,14, StatusType.Slow,0.6f,true),
            S("unit_saori_dress","드레스사오리",UnitTier.Epic,UnitFamily.Gas, AttackType.Field,TargetingType.First, 22,0.9f,15, StatusType.Slow,0.6f,true),
            S("unit_saori","사오리",UnitTier.Unique,UnitFamily.Gas, AttackType.Field,TargetingType.First, 40,0.7f,15, StatusType.Slow,0.9f,true),

            // ===== 전설 =====
            S("unit_wakamo","와카모",    UnitTier.Legend,UnitFamily.Salt, AttackType.Splash,TargetingType.HighestHP, 90,0.5f,16, StatusType.Burn,1.0f,true),
            S("unit_mika_swim","수영복미카",UnitTier.Legend,UnitFamily.Water, AttackType.Field,TargetingType.First, 80,0.4f,18, StatusType.Poison,1.0f,true),
            S("unit_hoshino_armed","무장호시노",UnitTier.Legend,UnitFamily.Metal, AttackType.Chain,TargetingType.First, 100,0.5f,20, StatusType.DefenseBreak,1.0f,true),
            S("unit_hina_dress","드레스히나",UnitTier.Legend,UnitFamily.Organic, AttackType.Field,TargetingType.First, 85,0.6f,17, StatusType.Burn,1.0f,true),
            S("unit_aris_armed","무장아리스",UnitTier.Legend,UnitFamily.Acid, AttackType.Splash,TargetingType.HighestHP, 120,0.3f,15, StatusType.Corrosion,1.0f,true),
        };

        var assets = new UnitData[defs.Count];
        for (int i = 0; i < defs.Count; i++) assets[i] = MakeUnit(defs[i], se);
        return assets;
    }

    static U D(string id, string name, UnitTier t, UnitFamily f,
        AttackType a, TargetingType tg, float d, float s, float r, bool eq = false)
    { return new U { id = id, name = name, tier = t, fam = f, atk = a, tgt = tg, dmg = d, spd = s, rng = r, equip = eq, se = null, seChance = 0 }; }

    static U S(string id, string name, UnitTier t, UnitFamily f,
        AttackType a, TargetingType tg, float d, float s, float r,
        StatusType st, float ch, bool eq = false)
    { return new U { id = id, name = name, tier = t, fam = f, atk = a, tgt = tg, dmg = d, spd = s, rng = r, equip = eq, se = st, seChance = ch }; }

    static UnitData MakeUnit(U def, Dictionary<StatusType, StatusEffectData> seDict)
    {
        string path = $"Assets/_Project/Data/UnitData/{def.id}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<UnitData>(path);

        // 기존 에셋이 있으면 unitPrefab을 보존하면서 나머지 업데이트
        if (existing != null)
        {
            GameObject savedPrefab = existing.unitPrefab;
            ApplyUnitData(existing, def, seDict);
            existing.unitPrefab = savedPrefab;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        var d = ScriptableObject.CreateInstance<UnitData>();
        ApplyUnitData(d, def, seDict);
        AssetDatabase.CreateAsset(d, path);
        return d;
    }

    /// <summary>
    /// UnitData에 정의값을 적용한다.
    /// </summary>
    static void ApplyUnitData(UnitData d, U def, Dictionary<StatusType, StatusEffectData> seDict)
    {
        d.unitId = def.id; d.displayName = def.name; d.tier = def.tier; d.family = def.fam;
        d.attackType = def.atk; d.targetingType = def.tgt;
        d.attackDamage = def.dmg; d.attackSpeed = def.spd; d.attackRange = def.rng;
        d.canEquip = def.equip;
        if (def.se.HasValue && seDict.ContainsKey(def.se.Value))
        { d.statusEffect = seDict[def.se.Value]; d.statusEffectChance = def.seChance; }
    }


    // ==================== 에셋 이름 마이그레이션 ====================
    /// <summary>
    /// 옛 ID(화학식 기준)로 저장된 에셋 파일을 새 ID(캐릭터 기준)로 이름만 변경한다.
    /// GUID가 유지되므로 프리팹 연결, 합성 레시피 등 모든 참조가 그대로 살아있다.
    /// </summary>
    static void MigrateAssetNames()
    {
        var renames = new (string oldId, string newId)[]
        {
        ("unit_fe", "unit_serika"),
        ("unit_cu", "unit_ayane"),
        ("unit_zn", "unit_nonomi"),
        ("unit_al", "unit_shiroko"),
        ("unit_fe2o3", "unit_shiroko_swim"),
        ("unit_cuso4", "unit_nonomi_swim"),
        ("unit_steel", "unit_hoshino"),
        ("unit_bronze", "unit_shiroko_terror"),
        ("unit_au", "unit_hoshino_swim"),
        ("unit_na", "unit_izuna"),
        ("unit_cl", "unit_michiru"),
        ("unit_k", "unit_tsukuyo"),
        ("unit_nacl", "unit_kikyou"),
        ("unit_kcl", "unit_renge"),
        ("unit_naoh", "unit_nagusa"),
        ("unit_caoh2", "unit_yukari"),
        ("unit_kmno4", "unit_nagusa_swim"),
        ("unit_h2", "unit_koharu"),
        ("unit_o2", "unit_hifumi"),
        ("unit_he", "unit_hanako"),
        ("unit_h2o", "unit_sakurako"),
        ("unit_d2o", "unit_mine"),
        ("unit_h2o2", "unit_nagisa"),
        ("unit_h2so4", "unit_mika"),
        ("unit_ch3", "unit_haruka"),
        ("unit_c2h4", "unit_kayoko"),
        ("unit_ethanol", "unit_aru"),
        ("unit_acetic", "unit_mutsuki"),
        ("unit_glucose", "unit_ako"),
        ("unit_baking", "unit_iori"),
        ("unit_caffeine", "unit_hina"),
        ("unit_s", "unit_momoi"),
        ("unit_p", "unit_midori"),
        ("unit_f2", "unit_yuzu"),
        ("unit_hcl_acid", "unit_rio"),
        ("unit_hf", "unit_himari"),
        ("unit_hno3", "unit_key"),
        ("unit_aquaregia", "unit_aris"),
        ("unit_c", "unit_hiyori"),
        ("unit_n2", "unit_atsuko"),
        ("unit_ar", "unit_misaki"),
        ("unit_co2", "unit_misaki_swim"),
        ("unit_nh3", "unit_hiyori_swim"),
        ("unit_ch4", "unit_saori_swim"),
        ("unit_o3", "unit_saori_dress"),
        ("unit_dryice", "unit_saori"),
        ("unit_fire", "unit_wakamo"),
        ("unit_abszero", "unit_mika_swim"),
        ("unit_lightning", "unit_hoshino_armed"),
        ("unit_plasma", "unit_hina_dress"),
        ("unit_fusion", "unit_aris_armed")
        };

        int renamed = 0;
        foreach (var (oldId, newId) in renames)
        {
            string oldPath = $"Assets/_Project/Data/UnitData/{oldId}.asset";
            string newPath = $"Assets/_Project/Data/UnitData/{newId}.asset";

            if (AssetDatabase.LoadAssetAtPath<UnitData>(oldPath) == null) continue;
            if (AssetDatabase.LoadAssetAtPath<UnitData>(newPath) != null) continue;

            string error = AssetDatabase.RenameAsset(oldPath, newId);
            if (string.IsNullOrEmpty(error)) renamed++;
            else Debug.LogWarning($"[ContentGen] 이름 변경 실패 {oldId} → {newId}: {error}");
        }

        if (renamed > 0)
            Debug.Log($"[ContentGen] 에셋 이름 변경 완료: {renamed}개");
    }

    // ==================== 합성 레시피 ====================
    /// <summary>
    /// 기본 합성 레시피. 형식: "결과ID = 재료ID:개수 + 재료ID:개수" (개수 생략 시 1)
    /// 등급별 연습생 환산 비용: 정규 3 / 정예 6 / 에이스 12
    /// 에이스 6종을 모두 만들면 연습생 18명이 정확히 4개씩 필요하다.
    /// (게헨나는 아비도스 연습생을 1명씩 재료로 사용해 인원 부족을 보완)
    /// </summary>
    static readonly string[] DefaultRecipes =
    {
        // ── 아비도스 ──
        "unit_shiroko_swim = unit_serika + unit_shiroko:2",
        "unit_nonomi_swim = unit_ayane + unit_nonomi:2",
        "unit_hoshino = unit_nonomi_swim + unit_serika + unit_ayane + unit_nonomi",
        "unit_shiroko_terror = unit_shiroko_swim + unit_ayane + unit_serika + unit_shiroko",
        "unit_hoshino_swim = unit_hoshino + unit_shiroko_terror",

        // ── 백귀야행 ──
        "unit_kikyou = unit_tsukuyo:2 + unit_michiru",
        "unit_renge = unit_izuna:2 + unit_michiru",
        "unit_nagusa = unit_renge + unit_michiru:2 + unit_tsukuyo",
        "unit_yukari = unit_kikyou + unit_izuna:2 + unit_tsukuyo",
        "unit_nagusa_swim = unit_nagusa + unit_yukari",

        // ── 트리니티 ──
        "unit_sakurako = unit_hanako:2 + unit_koharu",
        "unit_mine = unit_koharu:2 + unit_hifumi",
        "unit_nagisa = unit_sakurako + unit_mine",
        "unit_mika = unit_nagisa + unit_sakurako + unit_hifumi:3",

        // ── 게헨나 (아비도스 연습생 1명씩 포함) ──
        "unit_aru = unit_kayoko:2 + unit_serika",
        "unit_mutsuki = unit_haruka:2 + unit_ayane",
        "unit_ako = unit_aru + unit_kayoko:2 + unit_nonomi",
        "unit_iori = unit_mutsuki + unit_haruka:2 + unit_shiroko",
        "unit_hina = unit_ako + unit_iori",

        // ── 밀레니엄 ──
        "unit_rio = unit_midori:2 + unit_yuzu",
        "unit_himari = unit_momoi:2 + unit_yuzu",
        "unit_key = unit_rio + unit_himari",
        "unit_aris = unit_key + unit_rio + unit_himari",

        // ── 기타 학원 ──
        "unit_misaki_swim = unit_misaki:2 + unit_atsuko",
        "unit_hiyori_swim = unit_hiyori:2 + unit_atsuko",
        "unit_saori_swim = unit_hiyori_swim + unit_hiyori + unit_atsuko:2",
        "unit_saori_dress = unit_misaki_swim + unit_misaki:2 + unit_hiyori",
        "unit_saori = unit_saori_swim + unit_saori_dress",
    };

    static void LinkMergeChains(UnitData[] units)
    {
        // 이종 합성 시스템(MergeRecipeDatabase)으로 이전됨. (하위 호환용 빈 함수)
    }

    /// <summary>
    /// MainMergeRecipes 에셋을 준비한다.
    /// 레시피가 이미 있으면(에디터에서 수정한 경우) 덮어쓰지 않는다.
    /// 기본값으로 되돌리려면 Tools → ChemicalDefense → Reset Merge Recipes To Default.
    /// </summary>
    static void CreateMergeRecipeDatabase(UnitData[] units)
    {
        var db = LoadOrCreateRecipeDatabase();
        if (db.recipes.Count > 0) return;

        FillDefaultRecipes(db, units);
        EditorUtility.SetDirty(db);
    }

    [MenuItem("Tools/ChemicalDefense/Reset Merge Recipes To Default")]
    public static void ResetMergeRecipes()
    {
        bool ok = EditorUtility.DisplayDialog(
            "합성 레시피 초기화",
            "MainMergeRecipes의 모든 레시피를 지우고 기본 레시피로 다시 채웁니다.\n" +
            "합성표 편집기에서 직접 수정한 내용은 사라집니다.\n\n계속할까요?",
            "초기화", "취소");
        if (!ok) return;

        var db = LoadOrCreateRecipeDatabase();
        FillDefaultRecipes(db, LoadAllUnits());
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
    }

    static MergeRecipeDatabase LoadOrCreateRecipeDatabase()
    {
        string path = "Assets/_Project/Data/MainMergeRecipes.asset";
        var db = AssetDatabase.LoadAssetAtPath<MergeRecipeDatabase>(path);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<MergeRecipeDatabase>();
            AssetDatabase.CreateAsset(db, path);
        }
        return db;
    }

    static UnitData[] LoadAllUnits()
    {
        string[] guids = AssetDatabase.FindAssets("t:UnitData", new[] { "Assets/_Project/Data/UnitData" });
        var list = new List<UnitData>();
        foreach (string guid in guids)
        {
            var u = AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(guid));
            if (u != null) list.Add(u);
        }
        return list.ToArray();
    }

    /// <summary>
    /// DefaultRecipes 문자열을 해석하여 레시피 목록을 채운다.
    /// </summary>
    static void FillDefaultRecipes(MergeRecipeDatabase db, UnitData[] units)
    {
        var byId = new Dictionary<string, UnitData>();
        foreach (var u in units)
            if (u != null) byId[u.unitId] = u;

        db.recipes.Clear();
        int failed = 0;

        foreach (string line in DefaultRecipes)
        {
            string[] halves = line.Split('=');
            string resultId = halves[0].Trim();

            if (!byId.TryGetValue(resultId, out UnitData result))
            {
                Debug.LogWarning($"[ContentGen] 레시피 결과 유닛을 찾을 수 없음: {resultId}");
                failed++;
                continue;
            }

            var recipe = new MergeRecipe { result = result };
            bool valid = true;

            foreach (string token in halves[1].Split('+'))
            {
                string[] parts = token.Trim().Split(':');
                string ingId = parts[0].Trim();
                int count = parts.Length > 1 ? int.Parse(parts[1].Trim()) : 1;

                if (!byId.TryGetValue(ingId, out UnitData ingUnit))
                {
                    Debug.LogWarning($"[ContentGen] 재료 유닛을 찾을 수 없음: {ingId} (결과: {resultId})");
                    valid = false;
                    break;
                }

                recipe.ingredients.Add(new MergeRecipe.Ingredient { unit = ingUnit, count = count });
            }

            if (valid) db.recipes.Add(recipe);
            else failed++;
        }

        Debug.Log($"[ContentGen] 합성 레시피 {db.recipes.Count}개 생성" +
                  (failed > 0 ? $" (실패 {failed}개)" : ""));
    }

    static void L(UnitData[] units, string from, string to)
    {
        // 하위 호환용 (더 이상 사용 안 함)
    }

    // ==================== 적 ====================
    static void CreateAllEnemies()
    {
        // 일반 적 3종 (장갑은 웨이브에서 결정되므로 기본값)
        MakeEnemy("enemy_slime", "슬라임", 40, 2.0f, false, 3, ArmorType.Light);
        MakeEnemy("enemy_golem", "골렘", 100, 1.5f, false, 5, ArmorType.Heavy);
        MakeEnemy("enemy_specter", "스펙터", 60, 3.5f, false, 4, ArmorType.Special);

        // 보스 3종
        MakeEnemy("enemy_boss_drake", "드레이크", 480, 1.0f, true, 12, ArmorType.Light);
        MakeEnemy("enemy_boss_dragon", "드래곤", 800, 0.8f, true, 18, ArmorType.Heavy);
        MakeEnemy("enemy_boss_hydra", "히드라", 1200, 0.6f, true, 24, ArmorType.Special);
    }

    static void MakeEnemy(string id, string name, float hp, float spd, bool boss, int gold, ArmorType armor)
    {
        string path = $"Assets/_Project/Data/EnemyData/{id}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<EnemyData>(path);

        // 기존 에셋이 있으면 프리팹을 보존하며 업데이트
        if (existing != null)
        {
            GameObject savedPrefab = existing.enemyPrefab;
            existing.enemyId = id; existing.displayName = name;
            existing.maxHp = hp; existing.moveSpeed = spd;
            existing.isBoss = boss; existing.goldReward = gold;
            existing.armorType = armor; existing.baseDefense = 0f;
            existing.enemyPrefab = savedPrefab;
            EditorUtility.SetDirty(existing);
            return;
        }

        var d = ScriptableObject.CreateInstance<EnemyData>();
        d.enemyId = id; d.displayName = name; d.maxHp = hp; d.moveSpeed = spd;
        d.isBoss = boss; d.goldReward = gold; d.armorType = armor; d.baseDefense = 0f;
        AssetDatabase.CreateAsset(d, path);
    }

    // ==================== UnitDatabase 갱신 ====================
    static void UpdateUnitDatabase(UnitData[] units)
    {
        var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Project/Data/MainUnitDatabase.asset");
        if (db == null) { Debug.LogWarning("[ContentGen] MainUnitDatabase 없음"); return; }
        db.allUnits.Clear();
        foreach (var u in units)
            if (u.tier == UnitTier.Normal || u.tier == UnitTier.Rare)
                db.allUnits.Add(u);
        EditorUtility.SetDirty(db);
        Debug.Log($"[ContentGen] UnitDatabase: {db.allUnits.Count}종 등록");
    }
}
#endif
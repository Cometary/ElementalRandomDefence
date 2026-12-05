using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 소환 가능한 전체 유닛 목록과 웨이브별 등급 확률을 관리한다.
/// 소환 풀은 견습(Normal) / 정규(Rare) / 정예(Epic)만 사용하며,
/// 영웅(Unique)과 전설(Legend)은 합성으로만 얻는다.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Unit Database")]
public class UnitDatabase : ScriptableObject
{
    /// <summary>
    /// 특정 웨이브부터 적용되는 소환 확률 구간.
    /// 구간 사이의 웨이브는 앞뒤 구간을 선형 보간한다.
    /// </summary>
    [Serializable]
    public class SummonStage
    {
        [Tooltip("이 구간이 시작되는 웨이브")]
        public int fromWave = 1;

        [Tooltip("견습 확률(%)")]
        public float normal = 100f;

        [Tooltip("정규 확률(%)")]
        public float rare = 0f;

        [Tooltip("정예 확률(%)")]
        public float epic = 0f;

        public SummonStage() { }

        public SummonStage(int fromWave, float normal, float rare, float epic)
        {
            this.fromWave = fromWave;
            this.normal = normal;
            this.rare = rare;
            this.epic = epic;
        }
    }

    [Header("Summon Cost")]
    public int summonCost = 10;

    [Header("웨이브별 소환 확률 (비워두면 기본 표 사용)")]
    [Tooltip("fromWave 오름차순으로 입력. 합계가 100이 아니어도 비율로 정규화된다.")]
    public List<SummonStage> summonStages = new();

    [Header("Unit Pool")]
    public List<UnitData> allUnits = new();

    /// <summary>
    /// 기본 소환 확률 표를 반환한다.
    /// 초반은 견습만, 웨이브가 오를수록 정규와 정예 비율이 올라간다.
    /// </summary>
    private static List<SummonStage> GetDefaultStages()
    {
        return new List<SummonStage>
        {
            new SummonStage(1, 100f, 0f, 0f),
            new SummonStage(4, 90f, 10f, 0f),
            new SummonStage(7, 80f, 20f, 0f),
            new SummonStage(10, 70f, 30f, 0f),
            new SummonStage(20, 60f, 32f, 8f),
            new SummonStage(30, 50f, 35f, 15f),
            new SummonStage(40, 40f, 38f, 22f),
        };
    }

    /// <summary>
    /// 현재 웨이브를 가져온다. 웨이브 시작 전(0)은 1웨이브로 취급한다.
    /// </summary>
    private static int GetCurrentWave()
    {
        if (WaveManager.Instance == null) return 1;
        return Mathf.Max(1, WaveManager.Instance.CurrentWave);
    }

    /// <summary>
    /// 해당 웨이브의 (견습, 정규, 정예) 확률을 반환한다. 합계는 100으로 정규화된다.
    /// </summary>
    public Vector3 GetRatesForWave(int wave)
    {
        List<SummonStage> stages = (summonStages != null && summonStages.Count > 0)
            ? summonStages
            : GetDefaultStages();

        // 첫 구간 이전이거나 마지막 구간 이후는 해당 구간 값을 그대로 쓴다.
        SummonStage first = stages[0];
        SummonStage last = stages[stages.Count - 1];

        float n, r, e;

        if (wave <= first.fromWave)
        {
            n = first.normal; r = first.rare; e = first.epic;
        }
        else if (wave >= last.fromWave)
        {
            n = last.normal; r = last.rare; e = last.epic;
        }
        else
        {
            // 웨이브가 속한 두 구간을 찾아 선형 보간한다.
            SummonStage a = first;
            SummonStage b = last;
            for (int i = 0; i < stages.Count - 1; i++)
            {
                if (wave >= stages[i].fromWave && wave < stages[i + 1].fromWave)
                {
                    a = stages[i];
                    b = stages[i + 1];
                    break;
                }
            }

            float t = (float)(wave - a.fromWave) / Mathf.Max(1, b.fromWave - a.fromWave);
            n = Mathf.Lerp(a.normal, b.normal, t);
            r = Mathf.Lerp(a.rare, b.rare, t);
            e = Mathf.Lerp(a.epic, b.epic, t);
        }

        float sum = n + r + e;
        if (sum <= 0f) return new Vector3(100f, 0f, 0f);

        return new Vector3(n / sum * 100f, r / sum * 100f, e / sum * 100f);
    }

    /// <summary>
    /// UI 표시용 확률 문자열을 반환한다. 예: "견습 70% / 정규 30%"
    /// </summary>
    public string GetRateText(int wave)
    {
        Vector3 rates = GetRatesForWave(wave);
        string text = $"견습 {rates.x:0}%";
        if (rates.y >= 0.5f) text += $" / 정규 {rates.y:0}%";
        if (rates.z >= 0.5f) text += $" / 정예 {rates.z:0}%";
        return text;
    }

    /// <summary>
    /// 현재 웨이브의 확률에 따라 랜덤으로 유닛 하나를 뽑는다.
    /// </summary>
    public UnitData GetRandomUnit()
    {
        UnitTier tier = RollTier(GetCurrentWave());
        List<UnitData> pool = GetUnitsOfTier(tier);

        // 해당 등급에 유닛이 없으면 Normal로 대체
        if (pool.Count == 0)
        {
            pool = GetUnitsOfTier(UnitTier.Normal);
            if (pool.Count == 0)
            {
                Debug.LogError("[UnitDatabase] 소환 가능한 유닛이 없습니다!");
                return null;
            }
        }

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    /// <summary>
    /// 웨이브별 확률로 등급을 굴린다. 영웅/전설은 나오지 않는다.
    /// </summary>
    private UnitTier RollTier(int wave)
    {
        Vector3 rates = GetRatesForWave(wave);
        float roll = UnityEngine.Random.Range(0f, 100f);

        if (roll < rates.x) return UnitTier.Normal;
        if (roll < rates.x + rates.y) return UnitTier.Rare;
        return rates.z > 0f ? UnitTier.Epic : UnitTier.Rare;
    }

    private List<UnitData> GetUnitsOfTier(UnitTier tier)
    {
        var result = new List<UnitData>();
        for (int i = 0; i < allUnits.Count; i++)
        {
            if (allUnits[i].tier == tier)
                result.Add(allUnits[i]);
        }
        return result;
    }
}
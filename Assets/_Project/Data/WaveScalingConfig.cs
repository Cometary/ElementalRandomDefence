using UnityEngine;

/// <summary>
/// 무한 웨이브에서 적의 능력치 스케일링을 계산한다.
/// 웨이브가 오를수록 체력/방어력이 증가하며,
/// 10웨이브 단위로 추가 보너스가 붙는다.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Wave Scaling Config")]
public class WaveScalingConfig : ScriptableObject
{
    [Header("기본 증가율 (웨이브당)")]
    [Tooltip("웨이브마다 곱해지는 체력 배율")]
    public float hpGrowthPerWave = 1.055f;

    [Tooltip("웨이브마다 증가하는 방어력")]
    public float defensePerWave = 0.25f;

    [Header("10웨이브 단위 보너스")]
    [Tooltip("10웨이브마다 추가로 곱해지는 체력 배율")]
    public float hpBonusPerTenWaves = 1.3f;

    [Tooltip("10웨이브마다 추가되는 방어력")]
    public float defenseBonusPerTenWaves = 2f;

    [Header("보상")]
    [Tooltip("웨이브마다 곱해지는 킬 골드 배율")]
    public float goldGrowthPerWave = 1.03f;

    [Tooltip("10웨이브마다 추가로 곱해지는 킬 골드 배율")]
    public float goldBonusPerTenWaves = 1.1f;

    [Tooltip("웨이브를 클리어했을 때 받는 기본 보너스 골드")]
    public int clearBonusGold = 20;

    [Tooltip("웨이브마다 곱해지는 클리어 보너스 배율")]
    public float clearBonusGrowth = 1.02f;

    [Header("스폰 설정")]
    [Tooltip("웨이브마다 증가하는 적 수")]
    public float enemyCountGrowth = 0.3f;
    public int maxEnemyCount = 40;

    [Tooltip("스폰 간격 최솟값")]
    public float minSpawnInterval = 0.3f;

    [Header("보스")]
    [Tooltip("몇 웨이브마다 보스가 등장하는가")]
    public int bossInterval = 5;

    [Header("장갑 순환")]
    [Tooltip("몇 웨이브마다 장갑 타입이 바뀌는가")]
    public int armorRotationInterval = 3;

    /// <summary>
    /// 해당 웨이브의 장갑 타입을 반환한다.
    /// 일정 웨이브마다 경장갑 → 중장갑 → 특수장갑 순으로 순환한다.
    /// </summary>
    public ArmorType GetArmorType(int wave)
    {
        int cycle = ((wave - 1) / armorRotationInterval) % 3;
        return cycle switch
        {
            0 => ArmorType.Light,
            1 => ArmorType.Heavy,
            2 => ArmorType.Special,
            _ => ArmorType.Light
        };
    }

    /// <summary>
    /// 해당 웨이브의 체력 배율을 반환한다.
    /// </summary>
    public float GetHpMultiplier(int wave)
    {
        // 기본 성장
        float multiplier = Mathf.Pow(hpGrowthPerWave, wave - 1);

        // 10웨이브 단위 보너스
        int tenBlocks = (wave - 1) / 10;
        multiplier *= Mathf.Pow(hpBonusPerTenWaves, tenBlocks);

        return multiplier;
    }

    /// <summary>
    /// 해당 웨이브의 방어력을 반환한다.
    /// 방어력은 받는 피해를 일정량 감소시킨다.
    /// </summary>
    public float GetDefense(int wave)
    {
        float defense = defensePerWave * (wave - 1);

        int tenBlocks = (wave - 1) / 10;
        defense += defenseBonusPerTenWaves * tenBlocks;

        return defense;
    }

    /// <summary>
    /// 해당 웨이브의 골드 보상 배율을 반환한다.
    /// </summary>
    public float GetGoldMultiplier(int wave)
    {
        float multiplier = Mathf.Pow(goldGrowthPerWave, wave - 1);

        // 10웨이브 단위 보너스 (체력/방어력이 크게 오르는 구간에서 보상도 함께 오른다)
        int tenBlocks = (wave - 1) / 10;
        multiplier *= Mathf.Pow(goldBonusPerTenWaves, tenBlocks);

        return multiplier;
    }

    /// <summary>
    /// 해당 웨이브를 클리어했을 때 받는 보너스 골드를 반환한다.
    /// </summary>
    public int GetClearBonus(int wave)
    {
        return Mathf.RoundToInt(clearBonusGold * Mathf.Pow(clearBonusGrowth, wave - 1));
    }

    /// <summary>
    /// 해당 웨이브의 적 수를 반환한다.
    /// </summary>
    public int GetEnemyCount(int wave, int baseCount)
    {
        int count = baseCount + Mathf.FloorToInt(enemyCountGrowth * (wave - 1));
        return Mathf.Min(count, maxEnemyCount);
    }

    /// <summary>
    /// 해당 웨이브의 스폰 간격을 반환한다.
    /// </summary>
    public float GetSpawnInterval(int wave, float baseInterval)
    {
        float interval = baseInterval * Mathf.Pow(0.97f, wave - 1);
        return Mathf.Max(interval, minSpawnInterval);
    }

    /// <summary>
    /// 해당 웨이브에 보스가 등장하는지 확인한다.
    /// </summary>
    public bool IsBossWave(int wave)
    {
        return wave % bossInterval == 0;
    }
}
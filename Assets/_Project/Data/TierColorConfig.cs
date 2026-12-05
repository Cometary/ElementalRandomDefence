using UnityEngine;

/// <summary>
/// 유닛 등급별 색상을 정의한다.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Tier Color Config")]
public class TierColorConfig : ScriptableObject
{
    public Color normalColor = Color.gray;
    public Color rareColor = new Color(0.2f, 0.5f, 1f);     // 파랑
    public Color epicColor = new Color(0.6f, 0.2f, 0.8f);    // 보라
    public Color uniqueColor = new Color(1f, 0.8f, 0.2f);    // 금색
    public Color legendColor = new Color(1f, 0.3f, 0.2f);    // 빨강

    /// <summary>
    /// 등급에 해당하는 색상을 반환한다.
    /// </summary>
    public Color GetColor(UnitTier tier)
    {
        return tier switch
        {
            UnitTier.Normal => normalColor,
            UnitTier.Rare => rareColor,
            UnitTier.Epic => epicColor,
            UnitTier.Unique => uniqueColor,
            UnitTier.Legend => legendColor,
            _ => Color.white
        };
    }

    /// <summary>
    /// 등급의 표시 이름을 반환한다. 이름은 GameText에서 관리한다.
    /// </summary>
    public string GetTierName(UnitTier tier)
    {
        return GameText.TierName(tier);
    }
}
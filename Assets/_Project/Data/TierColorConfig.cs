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

    public string GetTierName(UnitTier tier)
    {
        return tier switch
        {
            UnitTier.Normal => "연습생",
            UnitTier.Rare => "정규",
            UnitTier.Epic => "정예",
            UnitTier.Unique => "에이스",
            UnitTier.Legend => "전설",
            _ => "알 수 없음"
        };
    }
}
using UnityEngine;

/// <summary>
/// 장갑 타입과 상태이상의 상성을 계산한다.
/// 
/// 상성표:
///           경장갑   중장갑   특수장갑
/// 화상       150%     75%      100%
/// 제압       100%    150%       75%
/// 약화        75%    100%      150%
/// 
/// 감속, 기절, 방어력감소는 상성 영향을 받지 않는다.
/// </summary>
public static class ArmorDamageTable
{
    private const float Strong = 1.5f;   // 특효
    private const float Normal = 1.0f;   // 보통
    private const float Weak = 0.75f;    // 반감

    /// <summary>
    /// 상태이상이 해당 장갑에 주는 피해 배율을 반환한다.
    /// </summary>
    public static float GetMultiplier(StatusType status, ArmorType armor)
    {
        return status switch
        {
            StatusType.Burn => armor switch
            {
                ArmorType.Light => Strong,
                ArmorType.Heavy => Weak,
                ArmorType.Special => Normal,
                _ => Normal
            },

            StatusType.Poison => armor switch
            {
                ArmorType.Light => Normal,
                ArmorType.Heavy => Strong,
                ArmorType.Special => Weak,
                _ => Normal
            },

            StatusType.Corrosion => armor switch
            {
                ArmorType.Light => Weak,
                ArmorType.Heavy => Normal,
                ArmorType.Special => Strong,
                _ => Normal
            },

            // 감속, 기절, 방어력감소는 상성 없음
            _ => Normal
        };
    }

    /// <summary>
    /// 장갑 타입의 한글 이름을 반환한다.
    /// </summary>
    public static string GetArmorName(ArmorType armor)
    {
        return armor switch
        {
            ArmorType.Light => "경장갑",
            ArmorType.Heavy => "중장갑",
            ArmorType.Special => "특수장갑",
            _ => armor.ToString()
        };
    }

    /// <summary>
    /// 장갑 타입의 표시 색상을 반환한다.
    /// </summary>
    public static Color GetArmorColor(ArmorType armor)
    {
        return armor switch
        {
            ArmorType.Light => new Color(1f, 0.6f, 0.3f),      // 주황
            ArmorType.Heavy => new Color(0.4f, 0.7f, 1f),      // 파랑
            ArmorType.Special => new Color(0.8f, 0.5f, 1f),    // 보라
            _ => Color.white
        };
    }
}
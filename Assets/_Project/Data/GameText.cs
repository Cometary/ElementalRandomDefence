using UnityEngine;

/// <summary>
/// 게임에 표시되는 이름과 색상을 한곳에서 관리한다.
/// 세력 이름, 등급 이름, 제목 등을 바꿀 때 이 파일만 수정하면 된다.
/// (UnitFamily enum 값은 내부 식별자이므로 그대로 두고, 표시 이름만 여기서 바꾼다.)
/// </summary>
public static class GameText
{
    // ───────── 게임 제목 ─────────
    public const string Title = "포메 무작위 막기";
    public const string Subtitle = "판타지 세계관 속 포메 왕국";

    // ───────── 용어 ─────────
    /// <summary>학원/계열을 부르는 말.</summary>
    public const string FactionLabel = "세력";

    // ───────── 세력 (UnitFamily 표시 이름) ─────────
    /// <summary>
    /// 계열의 표시 이름을 반환한다.
    /// Metal=성은기사단, Salt=그림자 암살단, Water=숲의 드루이드,
    /// Organic=화염 마술사단, Acid=연금 공방, Gas=서리 마술사단.
    /// </summary>
    public static string FamilyName(UnitFamily family) => family switch
    {
        UnitFamily.Metal => "성은기사단",
        UnitFamily.Salt => "그림자 암살단",
        UnitFamily.Water => "숲의 드루이드",
        UnitFamily.Organic => "화염 마술사단",
        UnitFamily.Acid => "연금 공방",
        UnitFamily.Gas => "서리 마술사단",
        _ => family.ToString()
    };

    /// <summary>
    /// 계열의 대표 색상을 반환한다. (흰/검정/초록/빨강/보라/파랑)
    /// 검정은 어두운 UI 배경에서 보이도록 밝은 회색 톤으로 둔다.
    /// </summary>
    public static Color FamilyColor(UnitFamily family) => family switch
    {
        UnitFamily.Metal => new Color(0.95f, 0.95f, 0.95f),   // 흰색
        UnitFamily.Salt => new Color(0.55f, 0.55f, 0.62f),    // 검정 (UI 가독성용 회색 톤)
        UnitFamily.Water => new Color(0.35f, 0.85f, 0.4f),    // 초록
        UnitFamily.Organic => new Color(1f, 0.35f, 0.3f),     // 빨강
        UnitFamily.Acid => new Color(0.7f, 0.4f, 0.95f),      // 보라
        UnitFamily.Gas => new Color(0.35f, 0.65f, 1f),        // 파랑
        _ => Color.white
    };

    // ───────── 등급 ─────────
    /// <summary>등급의 표시 이름을 반환한다. (견습/정규/정예/영웅/전설)</summary>
    public static string TierName(UnitTier tier) => tier switch
    {
        UnitTier.Normal => "견습",
        UnitTier.Rare => "정규",
        UnitTier.Epic => "정예",
        UnitTier.Unique => "영웅",
        UnitTier.Legend => "전설",
        _ => tier.ToString()
    };
}
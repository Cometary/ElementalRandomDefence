/// <summary>
/// 상태이상 종류.
/// Poison(제압), Burn(화상), Corrosion(약화)는 장갑 상성에 관여한다.
/// Slow(감속), Stun(기절), DefenseBreak(방어력 감소)는 유틸리티 효과다.
/// </summary>
public enum StatusType
{
    Poison,         // 제압 - 지속 피해 (중장갑 특효)
    Burn,           // 화상 - 지속 피해 (경장갑 특효)
    Corrosion,      // 약화 - 받는 피해 증가 (특수장갑 특효)
    Slow,           // 감속 - 이동속도 감소
    Stun,           // 기절 - 이동 정지
    DefenseBreak    // 방어력 감소 - 상수 + 퍼센트
}
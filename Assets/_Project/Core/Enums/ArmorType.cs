/// <summary>
/// 적의 장갑 타입. 상태이상 상성에 사용된다.
/// </summary>
public enum ArmorType
{
    Light,      // 경장갑 - 화상에 약함, 약화에 강함
    Heavy,      // 중장갑 - 제압에 약함, 화상에 강함
    Special     // 특수장갑 - 약화에 약함, 제압에 강함
}
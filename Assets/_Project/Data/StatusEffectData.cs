using UnityEngine;

/// <summary>
/// 상태이상의 설정값을 정의한다.
/// </summary>
[CreateAssetMenu(menuName = "ChemicalDefense/Status Effect Data")]
public class StatusEffectData : ScriptableObject
{
    public StatusType statusType;
    public string displayName;

    [Header("지속시간")]
    public float baseDuration = 3f;
    public float maxDuration = 30f;

    [Header("틱 피해 (제압 / 화상)")]
    public float tickInterval = 1f;
    public float damagePerTick = 5f;

    [Header("감속")]
    [Range(0f, 1f)]
    public float slowPercent = 0.3f;

    [Header("약화 (받는 피해 증가)")]
    [Range(0f, 1f)]
    public float damageAmplify = 0.2f;

    [Header("방어력 감소")]
    [Tooltip("스택마다 합연산으로 빼는 고정값")]
    public float defenseFlatReduction = 5f;

    [Tooltip("스택마다 곱연산으로 적용되는 감소율 (0.2 = 20% 감소)")]
    [Range(0f, 0.9f)]
    public float defensePercentReduction = 0.2f;

    [Header("기절")]
    public bool stopsMovement = false;

    [Header("중첩")]
    public bool stacksDuration = true;
}
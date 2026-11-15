/// <summary>
/// 적 하나에 적용 중인 상태이상의 런타임 상태.
/// StatusEffectData는 설정값, 이 클래스는 실행 중 변하는 값을 보관한다.
/// </summary>
public class StatusEffectInstance
{
    public StatusEffectData Data { get; private set; }
    public float RemainingDuration { get; set; }
    public float TickTimer { get; set; }

    /// <summary>중첩 수. 방어력 감소 등 스택 기반 효과에 사용.</summary>
    public int StackCount { get; private set; }

    public bool IsExpired => RemainingDuration <= 0f;

    public StatusEffectInstance(StatusEffectData data)
    {
        Data = data;
        RemainingDuration = data.baseDuration;
        TickTimer = 0f;
        StackCount = 1;
    }

    /// <summary>
    /// 지속시간을 누적하고 스택을 1 올린다.
    /// </summary>
    public void AddStack()
    {
        StackCount++;

        if (Data.stacksDuration)
        {
            RemainingDuration += Data.baseDuration;
            if (RemainingDuration > Data.maxDuration)
                RemainingDuration = Data.maxDuration;
        }
        else
        {
            if (RemainingDuration < Data.baseDuration)
                RemainingDuration = Data.baseDuration;
        }
    }
}
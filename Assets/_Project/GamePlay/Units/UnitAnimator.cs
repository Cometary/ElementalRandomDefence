using UnityEngine;

/// <summary>
/// 유닛의 대기/공격 애니메이션을 코드로 처리한다.
/// 대기: 위아래 부드러운 떠다니기
/// 공격: 타겟 방향으로 빠른 스케일 펀치 + 회전
/// </summary>
public class UnitAnimator : MonoBehaviour
{
    [Header("대기 모션")]
    [SerializeField] private float _bobSpeed = 2f;
    [SerializeField] private float _bobHeight = 0.1f;

    [Header("공격 모션")]
    [SerializeField] private float _attackScalePunch = 1.3f;
    [SerializeField] private float _attackDuration = 0.15f;

    private Vector3 _baseLocalPos;
    private Vector3 _baseScale;
    private float _bobTimer;
    private float _attackTimer;
    private bool _isAttacking;
    private Transform _attackTarget;

    private void Start()
    {
        _baseLocalPos = transform.localPosition;
        _baseScale = transform.localScale;
    }

    private void Update()
    {
        UpdateBob();
        UpdateAttackAnimation();
    }

    /// <summary>
    /// 대기 상태에서 위아래로 부드럽게 떠다니는 모션.
    /// </summary>
    private void UpdateBob()
    {
        _bobTimer += Time.deltaTime * _bobSpeed;
        float offsetY = Mathf.Sin(_bobTimer) * _bobHeight;
        transform.localPosition = _baseLocalPos + Vector3.up * offsetY;
    }

    /// <summary>
    /// 공격 모션 갱신. 스케일이 커졌다 원래대로 돌아온다.
    /// </summary>
    private void UpdateAttackAnimation()
    {
        if (!_isAttacking) return;

        _attackTimer += Time.deltaTime;
        float progress = _attackTimer / _attackDuration;

        if (progress < 0.5f)
        {
            // 전반: 커지기
            float t = progress * 2f;
            float scale = Mathf.Lerp(1f, _attackScalePunch, t);
            transform.localScale = _baseScale * scale;
        }
        else if (progress < 1f)
        {
            // 후반: 원래대로
            float t = (progress - 0.5f) * 2f;
            float scale = Mathf.Lerp(_attackScalePunch, 1f, t);
            transform.localScale = _baseScale * scale;
        }
        else
        {
            // 완료
            transform.localScale = _baseScale;
            _isAttacking = false;
        }
    }

    /// <summary>
    /// 공격 모션을 재생한다. UnitController에서 호출.
    /// </summary>
    public void PlayAttack(Transform target)
    {
        _isAttacking = true;
        _attackTimer = 0f;
        _attackTarget = target;

        // 타겟 방향으로 회전
        if (target != null)
        {
            Vector3 dir = target.position - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
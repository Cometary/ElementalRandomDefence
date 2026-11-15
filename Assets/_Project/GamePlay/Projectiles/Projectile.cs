using UnityEngine;

/// <summary>
/// 유닛에서 발사되어 적을 향해 이동한다.
/// 도착 시 AttackResolver를 통해 데미지를 적용하고 자기 파괴.
/// 타겟이 이동 중 사라지면 마지막 위치로 이동 후 소멸.
/// </summary>
public class Projectile : MonoBehaviour
{
    private EnemyController _target;
    private Vector3 _lastTargetPos;
    private float _speed;

    // 데미지 정보
    private AttackType _attackType;
    private float _damage;
    private int _stackCount;
    private Vector3 _unitPosition;
    private StatusEffectData _statusEffect;
    private float _statusChance;

    private bool _hasArrived;

    public void Initialize(
        EnemyController target,
        float speed,
        AttackType attackType,
        float damage,
        int stackCount,
        Vector3 unitPosition,
        StatusEffectData statusEffect,
        float statusChance)
    {
        _target = target;
        _lastTargetPos = target.transform.position;
        _speed = speed;
        _attackType = attackType;
        _damage = damage;
        _stackCount = stackCount;
        _unitPosition = unitPosition;
        _statusEffect = statusEffect;
        _statusChance = statusChance;
        _hasArrived = false;
    }

    private void Update()
    {
        if (_hasArrived) return;

        // 타겟이 살아있으면 위치 추적
        Vector3 destination;
        if (_target != null && !_target.IsDead)
        {
            destination = _target.transform.position;
            _lastTargetPos = destination;
        }
        else
        {
            // 타겟 사라짐 → 마지막 위치로 이동 후 소멸
            destination = _lastTargetPos;
        }

        // 이동
        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            _speed * Time.deltaTime
        );

        // 방향 전환 (진행 방향을 바라봄)
        Vector3 dir = destination - transform.position;
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(dir);
        }

        // 도착 체크
        if (Vector3.Distance(transform.position, destination) < 0.1f)
        {
            OnArrival();
        }
    }

    private void OnArrival()
    {
        _hasArrived = true;

        // 타겟이 살아있을 때만 데미지 적용
        if (_target != null && !_target.IsDead)
        {
            AttackResolver.Execute(
                _attackType,
                _target,
                _damage,
                _stackCount,
                _unitPosition,
                _statusEffect,
                _statusChance
            );
        }

        Destroy(gameObject);
    }
}
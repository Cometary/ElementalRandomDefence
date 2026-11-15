using UnityEngine;

/// <summary>
/// 투사체를 생성하고 관리한다.
/// UnitController에서 공격 시 호출된다.
/// </summary>
public class ProjectileManager : MonoBehaviour
{
    public static ProjectileManager Instance { get; private set; }

    [SerializeField] private Projectile _defaultProjectilePrefab;
    [SerializeField] private float _defaultSpeed = 15f;

    private Transform _projectileParent;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 투사체를 담을 부모 오브젝트 생성
        _projectileParent = new GameObject("Projectiles").transform;
    }

    /// <summary>
    /// 투사체를 발사한다.
    /// </summary>
    public void Spawn(
        Vector3 spawnPosition,
        EnemyController target,
        AttackType attackType,
        float damage,
        int stackCount,
        Vector3 unitPosition,
        StatusEffectData statusEffect,
        float statusChance)
    {
        if (target == null || target.IsDead) return;

        Projectile proj = Instantiate(
            _defaultProjectilePrefab,
            spawnPosition,
            Quaternion.identity,
            _projectileParent
        );

        proj.Initialize(
            target,
            _defaultSpeed,
            attackType,
            damage,
            stackCount,
            unitPosition,
            statusEffect,
            statusChance
        );
    }
}
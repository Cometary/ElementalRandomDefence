using System;
using UnityEngine;

/// <summary>
/// 골드를 소비하여 랜덤 유닛을 소환한다.
/// UnitDatabase에서 확률 뽑기 → UnitPlacementManager로 배치.
/// </summary>
public class UnitSummonSystem : MonoBehaviour
{
    public static UnitSummonSystem Instance { get; private set; }

    [SerializeField] private UnitDatabase _unitDatabase;

    public int SummonCost => _unitDatabase != null ? _unitDatabase.summonCost : 0;

    public event Action<UnitData> OnSummonSuccess; // 소환된 유닛 데이터
    public event Action<string> OnSummonFailed;     // 실패 사유

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// 소환을 시도한다. UI의 소환 버튼에서 호출.
    /// </summary>
    public void TrySummon()
    {
        if (GameManager.Instance.IsGameOver)
        {
            OnSummonFailed?.Invoke("게임 오버 상태입니다.");
            return;
        }

        int cost = _unitDatabase.summonCost;

        // 골드 부족 체크
        if (!GameManager.Instance.SpendGold(cost))
        {
            OnSummonFailed?.Invoke("골드가 부족합니다!");
            Debug.Log($"[Summon] 골드 부족! 필요: {cost}, 보유: {GameManager.Instance.Gold}");
            return;
        }

        // 랜덤 유닛 뽑기
        UnitData rolledUnit = _unitDatabase.GetRandomUnit();
        if (rolledUnit == null)
        {
            GameManager.Instance.AddGold(cost);
            OnSummonFailed?.Invoke("소환 가능한 유닛이 없습니다!");
            return;
        }

        // 이미 그리드에 배치된 유닛이면 그 스택에 합류
        bool addedToGrid = UnitPlacementManager.Instance.AddToPlacedUnit(rolledUnit.unitId);

        if (!addedToGrid)
        {
            // 아니면 창고에 보관
            bool stored = StorageManager.Instance.Store(rolledUnit, 1);
            if (!stored)
            {
                GameManager.Instance.AddGold(cost);
                OnSummonFailed?.Invoke("창고가 가득 찼습니다!");
                return;
            }
        }

        Debug.Log($"[소환] {rolledUnit.displayName} ({rolledUnit.tier})");
        OnSummonSuccess?.Invoke(rolledUnit);
    }
}
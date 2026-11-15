using System;
using UnityEngine;

/// <summary>
/// 그리드 슬롯의 잠금/해금을 관리한다.
/// 1칸으로 시작하여 골드를 지불해 최대 25칸까지 확장한다.
/// </summary>
public class GridExpansionManager : MonoBehaviour
{
    public static GridExpansionManager Instance { get; private set; }

    [Header("확장 설정")]
    [SerializeField] private int _startUnlockedCount = 1;
    [SerializeField] private int _baseCost = 10;
    [SerializeField] private float _costMultiplier = 1.12f;

    public int UnlockedCount { get; private set; }
    public int MaxSlots => GridManager.Instance != null
        ? GridManager.Instance.Width * GridManager.Instance.Height : 25;

    /// <summary>
    /// 다음 슬롯 해금 비용. 해금할수록 비싸진다.
    /// </summary>
    public int NextUnlockCost
    {
        get
        {
            if (UnlockedCount >= MaxSlots) return 0;
            return Mathf.RoundToInt(_baseCost * Mathf.Pow(_costMultiplier, UnlockedCount - 1));
        }
    }

    public bool CanExpand => UnlockedCount < MaxSlots;

    public event Action<int> OnSlotUnlocked; // 해금된 총 슬롯 수

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        UnlockedCount = _startUnlockedCount;
    }

    private void Start()
    {
        // 그리드 생성 이후에 초기 상태 적용
        Invoke(nameof(ApplyLockState), 0.1f);
    }

    /// <summary>
    /// 골드를 지불하고 슬롯을 하나 해금한다.
    /// </summary>
    public bool TryUnlockNext()
    {
        if (!CanExpand)
        {
            Debug.Log("[GridExpansion] 모든 슬롯이 해금되었습니다.");
            return false;
        }

        int cost = NextUnlockCost;
        if (!GameManager.Instance.SpendGold(cost))
        {
            Debug.Log($"[GridExpansion] 골드 부족! 필요: {cost}");
            return false;
        }

        UnlockedCount++;
        ApplyLockState();
        OnSlotUnlocked?.Invoke(UnlockedCount);

        Debug.Log($"[GridExpansion] 슬롯 해금! ({UnlockedCount}/{MaxSlots})");
        return true;
    }

    /// <summary>
    /// 해금 순서에 따라 슬롯의 잠금 상태를 적용한다.
    /// 중앙에서 바깥쪽으로 나선형으로 해금된다.
    /// </summary>
    public void ApplyLockState()
    {
        GridManager grid = GridManager.Instance;
        if (grid == null) return;

        var order = GetUnlockOrder(grid.Width, grid.Height);

        for (int i = 0; i < order.Length; i++)
        {
            GridSlot slot = grid.GetSlot(order[i].x, order[i].y);
            if (slot == null) continue;

            bool unlocked = i < UnlockedCount;
            slot.SetLocked(!unlocked);
        }
    }

    /// <summary>
    /// 해금 순서를 반환한다. 중앙부터 나선형으로 확장.
    /// </summary>
    private Vector2Int[] GetUnlockOrder(int width, int height)
    {
        var result = new Vector2Int[width * height];
        int centerX = width / 2;
        int centerY = height / 2;

        var list = new System.Collections.Generic.List<Vector2Int>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                list.Add(new Vector2Int(x, y));

        // 중앙에서 가까운 순으로 정렬
        list.Sort((a, b) =>
        {
            float distA = Mathf.Abs(a.x - centerX) + Mathf.Abs(a.y - centerY);
            float distB = Mathf.Abs(b.x - centerX) + Mathf.Abs(b.y - centerY);
            int cmp = distA.CompareTo(distB);
            if (cmp != 0) return cmp;
            // 거리가 같으면 좌표순
            cmp = a.y.CompareTo(b.y);
            if (cmp != 0) return cmp;
            return a.x.CompareTo(b.x);
        });

        return list.ToArray();
    }
}
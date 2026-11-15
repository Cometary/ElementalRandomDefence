using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [SerializeField] private GridSlot slotPrefab;
    [SerializeField] private Transform slotParent;

    [SerializeField] private int width = 5;
    [SerializeField] private int height = 5;
    [SerializeField] private float cellSize = 1.5f;

    private GridSlot[,] _slots;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        GenerateGrid();
    }

    private void GenerateGrid()
    {
        _slots = new GridSlot[width, height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector3 position = new Vector3(
                    x * cellSize,
                    0,
                    y * cellSize
                );

                GridSlot slot = Instantiate(slotPrefab, position, Quaternion.identity, slotParent);
                slot.Initialize(new Vector2Int(x, y));
                _slots[x, y] = slot;
            }
        }
    }

    /// <summary>
    /// 좌표로 슬롯을 가져온다.
    /// </summary>
    public GridSlot GetSlot(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height)
            return null;

        return _slots[x, y];
    }

    public int Width => width;
    public int Height => height;
}
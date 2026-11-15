using UnityEngine;

/// <summary>
/// 그리드에 분자 결합선과 화학 테마를 적용한다.
/// 슬롯 사이를 연결하는 얇은 선으로 분자 구조 느낌을 준다.
/// </summary>
public class GridVisualizer : MonoBehaviour
{
    [Header("Bond Lines")]
    [SerializeField] private float _bondWidth = 0.03f;
    [SerializeField] private float _bondHeight = 0.02f;
    [SerializeField] private Color _bondColor = new Color(0.3f, 0.6f, 0.8f, 0.4f);

    [Header("Slot Appearance")]
    [SerializeField] private Color _slotColor = new Color(0.15f, 0.2f, 0.25f, 0.9f);
    [SerializeField] private Color _slotEdgeColor = new Color(0.2f, 0.7f, 0.9f, 0.5f);
    [SerializeField] private Color _slotEmission = new Color(0.1f, 0.3f, 0.5f);

    private void Start()
    {
        // GridManager가 Awake에서 그리드를 생성하므로 Start에서 안전하게 접근 가능
        Invoke(nameof(ApplyVisuals), 0.1f);
    }

    /// <summary>
    /// 그리드 슬롯에 화학 테마 머티리얼을 적용하고 결합선을 생성한다.
    /// </summary>
    private void ApplyVisuals()
    {
        GridManager grid = GridManager.Instance;
        if (grid == null) return;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridSlot slot = grid.GetSlot(x, y);
                if (slot == null) continue;

                // 슬롯 색상은 GridSlot.SetLocked()가 관리하므로 여기서는 변경하지 않음

                // 오른쪽 슬롯과 결합선
                if (x < grid.Width - 1)
                {
                    GridSlot right = grid.GetSlot(x + 1, y);
                    if (right != null)
                        CreateBond(slot.transform.position, right.transform.position);
                }

                // 위쪽 슬롯과 결합선
                if (y < grid.Height - 1)
                {
                    GridSlot up = grid.GetSlot(x, y + 1);
                    if (up != null)
                        CreateBond(slot.transform.position, up.transform.position);
                }
            }
        }
    }

    /// <summary>
    /// 화학 테마 슬롯 머티리얼을 생성한다.
    /// </summary>
    private Material CreateSlotMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.SetColor("_BaseColor", _slotColor);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", _slotEmission * 0.3f);
        mat.SetFloat("_Smoothness", 0.7f);
        mat.SetFloat("_Metallic", 0.2f);
        return mat;
    }

    /// <summary>
    /// 두 슬롯 사이에 분자 결합선(얇은 실린더)을 생성한다.
    /// </summary>
    private void CreateBond(Vector3 from, Vector3 to)
    {
        GameObject bond = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bond.name = "MolecularBond";
        bond.transform.SetParent(transform);

        // 콜라이더 제거 (Raycast 간섭 방지)
        Collider col = bond.GetComponent<Collider>();
        if (col != null) Destroy(col);

        // 위치: 두 점의 중간
        Vector3 midPoint = (from + to) * 0.5f;
        midPoint.y = _bondHeight;
        bond.transform.position = midPoint;

        // 크기: 길이 = 두 점 사이 거리, 두께 = bondWidth
        float distance = Vector3.Distance(
            new Vector3(from.x, 0, from.z),
            new Vector3(to.x, 0, to.z)
        );
        bond.transform.localScale = new Vector3(_bondWidth, distance * 0.5f, _bondWidth);

        // 방향: 두 점을 잇는 방향으로 눕히기
        Vector3 direction = (to - from).normalized;
        direction.y = 0;
        bond.transform.up = direction;

        // 머티리얼
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material bondMat = new Material(shader);
        bondMat.SetColor("_BaseColor", _bondColor);
        bondMat.EnableKeyword("_EMISSION");
        bondMat.SetColor("_EmissionColor", _bondColor * 0.4f);
        bondMat.SetFloat("_Smoothness", 0.9f);

        bond.GetComponent<Renderer>().material = bondMat;
    }
}
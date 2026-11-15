using UnityEngine;

/// <summary>
/// 실험실 느낌의 바닥을 생성한다.
/// 어두운 바닥 + 미세한 그리드 패턴.
/// </summary>
public class LabBackground : MonoBehaviour
{
    [Header("Floor Settings")]
    [SerializeField] private float _floorSize = 30f;
    [SerializeField] private Color _floorColor = new Color(0.08f, 0.1f, 0.12f);
    [SerializeField] private Color _floorEmission = new Color(0.02f, 0.03f, 0.04f);

    [Header("Grid Lines")]
    [SerializeField] private bool _showGridLines = true;
    [SerializeField] private float _gridSpacing = 1.5f;
    [SerializeField] private float _gridLineWidth = 0.02f;
    [SerializeField] private Color _gridLineColor = new Color(0.15f, 0.25f, 0.3f, 0.3f);

    private void Start()
    {
        CreateFloor();

        if (_showGridLines)
            CreateGridLines();
    }

    /// <summary>
    /// 어두운 바닥 평면을 생성한다.
    /// </summary>
    private void CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "LabFloor";
        floor.transform.SetParent(transform);

        // 그리드 중앙에 배치 (그리드는 0~6 범위)
        floor.transform.position = new Vector3(3f, -0.01f, 3f);
        floor.transform.localScale = new Vector3(
            _floorSize * 0.1f,
            1f,
            _floorSize * 0.1f
        );

        // Raycast 방지 (드래그 간섭 방지)
        Collider col = floor.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.SetColor("_BaseColor", _floorColor);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", _floorEmission);
        mat.SetFloat("_Smoothness", 0.3f);
        mat.SetFloat("_Metallic", 0.1f);

        floor.GetComponent<Renderer>().material = mat;
    }

    /// <summary>
    /// 바닥에 미세한 그리드 라인을 추가한다.
    /// </summary>
    private void CreateGridLines()
    {
        float halfSize = _floorSize * 0.5f;
        float centerX = 3f;
        float centerZ = 3f;

        Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (lineShader == null) lineShader = Shader.Find("Sprites/Default");

        Material lineMat = new Material(lineShader);
        lineMat.SetColor("_BaseColor", _gridLineColor);

        // 세로 라인
        for (float x = centerX - halfSize; x <= centerX + halfSize; x += _gridSpacing)
        {
            CreateLine(
                new Vector3(x, 0.001f, centerZ - halfSize),
                new Vector3(x, 0.001f, centerZ + halfSize),
                lineMat
            );
        }

        // 가로 라인
        for (float z = centerZ - halfSize; z <= centerZ + halfSize; z += _gridSpacing)
        {
            CreateLine(
                new Vector3(centerX - halfSize, 0.001f, z),
                new Vector3(centerX + halfSize, 0.001f, z),
                lineMat
            );
        }
    }

    private void CreateLine(Vector3 from, Vector3 to, Material mat)
    {
        GameObject lineObj = new GameObject("GridLine");
        lineObj.transform.SetParent(transform);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = mat;
        lr.startWidth = _gridLineWidth;
        lr.endWidth = _gridLineWidth;
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
    }
}
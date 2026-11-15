using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적 이동 경로를 형광 라인으로 시각화한다.
/// 웨이포인트를 따라 바닥에 빛나는 튜브를 그린다.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class PathVisualizer : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private List<Transform> _waypoints;

    [Header("Line Settings")]
    [SerializeField] private float _lineWidth = 0.15f;
    [SerializeField] private float _lineHeight = 0.05f;
    [SerializeField] private Color _lineColor = new Color(0.2f, 0.8f, 0.4f, 0.6f);
    [SerializeField] private Color _emissionColor = new Color(0.1f, 1f, 0.3f);

    private LineRenderer _lineRenderer;

    private void Start()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        SetupLine();
        DrawPath();
    }

    /// <summary>
    /// LineRenderer 기본 설정.
    /// </summary>
    private void SetupLine()
    {
        // 발광 머티리얼 생성 (URP 호환)
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material emissiveMat = new Material(shader);
        emissiveMat.SetColor("_BaseColor", _lineColor);
        emissiveMat.EnableKeyword("_EMISSION");
        emissiveMat.SetColor("_EmissionColor", _emissionColor * 0.5f);
        emissiveMat.SetFloat("_Smoothness", 0.8f);

        _lineRenderer.material = emissiveMat;
        _lineRenderer.startWidth = _lineWidth;
        _lineRenderer.endWidth = _lineWidth;
        _lineRenderer.useWorldSpace = true;
        _lineRenderer.numCornerVertices = 4;
        _lineRenderer.numCapVertices = 4;
        _lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _lineRenderer.receiveShadows = false;
    }

    /// <summary>
    /// 웨이포인트를 따라 경로를 그린다.
    /// </summary>
    private void DrawPath()
    {
        if (_waypoints == null || _waypoints.Count < 2)
        {
            _lineRenderer.positionCount = 0;
            return;
        }

        _lineRenderer.positionCount = _waypoints.Count;

        for (int i = 0; i < _waypoints.Count; i++)
        {
            Vector3 pos = _waypoints[i].position;
            pos.y = _lineHeight;
            _lineRenderer.SetPosition(i, pos);
        }
    }
}
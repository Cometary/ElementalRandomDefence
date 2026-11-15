using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 유닛의 시각적 표현을 관리한다.
/// - 등급별 머티리얼 색상
/// - 유닛 위에 이름 + 스택 수 표시
/// </summary>
public class UnitVisual : MonoBehaviour
{
    [SerializeField] private TierColorConfig _tierColors;

    [Tooltip("모델에 등급 색상을 입힐지 여부. 3D 모델 사용 시 꺼두세요.")]
    [SerializeField] private bool _applyTierColorToModel = false;

    private UnitController _unit;
    private Renderer _renderer;
    private Text _labelText;
    private Canvas _labelCanvas;

    private void Awake()
    {
        _unit = GetComponent<UnitController>();
        _renderer = GetComponent<Renderer>();
    }

    private void Start()
    {
        if (_unit != null)
        {
            _unit.OnStackChanged += OnStackChanged;
            CreateLabel();
            ApplyTierColor();
            UpdateLabel();
        }
    }

    private void OnDestroy()
    {
        if (_unit != null)
            _unit.OnStackChanged -= OnStackChanged;
    }

    /// <summary>
    /// Initialize 이후 호출용. Start보다 늦게 데이터가 설정될 수 있으므로.
    /// </summary>
    private void LateUpdate()
    {
        // UnitData가 설정된 후 한 번만 초기화
        if (_unit.UnitData != null && _labelCanvas == null)
        {
            CreateLabel();
            ApplyTierColor();
            UpdateLabel();
        }

        // 라벨이 항상 카메라를 향하도록
        if (_labelCanvas != null && Camera.main != null)
        {
            _labelCanvas.transform.rotation = Camera.main.transform.rotation;
        }
    }

    /// <summary>
    /// 등급 색상을 모델에 입힌다.
    /// 3D 모델에 자체 텍스처가 있으면 색이 덮어씌워지므로 기본적으로 비활성화.
    /// 기본 도형(Sphere 등)을 쓸 때만 켜면 된다.
    /// </summary>
    private void ApplyTierColor()
    {
        if (!_applyTierColorToModel) return;
        if (_renderer == null || _unit.UnitData == null || _tierColors == null)
            return;

        Color color = _tierColors.GetColor(_unit.UnitData.tier);
        _renderer.material.color = color;
    }

    private void CreateLabel()
    {
        if (_labelCanvas != null || _unit.UnitData == null)
            return;

        // 월드 스페이스 캔버스 생성
        GameObject canvasObj = new GameObject("UnitLabel");
        canvasObj.transform.SetParent(transform);
        canvasObj.transform.localPosition = Vector3.up * 0.8f;

        _labelCanvas = canvasObj.AddComponent<Canvas>();
        _labelCanvas.renderMode = RenderMode.WorldSpace;

        RectTransform canvasRect = _labelCanvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(2f, 0.5f);
        canvasRect.localScale = Vector3.one * 0.01f;

        // 텍스트 생성
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);

        _labelText = textObj.AddComponent<Text>();
        _labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _labelText.fontSize = 28;
        _labelText.alignment = TextAnchor.MiddleCenter;
        _labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
        _labelText.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform textRect = _labelText.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(200f, 50f);
        textRect.localPosition = Vector3.zero;

        // 등급 색상을 텍스트에도 적용
        if (_tierColors != null)
            _labelText.color = _tierColors.GetColor(_unit.UnitData.tier);
        else
            _labelText.color = Color.white;
    }

    private void UpdateLabel()
    {
        if (_labelText == null || _unit.UnitData == null) return;

        string name = _unit.UnitData.displayName;
        int stack = _unit.StackCount;

        _labelText.text = stack > 1 ? $"{name} x{stack}" : name;
    }

    private void OnStackChanged(int newStack)
    {
        UpdateLabel();
    }
}
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 윈도우 OS 스타일의 드래그 가능한 패널.
/// 상단 타이틀바를 잡고 드래그하여 이동.
/// 우측 상단 X 버튼으로 닫기.
/// AddWindowBar()로 타이틀바를 코드에서 자동 생성한다.
/// </summary>
public class DraggablePanel : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    [Header("Window Settings")]
    [SerializeField] private string _windowTitle = "창";
    [SerializeField] private bool _clampToScreen = true;

    [Header("Colors")]
    [SerializeField] private Color _barColor = new Color(0.15f, 0.15f, 0.2f, 1f);
    [SerializeField] private Color _titleColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private Color _closeBtnColor = new Color(0.8f, 0.2f, 0.2f, 1f);

    private RectTransform _panelRect;
    private RectTransform _barRect;
    private Canvas _canvas;
    private Vector2 _dragOffset;
    private bool _barCreated;

    private void Awake()
    {
        _panelRect = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
    }

    private void Start()
    {
        if (!_barCreated)
            CreateWindowBar();
    }

    /// <summary>
    /// 타이틀바, 제목 텍스트, X 닫기 버튼을 코드로 생성한다.
    /// 패널 상단에 자동 배치된다.
    /// </summary>
    private void CreateWindowBar()
    {
        _barCreated = true;
        float barHeight = 26f;

        // === 타이틀바 배경 ===
        GameObject barObj = new GameObject("WindowBar");
        barObj.transform.SetParent(transform, false);
        barObj.transform.SetAsFirstSibling();

        Image barImage = barObj.AddComponent<Image>();
        barImage.color = _barColor;

        _barRect = barObj.GetComponent<RectTransform>();
        // 상단에 좌우 스트레치
        _barRect.anchorMin = new Vector2(0, 1);
        _barRect.anchorMax = new Vector2(1, 1);
        _barRect.pivot = new Vector2(0.5f, 1f);
        _barRect.offsetMin = new Vector2(0, -barHeight);
        _barRect.offsetMax = new Vector2(0, 0);

        // === 제목 텍스트 ===
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(barObj.transform, false);

        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = _windowTitle;
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 14;
        titleText.color = _titleColor;
        titleText.alignment = TextAnchor.MiddleLeft;

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = new Vector2(8, 0);
        titleRect.offsetMax = new Vector2(-30, 0);

        // === X 닫기 버튼 ===
        GameObject closeBtnObj = new GameObject("CloseButton");
        closeBtnObj.transform.SetParent(barObj.transform, false);

        Image closeBg = closeBtnObj.AddComponent<Image>();
        closeBg.color = _closeBtnColor;

        Button closeBtn = closeBtnObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(ClosePanel);

        RectTransform closeRect = closeBtnObj.GetComponent<RectTransform>();
        // 우측 상단 고정
        closeRect.anchorMin = new Vector2(1, 0);
        closeRect.anchorMax = new Vector2(1, 1);
        closeRect.pivot = new Vector2(1, 0.5f);
        closeRect.offsetMin = new Vector2(-26, 2);
        closeRect.offsetMax = new Vector2(-2, -2);

        // X 텍스트
        GameObject xTextObj = new GameObject("XText");
        xTextObj.transform.SetParent(closeBtnObj.transform, false);

        Text xText = xTextObj.AddComponent<Text>();
        xText.text = "✕";
        xText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        xText.fontSize = 14;
        xText.color = Color.white;
        xText.alignment = TextAnchor.MiddleCenter;

        RectTransform xRect = xTextObj.GetComponent<RectTransform>();
        xRect.anchorMin = Vector2.zero;
        xRect.anchorMax = Vector2.one;
        xRect.offsetMin = Vector2.zero;
        xRect.offsetMax = Vector2.zero;

        // === 패널 콘텐츠를 타이틀바 아래로 밀기 ===
        // 기존 콘텐츠에 상단 패딩 추가
        VerticalLayoutGroup layout = GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            var padding = layout.padding;
            padding.top += (int)barHeight;
            layout.padding = padding;
        }
    }

    /// <summary>
    /// 패널을 닫는다 (비활성화).
    /// </summary>
    private void ClosePanel()
    {
        gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // 타이틀바 영역에서만 드래그 시작
        if (_barRect != null && !RectTransformUtility.RectangleContainsScreenPoint(
            _barRect, eventData.position, eventData.pressEventCamera))
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _panelRect.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);

        _dragOffset = (Vector2)_panelRect.localPosition - localPoint;
        _panelRect.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 타이틀바를 잡았을 때만 드래그
        if (_barRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _panelRect.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);

        Vector2 newPos = localPoint + _dragOffset;

        if (_clampToScreen)
            newPos = ClampToCanvas(newPos);

        _panelRect.localPosition = newPos;
    }

    private Vector2 ClampToCanvas(Vector2 position)
    {
        if (_canvas == null) return position;

        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
        Vector2 canvasSize = canvasRect.rect.size;
        Vector2 panelSize = _panelRect.rect.size;
        Vector2 pivot = _panelRect.pivot;

        float minX = -canvasSize.x * 0.5f + panelSize.x * pivot.x;
        float maxX = canvasSize.x * 0.5f - panelSize.x * (1f - pivot.x);
        float minY = -canvasSize.y * 0.5f + panelSize.y * pivot.y;
        float maxY = canvasSize.y * 0.5f - panelSize.y * (1f - pivot.y);

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        return position;
    }
}
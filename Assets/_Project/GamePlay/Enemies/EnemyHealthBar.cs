using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 적 머리 위에 HP바와 상태이상 아이콘을 표시한다.
/// 월드 스페이스 캔버스를 코드로 생성하여 프리팹 수정을 최소화한다.
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float _barHeight = 1.2f;
    [SerializeField] private float _barWidth = 1.0f;
    [SerializeField] private float _barThickness = 0.08f;

    [Header("Colors")]
    [SerializeField] private Color _hpColor = new Color(0.2f, 0.8f, 0.2f);
    [SerializeField] private Color _hpBgColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
    [SerializeField] private Color _bossHpColor = new Color(0.9f, 0.2f, 0.2f);

    private EnemyController _enemy;
    private StatusEffectHandler _statusHandler;
    private Canvas _canvas;
    private Image _hpFill;
    private RectTransform _fillRect;
    private Transform _iconParent;

    // 상태이상 아이콘 색상
    private static readonly Dictionary<StatusType, Color> StatusColors = new()
    {
        { StatusType.Poison, new Color(0.4f, 0.9f, 0.2f) },
        { StatusType.Burn, new Color(1f, 0.4f, 0.1f) },
        { StatusType.Corrosion, new Color(0.7f, 0.5f, 0.9f) },
        { StatusType.Slow, new Color(0.3f, 0.6f, 1f) },
        { StatusType.Stun, new Color(1f, 1f, 0.3f) },
        { StatusType.DefenseBreak, new Color(1f, 0.7f, 0.7f) }
    };

    // 상태이상 아이콘 문자
    private static readonly Dictionary<StatusType, string> StatusSymbols = new()
    {
        { StatusType.Poison, "제" },
        { StatusType.Burn, "화" },
        { StatusType.Corrosion, "약" },
        { StatusType.Slow, "감" },
        { StatusType.Stun, "기" },
        { StatusType.DefenseBreak, "방" }
    };

    private readonly Dictionary<StatusType, GameObject> _activeIcons = new();

    private void Awake()
    {
        _enemy = GetComponent<EnemyController>();
        _statusHandler = GetComponent<StatusEffectHandler>();
    }

    private void Start()
    {
        CreateUI();
    }

    private void LateUpdate()
    {
        if (_enemy == null || _enemy.IsDead)
        {
            if (_canvas != null)
                _canvas.gameObject.SetActive(false);
            return;
        }

        UpdateHpBar();
        UpdateStatusIcons();

        // 카메라를 향하도록 회전
        if (_canvas != null && Camera.main != null)
        {
            _canvas.transform.rotation = Camera.main.transform.rotation;
        }
    }

    /// <summary>
    /// HP바와 아이콘 영역을 코드로 생성한다.
    /// </summary>
    private void CreateUI()
    {
        // 월드 스페이스 캔버스
        GameObject canvasObj = new GameObject("HealthBarCanvas");
        canvasObj.transform.SetParent(transform);
        canvasObj.transform.localPosition = Vector3.up * _barHeight;

        _canvas = canvasObj.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;

        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(_barWidth * 100f, 30f);
        canvasRect.localScale = Vector3.one * 0.01f;

        // HP바 배경
        GameObject bgObj = new GameObject("HpBg");
        bgObj.transform.SetParent(canvasObj.transform, false);

        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = _hpBgColor;

        RectTransform bgRect = bgImage.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(_barWidth * 100f, _barThickness * 100f);
        bgRect.localPosition = Vector3.zero;

        // HP바 채우기
        GameObject fillObj = new GameObject("HpFill");
        fillObj.transform.SetParent(bgObj.transform, false);

        _hpFill = fillObj.AddComponent<Image>();
        // 장갑 타입 색상으로 표시
        _hpFill.color = ArmorDamageTable.GetArmorColor(_enemy.ArmorType);

        _fillRect = _hpFill.GetComponent<RectTransform>();
        _fillRect.anchorMin = new Vector2(0, 0);
        _fillRect.anchorMax = new Vector2(1, 1);
        _fillRect.offsetMin = Vector2.zero;
        _fillRect.offsetMax = Vector2.zero;
        _fillRect.pivot = new Vector2(0, 0.5f);

        // 상태이상 아이콘 부모
        GameObject iconParentObj = new GameObject("StatusIcons");
        iconParentObj.transform.SetParent(canvasObj.transform, false);

        RectTransform iconRect = iconParentObj.AddComponent<RectTransform>();
        iconRect.sizeDelta = new Vector2(_barWidth * 100f, 15f);
        iconRect.localPosition = new Vector3(0, -(_barThickness * 100f * 0.5f + 10f), 0);

        HorizontalLayoutGroup layout = iconParentObj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 2f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        _iconParent = iconParentObj.transform;
    }

    private void UpdateHpBar()
    {
        if (_fillRect == null || _enemy.Data == null) return;

        float ratio = _enemy.MaxHp > 0 ? _enemy.CurrentHp / _enemy.MaxHp : 0f;
        ratio = Mathf.Clamp01(ratio);

        _fillRect.anchorMax = new Vector2(ratio, 1);

        // 장갑 색상 유지, 체력이 낮으면 어둡게
        Color armorColor = ArmorDamageTable.GetArmorColor(_enemy.ArmorType);
        if (ratio < 0.3f)
            _hpFill.color = armorColor * 0.6f;
        else
            _hpFill.color = armorColor;
    }

    private void UpdateStatusIcons()
    {
        if (_statusHandler == null || _iconParent == null) return;

        // 각 상태이상 타입에 대해 아이콘 표시/숨기기
        foreach (var kvp in StatusSymbols)
        {
            StatusType type = kvp.Key;
            bool hasEffect = _statusHandler.HasEffect(type);

            if (hasEffect && !_activeIcons.ContainsKey(type))
            {
                // 아이콘 생성
                GameObject iconObj = CreateStatusIcon(type);
                _activeIcons[type] = iconObj;
            }
            else if (!hasEffect && _activeIcons.ContainsKey(type))
            {
                // 아이콘 제거
                Destroy(_activeIcons[type]);
                _activeIcons.Remove(type);
            }
        }
    }

    /// <summary>
    /// 상태이상 아이콘을 생성한다.
    /// </summary>
    private GameObject CreateStatusIcon(StatusType type)
    {
        GameObject iconObj = new GameObject($"Icon_{type}");
        iconObj.transform.SetParent(_iconParent, false);

        Image bg = iconObj.AddComponent<Image>();
        bg.color = new Color(0, 0, 0, 0.6f);

        RectTransform rect = bg.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(14f, 14f);

        // 텍스트 라벨
        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(iconObj.transform, false);

        Text label = textObj.AddComponent<Text>();
        label.text = StatusSymbols[type];
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 10;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = StatusColors[type];

        RectTransform textRect = label.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(14f, 14f);
        textRect.localPosition = Vector3.zero;

        return iconObj;
    }
}
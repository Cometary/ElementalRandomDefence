using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 학원별 강화 UI.
/// 6개 학원 × 3종 강화를 버튼으로 표시한다.
/// </summary>
public class SchoolUpgradeUI : MonoBehaviour
{
    [Header("패널")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _contentParent;
    [SerializeField] private Button _slotButtonPrefab;

    [Header("토글")]
    [SerializeField] private Button _toggleButton;
    [SerializeField] private Text _toggleButtonText;

    private void Start()
    {
        if (_panel != null) _panel.SetActive(false);

        if (_toggleButton != null)
            _toggleButton.onClick.AddListener(TogglePanel);

        if (SchoolUpgradeManager.Instance != null)
            SchoolUpgradeManager.Instance.OnUpgradeChanged += RefreshList;

        if (GameManager.Instance != null)
            GameManager.Instance.OnGoldChanged += (_) => RefreshList();
    }

    private void OnDestroy()
    {
        if (SchoolUpgradeManager.Instance != null)
            SchoolUpgradeManager.Instance.OnUpgradeChanged -= RefreshList;
    }

    private void TogglePanel()
    {
        if (_panel == null) return;

        bool newState = !_panel.activeSelf;
        _panel.SetActive(newState);

        if (newState) RefreshList();
    }

    /// <summary>
    /// 학원별 강화 목록을 표시한다.
    /// </summary>
    private void RefreshList()
    {
        if (_contentParent == null || !_panel.activeSelf) return;

        for (int i = _contentParent.childCount - 1; i >= 0; i--)
            Destroy(_contentParent.GetChild(i).gameObject);

        var families = new[] {
            UnitFamily.Metal, UnitFamily.Salt, UnitFamily.Water,
            UnitFamily.Organic, UnitFamily.Acid, UnitFamily.Gas
        };

        var types = new[] {
            SchoolUpgradeManager.UpgradeType.Damage,
            SchoolUpgradeManager.UpgradeType.AttackSpeed,
            SchoolUpgradeManager.UpgradeType.StatusChance
        };

        foreach (var fam in families)
        {
            CreateHeader(fam);

            foreach (var type in types)
            {
                CreateUpgradeButton(fam, type);
            }
        }
    }

    private void CreateHeader(UnitFamily family)
    {
        Button header = Instantiate(_slotButtonPrefab, _contentParent);
        header.gameObject.SetActive(true);
        header.interactable = false;

        Image img = header.GetComponent<Image>();
        if (img != null) img.color = GetFamilyColor(family) * 0.4f;

        Text text = header.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = $"━ {GetFamilyName(family)} ━";
            text.fontSize = 14;
            text.fontStyle = FontStyle.Bold;
            text.color = GetFamilyColor(family);
            text.alignment = TextAnchor.MiddleCenter;
        }

        SetHeight(header.gameObject, 26);
    }

    private void CreateUpgradeButton(UnitFamily family, SchoolUpgradeManager.UpgradeType type)
    {
        var mgr = SchoolUpgradeManager.Instance;
        if (mgr == null) return;

        Button btn = Instantiate(_slotButtonPrefab, _contentParent);
        btn.gameObject.SetActive(true);

        int level = mgr.GetLevel(family, type);
        int cost = mgr.GetUpgradeCost(family, type);
        bool canUpgrade = mgr.CanUpgrade(family, type);
        bool canAfford = GameManager.Instance != null && GameManager.Instance.Gold >= cost;

        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.color = canUpgrade && canAfford
                ? new Color(0.15f, 0.3f, 0.2f, 0.95f)
                : new Color(0.15f, 0.15f, 0.2f, 0.95f);
        }

        Text text = btn.GetComponentInChildren<Text>();
        if (text != null)
        {
            string costStr = canUpgrade ? $"{cost}G" : "MAX";
            text.text = $"  {SchoolUpgradeManager.GetTypeName(type)} {mgr.GetEffectText(family, type)}  Lv.{level}/{mgr.MaxLevel}  [{costStr}]";
            text.fontSize = 12;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = canUpgrade && canAfford ? Color.white : new Color(0.6f, 0.6f, 0.6f);
        }

        SetHeight(btn.gameObject, 28);

        btn.interactable = canUpgrade && canAfford;
        btn.onClick.AddListener(() => mgr.TryUpgrade(family, type));
    }

    private void SetHeight(GameObject obj, float height)
    {
        LayoutElement le = obj.GetComponent<LayoutElement>();
        if (le == null) le = obj.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }

    private string GetFamilyName(UnitFamily f) => f switch
    {
        UnitFamily.Metal => "아비도스",
        UnitFamily.Salt => "백귀야행",
        UnitFamily.Water => "트리니티",
        UnitFamily.Organic => "게헨나",
        UnitFamily.Acid => "밀레니엄",
        UnitFamily.Gas => "기타 학원",
        _ => f.ToString()
    };

    private Color GetFamilyColor(UnitFamily f) => f switch
    {
        UnitFamily.Metal => new Color(0.9f, 0.8f, 0.4f),
        UnitFamily.Salt => new Color(0.8f, 0.5f, 0.9f),
        UnitFamily.Water => new Color(0.4f, 0.7f, 1f),
        UnitFamily.Organic => new Color(1f, 0.5f, 0.5f),
        UnitFamily.Acid => new Color(0.4f, 0.9f, 0.9f),
        UnitFamily.Gas => new Color(0.8f, 0.8f, 0.8f),
        _ => Color.white
    };
}
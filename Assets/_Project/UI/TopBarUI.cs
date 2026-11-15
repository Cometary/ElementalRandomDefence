using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 상단 액션 바.
/// 소환, 칸 확장, 강화 버튼을 표시한다.
/// </summary>
public class TopBarUI : MonoBehaviour
{
    [Header("버튼 참조")]
    [SerializeField] private Button _summonBtn;
    [SerializeField] private Text _summonText;

    [SerializeField] private Button _expandBtn;
    [SerializeField] private Text _expandText;

    private void Start()
    {
        StyleButton(_summonBtn, new Color(0.15f, 0.3f, 0.15f));
        StyleButton(_expandBtn, new Color(0.15f, 0.25f, 0.3f));

        if (_summonBtn != null)
            _summonBtn.onClick.AddListener(OnSummonClicked);

        if (_expandBtn != null)
            _expandBtn.onClick.AddListener(OnExpandClicked);

        if (GameManager.Instance != null)
            GameManager.Instance.OnGoldChanged += UpdateTexts;

        if (GridExpansionManager.Instance != null)
            GridExpansionManager.Instance.OnSlotUnlocked += (_) => UpdateTexts(0);

        UpdateTexts(0);
    }

    /// <summary>
    /// 버튼 텍스트를 갱신한다.
    /// </summary>
    private void UpdateTexts(int _)
    {
        if (_summonText != null && UnitSummonSystem.Instance != null)
            _summonText.text = $"소환\n({UnitSummonSystem.Instance.SummonCost}G)";

        if (_expandText != null && GridExpansionManager.Instance != null)
        {
            var exp = GridExpansionManager.Instance;
            if (exp.CanExpand)
                _expandText.text = $"칸 확장\n({exp.NextUnlockCost}G)";
            else
                _expandText.text = "칸 확장\n완료";

            if (_expandBtn != null)
                _expandBtn.interactable = exp.CanExpand;
        }
    }

    private void OnSummonClicked()
    {
        if (UnitSummonSystem.Instance != null)
            UnitSummonSystem.Instance.TrySummon();
    }

    private void OnExpandClicked()
    {
        if (GridExpansionManager.Instance != null)
            GridExpansionManager.Instance.TryUnlockNext();
    }

    /// <summary>
    /// 버튼 배경색을 설정하고 텍스트를 밝게 한다.
    /// </summary>
    private void StyleButton(Button btn, Color bgColor)
    {
        if (btn == null) return;

        Image img = btn.GetComponent<Image>();
        if (img != null) img.color = bgColor;

        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        btn.colors = colors;

        Text txt = btn.GetComponentInChildren<Text>();
        if (txt != null) txt.color = Color.white;
    }
}
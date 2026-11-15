using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 선택한 유닛의 상세 정보를 표시하는 UI 패널.
/// 합성 가능 여부를 바로 보여주고, 가능하면 원클릭으로 합성한다.
/// </summary>
public class UnitInfoPanel : MonoBehaviour
{
    public static UnitInfoPanel Instance { get; private set; }

    [SerializeField] private GameObject _panel;
    [SerializeField] private Text _nameText;
    [SerializeField] private Text _tierText;
    [SerializeField] private Text _statsText;
    [SerializeField] private TierColorConfig _tierColors;

    [Header("자동 레이아웃")]
    [Tooltip("체크하면 코드에서 세로 레이아웃을 강제 적용해 요소가 겹치지 않는다.")]
    [SerializeField] private bool _autoLayout = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (_panel != null)
            _panel.SetActive(false);

        if (_autoLayout)
            ApplyAutoLayout();
    }

    /// <summary>
    /// 패널 안의 요소들(이름, 등급, 스탯, 버튼)을 세로로 자동 정렬한다.
    /// Inspector에서 위치를 잘못 잡아도 겹치지 않도록 보정한다.
    /// </summary>
    private void ApplyAutoLayout()
    {
        if (_panel == null) return;

        // 텍스트/버튼들의 공통 부모를 찾는다 (보통 panel 바로 아래)
        Transform contentRoot = _panel.transform;

        // 이미 레이아웃 그룹이 있으면 건드리지 않음
        if (contentRoot.GetComponent<VerticalLayoutGroup>() != null) return;

        VerticalLayoutGroup layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 40, 12); // 상단은 타이틀바 공간 확보
        layout.spacing = 6;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // 각 자식에 LayoutElement를 붙여 높이를 지정
        SetLayoutHeight(_nameText, 30);
        SetLayoutHeight(_tierText, 24);
        SetLayoutHeight(_statsText, 200);

        ContentSizeFitter fitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void SetLayoutHeight(Component comp, float height)
    {
        if (comp == null) return;
        GameObject obj = comp.gameObject;

        LayoutElement le = obj.GetComponent<LayoutElement>();
        if (le == null) le = obj.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }

    /// <summary>
    /// 그리드에 배치된 유닛의 정보를 표시한다.
    /// </summary>
    public void Show(UnitController unit)
    {
        if (unit == null || unit.UnitData == null)
        {
            Hide();
            return;
        }

        Render(unit.UnitData, unit.StackCount,
            unit.GetEffectiveDamage(),
            unit.GetEffectiveAttackSpeed(),
            unit.GetEffectiveRange(),
            unit.GetEffectiveStatusChance());
    }

    /// <summary>
    /// 창고에 있는 유닛(그리드에 없는 유닛)의 정보를 표시한다.
    /// 학원 강화는 배치 여부와 상관없이 적용되므로 같은 수치로 계산한다.
    /// </summary>
    public void ShowData(UnitData data, int stackCount)
    {
        if (data == null)
        {
            Hide();
            return;
        }

        float damage = data.attackDamage;
        float speed = data.attackSpeed;
        float statusChance = data.statusEffectChance;

        if (SchoolUpgradeManager.Instance != null)
        {
            damage *= SchoolUpgradeManager.Instance.GetDamageMultiplier(data.family);
            speed *= SchoolUpgradeManager.Instance.GetAttackSpeedMultiplier(data.family);
            statusChance += SchoolUpgradeManager.Instance.GetStatusChanceBonus(data.family);
        }

        Render(data, stackCount, damage, speed, data.attackRange, Mathf.Clamp01(statusChance));
    }

    /// <summary>
    /// 패널 내용을 채운다. Show / ShowData가 공통으로 사용한다.
    /// </summary>
    private void Render(UnitData data, int stackCount,
        float damage, float attackSpeed, float range, float statusChance)
    {
        if (_panel != null)
            _panel.SetActive(true);

        if (_nameText != null)
            _nameText.text = $"{data.displayName} x{stackCount}";

        if (_tierText != null)
        {
            _tierText.text = _tierColors != null
                ? _tierColors.GetTierName(data.tier)
                : data.tier.ToString();

            if (_tierColors != null)
                _tierText.color = _tierColors.GetColor(data.tier);
        }

        if (_statsText == null) return;

        string attackType = GetAttackTypeName(data.attackType);
        string targeting = GetTargetingName(data.targetingType);
        string familyName = GetFamilyName(data.family);
        string status = data.statusEffect != null
            ? $"{data.statusEffect.displayName} ({statusChance * 100f:F0}%)"
            : "없음";

        // 이 유닛이 재료로 들어가는 레시피 개수 (자세한 내용은 하단 바)
        int recipeCount = MergeSystem.Instance != null
            ? MergeSystem.Instance.CountRecipesUsing(data) : 0;
        string merge = recipeCount > 0
            ? $"{recipeCount}개 (하단 바에서 선택)"
            : "불가 (최종 등급)";

        _statsText.text =
            $"학원: {familyName}\n" +
            $"공격력: {FormatStat(data.attackDamage, damage)}\n" +
            $"공속: {FormatStat(data.attackSpeed, attackSpeed)}/초\n" +
            $"사거리: {FormatStat(data.attackRange, range)}\n" +
            $"공격 타입: {attackType}\n" +
            $"타겟팅: {targeting}\n" +
            $"상태이상: {status}\n" +
            $"훈련: {merge}";
    }

    public void Hide()
    {
        if (_panel != null)
            _panel.SetActive(false);
    }

    private string FormatStat(float baseVal, float effectiveVal)
    {
        if (Mathf.Approximately(baseVal, effectiveVal))
            return $"{baseVal:F1}";
        return $"{effectiveVal:F1} ({baseVal:F1}+{effectiveVal - baseVal:F1})";
    }

    private static string GetAttackTypeName(AttackType type)
    {
        return type switch
        {
            AttackType.Single => "단일",
            AttackType.Splash => "범위",
            AttackType.Chain => "연쇄",
            AttackType.Field => "장판",
            _ => type.ToString()
        };
    }

    private static string GetTargetingName(TargetingType type)
    {
        return type switch
        {
            TargetingType.First => "선두 우선",
            TargetingType.HighestHP => "고체력 우선",
            TargetingType.LowestHP => "저체력 우선",
            TargetingType.BossFirst => "보스 우선",
            TargetingType.UnpoisonedFirst => "미제압 우선",
            _ => type.ToString()
        };
    }

    private static string GetFamilyName(UnitFamily family)
    {
        return family switch
        {
            UnitFamily.Water => "트리니티",
            UnitFamily.Salt => "백귀야행",
            UnitFamily.Gas => "기타 학원",
            UnitFamily.Acid => "밀레니엄",
            UnitFamily.Metal => "아비도스",
            UnitFamily.Organic => "게헨나",
            _ => family.ToString()
        };
    }
}
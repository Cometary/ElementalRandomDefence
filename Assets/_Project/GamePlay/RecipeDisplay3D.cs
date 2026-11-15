using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 3D 공간에 실제 캐릭터 모델을 배치하여 합성표를 시각적으로 표시한다.
/// A + B = C 형태로 나열하며, 카메라가 해당 공간으로 이동하여 확인한다.
/// </summary>
public class RecipeDisplay3D : MonoBehaviour
{
    public static RecipeDisplay3D Instance { get; private set; }

    [Header("배치 위치")]
    [SerializeField] private Vector3 _displayOrigin = new Vector3(50f, 0f, 0f);
    [SerializeField] private float _rowSpacing = 3f;
    [SerializeField] private float _familySpacing = 4f;
    [SerializeField] private float _itemSpacing = 2.5f;

    [Header("모델 설정")]
    [SerializeField] private float _modelScale = 1f;
    [SerializeField] private UnitController _fallbackPrefab;

    [Header("참조")]
    [SerializeField] private TierColorConfig _tierColors;
    [SerializeField] private Font _labelFont;

    [Header("카메라 전환")]
    [SerializeField] private TopDownCamera _camera;
    [SerializeField] private Button _toggleButton;
    [SerializeField] private Text _toggleButtonText;

    private bool _isViewing;
    private Transform _displayRoot;
    private bool _isBuilt;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (_toggleButton != null)
            _toggleButton.onClick.AddListener(ToggleView);

        UpdateButtonText();
        BuildDisplay();
    }

    /// <summary>
    /// 합성표 공간과 전투 맵을 오간다. Unity 버튼 OnClick에서 호출 가능.
    /// </summary>
    public void ToggleView()
    {
        _isViewing = !_isViewing;

        if (_camera != null)
        {
            if (_isViewing)
                _camera.MoveToRecipeArea(_displayOrigin);
            else
                _camera.ReturnToBattleArea();
        }

        UpdateButtonText();
    }

    private void UpdateButtonText()
    {
        if (_toggleButtonText != null)
            _toggleButtonText.text = _isViewing ? "전투맵" : "합성표";
    }

    /// <summary>
    /// 3D 공간에 합성표를 배치한다.
    /// 학원별로 행을 나누고, 각 행에 A + B = C 형태로 나열.
    /// </summary>
    private void BuildDisplay()
    {
        if (_isBuilt || MergeSystem.Instance == null || MergeSystem.Instance.Database == null) return;
        _isBuilt = true;

        GameObject rootObj = new GameObject("RecipeDisplay3D_Root");
        rootObj.transform.position = _displayOrigin;
        _displayRoot = rootObj.transform;

        var db = MergeSystem.Instance.Database;

        // 결과 유닛의 학원별로 그룹핑
        var families = new Dictionary<UnitFamily, List<MergeRecipe>>();
        foreach (var recipe in db.recipes)
        {
            if (recipe.result == null) continue;
            var fam = recipe.result.family;
            if (!families.ContainsKey(fam)) families[fam] = new List<MergeRecipe>();
            families[fam].Add(recipe);
        }

        var order = new[] {
            UnitFamily.Metal, UnitFamily.Salt, UnitFamily.Water,
            UnitFamily.Organic, UnitFamily.Acid, UnitFamily.Gas
        };

        // 학원마다 필요한 최대 재료 슬롯 수에 맞춰 폭을 계산
        float currentX = 0f;

        foreach (var fam in order)
        {
            if (!families.ContainsKey(fam)) continue;

            var recipes = families[fam];
            recipes.Sort((a, b) => a.result.tier.CompareTo(b.result.tier));

            int maxSlots = 1;
            foreach (var r in recipes)
                maxSlots = Mathf.Max(maxSlots, r.ingredients.Count);

            // 폭 = (재료 슬롯 수 + 결과 1칸) * 간격 + 여백
            float familyWidth = (maxSlots + 1) * _itemSpacing + _familySpacing;

            CreateLabel(GetFamilyName(fam),
                new Vector3(currentX + familyWidth * 0.4f, 1f, _rowSpacing * 1.5f),
                GetFamilyColor(fam), 50);

            float currentZ = 0f;
            foreach (var recipe in recipes)
            {
                CreateRecipeRow(recipe, currentX, currentZ);
                currentZ -= _rowSpacing;
            }

            currentX += familyWidth;
        }
    }

    /// <summary>
    /// 합성 한 줄을 배치한다: 재료들(각기 다를 수 있음) = 결과
    /// </summary>
    private void CreateRecipeRow(MergeRecipe recipe, float startX, float zPos)
    {
        float x = startX;

        for (int i = 0; i < recipe.ingredients.Count; i++)
        {
            var ing = recipe.ingredients[i];
            if (ing.unit == null) continue;

            SpawnModel(ing.unit, new Vector3(x, 0f, zPos));

            CreateLabel(ing.unit.displayName,
                        new Vector3(x, -1.2f, zPos),
                        GetTierColor(ing.unit.tier), 20);

            if (ing.count > 1)
            {
                CreateLabel($"x{ing.count}",
                            new Vector3(x, 0.9f, zPos),
                            Color.white, 18);
            }

            if (i < recipe.ingredients.Count - 1)
            {
                CreateLabel("+", new Vector3(x + _itemSpacing * 0.5f, 0.5f, zPos),
                            Color.white, 50);
            }
            x += _itemSpacing;
        }

        // = 기호
        CreateLabel("=", new Vector3(x - _itemSpacing * 0.5f, 0.5f, zPos),
                    Color.yellow, 50);

        // 결과 배치
        SpawnModel(recipe.result, new Vector3(x, 0f, zPos));

        CreateLabel(recipe.result.displayName,
                    new Vector3(x, -1.2f, zPos),
                    GetTierColor(recipe.result.tier), 22);
    }

    /// <summary>
    /// 유닛 모델을 생성한다. 프리팹이 없으면 기본 프리팹 사용.
    /// </summary>
    private void SpawnModel(UnitData data, Vector3 localPos)
    {
        GameObject model;

        if (data.unitPrefab != null)
        {
            model = Instantiate(data.unitPrefab, _displayRoot);
        }
        else if (_fallbackPrefab != null)
        {
            model = Instantiate(_fallbackPrefab.gameObject, _displayRoot);
        }
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            model.transform.SetParent(_displayRoot);
            model.transform.localScale = Vector3.one * 0.5f;
        }

        model.transform.localPosition = localPos;
        model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        model.transform.localScale *= _modelScale;
        model.name = $"Display_{data.displayName}";

        // 전투 로직 제거 (전시용이므로)
        var controller = model.GetComponent<UnitController>();
        if (controller != null) Destroy(controller);

        var animator = model.GetComponent<UnitAnimator>();
        if (animator != null) Destroy(animator);

        var visual = model.GetComponent<UnitVisual>();
        if (visual != null) Destroy(visual);

        // 콜라이더 제거
        foreach (var col in model.GetComponentsInChildren<Collider>())
            Destroy(col);
    }

    /// <summary>
    /// 3D 공간에 텍스트 라벨을 생성한다.
    /// </summary>
    private void CreateLabel(string text, Vector3 localPos, Color color, int fontSize)
    {
        GameObject labelObj = new GameObject($"Label_{text}");
        labelObj.transform.SetParent(_displayRoot);
        labelObj.transform.localPosition = localPos;
        labelObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Canvas canvas = labelObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(400f, 100f);
        canvasRect.localScale = Vector3.one * 0.01f;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(labelObj.transform, false);

        Text label = textObj.AddComponent<Text>();
        label.text = text;
        label.font = _labelFont;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform textRect = label.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(400f, 100f);
        textRect.localPosition = Vector3.zero;
    }

    private Color GetTierColor(UnitTier tier)
    {
        return _tierColors != null ? _tierColors.GetColor(tier) : Color.white;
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
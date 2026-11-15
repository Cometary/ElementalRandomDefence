using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD UI를 관리한다.
/// 체력, 골드, 웨이브 표시만 담당.
/// 액션 버튼은 TopBarUI가 담당.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private Text _hpText;
    [SerializeField] private Text _waveText;
    [SerializeField] private Text _goldText;

    private void Start()
    {
        GameManager.Instance.OnHpChanged += UpdateHpText;
        GameManager.Instance.OnGoldChanged += UpdateGoldText;
        WaveManager.Instance.OnWaveStart += UpdateWaveText;
        WaveManager.Instance.OnWaveCleared += OnWaveCleared;

        UpdateHpText(GameManager.Instance.CurrentHp, GameManager.Instance.MaxHp);
        UpdateGoldText(GameManager.Instance.Gold);

        if (_waveText != null)
            _waveText.text = "준비 중...";
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnHpChanged -= UpdateHpText;
            GameManager.Instance.OnGoldChanged -= UpdateGoldText;
        }
        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.OnWaveStart -= UpdateWaveText;
            WaveManager.Instance.OnWaveCleared -= OnWaveCleared;
        }
    }

    private void UpdateHpText(int current, int max)
    {
        if (_hpText != null)
            _hpText.text = $"체력: {current} / {max}";
    }

    private void UpdateGoldText(int gold)
    {
        if (_goldText != null)
            _goldText.text = $"골드: {gold}";
    }

    private void UpdateWaveText(int waveNumber)
    {
        if (_waveText == null) return;

        ArmorType armor = WaveManager.Instance.CurrentArmorType;
        string armorName = ArmorDamageTable.GetArmorName(armor);
        Color armorColor = ArmorDamageTable.GetArmorColor(armor);

        _waveText.text = $"웨이브 {waveNumber}  [{armorName}]";
        _waveText.color = armorColor;
    }

    private void OnWaveCleared(int waveNumber)
    {
        if (_waveText == null) return;

        _waveText.text = $"웨이브 {waveNumber} 클리어!";
        _waveText.color = new Color(0.4f, 1f, 0.5f);
    }
}
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 數值條 UI：顯示四項數值（Slider + 數字）、目前回合數、成長階段、便便數量、下一回合倒數。
/// - 只負責「顯示」，不改任何數值。
/// - 訂閱 PetStats 與 TimeTurnManager 的事件，數值有變才更新畫面（不在 Update 每幀重設文字）。
/// </summary>
public class StatBarUI : MonoBehaviour
{
    [Header("資料來源（拖場景中的 Pet 物件）")]
    [SerializeField] private PetStats _petStats;

    [Header("四條數值條（Slider，Min 0 / Max 100）")]
    [SerializeField] private Slider _hungerSlider;
    [SerializeField] private Slider _cleanlinessSlider;
    [SerializeField] private Slider _staminaSlider;
    [SerializeField] private Slider _happinessSlider;

    [Header("四個數字文字（可不填）")]
    [SerializeField] private TMP_Text _hungerValueText;
    [SerializeField] private TMP_Text _cleanlinessValueText;
    [SerializeField] private TMP_Text _staminaValueText;
    [SerializeField] private TMP_Text _happinessValueText;

    [Header("資訊文字（可不填）")]
    [Tooltip("顯示：DAY N")]
    [SerializeField] private TMP_Text _turnText;
    [Tooltip("幾回合算一天（DAY N 用）")]
    [SerializeField] private int _turnsPerDay = 5;
    [Tooltip("顯示：成長階段")]
    [SerializeField] private TMP_Text _stageText;
    [Tooltip("顯示：便便數量")]
    [SerializeField] private TMP_Text _poopText;
    [Tooltip("顯示：下一回合倒數秒數")]
    [SerializeField] private TMP_Text _countdownText;

    // 上一次顯示的倒數秒數，秒數有變才更新文字（避免每幀產生垃圾記憶體）
    private int _lastCountdown = -1;

    private void OnEnable()
    {
        if (_petStats != null)
        {
            _petStats.OnStatsChanged += RefreshStats;
            _petStats.OnPoopCountChanged += RefreshPoop;
            _petStats.OnStageChanged += RefreshStage;
            _petStats.OnReset += RefreshAfterReset;
        }
        if (TimeTurnManager.Instance != null)
            TimeTurnManager.Instance.OnTurnPassed += RefreshTurn;
    }

    private void OnDisable()
    {
        if (_petStats != null)
        {
            _petStats.OnStatsChanged -= RefreshStats;
            _petStats.OnPoopCountChanged -= RefreshPoop;
            _petStats.OnStageChanged -= RefreshStage;
            _petStats.OnReset -= RefreshAfterReset;
        }
        if (TimeTurnManager.Instance != null)
            TimeTurnManager.Instance.OnTurnPassed -= RefreshTurn;
    }

    private void Start()
    {
        if (_petStats == null)
        {
            Debug.LogError("[StatBarUI] 沒有拖入 PetStats，請在 Inspector 把 Pet 物件拖到 Pet Stats 欄位。");
            return;
        }
        // 開場先全部刷新一次
        RefreshStats();
        RefreshPoop(_petStats.PoopCount);
        RefreshStage(_petStats.Stage);
        RefreshTurn(TimeTurnManager.Instance != null ? TimeTurnManager.Instance.TotalTurns : 0);
    }

    private void Update()
    {
        // 倒數：只有整數秒數改變時才更新文字
        if (_countdownText == null || TimeTurnManager.Instance == null) return;

        int seconds = Mathf.CeilToInt(TimeTurnManager.Instance.SecondsUntilNextTurn);
        if (seconds != _lastCountdown)
        {
            _lastCountdown = seconds;
            // TMP 的 SetText(格式, 數字) 不會產生新字串，適合放在 Update
            _countdownText.SetText("下回合：{0} 秒", seconds);
        }
    }

    /// <summary>重新讀取四項數值並更新數值條</summary>
    private void RefreshStats()
    {
        SetBar(_hungerSlider, _hungerValueText, _petStats.Hunger);
        SetBar(_cleanlinessSlider, _cleanlinessValueText, _petStats.Cleanliness);
        SetBar(_staminaSlider, _staminaValueText, _petStats.Stamina);
        SetBar(_happinessSlider, _happinessValueText, _petStats.Happiness);
    }

    private void RefreshPoop(int count)
    {
        if (_poopText != null) _poopText.SetText("便便：{0}", count);
    }

    private void RefreshStage(GrowthStage stage)
    {
        if (_stageText == null) return;
        switch (stage)
        {
            case GrowthStage.Egg: _stageText.text = "階段：蛋"; break;
            case GrowthStage.Baby: _stageText.text = "階段：幼年期"; break;
            case GrowthStage.Adult: _stageText.text = "階段：成年期"; break;
        }
    }

    private void RefreshTurn(int totalTurns)
    {
        if (_turnText == null) return;
        int day = totalTurns / Mathf.Max(1, _turnsPerDay) + 1;
        _turnText.SetText("DAY {0}", day);
    }

    /// <summary>重新開局後把 DAY 歸回 1</summary>
    private void RefreshAfterReset() => RefreshTurn(0);

    /// <summary>設定一條數值條與它的數字（欄位沒拖就跳過，不會報錯）</summary>
    private static void SetBar(Slider slider, TMP_Text valueText, int value)
    {
        if (slider != null) slider.value = value;
        if (valueText != null) valueText.SetText("{0}", value);
    }
}

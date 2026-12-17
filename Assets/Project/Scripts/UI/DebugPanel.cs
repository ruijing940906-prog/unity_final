using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 右側的開發者測試按鈕：快轉 1 回合、快轉 10 回合、數值全滿、數值全空、清除提示已讀記錄。
/// - 按鈕事件在程式裡綁定（AddListener），不需要在按鈕的 On Click() 手動設定。
/// - 勾選「正式版隱藏」後，打包成非 Development Build 時整個面板會自動隱藏。
/// </summary>
public class DebugPanel : MonoBehaviour
{
    [Header("資料來源")]
    [Tooltip("拖場景中的 Pet 物件")]
    [SerializeField] private PetStats _petStats;
    [Tooltip("拖掛有 ClickTooltipManager 的 ActionBar 物件")]
    [SerializeField] private ClickTooltipManager _tooltipManager;

    [Header("按鈕（拖 DebugPanel 底下的按鈕）")]
    [SerializeField] private Button _forward1Button;
    [SerializeField] private Button _forward10Button;
    [SerializeField] private Button _fillAllButton;
    [SerializeField] private Button _emptyAllButton;
    [SerializeField] private Button _resetTipsButton;

    [Header("設定")]
    [Tooltip("快轉大按鈕一次快轉幾回合")]
    [SerializeField] private int _bigForwardTurns = 10;
    [Tooltip("勾選後，正式版（非 Development Build）會自動隱藏這個面板")]
    [SerializeField] private bool _hideInReleaseBuild = true;

    private void Awake()
    {
        // 在編輯器或 Development Build 中才顯示
        if (_hideInReleaseBuild && !Application.isEditor && !Debug.isDebugBuild)
            gameObject.SetActive(false);
    }

    // 綁定與解除必須成對
    private void OnEnable()
    {
        if (_forward1Button != null) _forward1Button.onClick.AddListener(OnForward1);
        if (_forward10Button != null) _forward10Button.onClick.AddListener(OnForward10);
        if (_fillAllButton != null) _fillAllButton.onClick.AddListener(OnFillAll);
        if (_emptyAllButton != null) _emptyAllButton.onClick.AddListener(OnEmptyAll);
        if (_resetTipsButton != null) _resetTipsButton.onClick.AddListener(OnResetTips);
    }

    private void OnDisable()
    {
        if (_forward1Button != null) _forward1Button.onClick.RemoveListener(OnForward1);
        if (_forward10Button != null) _forward10Button.onClick.RemoveListener(OnForward10);
        if (_fillAllButton != null) _fillAllButton.onClick.RemoveListener(OnFillAll);
        if (_emptyAllButton != null) _emptyAllButton.onClick.RemoveListener(OnEmptyAll);
        if (_resetTipsButton != null) _resetTipsButton.onClick.RemoveListener(OnResetTips);
    }

    private void OnForward1()
    {
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.ProcessTurn();
    }

    private void OnForward10()
    {
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.FastForward(_bigForwardTurns);
    }

    private void OnFillAll()
    {
        if (_petStats != null) _petStats.SetAllStats(100);
    }

    private void OnEmptyAll()
    {
        if (_petStats != null) _petStats.SetAllStats(0);
    }

    private void OnResetTips()
    {
        if (_tooltipManager != null) _tooltipManager.ResetAllTips();
    }
}

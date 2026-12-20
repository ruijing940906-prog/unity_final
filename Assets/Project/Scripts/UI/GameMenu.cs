using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 右下角收合選單：點「選單」按鈕展開／收起。
/// 玩家區：時間 +1、時間 +10、跳過教學、重看教學、重新開始（會先問「確定嗎？」）
/// 開發者區：數值全滿、數值全空（錄影示範用，build 版也看得到，可用勾選隱藏）
/// 取代原本右側的 DebugPanel。
/// 之後的「換外殼」「音效開關」也會加在這裡。
/// </summary>
public class GameMenu : MonoBehaviour
{
    [Header("資料來源")]
    [SerializeField] private PetStats _petStats;
    [Tooltip("拖掛有 ClickTooltipManager 的 ActionBar")]
    [SerializeField] private ClickTooltipManager _tooltipManager;
    [Tooltip("拖掛有 EndingManager 的 Managers")]
    [SerializeField] private EndingManager _endingManager;

    [Header("選單本體")]
    [Tooltip("右下角的「選單」按鈕")]
    [SerializeField] private Button _toggleButton;
    [Tooltip("展開後出現的按鈕面板")]
    [SerializeField] private GameObject _menuPanel;

    [Header("玩家按鈕")]
    [SerializeField] private Button _forward1Button;
    [SerializeField] private Button _forward10Button;
    [SerializeField] private Button _skipTutorialButton;
    [SerializeField] private Button _replayTutorialButton;
    [SerializeField] private Button _restartButton;

    [Header("開發者按鈕")]
    [Tooltip("開發者按鈕所在的區塊（取消勾選 Show Developer Buttons 會整塊隱藏）")]
    [SerializeField] private GameObject _developerSection;
    [SerializeField] private Button _fillAllButton;
    [SerializeField] private Button _emptyAllButton;
    [SerializeField] private bool _showDeveloperButtons = true;

    [Header("重新開始確認視窗")]
    [SerializeField] private GameObject _confirmPanel;
    [SerializeField] private Button _confirmYesButton;
    [SerializeField] private Button _confirmNoButton;

    [Header("設定")]
    [SerializeField] private int _bigForwardTurns = 10;
    [Tooltip("按了選單裡的按鈕後自動收起選單")]
    [SerializeField] private bool _closeAfterClick = false;

    private void Start()
    {
        if (_menuPanel != null) _menuPanel.SetActive(false);
        if (_confirmPanel != null) _confirmPanel.SetActive(false);
        if (_developerSection != null) _developerSection.SetActive(_showDeveloperButtons);
    }

    // 綁定與解除必須成對
    private void OnEnable()
    {
        Bind(_toggleButton, ToggleMenu, true);
        Bind(_forward1Button, OnForward1, true);
        Bind(_forward10Button, OnForward10, true);
        Bind(_skipTutorialButton, OnSkipTutorial, true);
        Bind(_replayTutorialButton, OnReplayTutorial, true);
        Bind(_restartButton, OnRestartClicked, true);
        Bind(_fillAllButton, OnFillAll, true);
        Bind(_emptyAllButton, OnEmptyAll, true);
        Bind(_confirmYesButton, OnConfirmYes, true);
        Bind(_confirmNoButton, OnConfirmNo, true);
    }

    private void OnDisable()
    {
        Bind(_toggleButton, ToggleMenu, false);
        Bind(_forward1Button, OnForward1, false);
        Bind(_forward10Button, OnForward10, false);
        Bind(_skipTutorialButton, OnSkipTutorial, false);
        Bind(_replayTutorialButton, OnReplayTutorial, false);
        Bind(_restartButton, OnRestartClicked, false);
        Bind(_fillAllButton, OnFillAll, false);
        Bind(_emptyAllButton, OnEmptyAll, false);
        Bind(_confirmYesButton, OnConfirmYes, false);
        Bind(_confirmNoButton, OnConfirmNo, false);
    }

    /// <summary>綁定或解除一顆按鈕（按鈕沒拖就跳過）</summary>
    private static void Bind(Button button, UnityEngine.Events.UnityAction action, bool add)
    {
        if (button == null) return;
        if (add) button.onClick.AddListener(action);
        else button.onClick.RemoveListener(action);
    }

    /// <summary>展開／收起選單</summary>
    public void ToggleMenu()
    {
        if (_menuPanel == null) return;
        _menuPanel.SetActive(!_menuPanel.activeSelf);
    }

    private void AfterClick()
    {
        if (_closeAfterClick && _menuPanel != null) _menuPanel.SetActive(false);
    }

    // ===== 玩家按鈕 =====

    private void OnForward1()
    {
        if (TimeTurnManager.Instance != null && !TimeTurnManager.Instance.IsPaused)
            TimeTurnManager.Instance.ProcessTurn();
        AfterClick();
    }

    private void OnForward10()
    {
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.FastForward(_bigForwardTurns);
        AfterClick();
    }

    private void OnSkipTutorial()
    {
        if (_tooltipManager != null) _tooltipManager.MarkAllTipsSeen();
        AfterClick();
    }

    private void OnReplayTutorial()
    {
        if (_tooltipManager != null) _tooltipManager.ResetAllTips();
        AfterClick();
    }

    private void OnRestartClicked()
    {
        // 有確認視窗就先問；沒有就直接重來
        if (_confirmPanel != null) _confirmPanel.SetActive(true);
        else DoRestart();
    }

    private void OnConfirmYes()
    {
        if (_confirmPanel != null) _confirmPanel.SetActive(false);
        DoRestart();
    }

    private void OnConfirmNo()
    {
        if (_confirmPanel != null) _confirmPanel.SetActive(false);
    }

    private void DoRestart()
    {
        if (_endingManager != null) _endingManager.Restart();
        if (_menuPanel != null) _menuPanel.SetActive(false);
    }

    // ===== 開發者按鈕 =====

    private void OnFillAll()
    {
        if (_petStats != null) _petStats.SetAllStats(100);
        AfterClick();
    }

    private void OnEmptyAll()
    {
        if (_petStats != null) _petStats.SetAllStats(0);
        AfterClick();
    }
}

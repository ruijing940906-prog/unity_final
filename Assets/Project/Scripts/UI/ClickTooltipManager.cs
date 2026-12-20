using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 底部四個功能鍵的點擊管理 + 首次提示攔截。
/// 流程：點圖示 → 寵物忙碌或提示視窗開著就忽略 → 這個功能沒看過提示？
///       → 是：顯示提示視窗（全螢幕遮罩擋住其他點擊），按「知道了」才記錄已讀並執行
///       → 否：直接執行
/// 執行 = 呼叫 PetFSM.TryDoAction，成功才觸發 OnActionConfirmed。
/// 已讀記錄存在 PlayerPrefs（鍵名 tip_seen_Feed 等），寫入後立即 PlayerPrefs.Save()（WebGL 必要）。
/// </summary>
public class ClickTooltipManager : MonoBehaviour
{
    /// <summary>通過提示攔截、且寵物接受動作後才觸發，參數 = 玩家選的動作</summary>
    public event Action<PetAction> OnActionConfirmed;

    private const string TIP_KEY_PREFIX = "tip_seen_";

    [Header("寵物狀態機（拖 Pet 物件）")]
    [SerializeField] private PetFSM _petFsm;

    [Header("四個功能鍵（拖 ActionBar 底下的按鈕）")]
    [SerializeField] private Button _feedButton;
    [SerializeField] private Button _cleanButton;
    [SerializeField] private Button _sleepButton;
    [SerializeField] private Button _playButton;

    [Header("提示視窗（拖 TooltipPopup 與它底下的物件）")]
    [Tooltip("整個提示視窗的根物件（含全螢幕遮罩），平常是隱藏的")]
    [SerializeField] private GameObject _tooltipRoot;
    [SerializeField] private TMP_Text _tooltipTitleText;
    [SerializeField] private TMP_Text _tooltipBodyText;
    [Tooltip("「知道了」按鈕")]
    [SerializeField] private Button _tooltipConfirmButton;

    [Header("提示內容（可直接在這裡改文字）")]
    [SerializeField] private string _feedTitle = "餵食";
    [SerializeField, TextArea(2, 4)] private string _feedBody = "給寵物吃東西，飢餓度 +30。\n進食中無法做其他動作。";
    [SerializeField] private string _cleanTitle = "洗澡";
    [SerializeField, TextArea(2, 4)] private string _cleanBody = "清掉所有便便，清潔度恢復。\n便便越多，清潔度掉得越快喔！";
    [SerializeField] private string _sleepTitle = "睡覺";
    [SerializeField, TextArea(2, 4)] private string _sleepBody = "讓寵物睡覺，體力會慢慢回升。\n再按一次「起床」就會醒來。";
    [SerializeField] private string _playTitle = "玩耍";
    [SerializeField, TextArea(2, 4)] private string _playBody = "和寵物玩接愛心小遊戲，\n得分越高越快樂！";

    // 目前提示視窗是為了哪個動作打開的
    private PetAction _pendingAction;

    /// <summary>提示視窗是否開啟中</summary>
    public bool IsTooltipOpen => _tooltipRoot != null && _tooltipRoot.activeSelf;

    private void Awake()
    {
        // 開場確保提示視窗是關的
        if (_tooltipRoot != null) _tooltipRoot.SetActive(false);
    }

    // 綁定與解除必須成對
    private void OnEnable()
    {
        if (_feedButton != null) _feedButton.onClick.AddListener(OnFeedClicked);
        if (_cleanButton != null) _cleanButton.onClick.AddListener(OnCleanClicked);
        if (_sleepButton != null) _sleepButton.onClick.AddListener(OnSleepClicked);
        if (_playButton != null) _playButton.onClick.AddListener(OnPlayClicked);
        if (_tooltipConfirmButton != null) _tooltipConfirmButton.onClick.AddListener(OnTooltipConfirmed);
    }

    private void OnDisable()
    {
        if (_feedButton != null) _feedButton.onClick.RemoveListener(OnFeedClicked);
        if (_cleanButton != null) _cleanButton.onClick.RemoveListener(OnCleanClicked);
        if (_sleepButton != null) _sleepButton.onClick.RemoveListener(OnSleepClicked);
        if (_playButton != null) _playButton.onClick.RemoveListener(OnPlayClicked);
        if (_tooltipConfirmButton != null) _tooltipConfirmButton.onClick.RemoveListener(OnTooltipConfirmed);
    }

    private void OnFeedClicked() => HandleClick(PetAction.Feed);
    private void OnCleanClicked() => HandleClick(PetAction.Clean);
    private void OnSleepClicked() => HandleClick(PetAction.Sleep);
    private void OnPlayClicked() => HandleClick(PetAction.Play);

    /// <summary>所有功能鍵共用的處理流程</summary>
    private void HandleClick(PetAction action)
    {
        if (_petFsm == null)
        {
            Debug.LogError("[ClickTooltipManager] 沒有拖入 PetFSM。");
            return;
        }

        // 提示視窗開著時忽略（遮罩通常已經擋住，這是雙重保險）
        if (IsTooltipOpen) return;

        // 睡覺中只能按「睡覺」（= 起床）；其他忙碌狀態一律忽略
        bool isWakeUp = action == PetAction.Sleep && _petFsm.State == PetState.Sleeping;
        if (_petFsm.IsBusy && !isWakeUp)
        {
            Debug.Log($"[ClickTooltipManager] 寵物正在忙（{_petFsm.State}），忽略 {action}");
            return;
        }

        // 起床不需要提示；其他功能第一次使用要先看提示
        if (!isWakeUp && !HasSeenTip(action))
        {
            ShowTooltip(action);
            return;
        }

        ConfirmAction(action);
    }

    /// <summary>顯示提示視窗</summary>
    private void ShowTooltip(PetAction action)
    {
        if (_tooltipRoot == null)
        {
            // 沒設定提示視窗就直接放行，避免卡死
            Debug.LogWarning("[ClickTooltipManager] 沒有拖入提示視窗，直接執行動作。");
            ConfirmAction(action);
            return;
        }

        _pendingAction = action;
        if (_tooltipTitleText != null) _tooltipTitleText.text = GetTitle(action);
        if (_tooltipBodyText != null) _tooltipBodyText.text = GetBody(action);
        _tooltipRoot.SetActive(true);
    }

    /// <summary>玩家按下「知道了」：記錄已讀、關閉視窗、執行動作</summary>
    private void OnTooltipConfirmed()
    {
        if (!IsTooltipOpen) return;

        MarkTipSeen(_pendingAction);
        _tooltipRoot.SetActive(false);

        // 看提示期間寵物狀態可能變了，再檢查一次
        if (!_petFsm.IsBusy) ConfirmAction(_pendingAction);
    }

    /// <summary>真正執行動作並通知其他腳本</summary>
    private void ConfirmAction(PetAction action)
    {
        if (_petFsm.TryDoAction(action))
            OnActionConfirmed?.Invoke(action);
    }

    // ===== 已讀記錄（PlayerPrefs）=====

    private static string GetKey(PetAction action) => TIP_KEY_PREFIX + action;

    private static bool HasSeenTip(PetAction action) => PlayerPrefs.GetInt(GetKey(action), 0) == 1;

    private static void MarkTipSeen(PetAction action)
    {
        PlayerPrefs.SetInt(GetKey(action), 1);
        PlayerPrefs.Save(); // WebGL 一定要 Save 才會寫進瀏覽器
    }

    /// <summary>清除所有提示的已讀記錄（除錯按鈕用）</summary>
    public void ResetAllTips()
    {
        foreach (PetAction action in Enum.GetValues(typeof(PetAction)))
            PlayerPrefs.DeleteKey(GetKey(action));
        PlayerPrefs.Save();
        Debug.Log("[ClickTooltipManager] 已清除所有提示已讀記錄");
    }

    /// <summary>把所有提示標成已讀（選單的「跳過教學」用）</summary>
    public void MarkAllTipsSeen()
    {
        foreach (PetAction action in Enum.GetValues(typeof(PetAction)))
            PlayerPrefs.SetInt(GetKey(action), 1);
        PlayerPrefs.Save();
        Debug.Log("[ClickTooltipManager] 已跳過所有新手提示");
    }

    private string GetTitle(PetAction action)
    {
        switch (action)
        {
            case PetAction.Feed: return _feedTitle;
            case PetAction.Clean: return _cleanTitle;
            case PetAction.Sleep: return _sleepTitle;
            case PetAction.Play: return _playTitle;
            default: return "";
        }
    }

    private string GetBody(PetAction action)
    {
        switch (action)
        {
            case PetAction.Feed: return _feedBody;
            case PetAction.Clean: return _cleanBody;
            case PetAction.Sleep: return _sleepBody;
            case PetAction.Play: return _playBody;
            default: return "";
        }
    }
}

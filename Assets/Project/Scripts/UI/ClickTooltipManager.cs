using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 底部四個功能鍵的點擊管理。
/// 流程：點圖示 → 寵物忙碌就忽略 → （第 3 步：首次提示視窗）→ 觸發 OnActionConfirmed → 交給 PetFSM 執行。
/// 第 2 步先做「點擊 → 防連點 → 執行」，第 3 步會在中間插入提示視窗，對外介面不變。
/// </summary>
public class ClickTooltipManager : MonoBehaviour
{
    /// <summary>通過檢查（之後還有提示攔截）後才觸發，參數 = 玩家選的動作</summary>
    public event Action<PetAction> OnActionConfirmed;

    [Header("寵物狀態機（拖 Pet 物件）")]
    [SerializeField] private PetFSM _petFsm;

    [Header("四個功能鍵（拖 ActionBar 底下的按鈕）")]
    [SerializeField] private Button _feedButton;
    [SerializeField] private Button _cleanButton;
    [SerializeField] private Button _sleepButton;
    [SerializeField] private Button _playButton;

    // 綁定與解除必須成對
    private void OnEnable()
    {
        if (_feedButton != null) _feedButton.onClick.AddListener(OnFeedClicked);
        if (_cleanButton != null) _cleanButton.onClick.AddListener(OnCleanClicked);
        if (_sleepButton != null) _sleepButton.onClick.AddListener(OnSleepClicked);
        if (_playButton != null) _playButton.onClick.AddListener(OnPlayClicked);
    }

    private void OnDisable()
    {
        if (_feedButton != null) _feedButton.onClick.RemoveListener(OnFeedClicked);
        if (_cleanButton != null) _cleanButton.onClick.RemoveListener(OnCleanClicked);
        if (_sleepButton != null) _sleepButton.onClick.RemoveListener(OnSleepClicked);
        if (_playButton != null) _playButton.onClick.RemoveListener(OnPlayClicked);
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

        // 睡覺中只能按「睡覺」（= 起床）；其他忙碌狀態一律忽略
        bool isWakeUp = action == PetAction.Sleep && _petFsm.State == PetState.Sleeping;
        if (_petFsm.IsBusy && !isWakeUp)
        {
            Debug.Log($"[ClickTooltipManager] 寵物正在忙（{_petFsm.State}），忽略 {action}");
            return;
        }

        // TODO 第 3 步：這裡會先檢查「是否看過提示」，沒看過就先顯示提示視窗

        ConfirmAction(action);
    }

    /// <summary>真正執行動作並通知其他腳本</summary>
    private void ConfirmAction(PetAction action)
    {
        if (_petFsm.TryDoAction(action))
            OnActionConfirmed?.Invoke(action);
    }
}

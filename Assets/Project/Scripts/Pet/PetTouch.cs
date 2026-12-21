using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 摸摸寵物：點角色 → 開心彈一下、快樂度 +N。
/// - 掛在 PetImage 上（PetImage 的 Raycast Target 要打勾才點得到）。
/// - 有冷卻時間，不能狂點刷快樂度。
/// - 寵物在忙（吃、洗、睡、玩）或死亡時不會反應。
/// - 12/21 新增事件 OnTouched（參數 = 這次有沒有加到快樂度），給愛心特效用。
/// </summary>
public class PetTouch : MonoBehaviour, IPointerClickHandler
{
    /// <summary>摸到寵物時觸發。true = 這次有加快樂度（冷卻結束），false = 冷卻中只彈一下</summary>
    public event Action<bool> OnTouched;

    [Header("資料來源")]
    [SerializeField] private PetStats _petStats;
    [SerializeField] private PetFSM _petFsm;
    [Tooltip("拖 PetImage 上的 PetVisualController")]
    [SerializeField] private PetVisualController _visual;

    [Header("設定")]
    [Tooltip("每摸一次快樂度 +多少")]
    [SerializeField] private int _happinessPerTouch = 2;
    [Tooltip("摸一次後要等幾秒才能再摸（會彈但不加快樂）")]
    [SerializeField] private float _cooldown = 1.5f;

    private float _lastRewardTime = -999f;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_petFsm == null || _petStats == null) return;
        if (_petFsm.IsBusy || _petFsm.State == PetState.Dead || _petStats.IsGameOver) return;

        // 每次點都會彈，冷卻結束才加快樂度
        if (_visual != null) _visual.PlayHappyBounce();

        bool rewarded = Time.time - _lastRewardTime >= _cooldown;
        if (rewarded)
        {
            _lastRewardTime = Time.time;
            _petStats.ChangeHappiness(_happinessPerTouch);
        }
        OnTouched?.Invoke(rewarded);
    }
}

using System;
using UnityEngine;

/// <summary>
/// 寵物行為狀態機（enum + switch）。
/// - 每個狀態有 EnterState / ExitState，不用一堆 bool 判斷。
/// - 進食、洗澡是「限時動作」：持續 _actionDuration 秒後自動回到 Idle。
/// - 睡眠：體力每秒回升，體力滿或玩家按「起床」就醒來。
/// - 動作中（IsBusy）會拒絕新的指令，避免連點造成動作打架；睡眠中只接受「起床」。
/// - 不在忙的時候，會依數值自動切換 Idle / Hungry / Tired / Sick（只是表情差異，不算忙碌）。
/// - 生病時仍可以餵食、洗澡、睡覺（照顧好就會痊癒）；死亡後拒絕所有動作。
/// </summary>
public class PetFSM : MonoBehaviour
{
    // ===== 事件（跨腳本介面）=====

    /// <summary>狀態改變時觸發，參數 = 新狀態</summary>
    public event Action<PetState> OnStateChanged;

    /// <summary>玩家要求玩遊戲時觸發（第 5 步由小遊戲接手）</summary>
    public event Action OnPlayRequested;

    [Header("資料來源（拖同一個 Pet 物件上的 PetStats）")]
    [SerializeField] private PetStats _petStats;

    [Header("動作時間")]
    [Tooltip("進食、洗澡動作持續幾秒")]
    [SerializeField] private float _actionDuration = 2f;

    [Header("睡眠")]
    [Tooltip("睡覺時，每秒回復多少體力（另外每回合也會回升，見 PetStats）")]
    [SerializeField] private float _staminaPerSecondWhileSleeping = 2f;

    [Header("低數值門檻（低於等於這個值就顯示飢餓／疲憊）")]
    [SerializeField] private int _hungryThreshold = 30;
    [SerializeField] private int _tiredThreshold = 20;

    [Header("目前狀態（執行時觀察用）")]
    [SerializeField] private PetState _state = PetState.Idle;

    // 目前狀態已經持續幾秒
    private float _stateTimer;
    // 睡眠時累積的小數體力（每滿 1 點才真的加）
    private float _sleepStaminaBuffer;

    /// <summary>目前狀態</summary>
    public PetState State => _state;

    /// <summary>是否在動作中（進食、洗澡、睡覺、玩遊戲）。忙碌時不接受新指令</summary>
    public bool IsBusy =>
        _state == PetState.Eating ||
        _state == PetState.Cleaning ||
        _state == PetState.Sleeping ||
        _state == PetState.Playing;

    private void OnEnable()
    {
        if (_petStats == null) return;
        _petStats.OnStatsChanged += HandleStatsChanged;
        _petStats.OnSickChanged += HandleSickChanged;
        _petStats.OnDied += HandleDied;
        _petStats.OnReset += HandleReset;
    }

    private void OnDisable()
    {
        if (_petStats == null) return;
        _petStats.OnStatsChanged -= HandleStatsChanged;
        _petStats.OnSickChanged -= HandleSickChanged;
        _petStats.OnDied -= HandleDied;
        _petStats.OnReset -= HandleReset;
    }

    private void Start()
    {
        if (_petStats == null)
        {
            Debug.LogError("[PetFSM] 沒有拖入 PetStats，請在 Inspector 把 Pet 物件拖到 Pet Stats 欄位。");
            return;
        }
        EnterState(PetState.Idle);
    }

    private void Update()
    {
        _stateTimer += Time.deltaTime;

        switch (_state)
        {
            case PetState.Eating:
            case PetState.Cleaning:
                // 限時動作：時間到回到待機
                if (_stateTimer >= _actionDuration) ChangeState(GetIdleLikeState());
                break;

            case PetState.Sleeping:
                // 每秒回升體力（累積小數，滿 1 點才加，避免每幀觸發事件）
                _sleepStaminaBuffer += _staminaPerSecondWhileSleeping * Time.deltaTime;
                if (_sleepStaminaBuffer >= 1f)
                {
                    int add = Mathf.FloorToInt(_sleepStaminaBuffer);
                    _sleepStaminaBuffer -= add;
                    _petStats.ChangeStamina(add);
                }
                // 體力滿了自動醒來
                if (_petStats.Stamina >= 100) ChangeState(GetIdleLikeState());
                break;
        }
    }

    /// <summary>
    /// 嘗試執行一個動作。忙碌時回傳 false 並拒絕。
    /// 睡覺中只接受 Sleep（= 起床）。
    /// </summary>
    public bool TryDoAction(PetAction action)
    {
        // 死掉或遊戲結束後不接受任何動作
        if (_state == PetState.Dead || (_petStats != null && _petStats.IsGameOver)) return false;

        // 睡覺中：只有再按一次「睡覺」才會起床
        if (_state == PetState.Sleeping)
        {
            if (action == PetAction.Sleep)
            {
                ChangeState(GetIdleLikeState());
                return true;
            }
            return false;
        }

        if (IsBusy) return false;

        switch (action)
        {
            case PetAction.Feed:
                ChangeState(PetState.Eating);
                return true;
            case PetAction.Clean:
                ChangeState(PetState.Cleaning);
                return true;
            case PetAction.Sleep:
                ChangeState(PetState.Sleeping);
                return true;
            case PetAction.Play:
                // 小遊戲在第 5 步實作，現在先發出事件並在 Console 提示
                Debug.Log("[PetFSM] 要求玩遊戲（小遊戲第 5 步才會做）");
                OnPlayRequested?.Invoke();
                return true;
        }
        return false;
    }

    /// <summary>小遊戲開始／結束時由 GameFlowManager 呼叫（第 5 步使用）</summary>
    public void SetPlaying(bool playing)
    {
        if (playing) ChangeState(PetState.Playing);
        else if (_state == PetState.Playing) ChangeState(GetIdleLikeState());
    }

    // ===== 狀態切換 =====

    private void ChangeState(PetState newState)
    {
        if (newState == _state) return;
        ExitState(_state);
        EnterState(newState);
    }

    private void EnterState(PetState state)
    {
        _state = state;
        _stateTimer = 0f;

        switch (state)
        {
            case PetState.Eating:
                _petStats.Feed();          // 飢餓度 +30（數值在 PetStats 設定）
                break;
            case PetState.Cleaning:
                _petStats.CleanAll();      // 清除便便、清潔度恢復
                break;
            case PetState.Sleeping:
                _sleepStaminaBuffer = 0f;
                _petStats.SetSleeping(true);
                break;
        }

        OnStateChanged?.Invoke(_state);
    }

    private void ExitState(PetState state)
    {
        switch (state)
        {
            case PetState.Sleeping:
                _petStats.SetSleeping(false);
                break;
        }
    }

    /// <summary>不忙的時候，依數值決定是「待機」「飢餓」還是「疲憊」</summary>
    private PetState GetIdleLikeState()
    {
        if (_petStats.IsDead) return PetState.Dead;
        if (_petStats.IsSick) return PetState.Sick;
        if (_petStats.Hunger <= _hungryThreshold) return PetState.Hungry;
        if (_petStats.Stamina <= _tiredThreshold) return PetState.Tired;
        return PetState.Idle;
    }

    /// <summary>數值改變時，如果沒在忙，就重新判斷待機／飢餓／疲憊</summary>
    private void HandleStatsChanged()
    {
        if (IsBusy || _state == PetState.Scared || _state == PetState.Dead) return;
        ChangeState(GetIdleLikeState());
    }

    /// <summary>生病或病好：沒在忙就立刻換狀態（忙完會自己判斷）</summary>
    private void HandleSickChanged(bool sick)
    {
        if (IsBusy || _state == PetState.Dead) return;
        ChangeState(GetIdleLikeState());
    }

    /// <summary>死亡：不管在做什麼都立刻進入 Dead</summary>
    private void HandleDied()
    {
        ChangeState(PetState.Dead);
    }

    /// <summary>重新開局：回到待機</summary>
    private void HandleReset()
    {
        ChangeState(PetState.Idle);
    }
}

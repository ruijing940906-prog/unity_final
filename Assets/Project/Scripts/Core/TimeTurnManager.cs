using System;
using UnityEngine;

/// <summary>
/// 回合計時器（單例）。
/// - 用 Time.deltaTime 累加時間，每滿 _secondsPerTurn 秒就結算一回合。
/// - 結算時「總回合數 +1」並觸發 OnTurnPassed，其餘規則（扣數值、便便、成長）由訂閱者（PetStats）處理。
/// - 提供 FastForward() 給右側除錯按鈕快轉，SetPaused() 給 GameFlowManager 在小遊戲時暫停。
///
/// [DefaultExecutionOrder(-100)]：讓這支腳本的 Awake 比其他腳本先執行，
/// 確保別的腳本在 OnEnable 訂閱事件時 Instance 已經存在。
/// </summary>
[DefaultExecutionOrder(-100)]
public class TimeTurnManager : MonoBehaviour
{
    /// <summary>全專案唯一的 TimeTurnManager（單例）</summary>
    public static TimeTurnManager Instance { get; private set; }

    /// <summary>每結算一回合觸發一次，參數 = 目前總回合數</summary>
    public event Action<int> OnTurnPassed;

    [Header("回合設定")]
    [Tooltip("1 回合 = 現實幾秒。正式版 300 秒；測試時可改成 5 秒")]
    [SerializeField] private float _secondsPerTurn = 300f;

    [Tooltip("一次 FastForward 最多能快轉幾回合（避免誤輸入太大數字卡住）")]
    [SerializeField] private int _maxFastForwardTurns = 100;

    [Header("執行狀態（僅供觀察，不用手動改）")]
    [SerializeField] private int _totalTurns = 0;
    [SerializeField] private bool _isPaused = false;

    // 目前已累計但尚未滿一回合的秒數
    private float _elapsed = 0f;
    // 快轉途中被要求停止（例如寵物生病、死亡、畢業）
    private bool _stopFastForwardRequested;

    /// <summary>目前總回合數</summary>
    public int TotalTurns => _totalTurns;

    /// <summary>是否暫停計時（小遊戲中為 true）</summary>
    public bool IsPaused => _isPaused;

    /// <summary>1 回合幾秒</summary>
    public float SecondsPerTurn => _secondsPerTurn;

    /// <summary>距離下一回合還剩幾秒（給 UI 顯示倒數用）</summary>
    public float SecondsUntilNextTurn => Mathf.Max(0f, _secondsPerTurn - _elapsed);

    private void Awake()
    {
        // 單例：場景裡如果不小心放了兩個，刪掉多出來的那個
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[TimeTurnManager] 場景中有重複的 TimeTurnManager，已刪除多餘的一個。");
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (_isPaused) return;
        if (_secondsPerTurn <= 0f) return; // 防呆：秒數設成 0 會無限結算

        _elapsed += Time.deltaTime;

        // 用 while 而不是 if：瀏覽器分頁切回來時 deltaTime 可能很大，一次補足多個回合
        // 注意是「扣除」已用掉的秒數而不是歸零，避免誤差累積
        while (_elapsed >= _secondsPerTurn)
        {
            _elapsed -= _secondsPerTurn;
            ProcessTurn();
        }
    }

    /// <summary>立即結算一回合（總回合數 +1，並通知所有訂閱者）</summary>
    public void ProcessTurn()
    {
        _totalTurns++;
        OnTurnPassed?.Invoke(_totalTurns);
    }

    /// <summary>連續結算 turns 回合（右側快轉按鈕用）</summary>
    public void FastForward(int turns)
    {
        int count = Mathf.Clamp(turns, 0, _maxFastForwardTurns);
        _stopFastForwardRequested = false;
        for (int i = 0; i < count; i++)
        {
            if (_isPaused) break;               // 結局畫面等暫停時不再快轉
            ProcessTurn();
            if (_stopFastForwardRequested) break; // 寵物生病等狀況，停下來讓玩家處理
        }
        _stopFastForwardRequested = false;
    }

    /// <summary>暫停／恢復計時（小遊戲進行中由 GameFlowManager 呼叫）</summary>
    public void SetPaused(bool paused)
    {
        _isPaused = paused;
    }

    /// <summary>要求正在進行的快轉停下來（PetStats 在寵物生病、死亡、畢業時呼叫）</summary>
    public void RequestStopFastForward()
    {
        _stopFastForwardRequested = true;
    }

    /// <summary>重新開局：回合數歸 0、計時歸 0、取消暫停</summary>
    public void ResetAll()
    {
        _totalTurns = 0;
        _elapsed = 0f;
        _isPaused = false;
        _stopFastForwardRequested = false;
    }

    /// <summary>重新開始計算目前這一回合的秒數（例如重新開局時使用）</summary>
    public void ResetTimer()
    {
        _elapsed = 0f;
    }
}

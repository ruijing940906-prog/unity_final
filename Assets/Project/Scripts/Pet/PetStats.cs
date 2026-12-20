using System;
using UnityEngine;

/// <summary>
/// 寵物的「資料與規則」：四項數值、便便數量、年齡（回合數）、成長階段、生病／死亡／畢業。
/// - 訂閱 TimeTurnManager.OnTurnPassed，每回合扣數值、依機率生成便便、檢查成長、檢查健康。
/// - 所有數值修改都要透過本類別的方法，內部一律 Clamp 到 0～100，並觸發 OnStatsChanged。
/// - 本腳本只管數字，不管畫面。
///
/// 健康規則（數字都在 Inspector 可調）：
///   任 2 項數值同時為 0 → 危險回合 +1；危險 3 回合 → 生病
///   生病後仍有 2 項為 0 → 生病回合 +1；生病 5 回合 → 死亡
///   4 項都不是 0 → 危險回合歸零、病好了
///   成年後再過 20 回合 → 畢業（結局）
/// </summary>
public class PetStats : MonoBehaviour
{
    // ===== 事件（跨腳本介面，修改前請先確認影響範圍）=====

    /// <summary>任一數值改變時觸發（UI 收到後重新讀取四項數值）</summary>
    public event Action OnStatsChanged;

    /// <summary>便便數量改變時觸發，參數 = 目前便便數量</summary>
    public event Action<int> OnPoopCountChanged;

    /// <summary>成長階段改變時觸發，參數 = 新階段</summary>
    public event Action<GrowthStage> OnStageChanged;

    /// <summary>生病或病好時觸發，參數 = 是否生病</summary>
    public event Action<bool> OnSickChanged;

    /// <summary>寵物死亡時觸發</summary>
    public event Action OnDied;

    /// <summary>寵物畢業（結局）時觸發，參數 = 養育期間的平均數值（0～100）</summary>
    public event Action<int> OnGraduated;

    /// <summary>重新開局後觸發（UI 與外觀收到後全部刷新）</summary>
    public event Action OnReset;

    // ===== 常數 =====
    private const int STAT_MIN = 0;
    private const int STAT_MAX = 100;

    // ===== Inspector 可調數值 =====

    [Header("初始值")]
    [SerializeField, Range(0, 100)] private int _startValue = 100;

    [Header("每回合變化（填正數，程式會自動扣）")]
    [Tooltip("每回合飽足度減少多少")]
    [SerializeField] private int _hungerDecayPerTurn = 5;
    [Tooltip("每回合清潔度基本減少多少")]
    [SerializeField] private int _cleanlinessDecayPerTurn = 2;
    [Tooltip("場上每多 1 個便便，清潔度每回合再多扣多少")]
    [SerializeField] private int _cleanlinessDecayPerPoop = 3;
    [Tooltip("每回合體力減少多少（清醒時）")]
    [SerializeField] private int _staminaDecayPerTurn = 3;
    [Tooltip("睡眠中每回合體力回升多少")]
    [SerializeField] private int _staminaRecoverPerTurnWhileSleeping = 10;
    [Tooltip("每回合快樂度減少多少")]
    [SerializeField] private int _happinessDecayPerTurn = 4;

    [Header("便便")]
    [Tooltip("每回合生成便便的機率（0～1，0.3 = 30%）")]
    [SerializeField, Range(0f, 1f)] private float _poopChancePerTurn = 0.3f;
    [Tooltip("場上最多幾個便便")]
    [SerializeField] private int _maxPoop = 3;

    [Header("恢復量")]
    [Tooltip("餵食一次飽足度 +多少")]
    [SerializeField] private int _feedAmount = 30;
    [Tooltip("洗澡後清潔度恢復到多少")]
    [SerializeField] private int _cleanRestoreTo = 100;

    [Header("小遊戲分數 → 快樂度")]
    [Tooltip("每 1 分換算成幾點快樂度")]
    [SerializeField] private float _happinessPerScore = 2f;
    [Tooltip("單次小遊戲最多加多少快樂度")]
    [SerializeField] private int _maxHappinessPerGame = 40;

    [Header("成長階段門檻（累計回合數）")]
    [Tooltip("達到幾回合變成幼年期")]
    [SerializeField] private int _babyTurnThreshold = 10;
    [Tooltip("達到幾回合變成成年期")]
    [SerializeField] private int _adultTurnThreshold = 30;
    [Tooltip("成年後再過幾回合畢業（結局）")]
    [SerializeField] private int _graduateTurnsAfterAdult = 20;

    [Header("健康規則")]
    [Tooltip("幾項數值同時為 0 才算危險")]
    [SerializeField] private int _zeroStatsForDanger = 2;
    [Tooltip("危險幾回合後生病")]
    [SerializeField] private int _dangerTurnsToSick = 3;
    [Tooltip("生病後再幾回合沒改善就死亡")]
    [SerializeField] private int _sickTurnsToDeath = 5;

    [Header("目前狀態（執行時觀察用，不用手動改）")]
    [SerializeField] private int _hunger;
    [SerializeField] private int _cleanliness;
    [SerializeField] private int _stamina;
    [SerializeField] private int _happiness;
    [SerializeField] private int _poopCount;
    [SerializeField] private int _ageTurns;
    [SerializeField] private GrowthStage _stage = GrowthStage.Egg;
    [SerializeField] private bool _isSleeping;
    [SerializeField] private int _dangerTurns;
    [SerializeField] private int _sickTurns;
    [SerializeField] private bool _isSick;
    [SerializeField] private bool _isDead;
    [SerializeField] private bool _isGraduated;

    // 用來算結局評語的平均值
    private long _careSum;
    private int _careSamples;

    // ===== 唯讀屬性（給 UI 與其他腳本讀取）=====
    public int Hunger => _hunger;
    public int Cleanliness => _cleanliness;
    public int Stamina => _stamina;
    public int Happiness => _happiness;
    public int PoopCount => _poopCount;
    public int AgeTurns => _ageTurns;
    public GrowthStage Stage => _stage;
    public bool IsSleeping => _isSleeping;
    public int MaxPoop => _maxPoop;
    public bool IsSick => _isSick;
    public bool IsDead => _isDead;
    public bool IsGraduated => _isGraduated;
    /// <summary>遊戲是否已經結束（死亡或畢業）</summary>
    public bool IsGameOver => _isDead || _isGraduated;

    /// <summary>養育期間平均數值（0～100）</summary>
    public int AverageCare => _careSamples > 0 ? (int)(_careSum / _careSamples) : _startValue;

    private void Awake()
    {
        ResetValues();
    }

    private void Start()
    {
        // 讓 UI 一開場就顯示正確數值
        OnStatsChanged?.Invoke();
        OnPoopCountChanged?.Invoke(_poopCount);
    }

    // 訂閱與取消訂閱必須成對
    private void OnEnable()
    {
        if (TimeTurnManager.Instance != null)
            TimeTurnManager.Instance.OnTurnPassed += HandleTurnPassed;
        else
            Debug.LogError("[PetStats] 找不到 TimeTurnManager，請確認場景中有掛 TimeTurnManager 的物件。");
    }

    private void OnDisable()
    {
        if (TimeTurnManager.Instance != null)
            TimeTurnManager.Instance.OnTurnPassed -= HandleTurnPassed;
    }

    /// <summary>把所有數值回到開局狀態（不發事件）</summary>
    private void ResetValues()
    {
        _hunger = _startValue;
        _cleanliness = _startValue;
        _stamina = _startValue;
        _happiness = _startValue;
        _poopCount = 0;
        _ageTurns = 0;
        _stage = GrowthStage.Egg;
        _isSleeping = false;
        _dangerTurns = 0;
        _sickTurns = 0;
        _isSick = false;
        _isDead = false;
        _isGraduated = false;
        _careSum = 0;
        _careSamples = 0;
    }

    /// <summary>重新開局（結局畫面的「再養一隻」呼叫）</summary>
    public void ResetAll()
    {
        ResetValues();
        OnReset?.Invoke();
        OnStatsChanged?.Invoke();
        OnPoopCountChanged?.Invoke(_poopCount);
        OnStageChanged?.Invoke(_stage);
        OnSickChanged?.Invoke(false);
    }

    // ===== 回合結算 =====

    /// <summary>
    /// 每回合由 TimeTurnManager 呼叫（透過事件）。
    /// 順序：扣數值 → 便便生成 → 成長檢查 → 健康檢查 → 畢業檢查
    /// </summary>
    private void HandleTurnPassed(int totalTurns)
    {
        if (IsGameOver) return; // 已經結束就不再結算

        _ageTurns = totalTurns;

        // 1. 四項數值扣減
        _hunger = ClampStat(_hunger - _hungerDecayPerTurn);
        _cleanliness = ClampStat(_cleanliness - _cleanlinessDecayPerTurn - _poopCount * _cleanlinessDecayPerPoop);
        _happiness = ClampStat(_happiness - _happinessDecayPerTurn);

        if (_isSleeping)
            _stamina = ClampStat(_stamina + _staminaRecoverPerTurnWhileSleeping);
        else
            _stamina = ClampStat(_stamina - _staminaDecayPerTurn);

        // 記錄平均（結局評語用）
        _careSum += (_hunger + _cleanliness + _stamina + _happiness) / 4;
        _careSamples++;

        OnStatsChanged?.Invoke();

        // 2. 依機率生成便便（有上限）
        if (_poopCount < _maxPoop && UnityEngine.Random.value < _poopChancePerTurn)
        {
            _poopCount++;
            OnPoopCountChanged?.Invoke(_poopCount);
        }

        // 3. 成長
        UpdateStage();

        // 4. 健康
        UpdateHealth();

        // 5. 畢業
        if (!_isDead && _stage == GrowthStage.Adult && _ageTurns >= _adultTurnThreshold + _graduateTurnsAfterAdult)
        {
            _isGraduated = true;
            Debug.Log($"[PetStats] 畢業了！平均照顧分數：{AverageCare}");
            RequestStopFastForward();
            OnGraduated?.Invoke(AverageCare);
        }
    }

    /// <summary>依累計回合數判斷成長階段，有變化才觸發事件</summary>
    private void UpdateStage()
    {
        GrowthStage newStage = GrowthStage.Egg;
        if (_ageTurns >= _adultTurnThreshold) newStage = GrowthStage.Adult;
        else if (_ageTurns >= _babyTurnThreshold) newStage = GrowthStage.Baby;

        if (newStage != _stage)
        {
            _stage = newStage;
            Debug.Log($"[PetStats] 成長了！目前階段：{_stage}");
            OnStageChanged?.Invoke(_stage);
        }
    }

    /// <summary>健康檢查：危險 → 生病 → 死亡；全部不是 0 就痊癒</summary>
    private void UpdateHealth()
    {
        int zeroCount = CountZeroStats();

        if (zeroCount == 0)
        {
            _dangerTurns = 0;
            _sickTurns = 0;
            if (_isSick) SetSick(false);
            return;
        }

        if (zeroCount < _zeroStatsForDanger) return; // 只有 1 項是 0：不惡化也不痊癒

        if (!_isSick)
        {
            _dangerTurns++;
            if (_dangerTurns >= _dangerTurnsToSick) SetSick(true);
        }
        else
        {
            _sickTurns++;
            if (_sickTurns >= _sickTurnsToDeath)
            {
                _isDead = true;
                Debug.Log("[PetStats] 寵物死掉了…");
                RequestStopFastForward();
                OnDied?.Invoke();
            }
        }
    }

    private void SetSick(bool sick)
    {
        _isSick = sick;
        Debug.Log(sick ? "[PetStats] 寵物生病了！" : "[PetStats] 寵物病好了！");
        if (sick) RequestStopFastForward(); // 快轉時遇到生病就停下來
        OnSickChanged?.Invoke(sick);
    }

    private int CountZeroStats()
    {
        int count = 0;
        if (_hunger <= 0) count++;
        if (_cleanliness <= 0) count++;
        if (_stamina <= 0) count++;
        if (_happiness <= 0) count++;
        return count;
    }

    private static void RequestStopFastForward()
    {
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.RequestStopFastForward();
    }

    // ===== 數值修改方法（外部一律呼叫這些）=====

    /// <summary>改變飽足度（正數加、負數減）</summary>
    public void ChangeHunger(int amount) { _hunger = ClampStat(_hunger + amount); OnStatsChanged?.Invoke(); }

    /// <summary>改變清潔度（正數加、負數減）</summary>
    public void ChangeCleanliness(int amount) { _cleanliness = ClampStat(_cleanliness + amount); OnStatsChanged?.Invoke(); }

    /// <summary>改變體力（正數加、負數減）</summary>
    public void ChangeStamina(int amount) { _stamina = ClampStat(_stamina + amount); OnStatsChanged?.Invoke(); }

    /// <summary>改變快樂度（正數加、負數減）</summary>
    public void ChangeHappiness(int amount) { _happiness = ClampStat(_happiness + amount); OnStatsChanged?.Invoke(); }

    /// <summary>餵食：飽足度 + _feedAmount</summary>
    public void Feed() => ChangeHunger(_feedAmount);

    /// <summary>洗澡：清除全部便便，清潔度恢復到 _cleanRestoreTo</summary>
    public void CleanAll()
    {
        _cleanliness = ClampStat(Mathf.Max(_cleanliness, _cleanRestoreTo));
        OnStatsChanged?.Invoke();

        if (_poopCount != 0)
        {
            _poopCount = 0;
            OnPoopCountChanged?.Invoke(_poopCount);
        }
    }

    /// <summary>設定是否在睡覺（PetFSM 進入／離開睡眠時呼叫）</summary>
    public void SetSleeping(bool sleeping) => _isSleeping = sleeping;

    /// <summary>小遊戲得分換算快樂度（每分 _happinessPerScore 點，上限 _maxHappinessPerGame）</summary>
    public void AddHappinessFromScore(int score)
    {
        if (score <= 0) return;
        int amount = Mathf.Min(Mathf.RoundToInt(score * _happinessPerScore), _maxHappinessPerGame);
        ChangeHappiness(amount);
    }

    /// <summary>除錯用：四項數值全部設成同一個值（全滿傳 100、全空傳 0）</summary>
    public void SetAllStats(int value)
    {
        int v = ClampStat(value);
        _hunger = v;
        _cleanliness = v;
        _stamina = v;
        _happiness = v;
        OnStatsChanged?.Invoke();
    }

    /// <summary>把數值限制在 0～100</summary>
    private static int ClampStat(int value) => Mathf.Clamp(value, STAT_MIN, STAT_MAX);
}

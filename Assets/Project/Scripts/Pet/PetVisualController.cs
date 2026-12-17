using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 寵物的外觀控制：依「成長階段 + 表情」換角色圖。
/// - 訂閱 PetStats.OnStageChanged（長大換圖）、PetStats.OnStatsChanged（數值低變難過）、PetFSM.OnStateChanged（吃、睡等動作換表情）。
/// - 程式只呼叫 SetExpression()，不直接引用任何圖片；圖片都放在 PetStageData。
/// - 缺圖時：該階段的表情 → 該階段的 Normal → 全域佔位圖，絕不噴 NullReferenceException。
/// - 第 6 步會在這裡加入 Squash & Stretch 與粒子特效。
/// </summary>
public class PetVisualController : MonoBehaviour
{
    [Header("資料來源（拖 Pet 物件）")]
    [SerializeField] private PetStats _petStats;
    [SerializeField] private PetFSM _petFsm;

    [Header("顯示角色的 Image（拖 PetImage）")]
    [SerializeField] private Image _petImage;

    [Header("各階段的圖片資料（依序：蛋、幼年、成年）")]
    [SerializeField] private PetStageData[] _stageDataList;

    [Header("全域佔位圖（所有圖都找不到時使用）")]
    [SerializeField] private Sprite _placeholderSprite;

    [Header("表情規則")]
    [Tooltip("快樂度大於等於這個值，待機時顯示開心表情")]
    [SerializeField] private int _happyThreshold = 80;
    [Tooltip("快樂度或清潔度小於等於這個值，待機時顯示難過表情")]
    [SerializeField] private int _sadThreshold = 30;

    [Header("目前顯示（觀察用）")]
    [SerializeField] private Expression _currentExpression = Expression.Normal;

    private void OnEnable()
    {
        if (_petStats != null)
        {
            _petStats.OnStageChanged += HandleStageChanged;
            _petStats.OnStatsChanged += HandleStatsChanged;
        }
        if (_petFsm != null) _petFsm.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (_petStats != null)
        {
            _petStats.OnStageChanged -= HandleStageChanged;
            _petStats.OnStatsChanged -= HandleStatsChanged;
        }
        if (_petFsm != null) _petFsm.OnStateChanged -= HandleStateChanged;
    }

    private void Start()
    {
        if (_petImage == null)
        {
            Debug.LogError("[PetVisualController] 沒有拖入 Pet Image。");
            return;
        }
        RefreshExpression();
    }

    /// <summary>設定表情並立即換圖</summary>
    public void SetExpression(Expression expression)
    {
        _currentExpression = expression;
        ApplySprite();
    }

    // ===== 事件處理 =====

    private void HandleStageChanged(GrowthStage stage) => ApplySprite();
    private void HandleStatsChanged() => RefreshExpression();
    private void HandleStateChanged(PetState state) => RefreshExpression();

    /// <summary>依目前狀態與數值決定表情</summary>
    private void RefreshExpression()
    {
        SetExpression(DecideExpression());
    }

    private Expression DecideExpression()
    {
        if (_petFsm != null)
        {
            switch (_petFsm.State)
            {
                case PetState.Eating: return Expression.Eat;
                case PetState.Sleeping: return Expression.Sleep;
                case PetState.Scared: return Expression.Scared;
                case PetState.Hungry:
                case PetState.Tired: return Expression.Sad;
                case PetState.Cleaning:
                case PetState.Playing: return Expression.Happy;
            }
        }

        if (_petStats != null)
        {
            if (_petStats.Happiness <= _sadThreshold || _petStats.Cleanliness <= _sadThreshold) return Expression.Sad;
            if (_petStats.Happiness >= _happyThreshold) return Expression.Happy;
        }
        return Expression.Normal;
    }

    // ===== 換圖（含缺圖回退）=====

    private void ApplySprite()
    {
        if (_petImage == null) return;

        Sprite sprite = null;
        PetStageData data = GetStageData();
        if (data != null) sprite = data.GetSprite(_currentExpression); // 表情 → 該階段 Normal
        if (sprite == null) sprite = _placeholderSprite;                 // → 全域佔位圖

        _petImage.sprite = sprite;
        _petImage.enabled = sprite != null; // 真的什麼圖都沒有就先隱藏，不會報錯
    }

    /// <summary>找出目前階段對應的 PetStageData（找不到回傳 null）</summary>
    private PetStageData GetStageData()
    {
        if (_stageDataList == null || _petStats == null) return null;

        for (int i = 0; i < _stageDataList.Length; i++)
        {
            if (_stageDataList[i] != null && _stageDataList[i].stage == _petStats.Stage)
                return _stageDataList[i];
        }
        return null;
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 寵物的外觀控制：依「成長階段 + 表情」換角色圖，並提供簡單的彈跳效果。
/// - 訂閱 PetStats（長大、數值、重新開局）與 PetFSM（狀態）事件，自動換表情。
/// - 程式只呼叫 SetExpression()，不直接引用任何圖片；圖片都放在 PetStageData。
/// - 缺圖時：該階段的表情 → 該階段的 Normal → 全域佔位圖，絕不噴 NullReferenceException。
/// - 生病時角色染成淡綠色、死亡時變灰半透明（沒畫生病／死亡圖也看得出來）。
/// - 12/21：進食時 Normal ↔ Eat 兩張圖輪流切換（像在咀嚼），並跟著一點點放大縮小。
/// - 12/21：睡覺（慢慢呼吸）、洗澡（左右扭）、玩耍（輕輕跳）也會動，但不換圖。
/// - 12/21：支援四種寵物（拖入 PetSpeciesPicker 後依種類取圖，重新開始會換下一種）。
/// - 第 6 步會在這裡加入更多 Squash & Stretch 與粒子特效。
/// </summary>
public class PetVisualController : MonoBehaviour
{
    [Header("資料來源（拖 Pet 物件）")]
    [SerializeField] private PetStats _petStats;
    [SerializeField] private PetFSM _petFsm;

    [Header("顯示角色的 Image（拖 PetImage）")]
    [SerializeField] private Image _petImage;

    [Header("寵物種類（四種寵物，拖 Managers 或掛 PetSpeciesPicker 的物件）")]
    [Tooltip("有拖的話依目前寵物種類取圖；沒拖就用下面的 Stage Data List（單一寵物）")]
    [SerializeField] private PetSpeciesPicker _speciesPicker;

    [Header("各階段的圖片資料（沒有 Species Picker 時使用：蛋、幼年、成年）")]
    [SerializeField] private PetStageData[] _stageDataList;

    [Header("全域佔位圖（所有圖都找不到時使用）")]
    [SerializeField] private Sprite _placeholderSprite;

    [Header("表情規則")]
    [Tooltip("快樂度大於等於這個值，待機時顯示開心表情")]
    [SerializeField] private int _happyThreshold = 80;
    [Tooltip("快樂度或清潔度小於等於這個值，待機時顯示難過表情")]
    [SerializeField] private int _sadThreshold = 30;

    [Header("狀態顏色（沒畫生病／死亡圖時用顏色表示，有畫就不染色）")]
    [SerializeField] private Color _normalTint = Color.white;
    [SerializeField] private Color _sickTint = new Color(0.75f, 1f, 0.7f, 1f);
    [SerializeField] private Color _deadTint = new Color(0.6f, 0.6f, 0.6f, 0.6f);

    [Header("彈跳（摸摸時）")]
    [SerializeField] private float _bounceDuration = 0.35f;
    [SerializeField] private float _bounceAmount = 0.2f;

    [Header("進食咀嚼（Eating 狀態時 Normal ↔ Eat 輪切）")]
    [Tooltip("每張圖停留幾秒（越小嚼越快）")]
    [SerializeField] private float _chewInterval = 0.25f;
    [Tooltip("咀嚼時縮放幅度（0.05 = 張嘴時放大 5%）")]
    [SerializeField] private float _chewScale = 0.05f;
    [Tooltip("縮放跟上的速度（越大越俐落）")]
    [SerializeField] private float _chewScaleSpeed = 18f;

    [Header("睡覺：慢慢呼吸")]
    [Tooltip("呼吸幅度（0.03 = 3%，0 = 不動）")]
    [SerializeField] private float _sleepBreathAmount = 0.03f;
    [Tooltip("每秒呼吸幾次")]
    [SerializeField] private float _sleepBreathSpeed = 0.4f;

    [Header("洗澡：左右扭")]
    [Tooltip("左右扭的角度（度，0 = 不動）")]
    [SerializeField] private float _cleanWiggleAngle = 5f;
    [Tooltip("每秒扭幾次")]
    [SerializeField] private float _cleanWiggleSpeed = 2.5f;

    [Header("玩耍：輕輕跳")]
    [Tooltip("跳動時壓扁／拉長幅度（0 = 不動）")]
    [SerializeField] private float _playHopAmount = 0.05f;
    [Tooltip("每秒跳幾下")]
    [SerializeField] private float _playHopSpeed = 2f;

    [Header("目前顯示（觀察用）")]
    [SerializeField] private Expression _currentExpression = Expression.Normal;

    private Coroutine _bounceRoutine;
    private Vector3 _baseScale = Vector3.one;
    private float _chewTimer;
    private bool _chewShowNormal;   // 輪切中：true = 顯示 Normal 圖（閉嘴）
    private bool _wasChewing;
    private bool _wasIdleMoving;
    private float _idleMoveTime;

    private void Awake()
    {
        if (_petImage != null) _baseScale = _petImage.rectTransform.localScale;
    }

    private void OnEnable()
    {
        if (_petStats != null)
        {
            _petStats.OnStageChanged += HandleStageChanged;
            _petStats.OnStatsChanged += HandleStatsChanged;
            _petStats.OnReset += HandleReset;
        }
        if (_petFsm != null) _petFsm.OnStateChanged += HandleStateChanged;
        if (_speciesPicker != null) _speciesPicker.OnSpeciesChanged += HandleSpeciesChanged;
    }

    private void OnDisable()
    {
        if (_petStats != null)
        {
            _petStats.OnStageChanged -= HandleStageChanged;
            _petStats.OnStatsChanged -= HandleStatsChanged;
            _petStats.OnReset -= HandleReset;
        }
        if (_petFsm != null) _petFsm.OnStateChanged -= HandleStateChanged;
        if (_speciesPicker != null) _speciesPicker.OnSpeciesChanged -= HandleSpeciesChanged;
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
        if (expression != _currentExpression && expression == Expression.Eat)
        {
            _chewTimer = 0f;
            _chewShowNormal = false; // 一開始先張嘴（Eat 圖）
        }
        _currentExpression = expression;
        ApplySprite();
    }

    /// <summary>短暫顯示開心表情並彈一下（摸摸時呼叫）</summary>
    public void PlayHappyBounce()
    {
        if (_petImage == null) return;
        SetExpression(Expression.Happy);
        if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
        _bounceRoutine = StartCoroutine(BounceRoutine());
    }

    private IEnumerator BounceRoutine()
    {
        RectTransform rt = _petImage.rectTransform;
        float t = 0f;
        while (t < _bounceDuration)
        {
            t += Time.deltaTime;
            float p = t / _bounceDuration;
            // 先壓扁再拉長再回彈：用 Sin 做出 Q 彈感
            float s = Mathf.Sin(p * Mathf.PI * 2f) * _bounceAmount * (1f - p);
            rt.localScale = new Vector3(_baseScale.x * (1f + s), _baseScale.y * (1f - s), _baseScale.z);
            yield return null;
        }
        rt.localScale = _baseScale;
        _bounceRoutine = null;
        RefreshExpression(); // 彈完回到原本該有的表情
    }

    // ===== 進食咀嚼 =====

    private void Update()
    {
        if (_petImage == null) return;
        UpdateStateMotion();
        bool chewing = _currentExpression == Expression.Eat && _bounceRoutine == null;
        RectTransform rt = _petImage.rectTransform;

        if (!chewing)
        {
            if (_wasChewing)
            {
                _wasChewing = false;
                if (_bounceRoutine == null) rt.localScale = _baseScale; // 吃完回到原本大小
            }
            return;
        }
        _wasChewing = true;

        // 輪切 Normal ↔ Eat
        _chewTimer += Time.deltaTime;
        if (_chewInterval > 0f && _chewTimer >= _chewInterval)
        {
            _chewTimer -= _chewInterval;
            _chewShowNormal = !_chewShowNormal;
            ApplySprite();
        }

        // 張嘴（Eat 圖）時放大一點、閉嘴（Normal 圖）時回到原本大小，平滑過去
        float target = _chewShowNormal ? 1f : 1f + _chewScale;
        float current = _baseScale.x != 0f ? rt.localScale.x / _baseScale.x : 1f;
        float k = 1f - Mathf.Exp(-_chewScaleSpeed * Time.deltaTime);
        float s = Mathf.Lerp(current, target, k);
        rt.localScale = new Vector3(_baseScale.x * s, _baseScale.y * s, _baseScale.z);
    }

    // ===== 睡覺／洗澡／玩耍的晃動（不換圖）=====

    private void UpdateStateMotion()
    {
        RectTransform rt = _petImage.rectTransform;
        PetState state = _petFsm != null ? _petFsm.State : PetState.Idle;
        bool moving = _bounceRoutine == null &&
                      (state == PetState.Sleeping || state == PetState.Cleaning || state == PetState.Playing);

        if (!moving)
        {
            if (_wasIdleMoving)
            {
                _wasIdleMoving = false;
                _idleMoveTime = 0f;
                rt.localRotation = Quaternion.identity;
                if (_bounceRoutine == null && _currentExpression != Expression.Eat) rt.localScale = _baseScale;
            }
            return;
        }

        if (!_wasIdleMoving) _idleMoveTime = 0f;
        _wasIdleMoving = true;
        _idleMoveTime += Time.deltaTime;
        float t = _idleMoveTime;
        float sx = 1f, sy = 1f, angle = 0f;

        switch (state)
        {
            case PetState.Sleeping:
                // 吸氣時橫向稍微變寬、高度稍微變矮，像肚子在起伏
                float b = (Mathf.Sin(t * _sleepBreathSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                sx = 1f + _sleepBreathAmount * b;
                sy = 1f + _sleepBreathAmount * 0.5f * b;
                break;
            case PetState.Cleaning:
                angle = Mathf.Sin(t * _cleanWiggleSpeed * Mathf.PI * 2f) * _cleanWiggleAngle;
                break;
            case PetState.Playing:
                // 用 |sin| 做出一下一下的彈跳：落地時壓扁、彈起時拉長
                float h = Mathf.Abs(Mathf.Sin(t * _playHopSpeed * Mathf.PI));
                float squash = (h - 0.5f) * 2f * _playHopAmount;
                sx = 1f - squash;
                sy = 1f + squash;
                break;
        }

        rt.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, _baseScale.z);
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ===== 事件處理 =====

    private void HandleStageChanged(GrowthStage stage) => ApplySprite();
    private void HandleStatsChanged() { if (_bounceRoutine == null) RefreshExpression(); }
    private void HandleStateChanged(PetState state) => RefreshExpression();
    private void HandleReset() => RefreshExpression();
    private void HandleSpeciesChanged(PetSpeciesData species) => RefreshExpression();

    /// <summary>目前畫面上的角色圖（小遊戲接的角色會用到）</summary>
    public Sprite CurrentSprite => _petImage != null ? _petImage.sprite : null;

    /// <summary>目前種類、目前階段的某個表情圖（結局畫面用，找不到回傳 null）</summary>
    public Sprite GetSpriteFor(Expression expression)
    {
        PetStageData data = GetStageData();
        return data != null ? data.GetSprite(expression) : null;
    }

    /// <summary>目前寵物種類（沒有用四種寵物時回傳 null）</summary>
    public PetSpeciesData CurrentSpecies => _speciesPicker != null ? _speciesPicker.Current : null;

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
                case PetState.Dead: return Expression.Dead;
                case PetState.Sick: return Expression.Sick;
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
        if (data != null)
        {
            // 生病沒有專屬圖時，固定用難過臉（再染綠色）
            if (_currentExpression == Expression.Sick && !data.HasOwnSprite(Expression.Sick))
                sprite = data.GetSprite(Expression.Sad);
            else if (_currentExpression == Expression.Eat && _chewShowNormal)
                sprite = data.GetSprite(Expression.Normal);   // 咀嚼輪切：閉嘴那一格
            else
                sprite = data.GetSprite(_currentExpression); // 表情 → 該階段 Normal
        }
        if (sprite == null) sprite = _placeholderSprite;                 // → 全域佔位圖

        _petImage.sprite = sprite;
        _petImage.enabled = sprite != null;

        // 生病、死亡加上顏色提示（有畫專屬圖的話就不染色）
        bool hasOwn = data != null && data.HasOwnSprite(_currentExpression);
        if (hasOwn) _petImage.color = _normalTint;
        else if (_currentExpression == Expression.Sick) _petImage.color = _sickTint;
        else if (_currentExpression == Expression.Dead) _petImage.color = _deadTint;
        else _petImage.color = _normalTint;
    }

    /// <summary>找出目前階段對應的 PetStageData（找不到回傳 null）</summary>
    private PetStageData GetStageData()
    {
        if (_petStats == null) return null;

        // 四種寵物：依目前種類取這個階段的圖
        if (_speciesPicker != null && _speciesPicker.Current != null)
            return _speciesPicker.Current.GetStage(_petStats.Stage);

        if (_stageDataList == null) return null;

        for (int i = 0; i < _stageDataList.Length; i++)
        {
            if (_stageDataList[i] != null && _stageDataList[i].stage == _petStats.Stage)
                return _stageDataList[i];
        }
        return null;
    }
}

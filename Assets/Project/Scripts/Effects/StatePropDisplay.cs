using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 寵物進入某個狀態時，在角色前面「彈出」一個道具，狀態結束就縮回消失。
/// 用法：
/// - 洗澡：道具 = 浴缸（Show State = Cleaning），浴缸放在 PetImage 後面一層 → 蓋住角色下半身。
/// - 吃飯：道具 = 食物（Show State = Eating），食物會一口一口變小（或換成「被咬過」的圖）。
/// 掛在道具 Image 自己身上。不用 Instantiate，只開關 Image，沒有額外配置記憶體。
/// </summary>
[RequireComponent(typeof(Image))]
public class StatePropDisplay : MonoBehaviour
{
    [Header("連結")]
    [Tooltip("拖 Pet 物件（有 PetFSM 的那個）")]
    [SerializeField] private PetFSM _petFsm;
    [Tooltip("寵物在哪個狀態時顯示（浴缸 = Cleaning，食物 = Eating）")]
    [SerializeField] private PetState _showState = PetState.Cleaning;

    [Header("彈出／收回")]
    [Tooltip("彈出要多久（秒）")]
    [SerializeField] private float _popInTime = 0.25f;
    [Tooltip("收回要多久（秒）")]
    [SerializeField] private float _popOutTime = 0.18f;
    [Tooltip("彈出時多彈大多少（0.2 = 先變 120% 再回來）")]
    [SerializeField] private float _overshoot = 0.2f;

    [Header("顯示中的小動作")]
    [Tooltip("上下輕晃幅度（像素，0 = 不晃）。浴缸可以填 3，食物填 0")]
    [SerializeField] private float _bobAmount = 3f;
    [Tooltip("上下輕晃速度（每秒幾次）")]
    [SerializeField] private float _bobSpeed = 1.5f;

    [Header("吃東西用（浴缸留空／0 即可）")]
    [Tooltip("一口一口換的圖，例如：完整 → 咬一口 → 剩一半。只有一張就留空")]
    [SerializeField] private Sprite[] _biteFrames;
    [Tooltip("咬幾口（每口食物抖一下、變小一點）。0 = 不咬")]
    [SerializeField] private int _bites = 0;
    [Tooltip("吃完時剩多大（1 = 不變小，0.4 = 剩 40%）")]
    [SerializeField, Range(0.1f, 1f)] private float _endScale = 1f;
    [Tooltip("整段吃多久（秒），建議和 PetFSM 的 Action Duration 一樣")]
    [SerializeField] private float _eatDuration = 2f;

    private Image _image;
    private RectTransform _rect;
    private Vector3 _baseScale;
    private Vector2 _basePos;
    private Sprite _baseSprite;

    private bool _showing;
    private float _timer;      // 彈出／收回用
    private float _showTime;   // 顯示了多久（咬與晃用）
    private int _lastBite;

    private void Awake()
    {
        _image = GetComponent<Image>();
        _rect = (RectTransform)transform;
        _baseScale = _rect.localScale;
        _basePos = _rect.anchoredPosition;
        _baseSprite = _image.sprite;
        _image.raycastTarget = false; // 不要擋到點寵物
        _image.enabled = false;
    }

    private void OnEnable()
    {
        if (_petFsm == null)
        {
            Debug.LogError($"[StatePropDisplay] {name} 沒有拖入 Pet Fsm。");
            return;
        }
        _petFsm.OnStateChanged += HandleStateChanged;
        if (_petFsm.State == _showState) Show(); else HideImmediately();
    }

    private void OnDisable()
    {
        if (_petFsm != null) _petFsm.OnStateChanged -= HandleStateChanged;
        HideImmediately();
    }

    private void HandleStateChanged(PetState state)
    {
        if (state == _showState) Show();
        else if (_showing) { _showing = false; _timer = 0f; }
    }

    private void Show()
    {
        _showing = true;
        _timer = 0f;
        _showTime = 0f;
        _lastBite = 0;
        _image.sprite = _baseSprite;
        _image.enabled = true;
    }

    private void HideImmediately()
    {
        _showing = false;
        if (_image == null) return;
        _image.enabled = false;
        _image.sprite = _baseSprite;
        _rect.localScale = _baseScale;
        _rect.anchoredPosition = _basePos;
    }

    private void Update()
    {
        if (!_image.enabled) return;
        float dt = Time.deltaTime;
        _timer += dt;

        float scale;
        if (_showing)
        {
            _showTime += dt;
            // 彈出：0 → 1+overshoot → 1
            float t = Mathf.Clamp01(_timer / _popInTime);
            scale = PopCurve(t);
            scale *= EatScale();
        }
        else
        {
            // 收回：目前大小 → 0
            float t = Mathf.Clamp01(_timer / _popOutTime);
            scale = (1f - t) * EatScale();
            if (t >= 1f) { HideImmediately(); return; }
        }

        _rect.localScale = _baseScale * scale;

        float bob = _bobAmount > 0f ? Mathf.Sin(_showTime * _bobSpeed * Mathf.PI * 2f) * _bobAmount : 0f;
        _rect.anchoredPosition = _basePos + new Vector2(0f, bob + BiteShake());
    }

    private float PopCurve(float t)
    {
        if (t < 0.6f) return Mathf.Lerp(0f, 1f + _overshoot, t / 0.6f);
        return Mathf.Lerp(1f + _overshoot, 1f, (t - 0.6f) / 0.4f);
    }

    /// <summary>吃東西：依進度變小，並在每一口時換圖</summary>
    private float EatScale()
    {
        if (_bites <= 0 || _eatDuration <= 0f) return 1f;
        float progress = Mathf.Clamp01(_showTime / _eatDuration);
        int bite = Mathf.Min(_bites, Mathf.FloorToInt(progress * (_bites + 1)));

        if (bite != _lastBite)
        {
            _lastBite = bite;
            if (_biteFrames != null && _biteFrames.Length > 0)
            {
                int idx = Mathf.Min(bite, _biteFrames.Length - 1);
                if (_biteFrames[idx] != null) _image.sprite = _biteFrames[idx];
            }
        }
        return Mathf.Lerp(1f, _endScale, (float)bite / _bites);
    }

    /// <summary>每咬一口時往下抖一下</summary>
    private float BiteShake()
    {
        if (_bites <= 0 || _eatDuration <= 0f) return 0f;
        float biteLen = _eatDuration / (_bites + 1);
        float inBite = (_showTime % biteLen) / biteLen;
        return inBite < 0.15f ? -6f * Mathf.Sin(inBite / 0.15f * Mathf.PI) : 0f;
    }
}

/*
=== Unity 設定清單 ===
（詳細步驟看 StepI_洗澡浴缸與吃飯食物教學.md）
1. 放到 Assets/Project/Scripts/Effects/
2. 浴缸：ScreenArea 底下新增 Image「Bathtub」，排在 PetImage 下面一層（才會蓋在角色前面）
   Add Component → StatePropDisplay：Pet Fsm 拖 Pet、Show State = Cleaning、Bob Amount 3、Bites 0
3. 食物：ScreenArea 底下新增 Image「Food」，排在 PetImage 下面一層
   Add Component → StatePropDisplay：Pet Fsm 拖 Pet、Show State = Eating、Bob Amount 0、
   Bites 3、End Scale 0.4、Eat Duration = PetFSM 的 Action Duration
*/

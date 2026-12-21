using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 摸寵物時，從角色身邊冒出愛心：「啵」一下彈出 → 往上飄、左右輕晃 → 淡出。
/// - 有加到快樂度時冒比較多顆，冷卻中只冒一顆（看得出有摸到，但不會一直刷）。
/// - 用物件池：一開始複製好，播放中不 Instantiate。
/// 掛在空物件 HeartEmitter 上（放在角色胸口），底下放一個愛心 Image 當範本。
/// </summary>
public class HeartBurstEffect : MonoBehaviour
{
    [Header("連結")]
    [Tooltip("拖 PetImage（有 PetTouch 的那個）")]
    [SerializeField] private PetTouch _petTouch;
    [Tooltip("愛心範本 Image（HeartEmitter 底下的子物件）")]
    [SerializeField] private Image _heartTemplate;

    [Header("數量")]
    [SerializeField] private int _poolSize = 12;
    [Tooltip("有加快樂度時冒幾顆")]
    [SerializeField] private int _rewardCount = 3;
    [Tooltip("冷卻中再摸冒幾顆（0 = 不冒）")]
    [SerializeField] private int _cooldownCount = 1;
    [Tooltip("每顆愛心之間隔幾秒冒出來（0 = 同時冒）")]
    [SerializeField] private float _interval = 0.2f;

    [Header("移動")]
    [Tooltip("每顆愛心飄多久（秒）")]
    [SerializeField] private float _lifetime = 1.1f;
    [Tooltip("出生位置左右散開多寬（像素）")]
    [SerializeField] private float _spreadX = 60f;
    [Tooltip("往上飄多少（像素）")]
    [SerializeField] private float _riseY = 110f;
    [SerializeField] private float _swayAmount = 8f;
    [SerializeField] private float _swaySpeed = 2f;

    [Header("大小")]
    [SerializeField] private float _scale = 1f;
    [Tooltip("每顆大小隨機差異")]
    [SerializeField] private float _sizeRandom = 0.3f;
    [Tooltip("每顆隨機旋轉角度（度）")]
    [SerializeField] private float _tiltRandom = 20f;

    private RectTransform[] _rects;
    private Image[] _images;
    private float[] _age;
    private float[] _delay;
    private float[] _size;
    private float[] _startX;
    private float[] _phase;
    private bool[] _alive;
    private Color _baseColor;

    private void Awake()
    {
        if (_heartTemplate == null)
        {
            Debug.LogError("[HeartBurstEffect] 沒有拖入 Heart Template。");
            enabled = false;
            return;
        }
        _baseColor = _heartTemplate.color;
        _heartTemplate.raycastTarget = false;
        _heartTemplate.gameObject.SetActive(false);

        _rects = new RectTransform[_poolSize];
        _images = new Image[_poolSize];
        _age = new float[_poolSize];
        _delay = new float[_poolSize];
        _size = new float[_poolSize];
        _startX = new float[_poolSize];
        _phase = new float[_poolSize];
        _alive = new bool[_poolSize];

        for (int i = 0; i < _poolSize; i++)
        {
            Image img = Instantiate(_heartTemplate, transform);
            img.name = "Heart_" + i;
            img.gameObject.SetActive(false);
            _images[i] = img;
            _rects[i] = img.rectTransform;
        }
    }

    private void OnEnable()
    {
        if (_petTouch != null) _petTouch.OnTouched += HandleTouched;
    }

    private void OnDisable()
    {
        if (_petTouch != null) _petTouch.OnTouched -= HandleTouched;
        if (_images == null) return;
        for (int i = 0; i < _poolSize; i++)
        {
            _alive[i] = false;
            _images[i].gameObject.SetActive(false);
        }
    }

    private void HandleTouched(bool rewarded)
    {
        Burst(rewarded ? _rewardCount : _cooldownCount);
    }

    /// <summary>冒出 count 顆愛心（其他地方也可以呼叫，例如小遊戲結算回來時）</summary>
    public void Burst(int count)
    {
        if (_images == null) return;
        for (int n = 0; n < count; n++)
        {
            int i = FindFree();
            if (i < 0) return; // 池子滿了就不冒
            _alive[i] = true;
            _age[i] = 0f;
            _delay[i] = n * _interval; // 一顆接一顆，依序浮現
            _size[i] = _scale * (1f + Random.Range(-_sizeRandom, _sizeRandom));
            _startX[i] = Random.Range(-_spreadX, _spreadX) * 0.5f;
            _phase[i] = Random.Range(0f, Mathf.PI * 2f);
            _rects[i].localRotation = Quaternion.Euler(0f, 0f, Random.Range(-_tiltRandom, _tiltRandom));
            _rects[i].localScale = Vector3.zero;
            _rects[i].anchoredPosition = new Vector2(_startX[i], 0f);
            _images[i].color = _baseColor;
            _images[i].gameObject.SetActive(true);
        }
    }

    private int FindFree()
    {
        for (int i = 0; i < _poolSize; i++) if (!_alive[i]) return i;
        return -1;
    }

    private void Update()
    {
        if (_rects == null) return;
        float dt = Time.deltaTime;

        for (int i = 0; i < _poolSize; i++)
        {
            if (!_alive[i]) continue;
            _age[i] += dt;
            float a = _age[i] - _delay[i];
            if (a < 0f) continue; // 還在排隊

            float t = a / _lifetime;
            if (t >= 1f)
            {
                _alive[i] = false;
                _images[i].gameObject.SetActive(false);
                continue;
            }

            // 前 20% 彈出（超過一點再回來），之後維持
            float pop = t < 0.12f ? Mathf.Lerp(0f, 1.25f, t / 0.12f)
                      : t < 0.22f ? Mathf.Lerp(1.25f, 1f, (t - 0.12f) / 0.1f)
                      : 1f;
            float s = pop * _size[i];
            _rects[i].localScale = new Vector3(s, s, 1f);

            // 往上飄（先快後慢）＋左右晃
            float ease = 1f - (1f - t) * (1f - t);
            float sway = Mathf.Sin(a * _swaySpeed * Mathf.PI * 2f + _phase[i]) * _swayAmount;
            _rects[i].anchoredPosition = new Vector2(_startX[i] + sway, _riseY * ease);

            // 後 35% 淡出
            Color c = _baseColor;
            c.a = _baseColor.a * (t > 0.65f ? 1f - (t - 0.65f) / 0.35f : 1f);
            _images[i].color = c;
        }
    }
}

/*
=== Unity 設定清單 ===
1. 放到 Assets/Project/Scripts/Effects/，並用 stepI 版本覆蓋 Scripts/Pet/PetTouch.cs（新增 OnTouched 事件）
2. ScreenArea 右鍵 → Create Empty，改名 HeartEmitter，排在 PetImage 下面一格（畫在角色前面），拖到角色胸口
3. HeartEmitter 右鍵 → UI → Image，改名 Heart_Template：Source Image 拖 fx_heart，Width/Height 約 36，Raycast Target 取消
4. HeartEmitter → Add Component → HeartBurstEffect：Pet Touch 拖 PetImage、Heart Template 拖 Heart_Template
*/

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 睡覺時從角色頭上一直飄出 Z：
/// 每隔一段時間冒出一個 Z → 往右上飄、左右輕晃、慢慢變大 → 淡出消失。
/// 用物件池（一開始就複製好幾個 Z），播放中不會再 Instantiate。
/// 掛在一個空物件 ZzzEmitter 上（放在角色頭的右上方），底下放一個 Z 的 Image 當範本。
/// 12/21 新增 Active State：可以改成別的狀態時才冒（例如 Cleaning 洗澡冒泡泡），預設仍是 Sleeping。
/// </summary>
public class SleepZzzEffect : MonoBehaviour
{
    [Header("連結")]
    [Tooltip("拖 Pet 物件（有 PetFSM 的那個）")]
    [SerializeField] private PetFSM _petFsm;
    [Tooltip("Z 的範本 Image（ZzzEmitter 底下的子物件，取消勾選隱藏也可以）")]
    [SerializeField] private Image _zTemplate;
    [Tooltip("寵物在哪個狀態時才冒出來（睡覺 = Sleeping，洗澡泡泡 = Cleaning）")]
    [SerializeField] private PetState _activeState = PetState.Sleeping;

    [Header("數量與頻率")]
    [Tooltip("物件池大小（同時最多幾個 Z）")]
    [SerializeField] private int _poolSize = 6;
    [Tooltip("幾秒冒一個 Z")]
    [SerializeField] private float _spawnInterval = 0.8f;
    [Tooltip("每個 Z 飄多久（秒）")]
    [SerializeField] private float _lifetime = 2.4f;

    [Header("移動")]
    [Tooltip("總共往右飄多少像素")]
    [SerializeField] private float _driftX = 50f;
    [Tooltip("總共往上飄多少像素")]
    [SerializeField] private float _riseY = 120f;
    [Tooltip("左右搖晃幅度（像素）")]
    [SerializeField] private float _swayAmount = 10f;
    [Tooltip("左右搖晃速度（每秒幾次）")]
    [SerializeField] private float _swaySpeed = 1.2f;

    [Header("大小")]
    [SerializeField] private float _startScale = 0.4f;
    [SerializeField] private float _endScale = 1.1f;
    [Tooltip("每個 Z 大小隨機差異（0 = 都一樣）")]
    [SerializeField] private float _sizeRandom = 0.2f;
    [Tooltip("每個 Z 隨機旋轉角度（度）")]
    [SerializeField] private float _tiltRandom = 15f;

    private RectTransform[] _rects;
    private Image[] _images;
    private float[] _age;
    private float[] _sizeMul;
    private bool[] _alive;
    private float _spawnTimer;
    private bool _sleeping;
    private Color _baseColor;

    private void Awake()
    {
        if (_zTemplate == null)
        {
            Debug.LogError("[SleepZzzEffect] 沒有拖入 Z Template。");
            enabled = false;
            return;
        }
        _baseColor = _zTemplate.color;
        _zTemplate.raycastTarget = false;
        _zTemplate.gameObject.SetActive(false);

        _rects = new RectTransform[_poolSize];
        _images = new Image[_poolSize];
        _age = new float[_poolSize];
        _sizeMul = new float[_poolSize];
        _alive = new bool[_poolSize];

        // 只在一開始複製一次（物件池）
        for (int i = 0; i < _poolSize; i++)
        {
            Image img = Instantiate(_zTemplate, transform);
            img.name = "Z_" + i;
            img.gameObject.SetActive(false);
            _images[i] = img;
            _rects[i] = img.rectTransform;
        }
    }

    private void OnEnable()
    {
        if (_petFsm != null)
        {
            _petFsm.OnStateChanged += HandleStateChanged;
            HandleStateChanged(_petFsm.State);
        }
    }

    private void OnDisable()
    {
        if (_petFsm != null) _petFsm.OnStateChanged -= HandleStateChanged;
        HideAll();
    }

    private void HandleStateChanged(PetState state)
    {
        bool wasSleeping = _sleeping;
        _sleeping = state == _activeState;
        if (_sleeping && !wasSleeping) _spawnTimer = _spawnInterval; // 一睡著馬上冒第一個
        // 醒來時不立刻清掉，讓已經飄出來的 Z 自然淡出
    }

    private void Update()
    {
        if (_rects == null) return;
        float dt = Time.deltaTime;

        if (_sleeping)
        {
            _spawnTimer += dt;
            if (_spawnTimer >= _spawnInterval)
            {
                _spawnTimer = 0f;
                Spawn();
            }
        }

        for (int i = 0; i < _poolSize; i++)
        {
            if (!_alive[i]) continue;
            _age[i] += dt;
            float t = _age[i] / _lifetime;
            if (t >= 1f)
            {
                _alive[i] = false;
                _images[i].gameObject.SetActive(false);
                continue;
            }

            // 往右上飄，加一點左右搖晃
            float sway = Mathf.Sin(_age[i] * _swaySpeed * Mathf.PI * 2f) * _swayAmount;
            _rects[i].anchoredPosition = new Vector2(_driftX * t + sway, _riseY * t);

            // 慢慢變大
            float s = Mathf.Lerp(_startScale, _endScale, t) * _sizeMul[i];
            _rects[i].localScale = new Vector3(s, s, 1f);

            // 前 20% 淡入，後 40% 淡出
            float a = t < 0.2f ? t / 0.2f : (t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f);
            Color c = _baseColor;
            c.a = _baseColor.a * a;
            _images[i].color = c;
        }
    }

    private void Spawn()
    {
        for (int i = 0; i < _poolSize; i++)
        {
            if (_alive[i]) continue;
            _alive[i] = true;
            _age[i] = 0f;
            _sizeMul[i] = 1f + Random.Range(-_sizeRandom, _sizeRandom);
            _rects[i].anchoredPosition = Vector2.zero;
            _rects[i].localRotation = Quaternion.Euler(0f, 0f, Random.Range(-_tiltRandom, _tiltRandom));
            _rects[i].localScale = Vector3.one * _startScale;
            Color c = _baseColor;
            c.a = 0f;
            _images[i].color = c;
            _images[i].gameObject.SetActive(true);
            _rects[i].SetAsLastSibling();
            return;
        }
        // 池子用完就這次不冒，不會再新增物件
    }

    private void HideAll()
    {
        if (_alive == null) return;
        for (int i = 0; i < _poolSize; i++)
        {
            _alive[i] = false;
            if (_images[i] != null) _images[i].gameObject.SetActive(false);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 點擊時在滑鼠位置冒出幾顆小星星（往外散開、轉一下、縮小淡出）。
/// 用物件池：一開始複製好星星，之後重複使用，不會一直 Instantiate。
/// 掛在一個撐滿全螢幕的空物件 ClickFxLayer 上（放在 Canvas 底下最後一個），底下放一顆星星 Image 當範本。
/// </summary>
public class ClickSparkle : MonoBehaviour
{
    [Tooltip("星星範本 Image（ClickFxLayer 底下的子物件）")]
    [SerializeField] private Image _template;

    [Header("數量")]
    [SerializeField] private int _poolSize = 20;
    [SerializeField] private int _minPerClick = 3;
    [SerializeField] private int _maxPerClick = 5;

    [Header("動態")]
    [SerializeField] private float _lifetime = 0.5f;
    [Tooltip("往外散開的距離（像素）")]
    [SerializeField] private float _minDistance = 25f;
    [SerializeField] private float _maxDistance = 55f;
    [SerializeField] private float _minSize = 0.5f;
    [SerializeField] private float _maxSize = 1f;
    [Tooltip("轉幾度")]
    [SerializeField] private float _spin = 180f;
    [Tooltip("星星顏色（隨機挑一個）")]
    [SerializeField] private Color[] _colors = { Color.white };

    private RectTransform _layer;
    private RectTransform[] _rects;
    private Image[] _images;
    private Vector2[] _start;
    private Vector2[] _dir;
    private float[] _age;
    private float[] _size;
    private float[] _spinDir;
    private bool[] _alive;
    private int _next;

    private void Awake()
    {
        _layer = transform as RectTransform;
        if (_template == null)
        {
            Debug.LogError("[ClickSparkle] 沒有拖入 Template。");
            enabled = false;
            return;
        }
        _template.raycastTarget = false;
        _template.gameObject.SetActive(false);

        _rects = new RectTransform[_poolSize];
        _images = new Image[_poolSize];
        _start = new Vector2[_poolSize];
        _dir = new Vector2[_poolSize];
        _age = new float[_poolSize];
        _size = new float[_poolSize];
        _spinDir = new float[_poolSize];
        _alive = new bool[_poolSize];

        for (int i = 0; i < _poolSize; i++)
        {
            Image img = Instantiate(_template, transform);
            img.name = "Sparkle_" + i;
            img.gameObject.SetActive(false);
            _images[i] = img;
            _rects[i] = img.rectTransform;
        }
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            Burst(mouse.position.ReadValue());

        float dt = Time.unscaledDeltaTime;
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
            float ease = 1f - (1f - t) * (1f - t);               // 先快後慢
            _rects[i].anchoredPosition = _start[i] + _dir[i] * ease;
            float pop = t < 0.25f ? t / 0.25f : 1f - (t - 0.25f) / 0.75f; // 先變大再縮小
            float s = _size[i] * pop;
            _rects[i].localScale = new Vector3(s, s, 1f);
            _rects[i].localRotation = Quaternion.Euler(0f, 0f, _spin * _spinDir[i] * t);
        }
    }

    private void Burst(Vector2 screenPos)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screenPos, null, out Vector2 local)) return;

        int count = Random.Range(_minPerClick, _maxPerClick + 1);
        float baseAngle = Random.Range(0f, 360f);
        for (int k = 0; k < count; k++)
        {
            int i = _next;
            _next = (_next + 1) % _poolSize; // 池子用完就重複使用最舊的

            float angle = (baseAngle + 360f / count * k + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
            _start[i] = local;
            _dir[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(_minDistance, _maxDistance);
            _age[i] = 0f;
            _size[i] = Random.Range(_minSize, _maxSize);
            _spinDir[i] = Random.value < 0.5f ? -1f : 1f;
            _alive[i] = true;

            if (_colors != null && _colors.Length > 0) _images[i].color = _colors[Random.Range(0, _colors.Length)];
            _rects[i].anchoredPosition = local;
            _rects[i].localScale = Vector3.zero;
            _images[i].gameObject.SetActive(true);
        }
    }
}

using UnityEngine;

/// <summary>
/// 讓裝飾物件「動動」：上下漂浮、左右搖擺、縮放呼吸、閃爍，可以自由組合。
/// 掛在任何 UI 物件上即可（不用寫程式），每個物件會自動錯開節奏，看起來比較自然。
///
/// 注意：如果圖片是「整張畫布大小、元素只在角落」的圖層，請只用「漂浮」和「閃爍」，
/// 不要開「搖擺」和「呼吸」（會以整張圖的中心旋轉／縮放，元素會亂飄）。
/// 想讓單一元素搖擺，要把它單獨裁切成一張圖。
/// </summary>
public class FloatWiggle : MonoBehaviour
{
    [Header("上下漂浮")]
    [SerializeField] private bool _float = true;
    [Tooltip("漂浮距離（像素）")]
    [SerializeField] private float _floatAmount = 8f;
    [Tooltip("漂浮速度（每秒幾次）")]
    [SerializeField] private float _floatSpeed = 0.6f;

    [Header("左右搖擺（旋轉）")]
    [SerializeField] private bool _wiggle = false;
    [Tooltip("搖擺角度（度）")]
    [SerializeField] private float _wiggleAngle = 8f;
    [SerializeField] private float _wiggleSpeed = 0.8f;

    [Header("縮放呼吸")]
    [SerializeField] private bool _pulse = false;
    [Tooltip("放大比例（0.05 = 最大放大 5%）")]
    [SerializeField] private float _pulseAmount = 0.05f;
    [SerializeField] private float _pulseSpeed = 1f;

    [Header("閃爍（透明度）")]
    [SerializeField] private bool _twinkle = false;
    [Tooltip("最暗時的透明度（0～1）")]
    [SerializeField, Range(0f, 1f)] private float _twinkleMinAlpha = 0.4f;
    [SerializeField] private float _twinkleSpeed = 1.2f;

    [Header("節奏")]
    [Tooltip("勾選後每個物件隨機錯開節奏")]
    [SerializeField] private bool _randomPhase = true;

    private RectTransform _rect;
    private CanvasGroup _canvasGroup;
    private Vector2 _basePos;
    private Vector3 _baseScale;
    private float _phase;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _basePos = _rect.anchoredPosition;
        _baseScale = _rect.localScale;
        _phase = _randomPhase ? Random.Range(0f, 10f) : 0f;

        if (_twinkle)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnDisable()
    {
        // 關掉時回到原位
        if (_rect == null) return;
        _rect.anchoredPosition = _basePos;
        _rect.localScale = _baseScale;
        _rect.localRotation = Quaternion.identity;
        if (_canvasGroup != null) _canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        float t = Time.unscaledTime + _phase;
        const float TWO_PI = Mathf.PI * 2f;

        if (_float)
            _rect.anchoredPosition = _basePos + new Vector2(0f, Mathf.Sin(t * _floatSpeed * TWO_PI) * _floatAmount);

        if (_wiggle)
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * _wiggleSpeed * TWO_PI) * _wiggleAngle);

        if (_pulse)
            _rect.localScale = _baseScale * (1f + (Mathf.Sin(t * _pulseSpeed * TWO_PI) * 0.5f + 0.5f) * _pulseAmount);

        if (_twinkle && _canvasGroup != null)
            _canvasGroup.alpha = Mathf.Lerp(_twinkleMinAlpha, 1f, Mathf.Sin(t * _twinkleSpeed * TWO_PI) * 0.5f + 0.5f);
    }
}

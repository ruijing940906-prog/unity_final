using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 睡覺時的月亮（只有一顆）：
/// 睡著 → 從上方緩緩降下、淡入 → 停在原位輕輕上下浮動、左右微微擺動。
/// 醒來 → 往上收回、淡出。
/// 直接掛在月亮 Image 上（例如 Moon），位置擺在月亮「停下來」的地方。
/// </summary>
[RequireComponent(typeof(Image))]
public class SleepMoon : MonoBehaviour
{
    [Header("連結")]
    [Tooltip("拖 Pet 物件（有 PetFSM 的那個）")]
    [SerializeField] private PetFSM _petFsm;
    [Tooltip("寵物在哪個狀態時出現")]
    [SerializeField] private PetState _activeState = PetState.Sleeping;

    [Header("進場／退場")]
    [Tooltip("從多高的地方降下來（像素）")]
    [SerializeField] private float _dropHeight = 60f;
    [Tooltip("降下、收回要幾秒")]
    [SerializeField] private float _fadeDuration = 0.8f;

    [Header("微微動")]
    [Tooltip("上下浮動幅度（像素）")]
    [SerializeField] private float _bobAmount = 6f;
    [Tooltip("上下浮動速度（每秒幾次）")]
    [SerializeField] private float _bobSpeed = 0.5f;
    [Tooltip("左右擺動角度（度）")]
    [SerializeField] private float _swingAngle = 6f;
    [Tooltip("左右擺動速度（每秒幾次）")]
    [SerializeField] private float _swingSpeed = 0.35f;

    private RectTransform _rect;
    private Image _image;
    private Vector2 _homePos;
    private Color _baseColor;
    private float _show;    // 0 = 藏起來，1 = 完全出現
    private bool _active;
    private float _time;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _image = GetComponent<Image>();
        _image.raycastTarget = false;
        _homePos = _rect.anchoredPosition;
        _baseColor = _image.color;
        Apply();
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
    }

    private void HandleStateChanged(PetState state)
    {
        _active = state == _activeState;
    }

    private void Update()
    {
        float target = _active ? 1f : 0f;
        float step = _fadeDuration > 0f ? Time.deltaTime / _fadeDuration : 1f;
        _show = Mathf.MoveTowards(_show, target, step);
        if (_show > 0f) _time += Time.deltaTime;
        else _time = 0f;
        Apply();
    }

    private void Apply()
    {
        // 進場用 ease-out：先快後慢，最後輕輕停住
        float e = 1f - (1f - _show) * (1f - _show);
        float bob = Mathf.Sin(_time * _bobSpeed * Mathf.PI * 2f) * _bobAmount;
        float swing = Mathf.Sin(_time * _swingSpeed * Mathf.PI * 2f) * _swingAngle;

        _rect.anchoredPosition = _homePos + new Vector2(0f, (1f - e) * _dropHeight + bob * e);
        _rect.localRotation = Quaternion.Euler(0f, 0f, swing);

        Color c = _baseColor;
        c.a = _baseColor.a * e;
        _image.color = c;
        _image.enabled = _show > 0f;
    }
}

/*
=== Unity 設定清單 ===
1. 放到 Assets/Project/Scripts/Effects/
2. ScreenArea 右鍵 → UI → Image，改名 Moon：Source Image 拖 fx_moon，Width/Height 約 56，Raycast Target 取消
3. 用 Rect Tool 把 Moon 拖到角色頭的左上或右上（這是月亮最後停的位置）
4. Moon → Add Component → SleepMoon，Pet Fsm 拖 Pet
*/

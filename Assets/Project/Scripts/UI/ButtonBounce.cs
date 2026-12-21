using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 按鈕 Q 彈回饋：滑鼠移上去稍微放大、按下去縮小、放開時彈一下回原大小。
/// 直接加在任何按鈕上（可以全選所有按鈕一次加）。只改 localScale，不影響排版。
/// 12/21 新增：按下時觸發靜態事件 OnAnyPressed，給 SoundManager 播點擊音效（每顆按鈕不用另外設定）。
/// </summary>
public class ButtonBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    /// <summary>任何一顆按鈕被按下時觸發（給音效用）</summary>
    public static event Action OnAnyPressed;

    [Tooltip("要縮放的物件（空著 = 自己）")]
    [SerializeField] private RectTransform _target;

    [Header("大小")]
    [SerializeField] private float _hoverScale = 1.06f;
    [SerializeField] private float _pressScale = 0.88f;

    [Header("彈跳")]
    [Tooltip("放開時多彈出去多少（0.15 = 超過 15% 再回來）")]
    [SerializeField] private float _overshoot = 0.15f;
    [Tooltip("彈回來要多久（秒）")]
    [SerializeField] private float _releaseDuration = 0.3f;
    [Tooltip("放大縮小的跟隨速度")]
    [SerializeField] private float _followSpeed = 18f;

    private Vector3 _baseScale = Vector3.one;
    private float _current = 1f;
    private float _goal = 1f;
    private bool _hover;
    private bool _pressed;
    private float _releaseTimer = -1f;
    private Selectable _selectable;

    private void Awake()
    {
        if (_target == null) _target = transform as RectTransform;
        if (_target != null) _baseScale = _target.localScale;
        _selectable = GetComponent<Selectable>();
    }

    private void OnDisable()
    {
        _hover = false;
        _pressed = false;
        _releaseTimer = -1f;
        _current = _goal = 1f;
        if (_target != null) _target.localScale = _baseScale;
    }

    private bool Interactable => _selectable == null || _selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e) { _hover = true; UpdateGoal(); }
    public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; UpdateGoal(); }

    public void OnPointerDown(PointerEventData e)
    {
        if (!Interactable) return;
        _pressed = true;
        _releaseTimer = -1f;
        UpdateGoal();
        OnAnyPressed?.Invoke();
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!_pressed) return;
        _pressed = false;
        _releaseTimer = 0f; // 開始彈回
        UpdateGoal();
    }

    private void UpdateGoal()
    {
        if (_pressed) _goal = _pressScale;
        else if (_hover && Interactable) _goal = _hoverScale;
        else _goal = 1f;
    }

    private void Update()
    {
        if (_target == null) return;
        float dt = Time.unscaledDeltaTime;

        if (_releaseTimer >= 0f)
        {
            // 放開：從按下的大小彈過頭再回到目標，像果凍
            _releaseTimer += dt;
            float p = Mathf.Clamp01(_releaseTimer / _releaseDuration);
            float wobble = Mathf.Sin(p * Mathf.PI) * _overshoot * (1f - p * 0.5f);
            _current = Mathf.Lerp(_pressScale, _goal, p) + wobble;
            if (p >= 1f) { _releaseTimer = -1f; _current = _goal; }
        }
        else
        {
            if (Mathf.Abs(_current - _goal) < 0.001f) return; // 沒在動就不用算
            _current = Mathf.Lerp(_current, _goal, 1f - Mathf.Exp(-_followSpeed * dt));
        }

        _target.localScale = _baseScale * _current;
    }
}

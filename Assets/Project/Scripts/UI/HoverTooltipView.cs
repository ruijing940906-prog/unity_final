using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 顯示懸停說明的小框，會跟著滑鼠移動，並且不會跑出畫面外。
/// 整個場景只需要一個，掛在 TooltipBox 物件上。
/// </summary>
public class HoverTooltipView : MonoBehaviour
{
    [Tooltip("說明框本體（平常隱藏）")]
    [SerializeField] private RectTransform _box;
    [SerializeField] private TMP_Text _label;

    [Header("設定")]
    [Tooltip("滑鼠停多久才出現（秒）")]
    [SerializeField] private float _delay = 0.25f;
    [Tooltip("說明框相對滑鼠的位置（像素）")]
    [SerializeField] private Vector2 _offset = new Vector2(20f, -20f);

    private Coroutine _showRoutine;
    private bool _visible;

    private void OnEnable()
    {
        HoverTooltip.OnShowRequested += HandleShow;
        HoverTooltip.OnHideRequested += HandleHide;
    }

    private void OnDisable()
    {
        HoverTooltip.OnShowRequested -= HandleShow;
        HoverTooltip.OnHideRequested -= HandleHide;
    }

    private void Start()
    {
        if (_box != null) _box.gameObject.SetActive(false);
    }

    private void HandleShow(string text)
    {
        if (_box == null || _label == null) return;
        _label.text = text;
        if (_showRoutine != null) StopCoroutine(_showRoutine);
        _showRoutine = StartCoroutine(ShowAfterDelay());
    }

    private IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSecondsRealtime(_delay);
        _box.gameObject.SetActive(true);
        _box.SetAsLastSibling(); // 確保在最上層
        _visible = true;
        FollowMouse();
        _showRoutine = null;
    }

    private void HandleHide()
    {
        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
            _showRoutine = null;
        }
        _visible = false;
        if (_box != null) _box.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_visible) FollowMouse();
    }

    /// <summary>讓說明框跟著滑鼠，碰到畫面邊緣就往內推</summary>
    private void FollowMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 pos = mouse.position.ReadValue() + _offset;

        // 依說明框實際大小，避免超出螢幕右邊或下面
        Vector2 size = _box.rect.size * _box.lossyScale;
        if (pos.x + size.x > Screen.width) pos.x = mouse.position.ReadValue().x - size.x - _offset.x;
        if (pos.y - size.y < 0f) pos.y = mouse.position.ReadValue().y + size.y - _offset.y;

        _box.position = pos;
    }
}

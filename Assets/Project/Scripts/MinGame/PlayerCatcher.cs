using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 小遊戲中玩家控制的接盤（寵物）。
/// 操作：按住 ← → 方向鍵（或 A / D），或按住滑鼠／手指在畫面左半邊、右半邊，就會持續移動。
/// 使用 Unity 6 預設的新版 Input System。
/// 只有 MiniGameManager 設為可移動（CanMove = true）時才會動。
/// </summary>
public class PlayerCatcher : MonoBehaviour
{
    [Tooltip("移動範圍（拖 PlayArea）")]
    [SerializeField] private RectTransform _playArea;
    [Tooltip("左右移動速度（每秒幾單位）")]
    [SerializeField] private float _moveSpeed = 500f;

    private RectTransform _rect;

    /// <summary>是否可以移動（倒數中、結算中為 false）</summary>
    public bool CanMove { get; set; }

    public RectTransform Rect
    {
        get
        {
            if (_rect == null) _rect = (RectTransform)transform;
            return _rect;
        }
    }

    private void Update()
    {
        if (!CanMove) return;

        float dir = ReadDirection();
        if (dir == 0f) return;

        Vector3 pos = Rect.localPosition;
        pos.x += dir * _moveSpeed * Time.deltaTime;

        // 不能超出遊戲區左右邊界
        if (_playArea != null)
        {
            float half = (_playArea.rect.width - Rect.rect.width) * 0.5f;
            pos.x = Mathf.Clamp(pos.x, -half, half);
        }
        Rect.localPosition = pos;
    }

    /// <summary>讀取輸入：-1 往左、1 往右、0 不動</summary>
    private float ReadDirection()
    {
        float dir = 0f;

        // 鍵盤
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir += 1f;
        }
        if (dir != 0f) return dir;

        // 滑鼠按住
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
            return mouse.position.ReadValue().x < Screen.width * 0.5f ? -1f : 1f;

        // 觸控按住（手機瀏覽器）
        Touchscreen touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
            return touch.primaryTouch.position.ReadValue().x < Screen.width * 0.5f ? -1f : 1f;

        return 0f;
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 滑鼠移到這個物件上時，顯示一段說明文字（例如按鈕只放圖示，懸停時顯示「餵食」）。
/// 掛在任何按鈕或圖示上，填好 Text 就可以，不用拖其他欄位。
/// 實際顯示由場景中的 HoverTooltipView 負責（透過靜態事件溝通，不用互相 Find）。
/// </summary>
public class HoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>要顯示說明時觸發，參數 = 文字</summary>
    public static event Action<string> OnShowRequested;
    /// <summary>要隱藏說明時觸發</summary>
    public static event Action OnHideRequested;

    [Tooltip("滑鼠懸停時顯示的文字")]
    [SerializeField, TextArea(1, 3)] private string _text = "說明";

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!string.IsNullOrEmpty(_text)) OnShowRequested?.Invoke(_text);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnHideRequested?.Invoke();
    }

    private void OnDisable()
    {
        // 按鈕被隱藏時（例如選單收起）也要把說明關掉
        OnHideRequested?.Invoke();
    }
}

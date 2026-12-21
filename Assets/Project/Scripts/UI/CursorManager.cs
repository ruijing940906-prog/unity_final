using UnityEngine;

/// <summary>
/// 自訂滑鼠游標（手指）。掛在 Managers 上即可。
/// 游標圖的 Texture Type 要設成 Cursor。WebGL 也支援。
/// </summary>
public class CursorManager : MonoBehaviour
{
    [Tooltip("游標圖（Texture Type = Cursor）")]
    [SerializeField] private Texture2D _cursor;
    [Tooltip("點擊的位置在圖上的哪個像素（從左上角算）。手指圖約在指尖 (11, 1)")]
    [SerializeField] private Vector2 _hotspot = new Vector2(11f, 1f);

    private void Start()
    {
        if (_cursor == null)
        {
            Debug.LogWarning("[CursorManager] 沒有拖入游標圖，使用系統游標。");
            return;
        }
        Cursor.SetCursor(_cursor, _hotspot, CursorMode.Auto);
    }

    private void OnDisable()
    {
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}

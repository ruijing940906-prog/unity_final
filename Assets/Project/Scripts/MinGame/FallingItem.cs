using UnityEngine;

/// <summary>
/// 掉落物（愛心或便便）。掛在掉落物的 Prefab 上。
/// 只存資料（種類、分數），移動與碰撞由 MiniGameManager 統一處理。
/// </summary>
public class FallingItem : MonoBehaviour
{
    public enum ItemType { Heart, Poop }

    [Tooltip("這是愛心還是便便")]
    [SerializeField] private ItemType _type = ItemType.Heart;
    [Tooltip("接到時的分數變化（愛心填正數，便便填負數）")]
    [SerializeField] private int _scoreValue = 10;

    public ItemType Type => _type;
    public int ScoreValue => _scoreValue;

    /// <summary>這個物件屬於哪個物件池（回收時用）</summary>
    public ObjectPool Pool { get; set; }

    /// <summary>掉落速度（每秒幾單位），生成時由 MiniGameManager 設定</summary>
    public float Speed { get; set; }

    private RectTransform _rect;
    public RectTransform Rect
    {
        get
        {
            if (_rect == null) _rect = (RectTransform)transform;
            return _rect;
        }
    }
}

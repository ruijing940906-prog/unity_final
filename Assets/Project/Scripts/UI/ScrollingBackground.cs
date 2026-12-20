using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 無限循環捲動的背景。掛在 RawImage 上。
/// 原理：不移動物件本身，而是讓圖片的 UV 一直往旁邊位移，搭配貼圖的 Wrap Mode = Repeat，就會無縫循環。
/// 背景圖必須是「左右接起來看不出接縫」的圖（格紋、點點、花紋都很適合）。
/// </summary>
[RequireComponent(typeof(RawImage))]
public class ScrollingBackground : MonoBehaviour
{
    [Tooltip("捲動速度：X 正數往左捲、負數往右捲；Y 是上下（0 = 不上下）")]
    [SerializeField] private Vector2 _scrollSpeed = new Vector2(0.03f, 0f);

    [Tooltip("圖片在畫面上重複幾次（數字越大，格子越小越密）")]
    [SerializeField] private Vector2 _tiling = new Vector2(2f, 1f);

    [Tooltip("勾選後會依畫面比例自動調整 Y 的重複次數，避免圖片被拉扁")]
    [SerializeField] private bool _keepAspect = true;

    private RawImage _rawImage;
    private Vector2 _offset;

    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();
        if (_rawImage.texture != null && _rawImage.texture.wrapMode != TextureWrapMode.Repeat)
            Debug.LogWarning("[ScrollingBackground] 背景圖的 Wrap Mode 不是 Repeat，捲動時會出現拉長的邊。請在圖片的 Inspector 把 Wrap Mode 改成 Repeat。");
    }

    private void Update()
    {
        _offset += _scrollSpeed * Time.unscaledDeltaTime;
        // 只保留小數部分，數字不會無限變大
        _offset.x -= Mathf.Floor(_offset.x);
        _offset.y -= Mathf.Floor(_offset.y);

        Vector2 size = _tiling;
        if (_keepAspect && _rawImage.texture != null)
        {
            Rect r = _rawImage.rectTransform.rect;
            float texAspect = (float)_rawImage.texture.width / _rawImage.texture.height;
            float rectAspect = r.height > 0f ? r.width / r.height : 1f;
            size.y = _tiling.x * texAspect / rectAspect;
        }

        _rawImage.uvRect = new Rect(_offset, size);
    }
}

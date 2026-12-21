using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 簡單的逐格輪播：把幾張圖依序循環切換（例如便便兩張圖輪播，做出味道飄散的感覺）。
/// 掛在有 Image 的物件上（可以直接加在便便 Prefab 上），圖用拖的。
/// 不在 Update 配置記憶體，只換 sprite。
/// </summary>
[RequireComponent(typeof(Image))]
public class SpriteFlipbook : MonoBehaviour
{
    [Header("輪播的圖（依順序拖入，至少 2 張）")]
    [SerializeField] private Sprite[] _frames;

    [Header("設定")]
    [Tooltip("每張停留幾秒")]
    [SerializeField] private float _frameTime = 0.5f;
    [Tooltip("每個物件從隨機的一張開始（好幾坨便便才不會同步換圖）")]
    [SerializeField] private bool _randomStart = true;

    private Image _image;
    private float _timer;
    private int _index;

    private void Awake()
    {
        _image = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (_frames == null || _frames.Length == 0) return;
        _index = _randomStart ? Random.Range(0, _frames.Length) : 0;
        _timer = _randomStart ? Random.Range(0f, _frameTime) : 0f;
        Show();
    }

    private void Update()
    {
        if (_frames == null || _frames.Length < 2 || _frameTime <= 0f) return;
        _timer += Time.deltaTime;
        if (_timer < _frameTime) return;
        _timer -= _frameTime;
        _index = (_index + 1) % _frames.Length;
        Show();
    }

    private void Show()
    {
        if (_image != null && _frames[_index] != null) _image.sprite = _frames[_index];
    }
}

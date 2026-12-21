using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 換外殼：按一下「換外殼」按鈕就換成下一個外殼（輪流切換），不用解鎖。
/// 選擇會存在 PlayerPrefs，重新整理網頁還會記得。
/// 外殼圖全部用拖的，要新增外殼只要把 Shells 陣列加大再拖圖。
/// </summary>
public class ShellSwitcher : MonoBehaviour
{
    private const string ShellKey = "shell_index";

    [Header("要換圖的外殼 Image（拖 ShellImage）")]
    [SerializeField] private Image _shellImage;

    [Header("所有外殼圖（依切換順序）")]
    [SerializeField] private Sprite[] _shells;

    [Header("按鈕")]
    [Tooltip("換成下一個外殼")]
    [SerializeField] private Button _nextButton;
    [Tooltip("換成上一個外殼（可不填）")]
    [SerializeField] private Button _prevButton;

    [Header("切換時外殼彈一下")]
    [SerializeField] private bool _bounce = true;
    [SerializeField] private float _bounceDuration = 0.25f;
    [SerializeField] private float _bounceAmount = 0.06f;

    [Header("目前外殼（觀察用）")]
    [SerializeField] private int _currentIndex;

    private float _bounceTimer = -1f;
    private Vector3 _baseScale = Vector3.one;

    private void Awake()
    {
        if (_shellImage != null) _baseScale = _shellImage.rectTransform.localScale;
    }

    private void OnEnable()
    {
        if (_nextButton != null) _nextButton.onClick.AddListener(Next);
        if (_prevButton != null) _prevButton.onClick.AddListener(Prev);
    }

    private void OnDisable()
    {
        if (_nextButton != null) _nextButton.onClick.RemoveListener(Next);
        if (_prevButton != null) _prevButton.onClick.RemoveListener(Prev);
        if (_shellImage != null) _shellImage.rectTransform.localScale = _baseScale;
        _bounceTimer = -1f;
    }

    private void Start()
    {
        if (_shellImage == null || _shells == null || _shells.Length == 0)
        {
            Debug.LogError("[ShellSwitcher] 沒有拖入 Shell Image 或 Shells。");
            return;
        }
        int saved = PlayerPrefs.GetInt(ShellKey, 0);
        Apply(Mathf.Clamp(saved, 0, _shells.Length - 1), false);
    }

    public void Next() => Step(1);
    public void Prev() => Step(-1);

    private void Step(int dir)
    {
        if (_shells == null || _shells.Length == 0) return;
        int n = _shells.Length;
        Apply(((_currentIndex + dir) % n + n) % n, true);
    }

    private void Apply(int index, bool save)
    {
        _currentIndex = index;
        if (_shells[index] != null) _shellImage.sprite = _shells[index];
        if (save)
        {
            PlayerPrefs.SetInt(ShellKey, index);
            PlayerPrefs.Save();
            if (_bounce) _bounceTimer = 0f;
        }
    }

    private void Update()
    {
        if (_bounceTimer < 0f || _shellImage == null) return;
        _bounceTimer += Time.unscaledDeltaTime;
        float p = _bounceTimer / _bounceDuration;
        if (p >= 1f)
        {
            _shellImage.rectTransform.localScale = _baseScale;
            _bounceTimer = -1f;
            return;
        }
        float s = Mathf.Sin(p * Mathf.PI * 2f) * _bounceAmount * (1f - p);
        _shellImage.rectTransform.localScale = new Vector3(_baseScale.x * (1f + s), _baseScale.y * (1f - s), _baseScale.z);
    }
}

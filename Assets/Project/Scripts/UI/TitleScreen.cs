using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 開場標題畫面：
/// 1. 遊戲一開始顯示 TitlePanel，回合計時暫停
/// 2. 標題文字淡入 → 「點擊開始」閃爍
/// 3. 玩家點畫面任何地方（或等待自動開始）→ 整個標題畫面淡出 → 進入遊戲、恢復計時
/// 旁邊的小裝飾用 FloatWiggle 讓它們動動。
/// 12/21：新增 ShowAgain()，「再養一隻」／選單「重新開始」後回到標題頁。
/// </summary>
public class TitleScreen : MonoBehaviour
{
    [Header("物件")]
    [Tooltip("整個標題畫面（要先 Add Component → Canvas Group）")]
    [SerializeField] private CanvasGroup _titlePanel;
    [Tooltip("標題文字圖（淡入用，要先 Add Component → Canvas Group）")]
    [SerializeField] private CanvasGroup _titleLogo;
    [Tooltip("「點擊開始」提示（閃爍用，要先 Add Component → Canvas Group，可不填）")]
    [SerializeField] private CanvasGroup _tapHint;
    [Tooltip("全螢幕的透明按鈕，點了就開始")]
    [SerializeField] private Button _startButton;

    [Header("時間（秒）")]
    [SerializeField] private float _logoDelay = 0.3f;
    [SerializeField] private float _logoFadeIn = 1.2f;
    [SerializeField] private float _panelFadeOut = 0.8f;
    [Tooltip("幾秒後自動開始（0 = 不自動，一定要點）")]
    [SerializeField] private float _autoStartAfter = 0f;

    [Header("「點擊開始」閃爍")]
    [SerializeField] private float _hintBlinkSpeed = 1.2f;

    private bool _canStart;
    private bool _closing;
    private float _shownTime;

    private void OnEnable()
    {
        if (_startButton != null) _startButton.onClick.AddListener(OnStartClicked);
    }

    private void OnDisable()
    {
        if (_startButton != null) _startButton.onClick.RemoveListener(OnStartClicked);
    }

    private void Start()
    {
        if (_titlePanel == null)
        {
            Debug.LogError("[TitleScreen] 沒有拖入 Title Panel。");
            return;
        }
        Open();
    }

    /// <summary>重新顯示標題頁（重新開始時呼叫）</summary>
    public void ShowAgain()
    {
        if (_titlePanel == null) return;
        StopAllCoroutines();
        Open();
    }

    private void Open()
    {
        _canStart = false;
        _closing = false;
        if (_startButton != null) _startButton.interactable = true;
        _titlePanel.gameObject.SetActive(true);
        _titlePanel.alpha = 1f;
        if (_titleLogo != null) _titleLogo.alpha = 0f;
        if (_tapHint != null) _tapHint.alpha = 0f;

        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.SetPaused(true);
        StartCoroutine(IntroRoutine());
    }

    private IEnumerator IntroRoutine()
    {
        yield return new WaitForSecondsRealtime(_logoDelay);

        // 標題淡入
        float t = 0f;
        while (t < _logoFadeIn)
        {
            t += Time.unscaledDeltaTime;
            if (_titleLogo != null) _titleLogo.alpha = Mathf.SmoothStep(0f, 1f, t / _logoFadeIn);
            yield return null;
        }
        if (_titleLogo != null) _titleLogo.alpha = 1f;

        _canStart = true;
        _shownTime = Time.unscaledTime;
    }

    private void Update()
    {
        if (!_canStart || _closing) return;

        // 「點擊開始」閃爍
        if (_tapHint != null)
            _tapHint.alpha = Mathf.Sin((Time.unscaledTime - _shownTime) * _hintBlinkSpeed * Mathf.PI * 2f) * 0.5f + 0.5f;

        if (_autoStartAfter > 0f && Time.unscaledTime - _shownTime >= _autoStartAfter)
            OnStartClicked();
    }

    private void OnStartClicked()
    {
        // 標題還在淡入時點擊 → 直接跳到可以開始
        if (!_canStart)
        {
            StopAllCoroutines();
            if (_titleLogo != null) _titleLogo.alpha = 1f;
            _canStart = true;
            _shownTime = Time.unscaledTime;
            return;
        }
        if (_closing) return;
        _closing = true;
        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        if (_startButton != null) _startButton.interactable = false;

        float t = 0f;
        while (t < _panelFadeOut)
        {
            t += Time.unscaledDeltaTime;
            _titlePanel.alpha = 1f - t / _panelFadeOut;
            yield return null;
        }
        _titlePanel.alpha = 0f;

        // 先恢復計時再關閉面板（腳本掛在面板上的話，關閉後就不會再執行下一行）
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.SetPaused(false);
        _titlePanel.gameObject.SetActive(false);
    }
}

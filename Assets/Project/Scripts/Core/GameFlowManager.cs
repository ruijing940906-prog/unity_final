using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 畫面流程管理（單例）：主畫面 → 小遊戲 → 結算 → 主畫面。
/// - 收到 PetFSM.OnPlayRequested（玩家按「玩耍」）→ 進入小遊戲：暫停回合計時、寵物進入 Playing、開小遊戲面板。
/// - 收到 MiniGameManager.OnGameFinished → 顯示結算畫面、把分數換算成快樂度。
/// - 玩家按「返回」→ 關閉面板、恢復計時、寵物回到待機。
/// - 12/21：小遊戲裡接東西的角色 = 目前的寵物圖；新增「退出」鈕可中途離開（不加快樂度）。
/// </summary>
[DefaultExecutionOrder(-90)]
public class GameFlowManager : MonoBehaviour
{
    public enum GameState { Main, MiniGame, Result }

    /// <summary>全專案唯一的 GameFlowManager</summary>
    public static GameFlowManager Instance { get; private set; }

    [Header("寵物（拖 Pet 物件）")]
    [SerializeField] private PetStats _petStats;
    [SerializeField] private PetFSM _petFsm;

    [Tooltip("拖 Pet（有 PetVisualController 的物件），小遊戲接的角色會用目前寵物的圖")]
    [SerializeField] private PetVisualController _petVisual;

    [Header("小遊戲（拖 MiniGamePanel）")]
    [SerializeField] private MiniGameManager _miniGame;
    [Tooltip("小遊戲整個面板（平常隱藏）")]
    [SerializeField] private GameObject _miniGamePanel;
    [Tooltip("小遊戲裡接東西的角色 Image（Player 物件上的 Image）")]
    [SerializeField] private Image _catcherImage;
    [Tooltip("小遊戲中途離開的按鈕")]
    [SerializeField] private Button _quitButton;

    [Header("結算畫面（拖 ResultPanel 與底下物件）")]
    [SerializeField] private GameObject _resultPanel;
    [SerializeField] private TMP_Text _resultScoreText;
    [SerializeField] private TMP_Text _resultHappyText;
    [SerializeField] private Button _resultBackButton;
    [Tooltip("「再玩一次」按鈕")]
    [SerializeField] private Button _resultReplayButton;

    [Header("目前狀態（觀察用）")]
    [SerializeField] private GameState _state = GameState.Main;

    public GameState State => _state;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        if (_petFsm != null) _petFsm.OnPlayRequested += StartMiniGame;
        if (_miniGame != null) _miniGame.OnGameFinished += ShowResult;
        if (_resultBackButton != null) _resultBackButton.onClick.AddListener(BackToMain);
        if (_resultReplayButton != null) _resultReplayButton.onClick.AddListener(ReplayMiniGame);
        if (_quitButton != null) _quitButton.onClick.AddListener(QuitMiniGame);
    }

    private void OnDisable()
    {
        if (_petFsm != null) _petFsm.OnPlayRequested -= StartMiniGame;
        if (_miniGame != null) _miniGame.OnGameFinished -= ShowResult;
        if (_resultBackButton != null) _resultBackButton.onClick.RemoveListener(BackToMain);
        if (_resultReplayButton != null) _resultReplayButton.onClick.RemoveListener(ReplayMiniGame);
        if (_quitButton != null) _quitButton.onClick.RemoveListener(QuitMiniGame);
    }

    private void Start()
    {
        // 開場確保兩個面板都是關的
        if (_miniGamePanel != null) _miniGamePanel.SetActive(false);
        if (_resultPanel != null) _resultPanel.SetActive(false);
    }

    /// <summary>進入小遊戲</summary>
    public void StartMiniGame()
    {
        if (_state != GameState.Main || _miniGame == null) return;
        if (_petStats != null && _petStats.IsGameOver) return;

        _state = GameState.MiniGame;
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.SetPaused(true);
        if (_petFsm != null) _petFsm.SetPlaying(true);
        ApplyCatcherSprite();

        if (_miniGamePanel != null) _miniGamePanel.SetActive(true);
        if (_resultPanel != null) _resultPanel.SetActive(false);
        _miniGame.StartGame();
    }

    /// <summary>小遊戲結束，顯示結算</summary>
    private void ShowResult(int score)
    {
        _state = GameState.Result;

        int before = _petStats != null ? _petStats.Happiness : 0;
        if (_petStats != null) _petStats.AddHappinessFromScore(score);
        int gained = _petStats != null ? _petStats.Happiness - before : 0;

        if (_resultScoreText != null) _resultScoreText.SetText("得分：{0}", score);
        if (_resultHappyText != null) _resultHappyText.SetText("快樂度 +{0}", gained);
        if (_resultPanel != null) _resultPanel.SetActive(true);
    }

    /// <summary>結算畫面按「再玩一次」：直接開新的一局</summary>
    public void ReplayMiniGame()
    {
        if (_state != GameState.Result || _miniGame == null) return;
        _state = GameState.MiniGame;
        if (_resultPanel != null) _resultPanel.SetActive(false);
        _miniGame.StartGame();
    }

    /// <summary>小遊戲中途按「退出」：停止遊戲、不加快樂度，直接回主畫面</summary>
    public void QuitMiniGame()
    {
        if (_state == GameState.Main) return;
        if (_miniGame != null) _miniGame.AbortGame();
        BackToMain();
    }

    /// <summary>把小遊戲接東西的角色換成目前寵物的圖（四種寵物、各階段都會跟著變）</summary>
    private void ApplyCatcherSprite()
    {
        if (_catcherImage == null || _petVisual == null) return;
        Sprite sprite = _petVisual.CurrentSprite;
        if (sprite == null) return;
        _catcherImage.sprite = sprite;
        _catcherImage.preserveAspect = true;
    }

    /// <summary>從結算畫面回到主畫面</summary>
    public void BackToMain()
    {
        _state = GameState.Main;
        if (_resultPanel != null) _resultPanel.SetActive(false);
        if (_miniGamePanel != null) _miniGamePanel.SetActive(false);

        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.SetPaused(false);
        if (_petFsm != null) _petFsm.SetPlaying(false);
    }
}

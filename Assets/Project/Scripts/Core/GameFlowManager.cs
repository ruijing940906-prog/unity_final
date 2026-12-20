using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 畫面流程管理（單例）：主畫面 → 小遊戲 → 結算 → 主畫面。
/// - 收到 PetFSM.OnPlayRequested（玩家按「玩耍」）→ 進入小遊戲：暫停回合計時、寵物進入 Playing、開小遊戲面板。
/// - 收到 MiniGameManager.OnGameFinished → 顯示結算畫面、把分數換算成快樂度。
/// - 玩家按「返回」→ 關閉面板、恢復計時、寵物回到待機。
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

    [Header("小遊戲（拖 MiniGamePanel）")]
    [SerializeField] private MiniGameManager _miniGame;
    [Tooltip("小遊戲整個面板（平常隱藏）")]
    [SerializeField] private GameObject _miniGamePanel;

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
    }

    private void OnDisable()
    {
        if (_petFsm != null) _petFsm.OnPlayRequested -= StartMiniGame;
        if (_miniGame != null) _miniGame.OnGameFinished -= ShowResult;
        if (_resultBackButton != null) _resultBackButton.onClick.RemoveListener(BackToMain);
        if (_resultReplayButton != null) _resultReplayButton.onClick.RemoveListener(ReplayMiniGame);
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

using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 接愛心小遊戲（時間在 Inspector 的 Game Duration 設定，12/21 改 20 秒）。
/// 流程：StartGame() → 3-2-1 倒數 → 遊戲 30 秒（掉落愛心與便便，越來越快）→ 結束：回收全部掉落物 → 觸發 OnGameFinished(分數)。
/// - 掉落物用 ObjectPool 重複使用。
/// - 移動與碰撞都在這裡統一處理：用矩形重疊判斷是否接到（UI 物件不需要 Collider / Rigidbody / Tag）。
/// - 每次 StartGame 都會重置分數與計時。
/// </summary>
public class MiniGameManager : MonoBehaviour
{
    /// <summary>遊戲結束時觸發，參數 = 最終得分</summary>
    public event Action<int> OnGameFinished;

    /// <summary>接到掉落物時觸發，參數 = 掉落物種類（Heart / Poop）。給音效用。</summary>
    public event Action<FallingItem.ItemType> OnItemCaught;

    /// <summary>開場倒數每跳一下觸發，參數 = 剩幾秒（3、2、1），0 = START!。給音效用。</summary>
    public event Action<int> OnCountdownTick;

    [Header("場景物件")]
    [SerializeField] private RectTransform _playArea;
    [SerializeField] private PlayerCatcher _player;
    [SerializeField] private ObjectPool _heartPool;
    [SerializeField] private ObjectPool _poopPool;

    [Header("UI 文字")]
    [SerializeField] private TMP_Text _countdownText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _scoreText;

    [Header("時間")]
    [Tooltip("遊戲時間（秒）")]
    [SerializeField] private float _gameDuration = 20f;
    [Tooltip("開始前倒數幾秒")]
    [SerializeField] private int _countdownSeconds = 3;
    [Tooltip("倒數結束時顯示的文字")]
    [SerializeField] private string _startText = "START!";

    [Header("生成")]
    [Tooltip("一開始每隔幾秒掉一個")]
    [SerializeField] private float _spawnIntervalStart = 0.9f;
    [Tooltip("最後最快每隔幾秒掉一個")]
    [SerializeField] private float _spawnIntervalEnd = 0.45f;
    [Tooltip("掉愛心的機率（其餘是便便）")]
    [SerializeField, Range(0f, 1f)] private float _heartChance = 0.7f;

    [Header("掉落速度（每秒幾單位）")]
    [SerializeField] private float _fallSpeedStart = 250f;
    [SerializeField] private float _fallSpeedEnd = 450f;

    [Header("執行狀態（觀察用）")]
    [SerializeField] private int _score;
    [SerializeField] private bool _isPlaying;

    private float _timeLeft;
    private float _spawnTimer;
    private int _lastShownSeconds = -1;
    private Coroutine _countdownRoutine;
    private WaitForSeconds _oneSecond;

    private void Awake()
    {
        _oneSecond = new WaitForSeconds(1f);
    }

    /// <summary>開始一局（由 GameFlowManager 呼叫）</summary>
    public void StartGame()
    {
        // 重置
        StopGameImmediately();
        _score = 0;
        _timeLeft = _gameDuration;
        _spawnTimer = 0f;
        _lastShownSeconds = -1;
        UpdateScoreText();
        UpdateTimerText();

        // 玩家回到中間
        if (_player != null)
        {
            Vector3 pos = _player.Rect.localPosition;
            pos.x = 0f;
            _player.Rect.localPosition = pos;
            _player.CanMove = false;
        }

        _countdownRoutine = StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        if (_countdownText != null) _countdownText.gameObject.SetActive(true);

        for (int i = _countdownSeconds; i > 0; i--)
        {
            if (_countdownText != null) _countdownText.SetText("{0}", i);
            OnCountdownTick?.Invoke(i);
            yield return _oneSecond;
        }

        if (_countdownText != null) _countdownText.text = _startText;
        OnCountdownTick?.Invoke(0);
        _isPlaying = true;
        if (_player != null) _player.CanMove = true;

        yield return _oneSecond;
        if (_countdownText != null) _countdownText.gameObject.SetActive(false);
        _countdownRoutine = null;
    }

    private void Update()
    {
        if (!_isPlaying) return;

        // 計時
        _timeLeft -= Time.deltaTime;
        UpdateTimerText();
        if (_timeLeft <= 0f)
        {
            EndGame();
            return;
        }

        // 進度 0 → 1，用來讓生成間隔與速度逐漸加快
        float progress = 1f - Mathf.Clamp01(_timeLeft / _gameDuration);

        // 生成
        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer <= 0f)
        {
            SpawnItem(Mathf.Lerp(_fallSpeedStart, _fallSpeedEnd, progress));
            _spawnTimer = Mathf.Lerp(_spawnIntervalStart, _spawnIntervalEnd, progress);
        }

        // 移動與碰撞
        UpdateItems(_heartPool);
        UpdateItems(_poopPool);
    }

    private void SpawnItem(float speed)
    {
        ObjectPool pool = UnityEngine.Random.value < _heartChance ? _heartPool : _poopPool;
        if (pool == null || _playArea == null) return;

        FallingItem item = pool.Get();
        if (item == null) return;

        float halfW = (_playArea.rect.width - item.Rect.rect.width) * 0.5f;
        float topY = _playArea.rect.height * 0.5f + item.Rect.rect.height;
        item.Rect.localPosition = new Vector3(UnityEngine.Random.Range(-halfW, halfW), topY, 0f);
        item.Speed = speed;
    }

    /// <summary>移動某個池子裡所有在場上的掉落物，並檢查是否接到或掉出畫面</summary>
    private void UpdateItems(ObjectPool pool)
    {
        if (pool == null) return;

        List<FallingItem> items = pool.ActiveItems;
        float bottomY = -_playArea.rect.height * 0.5f;

        // 倒著跑，才能在迴圈中安全回收
        for (int i = items.Count - 1; i >= 0; i--)
        {
            FallingItem item = items[i];
            Vector3 pos = item.Rect.localPosition;
            pos.y -= item.Speed * Time.deltaTime;
            item.Rect.localPosition = pos;

            if (_player != null && IsOverlapping(item.Rect, _player.Rect))
            {
                AddScore(item.ScoreValue);
                OnItemCaught?.Invoke(item.Type);
                pool.Release(item);
            }
            else if (pos.y < bottomY - item.Rect.rect.height)
            {
                pool.Release(item); // 掉出下緣也要回收
            }
        }
    }

    /// <summary>兩個 UI 物件的矩形是否重疊（兩者需在同一個父物件 PlayArea 底下）</summary>
    private static bool IsOverlapping(RectTransform a, RectTransform b)
    {
        Vector2 pa = a.localPosition;
        Vector2 pb = b.localPosition;
        float dx = Mathf.Abs(pa.x - pb.x);
        float dy = Mathf.Abs(pa.y - pb.y);
        return dx < (a.rect.width + b.rect.width) * 0.5f &&
               dy < (a.rect.height + b.rect.height) * 0.5f;
    }

    private void AddScore(int amount)
    {
        _score = Mathf.Max(0, _score + amount); // 分數不低於 0
        UpdateScoreText();
    }

    private void EndGame()
    {
        StopGameImmediately();
        OnGameFinished?.Invoke(_score);
    }

    /// <summary>中途離開：停止遊戲、回收掉落物，不觸發 OnGameFinished（不加快樂度）</summary>
    public void AbortGame()
    {
        StopGameImmediately();
    }

    /// <summary>停止遊戲並回收所有掉落物</summary>
    private void StopGameImmediately()
    {
        _isPlaying = false;
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }
        if (_countdownText != null) _countdownText.gameObject.SetActive(false);
        if (_player != null) _player.CanMove = false;
        if (_heartPool != null) _heartPool.ReleaseAll();
        if (_poopPool != null) _poopPool.ReleaseAll();
    }

    private void OnDisable()
    {
        // 面板被關掉時也確保乾淨
        StopGameImmediately();
    }

    private void UpdateScoreText()
    {
        if (_scoreText != null) _scoreText.SetText("分數：{0}", _score);
    }

    private void UpdateTimerText()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, _timeLeft));
        if (seconds == _lastShownSeconds) return;
        _lastShownSeconds = seconds;
        if (_timerText != null) _timerText.SetText("{0} 秒", seconds);
    }
}

using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// 全遊戲音效與背景音樂。掛在 Managers 上，只靠聽別人的事件播聲音，其他腳本不用改。
/// 12/21 改版（照 RuiJing 的音效表）：
/// - BGM：一直播（標題、主畫面），小遊戲時換成 Gameplay，結局時變很小聲；播其他音效時自動變小聲，播完再慢慢回來。
/// - Gameplay：小遊戲（含結算畫面）時取代 BGM 循環播放。
/// - Click：所有按鈕＋點寵物。
/// - Attention：點下標題頁的那一刻、寵物長大。
/// - Sick：生病（數值過低不出聲）。
/// - Poop：出現便便。
/// - Sleep：睡覺時循環播放，醒來就停。
/// - Pop：小遊戲接到東西。
/// - Done：吃完、洗完澡、睡醒、玩完小遊戲。
/// - Game Win：畢業（結局畫面跳出時）。
/// 每個音效都可以單獨調音量（Volume）和最長播幾秒（Max Length，0 = 整段播完，超過會淡出切掉）。
/// 欄位沒拖音檔就不播，不會報錯。
/// </summary>
public class SoundManager : MonoBehaviour
{
    [Header("喇叭（AudioSource）")]
    [Tooltip("播 BGM 的 AudioSource（Loop 打勾、Play On Awake 取消）")]
    [SerializeField] private AudioSource _bgmSource;
    [Tooltip("播音效的 AudioSource（Loop 不勾、Play On Awake 取消）")]
    [SerializeField] private AudioSource _sfxSource;

    [Header("要監聽的物件")]
    [SerializeField] private PetStats _petStats;
    [Tooltip("拖 Pet（有 PetFSM 的物件）")]
    [SerializeField] private PetFSM _petFsm;
    [Tooltip("拖 PetImage（有 PetTouch 的物件），點寵物也有 click 聲")]
    [SerializeField] private PetTouch _petTouch;
    [Tooltip("掛 MiniGameManager 的物件（MiniGamePanel）")]
    [SerializeField] private MiniGameManager _miniGame;
    [Tooltip("標題頁的全螢幕透明按鈕（TitleScreen 的 Start Button），一點下去就播 attention")]
    [SerializeField] private Button _titleStartButton;
    [Tooltip("（備用）標題頁面板：沒拖 Start Button 時，面板關掉才播 attention")]
    [SerializeField] private GameObject _titlePanel;

    [Header("音樂")]
    [FormerlySerializedAs("_bgm")]
    [SerializeField] private AudioClip _bgm;
    [SerializeField, Range(0f, 1f)] private float _bgmVolume = 0.35f;
    [SerializeField] private AudioClip _gameplay;
    [SerializeField, Range(0f, 1f)] private float _gameplayVolume = 0.35f;
    [Tooltip("結局畫面時 BGM 的音量（小小聲）")]
    [SerializeField, Range(0f, 1f)] private float _endingBgmVolume = 0.12f;

    [Header("Click：所有按鈕、點寵物")]
    [FormerlySerializedAs("_click")]
    [SerializeField] private AudioClip _click;
    [FormerlySerializedAs("_clickVolume")]
    [SerializeField, Range(0f, 1f)] private float _clickVolume = 0.5f;
    [SerializeField] private float _clickMaxLength = 0.5f;

    [Header("Attention：進入遊戲、長大")]
    [SerializeField] private AudioClip _attention;
    [SerializeField, Range(0f, 1f)] private float _attentionVolume = 0.8f;
    [SerializeField] private float _attentionMaxLength = 1.5f;

    [Header("Sick：生病")]
    [FormerlySerializedAs("_sick")]
    [SerializeField] private AudioClip _sick;
    [SerializeField, Range(0f, 1f)] private float _sickVolume = 0.7f;
    [SerializeField] private float _sickMaxLength = 1.5f;

    [Header("Poop：出現便便")]
    [SerializeField] private AudioClip _poop;
    [SerializeField, Range(0f, 1f)] private float _poopVolume = 0.5f;
    [SerializeField] private float _poopMaxLength = 1f;

    [Header("Sleep：睡覺時循環")]
    [FormerlySerializedAs("_sleep")]
    [SerializeField] private AudioClip _sleep;
    [SerializeField, Range(0f, 1f)] private float _sleepVolume = 0.5f;

    [Header("Pop：小遊戲接到東西")]
    [SerializeField] private AudioClip _pop;
    [SerializeField, Range(0f, 1f)] private float _popVolume = 0.6f;
    [SerializeField] private float _popMaxLength = 0.6f;

    [Header("Done：吃完、洗完、睡醒、玩完")]
    [SerializeField] private AudioClip _done;
    [SerializeField, Range(0f, 1f)] private float _doneVolume = 0.7f;
    [SerializeField] private float _doneMaxLength = 1.5f;

    [Header("Game Win：畢業")]
    [SerializeField] private AudioClip _gameWin;
    [SerializeField, Range(0f, 1f)] private float _gameWinVolume = 0.8f;
    [SerializeField] private float _gameWinMaxLength = 0f;

    [Header("選用：Eat（按餵食當下）")]
    [FormerlySerializedAs("_eat")]
    [SerializeField] private AudioClip _eat;
    [SerializeField, Range(0f, 1f)] private float _eatVolume = 0.7f;
    [SerializeField] private float _eatMaxLength = 1.5f;

    [Header("選用：Death（死亡）")]
    [FormerlySerializedAs("_die")]
    [SerializeField] private AudioClip _death;
    [SerializeField, Range(0f, 1f)] private float _deathVolume = 0.8f;
    [SerializeField] private float _deathMaxLength = 0f;

    [Header("整體")]
    [Tooltip("所有音效的總音量（乘在每個音效的 Volume 上）")]
    [FormerlySerializedAs("_sfxVolume")]
    [SerializeField, Range(0f, 1f)] private float _sfxVolume = 1f;
    [Tooltip("播其他音效時 BGM 降到原本的幾倍（0.3 = 剩 30%）")]
    [SerializeField, Range(0f, 1f)] private float _bgmDuckRatio = 0.3f;
    [Tooltip("BGM 降低／回復要幾秒")]
    [SerializeField] private float _bgmDuckFade = 0.25f;
    [Tooltip("音效被切掉時淡出幾秒")]
    [SerializeField] private float _cutFade = 0.15f;
    [Tooltip("每次播放音高隨機 ±多少，讓重複的聲音不單調（0 = 不變）")]
    [SerializeField, Range(0f, 0.2f)] private float _pitchRandom = 0.04f;

    private enum MusicMode { Main, Game, Ending }

    private const int PoolSize = 6;
    private AudioSource[] _pool;
    private float[] _stopAt;      // 什麼時候開始淡出（-1 = 不切）
    private float[] _startVol;
    private AudioSource _loopSource;      // 睡覺聲用（程式自動建立）
    private MusicMode _mode = MusicMode.Main;
    private float _duckTimer;
    private float _bgmCurrentVol;
    private bool _titleWasOpen;
    private bool _attentionPlayedForTitle;
    private PetState _lastState = PetState.Idle;
    private int _lastPoop;

    private void Awake()
    {
        _loopSource = gameObject.AddComponent<AudioSource>();
        _loopSource.playOnAwake = false;
        _loopSource.loop = true;

        // 音效用小喇叭池：每個音效可以單獨切掉、淡出
        _pool = new AudioSource[PoolSize];
        _stopAt = new float[PoolSize];
        _startVol = new float[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            if (_sfxSource != null) src.outputAudioMixerGroup = _sfxSource.outputAudioMixerGroup;
            _pool[i] = src;
            _stopAt[i] = -1f;
        }
    }

    private void Start()
    {
        if (_petFsm != null) _lastState = _petFsm.State;
        if (_petStats != null) _lastPoop = _petStats.PoopCount;
        if (_titlePanel != null) _titleWasOpen = _titlePanel.activeInHierarchy;

        _mode = DecideMode();
        _bgmCurrentVol = MusicVolume(_mode);
        PlayMusicFor(_mode);
    }

    private void OnEnable()
    {
        ButtonBounce.OnAnyPressed += PlayClick;
        if (_titleStartButton != null) _titleStartButton.onClick.AddListener(HandleTitleClicked);
        if (_petTouch != null) _petTouch.OnTouched += HandleTouched;
        if (_petFsm != null) _petFsm.OnStateChanged += HandleStateChanged;
        if (_petStats != null)
        {
            _petStats.OnStageChanged += HandleStageChanged;
            _petStats.OnSickChanged += HandleSickChanged;
            _petStats.OnPoopCountChanged += HandlePoopChanged;
            _petStats.OnDied += HandleDied;
            _petStats.OnGraduated += HandleGraduated;
            _petStats.OnReset += HandleReset;
        }
        if (_miniGame != null)
        {
            _miniGame.OnItemCaught += HandleCaught;
            _miniGame.OnGameFinished += HandleGameFinished;
        }
    }

    private void OnDisable()
    {
        ButtonBounce.OnAnyPressed -= PlayClick;
        if (_titleStartButton != null) _titleStartButton.onClick.RemoveListener(HandleTitleClicked);
        if (_petTouch != null) _petTouch.OnTouched -= HandleTouched;
        if (_petFsm != null) _petFsm.OnStateChanged -= HandleStateChanged;
        if (_petStats != null)
        {
            _petStats.OnStageChanged -= HandleStageChanged;
            _petStats.OnSickChanged -= HandleSickChanged;
            _petStats.OnPoopCountChanged -= HandlePoopChanged;
            _petStats.OnDied -= HandleDied;
            _petStats.OnGraduated -= HandleGraduated;
            _petStats.OnReset -= HandleReset;
        }
        if (_miniGame != null)
        {
            _miniGame.OnItemCaught -= HandleCaught;
            _miniGame.OnGameFinished -= HandleGameFinished;
        }
    }

    private void Update()
    {
        // 備用：沒拖 Start Button 時，標題面板關掉才播
        if (_titleStartButton == null && _titlePanel != null)
        {
            bool open = _titlePanel.activeInHierarchy;
            if (_titleWasOpen && !open) Play(_attention, _attentionVolume, _attentionMaxLength);
            _titleWasOpen = open;
        }

        // 主畫面／小遊戲／結局切換音樂
        MusicMode mode = DecideMode();
        if (mode != _mode)
        {
            _mode = mode;
            PlayMusicFor(mode);
        }

        UpdateCuts();

        // 有音效在播（或睡覺聲在播）時 BGM 變小聲
        if (_duckTimer > 0f) _duckTimer -= Time.unscaledDeltaTime;
        bool duck = _duckTimer > 0f || _loopSource.isPlaying;
        float full = MusicVolume(_mode);
        float target = full * (duck ? _bgmDuckRatio : 1f);
        float speed = _bgmDuckFade > 0f ? Mathf.Max(full, 0.01f) / _bgmDuckFade : 999f;
        _bgmCurrentVol = Mathf.MoveTowards(_bgmCurrentVol, target, speed * Time.unscaledDeltaTime);
        if (_bgmSource != null) _bgmSource.volume = _bgmCurrentVol;
    }

    /// <summary>超過最長秒數的音效：淡出後停掉</summary>
    private void UpdateCuts()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < PoolSize; i++)
        {
            if (_stopAt[i] < 0f) continue;
            AudioSource src = _pool[i];
            if (!src.isPlaying) { _stopAt[i] = -1f; continue; }
            if (now < _stopAt[i]) continue;

            float k = _cutFade > 0f ? 1f - (now - _stopAt[i]) / _cutFade : 0f;
            if (k <= 0f)
            {
                src.Stop();
                _stopAt[i] = -1f;
            }
            else src.volume = _startVol[i] * k;
        }
    }

    private float MusicVolume(MusicMode mode) =>
        mode == MusicMode.Game ? _gameplayVolume : mode == MusicMode.Ending ? _endingBgmVolume : _bgmVolume;

    private MusicMode DecideMode()
    {
        if (_petStats != null && _petStats.IsGameOver) return MusicMode.Ending;
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.State != GameFlowManager.GameState.Main)
            return MusicMode.Game;
        return MusicMode.Main;
    }

    private void PlayMusicFor(MusicMode mode)
    {
        if (_bgmSource == null) return;
        AudioClip clip = mode == MusicMode.Game ? _gameplay : _bgm; // 結局也用 bgm，只是很小聲
        if (mode != MusicMode.Main) StopSleepLoop();

        if (clip == null) { _bgmSource.Stop(); return; }
        if (_bgmSource.clip == clip && _bgmSource.isPlaying) return;
        _bgmSource.clip = clip;
        _bgmSource.loop = true;
        _bgmSource.Play();
    }

    // ===== 播放 =====

    /// <summary>播一個音效（其他腳本或按鈕 OnClick 也可以直接呼叫）</summary>
    public void Play(AudioClip clip)
    {
        Play(clip, 1f, 0f);
    }

    /// <summary>播一個音效：volume = 這個音效的音量，maxLength = 最長播幾秒（0 = 整段）</summary>
    private void Play(AudioClip clip, float volume, float maxLength)
    {
        if (clip == null) return;
        int i = FindFreeSource();
        AudioSource src = _pool[i];
        src.Stop();
        src.clip = clip;
        src.pitch = 1f + Random.Range(-_pitchRandom, _pitchRandom);
        src.volume = volume * _sfxVolume;
        src.Play();

        bool cut = maxLength > 0f && maxLength < clip.length;
        _startVol[i] = src.volume;
        _stopAt[i] = cut ? Time.unscaledTime + maxLength : -1f;
        _duckTimer = Mathf.Max(_duckTimer, cut ? maxLength : clip.length);
    }

    private int FindFreeSource()
    {
        for (int i = 0; i < PoolSize; i++) if (!_pool[i].isPlaying) return i;
        // 全部都在播：搶播放最久的那個
        int oldest = 0;
        float maxTime = -1f;
        for (int i = 0; i < PoolSize; i++)
        {
            if (_pool[i].time > maxTime) { maxTime = _pool[i].time; oldest = i; }
        }
        return oldest;
    }

    private void PlayClick() => Play(_click, _clickVolume, _clickMaxLength);

    private void StartSleepLoop()
    {
        if (_sleep == null) return;
        _loopSource.clip = _sleep;
        _loopSource.volume = _sleepVolume * _sfxVolume;
        if (!_loopSource.isPlaying) _loopSource.Play();
    }

    private void StopSleepLoop()
    {
        if (_loopSource != null && _loopSource.isPlaying) _loopSource.Stop();
    }

    // ===== 事件 =====

    private void HandleTitleClicked()
    {
        if (_attentionPlayedForTitle) return; // 標題只播一次
        _attentionPlayedForTitle = true;
        Play(_attention, _attentionVolume, _attentionMaxLength);
    }

    private void HandleTouched(bool rewarded) => PlayClick();

    private void HandleStateChanged(PetState state)
    {
        PetState prev = _lastState;
        _lastState = state;

        if (state == PetState.Sleeping) StartSleepLoop();
        else if (prev == PetState.Sleeping) StopSleepLoop();

        if (state == PetState.Eating) Play(_eat, _eatVolume, _eatMaxLength);

        // 吃完、洗完、睡醒 → done（死掉不算）
        bool finished = prev == PetState.Eating || prev == PetState.Cleaning || prev == PetState.Sleeping;
        if (finished && state != PetState.Dead && (_petStats == null || !_petStats.IsGameOver))
            Play(_done, _doneVolume, _doneMaxLength);
    }

    private void HandleStageChanged(GrowthStage stage)
    {
        // 重新開始時會變回 Egg，那時不播
        if (stage != GrowthStage.Egg) Play(_attention, _attentionVolume, _attentionMaxLength);
    }

    private void HandleSickChanged(bool sick)
    {
        if (sick) Play(_sick, _sickVolume, _sickMaxLength);
    }

    private void HandlePoopChanged(int count)
    {
        if (count > _lastPoop) Play(_poop, _poopVolume, _poopMaxLength);
        _lastPoop = count;
    }

    private void HandleDied()
    {
        StopSleepLoop();
        Play(_death, _deathVolume, _deathMaxLength);
    }

    private void HandleGraduated(int averageCare)
    {
        StopSleepLoop();
        Play(_gameWin, _gameWinVolume, _gameWinMaxLength);
    }

    private void HandleReset()
    {
        StopSleepLoop();
        _attentionPlayedForTitle = false; // 回到標題頁後，再點一次還會響
        if (_petStats != null) _lastPoop = _petStats.PoopCount;
    }

    private void HandleCaught(FallingItem.ItemType type) => Play(_pop, _popVolume, _popMaxLength);

    private void HandleGameFinished(int score) => Play(_done, _doneVolume, _doneMaxLength);

    /// <summary>給「靜音」按鈕用：切換 BGM 開關</summary>
    public void ToggleBgm()
    {
        if (_bgmSource == null) return;
        _bgmSource.mute = !_bgmSource.mute;
    }
}

/*
=== Unity 設定清單 ===
1. 用這個檔案覆蓋 Assets/Project/Scripts/Audio/SoundManager.cs
2. Managers 上兩個 Audio Source：第一個 Loop 打勾（BGM），第二個 Loop 不勾（音效），都取消 Play On Awake
3. 點 Managers → SoundManager：
   - Bgm Source、Sfx Source 拖兩個 Audio Source
   - Pet Stats、Pet Fsm 拖 Pet；Pet Touch 拖 PetImage；Mini Game 拖 MiniGamePanel
   - Title Start Button 拖標題頁的全螢幕透明按鈕（TitleScreen 的 Start Button 那個）
   - 每個音效拖對應的音檔，Volume 調音量，Max Length 調最長秒數（0 = 整段播完）
*/

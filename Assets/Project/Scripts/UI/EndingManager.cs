using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 結局畫面：寵物死亡或畢業時顯示，並提供「再養一隻」重新開局。
/// - 訂閱 PetStats.OnDied、PetStats.OnGraduated。
/// - 顯示時暫停回合計時；重新開局時重置 PetStats 與 TimeTurnManager。
/// - 評語文字全部可以在 Inspector 修改。
/// - 12/21：畢業插圖沒拖的話，自動用「目前這隻寵物」的開心圖（四種寵物各自不同）。
/// </summary>
public class EndingManager : MonoBehaviour
{
    [Header("資料來源（拖 Pet 物件）")]
    [SerializeField] private PetStats _petStats;
    [Tooltip("拖掛 TitleScreen 的物件；重新開始後回到標題頁（沒拖會自己找）")]
    [SerializeField] private TitleScreen _titleScreen;
    [Tooltip("拖 Pet（有 PetVisualController 的物件），畢業時用目前寵物的開心圖")]
    [SerializeField] private PetVisualController _petVisual;

    [Header("結局畫面（拖 EndingPanel 與底下物件）")]
    [SerializeField] private GameObject _endingPanel;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _bodyText;
    [Tooltip("結局插圖（可不填）")]
    [SerializeField] private Image _endingImage;
    [SerializeField] private Button _restartButton;

    [Header("結局插圖（畢業不填 = 用目前寵物的開心圖；死亡不填 = 隱藏插圖）")]
    [SerializeField] private Sprite _graduateSprite;
    [SerializeField] private Sprite _deadSprite;

    [Header("畢業評語門檻（平均照顧分數）")]
    [SerializeField] private int _greatThreshold = 70;
    [SerializeField] private int _goodThreshold = 40;

    [Header("文字內容")]
    [SerializeField] private string _graduateTitle = "畢業啦！";
    [SerializeField, TextArea(2, 4)] private string _greatBody = "超幸福的寶寶！\n謝謝你每天細心照顧牠 🌟";
    [SerializeField, TextArea(2, 4)] private string _goodBody = "平凡又快樂的一生 😊\n牠很喜歡你喔！";
    [SerializeField, TextArea(2, 4)] private string _poorBody = "雖然長大了…\n下次要多陪陪牠喔 😢";
    [SerializeField] private string _deadTitle = "寵物離開了…";
    [SerializeField, TextArea(2, 4)] private string _deadBody = "生病太久沒有被照顧到。\n下次要記得餵食、洗澡和陪牠玩喔。";

    private void OnEnable()
    {
        if (_petStats != null)
        {
            _petStats.OnDied += ShowDeadEnding;
            _petStats.OnGraduated += ShowGraduateEnding;
        }
        if (_restartButton != null) _restartButton.onClick.AddListener(Restart);
    }

    private void OnDisable()
    {
        if (_petStats != null)
        {
            _petStats.OnDied -= ShowDeadEnding;
            _petStats.OnGraduated -= ShowGraduateEnding;
        }
        if (_restartButton != null) _restartButton.onClick.RemoveListener(Restart);
    }

    private void Start()
    {
        if (_endingPanel != null) _endingPanel.SetActive(false);
    }

    private void ShowDeadEnding()
    {
        Show(_deadTitle, _deadBody, _deadSprite);
    }

    private void ShowGraduateEnding(int averageCare)
    {
        string body;
        if (averageCare >= _greatThreshold) body = _greatBody;
        else if (averageCare >= _goodThreshold) body = _goodBody;
        else body = _poorBody;

        Sprite sprite = _graduateSprite;
        if (sprite == null) sprite = FindPetHappySprite();
        Show(_graduateTitle, body + "\n\n平均照顧分數：" + averageCare, sprite);
    }

    /// <summary>找目前這隻寵物、目前階段的開心圖；找不到就用畫面上正在顯示的寵物圖</summary>
    private Sprite FindPetHappySprite()
    {
        if (_petVisual == null) _petVisual = FindFirstObjectByType<PetVisualController>();
        if (_petVisual == null)
        {
            Debug.LogWarning("[EndingManager] 找不到 PetVisualController，畢業插圖會是空的。請把 Pet 拖進 Pet Visual 欄位。");
            return null;
        }

        Sprite sprite = null;
        PetSpeciesData species = _petVisual.CurrentSpecies;
        if (species != null && _petStats != null)
        {
            PetStageData data = species.GetStage(_petStats.Stage);
            if (data != null) sprite = data.GetSprite(Expression.Happy);
        }
        if (sprite == null) sprite = _petVisual.CurrentSprite;
        if (sprite == null) Debug.LogWarning("[EndingManager] 這隻寵物沒有可用的圖，畢業插圖會是空的。");
        return sprite;
    }

    private void Show(string title, string body, Sprite sprite)
    {
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.SetPaused(true);

        if (_titleText != null) _titleText.text = title;
        if (_bodyText != null) _bodyText.text = body;
        if (_endingImage != null)
        {
            _endingImage.sprite = sprite;
            _endingImage.preserveAspect = true;
            _endingImage.gameObject.SetActive(sprite != null);
        }
        if (_endingPanel != null) _endingPanel.SetActive(true);
    }

    /// <summary>再養一隻：全部重置（選單的「重新開始」也會呼叫）</summary>
    public void Restart()
    {
        if (TimeTurnManager.Instance != null) TimeTurnManager.Instance.ResetAll();
        if (_petStats != null) _petStats.ResetAll();
        if (_endingPanel != null) _endingPanel.SetActive(false);

        // 回到標題頁（標題頁會暫停計時，點下去才開始）
        if (_titleScreen == null) _titleScreen = FindFirstObjectByType<TitleScreen>(FindObjectsInactive.Include);
        if (_titleScreen != null) _titleScreen.ShowAgain();
    }
}

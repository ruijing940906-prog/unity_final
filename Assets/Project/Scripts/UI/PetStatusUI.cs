using TMPro;
using UnityEngine;

/// <summary>
/// 顯示寵物目前狀態的簡易 UI（第 2 步測試用，之後會由角色表情取代）：
/// - 狀態文字（待機、進食中、睡覺中…）
/// - 睡覺時顯示黑色半透明遮罩
/// - 睡覺時把「睡覺」按鈕文字改成「起床」
/// </summary>
public class PetStatusUI : MonoBehaviour
{
    [Header("寵物狀態機（拖 Pet 物件）")]
    [SerializeField] private PetFSM _petFsm;

    [Header("UI（都可不填）")]
    [Tooltip("顯示目前狀態的文字")]
    [SerializeField] private TMP_Text _stateText;
    [Tooltip("睡覺時顯示的黑色遮罩物件")]
    [SerializeField] private GameObject _sleepOverlay;
    [Tooltip("睡覺按鈕上的文字（睡覺時會變成「起床」）")]
    [SerializeField] private TMP_Text _sleepButtonLabel;

    private void OnEnable()
    {
        if (_petFsm != null) _petFsm.OnStateChanged += Refresh;
    }

    private void OnDisable()
    {
        if (_petFsm != null) _petFsm.OnStateChanged -= Refresh;
    }

    private void Start()
    {
        if (_petFsm != null) Refresh(_petFsm.State);
    }

    private void Refresh(PetState state)
    {
        bool sleeping = state == PetState.Sleeping;

        if (_sleepOverlay != null) _sleepOverlay.SetActive(sleeping);
        if (_sleepButtonLabel != null) _sleepButtonLabel.text = sleeping ? "起床" : "睡覺";
        if (_stateText != null) _stateText.text = "狀態：" + GetStateName(state);
    }

    private static string GetStateName(PetState state)
    {
        switch (state)
        {
            case PetState.Idle: return "待機";
            case PetState.Eating: return "進食中";
            case PetState.Cleaning: return "洗澡中";
            case PetState.Sleeping: return "睡覺中 Zzz";
            case PetState.Scared: return "受驚";
            case PetState.Tired: return "好累…";
            case PetState.Hungry: return "肚子餓…";
            case PetState.Playing: return "玩遊戲中";
            case PetState.Sick: return "生病了…快照顧牠！";
            case PetState.Dead: return "…";
            default: return state.ToString();
        }
    }
}

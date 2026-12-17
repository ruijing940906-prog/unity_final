using UnityEngine;

/// <summary>
/// 便便顯示：場景中事先擺好幾個便便物件（數量 = PetStats 的 Max Poop），
/// 依便便數量開關顯示，不用 Instantiate / Destroy。
/// 洗澡時 PetStats 把數量歸 0，這裡收到事件就會全部隱藏。
/// </summary>
public class PoopDisplay : MonoBehaviour
{
    [Header("資料來源（拖 Pet 物件）")]
    [SerializeField] private PetStats _petStats;

    [Header("事先擺好的便便物件（依出現順序拖入）")]
    [SerializeField] private GameObject[] _poopObjects;

    private void OnEnable()
    {
        if (_petStats != null) _petStats.OnPoopCountChanged += Refresh;
    }

    private void OnDisable()
    {
        if (_petStats != null) _petStats.OnPoopCountChanged -= Refresh;
    }

    private void Start()
    {
        if (_petStats != null) Refresh(_petStats.PoopCount);
        if (_poopObjects != null && _petStats != null && _poopObjects.Length < _petStats.MaxPoop)
            Debug.LogWarning($"[PoopDisplay] 便便物件只有 {_poopObjects.Length} 個，少於 Max Poop（{_petStats.MaxPoop}），多的便便不會顯示。");
    }

    /// <summary>前 count 個顯示，其餘隱藏</summary>
    private void Refresh(int count)
    {
        if (_poopObjects == null) return;
        for (int i = 0; i < _poopObjects.Length; i++)
        {
            if (_poopObjects[i] != null) _poopObjects[i].SetActive(i < count);
        }
    }
}

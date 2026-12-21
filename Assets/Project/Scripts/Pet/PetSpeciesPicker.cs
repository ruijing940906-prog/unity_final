using System;
using UnityEngine;

/// <summary>
/// 決定這一局是哪一種寵物。
/// 用「洗牌袋」：把所有種類洗亂後依序發，全部發完才重新洗牌，
/// 所以連續 N 局（N = 種類數）不會重複，而且新的一輪第一隻不會跟上一隻一樣。
/// 洗牌結果存在 PlayerPrefs，重新整理網頁也會接著發下一隻。
/// 時機：遊戲一開始選一隻；按「重新開始」（PetStats.OnReset）時換下一隻。
/// </summary>
public class PetSpeciesPicker : MonoBehaviour
{
    private const string BagKey = "species_bag";
    private const string IndexKey = "species_bag_index";

    [Header("所有寵物種類（拖 PetSpeciesData）")]
    [SerializeField] private PetSpeciesData[] _species;

    [Header("資料來源（拖 Pet 物件）")]
    [SerializeField] private PetStats _petStats;

    [Header("測試用：填 0 以上就固定這一種（-1 = 隨機）")]
    [SerializeField] private int _forceIndex = -1;

    [Header("目前寵物（觀察用）")]
    [SerializeField] private PetSpeciesData _current;

    /// <summary>換了一種寵物時通知（PetVisualController 會跟著換圖）</summary>
    public event Action<PetSpeciesData> OnSpeciesChanged;

    public PetSpeciesData Current => _current;

    private int[] _bag;
    private int _bagIndex;
    private int _lastPicked = -1;

    private void Awake()
    {
        if (_species == null || _species.Length == 0)
        {
            Debug.LogError("[PetSpeciesPicker] 沒有拖入任何 Pet Species Data。");
            return;
        }
        LoadBag();
        PickNext();
    }

    private void OnEnable()
    {
        if (_petStats != null) _petStats.OnReset += PickNext;
    }

    private void OnDisable()
    {
        if (_petStats != null) _petStats.OnReset -= PickNext;
    }

    /// <summary>發下一隻寵物</summary>
    public void PickNext()
    {
        if (_species == null || _species.Length == 0) return;

        int picked;
        if (_forceIndex >= 0 && _forceIndex < _species.Length)
        {
            picked = _forceIndex;
        }
        else
        {
            if (_bag == null || _bagIndex >= _bag.Length) Reshuffle();
            picked = _bag[_bagIndex];
            _bagIndex++;
            SaveBag();
        }

        _lastPicked = picked;
        _current = _species[picked];
        OnSpeciesChanged?.Invoke(_current);
    }

    private void Reshuffle()
    {
        int n = _species.Length;
        _bag = new int[n];
        for (int i = 0; i < n; i++) _bag[i] = i;

        // Fisher-Yates 洗牌
        for (int i = n - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = _bag[i]; _bag[i] = _bag[j]; _bag[j] = tmp;
        }
        // 新一輪第一隻不要跟上一隻一樣
        if (n > 1 && _bag[0] == _lastPicked)
        {
            int tmp = _bag[0]; _bag[0] = _bag[n - 1]; _bag[n - 1] = tmp;
        }
        _bagIndex = 0;
    }

    private void SaveBag()
    {
        if (_bag == null) return;
        PlayerPrefs.SetString(BagKey, string.Join(",", _bag));
        PlayerPrefs.SetInt(IndexKey, _bagIndex);
        PlayerPrefs.Save();
    }

    private void LoadBag()
    {
        string saved = PlayerPrefs.GetString(BagKey, "");
        if (string.IsNullOrEmpty(saved)) { _bag = null; return; }

        string[] parts = saved.Split(',');
        // 種類數量改過的話，舊紀錄作廢
        if (parts.Length != _species.Length) { _bag = null; return; }

        _bag = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out _bag[i]) || _bag[i] < 0 || _bag[i] >= _species.Length)
            {
                _bag = null;
                return;
            }
        }
        _bagIndex = PlayerPrefs.GetInt(IndexKey, 0);
        if (_bagIndex > 0 && _bagIndex <= _bag.Length) _lastPicked = _bag[_bagIndex - 1];
    }

    /// <summary>清除洗牌紀錄（測試用）</summary>
    [ContextMenu("清除洗牌紀錄")]
    public void ClearSavedBag()
    {
        PlayerPrefs.DeleteKey(BagKey);
        PlayerPrefs.DeleteKey(IndexKey);
        PlayerPrefs.Save();
        _bag = null;
    }
}

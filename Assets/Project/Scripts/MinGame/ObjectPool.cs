using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 物件池：遊戲開始前先建立好一批物件，之後重複使用，不頻繁 Instantiate / Destroy。
/// - Get()：拿一個物件出來（池子空了才會多建一個，並在 Console 提醒）
/// - Release()：用完收回
/// - ReleaseAll()：小遊戲結束時全部收回
/// </summary>
public class ObjectPool : MonoBehaviour
{
    [Tooltip("要重複使用的 Prefab（需掛 FallingItem）")]
    [SerializeField] private FallingItem _prefab;
    [Tooltip("一開始先建立幾個")]
    [SerializeField] private int _initialCount = 10;
    [Tooltip("物件要放在哪個父物件底下（拖 PlayArea）")]
    [SerializeField] private RectTransform _parent;

    private readonly Queue<FallingItem> _available = new Queue<FallingItem>();
    private readonly List<FallingItem> _active = new List<FallingItem>();

    /// <summary>目前在場上的物件（MiniGameManager 用來移動與檢查碰撞）</summary>
    public List<FallingItem> ActiveItems => _active;

    private void Awake()
    {
        if (_prefab == null)
        {
            Debug.LogError($"[ObjectPool] {name} 沒有拖入 Prefab。");
            return;
        }
        for (int i = 0; i < _initialCount; i++)
            _available.Enqueue(CreateNew());
    }

    private FallingItem CreateNew()
    {
        FallingItem item = Instantiate(_prefab, _parent != null ? _parent : transform, false);
        item.Pool = this;
        item.gameObject.SetActive(false);
        return item;
    }

    /// <summary>取出一個物件（會自動啟用）</summary>
    public FallingItem Get()
    {
        if (_prefab == null) return null;

        FallingItem item;
        if (_available.Count > 0)
        {
            item = _available.Dequeue();
        }
        else
        {
            Debug.LogWarning($"[ObjectPool] {name} 不夠用，多建立一個。可以把 Initial Count 調大。");
            item = CreateNew();
        }
        item.gameObject.SetActive(true);
        _active.Add(item);
        return item;
    }

    /// <summary>收回一個物件</summary>
    public void Release(FallingItem item)
    {
        if (item == null || !_active.Remove(item)) return;
        item.gameObject.SetActive(false);
        _available.Enqueue(item);
    }

    /// <summary>收回所有在場上的物件</summary>
    public void ReleaseAll()
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            FallingItem item = _active[i];
            item.gameObject.SetActive(false);
            _available.Enqueue(item);
        }
        _active.Clear();
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manajer reusable untuk sistem pengumpulan objek cerita (seperti 4 Barang Warga + 1 Usable Final Object).
/// Menggunakan flag generik `isObjectUnlocked` agar dapat dipakai ulang di scene/chapter mana pun
/// tanpa mengganggu sistem Paper bawaan HorrorEyes.
/// </summary>
public class StoryCollectibleManager : MonoBehaviour
{
    [Header("=== GENERIC REUSABLE STATE ===")]
    [Tooltip("Flag generik: bernilai true setelah syarat (misal 4 item reguler + vision) terpenuhi untuk membuka item akhir")]
    public bool isObjectUnlocked = false;

    [Tooltip("Bernilai true ketika item akhir (usable) sudah berhasil diambil player")]
    public bool hasFinalUsableObject = false;

    [Header("=== DAFTAR ITEM ===")]
    [Tooltip("Item reguler yang dapat dikumpulkan dalam urutan bebas (misal 4 barang warga)")]
    public List<StoryCollectibleItem> regularItems = new List<StoryCollectibleItem>();

    [Tooltip("Item akhir yang baru terbuka saat isObjectUnlocked == true (misal Boneka Ibu Ratih)")]
    public StoryCollectibleItem finalLockedItem;

    [Header("=== EVENTS ===")]
    public UnityEvent<StoryCollectibleItem> onAnyItemCollected = new UnityEvent<StoryCollectibleItem>();
    public UnityEvent onAllRegularItemsCollected = new UnityEvent();
    public UnityEvent onFinalObjectUnlocked = new UnityEvent();
    public UnityEvent onFinalObjectCollected = new UnityEvent();

    private bool hasTriggeredAllRegular = false;

    public int GetCollectedRegularCount()
    {
        int count = 0;
        for (int i = 0; i < regularItems.Count; i++)
        {
            if (regularItems[i] != null && regularItems[i].isCollected) count++;
        }
        return count;
    }

    public int GetTotalCount()
    {
        int total = regularItems.Count + (finalLockedItem != null ? 1 : 0);
        return Mathf.Max(1, total);
    }

    public int GetCollectedTotalCount()
    {
        return GetCollectedRegularCount() + (finalLockedItem != null && finalLockedItem.isCollected ? 1 : 0);
    }

    public void RegisterRegularItem(StoryCollectibleItem item)
    {
        if (item == null) return;
        item.manager = this;
        item.isFinalLockedObject = false;
        if (!regularItems.Contains(item))
        {
            regularItems.Add(item);
        }
    }

    public void RegisterFinalLockedItem(StoryCollectibleItem item)
    {
        if (item == null) return;
        item.manager = this;
        item.isFinalLockedObject = true;
        item.isUsableObject = true;
        finalLockedItem = item;
        item.gameObject.SetActive(isObjectUnlocked && !item.isCollected);
    }

    public void NotifyItemCollected(StoryCollectibleItem item)
    {
        if (item == null) return;

        onAnyItemCollected?.Invoke(item);

        if (item == finalLockedItem)
        {
            hasFinalUsableObject = true;
            onFinalObjectCollected?.Invoke();
            return;
        }

        if (!hasTriggeredAllRegular && regularItems.Count > 0 && GetCollectedRegularCount() >= regularItems.Count)
        {
            hasTriggeredAllRegular = true;
            onAllRegularItemsCollected?.Invoke();
        }
    }

    /// <summary>
    /// Membuka item akhir (mengubah `isObjectUnlocked = true` dan memunculkan objeknya di scene).
    /// </summary>
    public void UnlockFinalObject()
    {
        if (isObjectUnlocked) return;
        isObjectUnlocked = true;

        if (finalLockedItem != null && !finalLockedItem.isCollected)
        {
            finalLockedItem.gameObject.SetActive(true);
        }

        onFinalObjectUnlocked?.Invoke();
    }
}

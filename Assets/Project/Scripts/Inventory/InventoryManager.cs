using System;
using System.Collections.Generic;
using UnityEngine;
using Rofurly.Furniture;

namespace Rofurly.Inventory
{
    /// <summary>
    /// Satu baris data barang di dalam Inventory beserta jumlah unitnya.
    /// </summary>
    [Serializable]
    public class InventoryEntry
    {
        public FurnitureData data;
        public int quantity;

        public InventoryEntry(FurnitureData data, int quantity)
        {
            this.data = data;
            this.quantity = quantity;
        }
    }

    /// <summary>
    /// Pengelola pusat daftar furnitur milik pengguna (Inventory).
    /// Dipasang pada objek Managers di MainScene.unity.
    /// Menyediakan AddItem, RemoveItem, GetItems, dan event OnInventoryChanged agar UI otomatis ter-update.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [Header("Isi Inventory Saat Ini (Terlihat di Inspector saat Play Mode)")]
        [SerializeField] private List<InventoryEntry> entries = new List<InventoryEntry>();

        /// <summary>
        /// Dipicu setiap kali barang ditambahkan, dikurangi, dihapus, atau dikosongkan.
        /// CatalogUI dan InventoryUI mendengarkan event ini untuk memperbarui tampilan secara otomatis.
        /// </summary>
        public event Action OnInventoryChanged;

        /// <summary>
        /// Dipicu saat pengguna menekan tombol 'Taruh' pada suatu barang di Inventory.
        /// PlacementController (Tahap 4) akan mendengarkan event ini untuk memunculkan Ghost Preview.
        /// </summary>
        public event Action<FurnitureData> OnItemSelectedForPlacement;

        /// <summary>Jumlah jenis furnitur berbeda yang saat ini tersimpan di Inventory.</summary>
        public int UniqueItemCount => entries.Count;

        /// <summary>Total seluruh unit furnitur yang tersimpan di Inventory.</summary>
        public int TotalItemCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null && entries[i].data != null)
                    {
                        total += Mathf.Max(0, entries[i].quantity);
                    }
                }
                return total;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SanitizeEntries();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Mengembalikan daftar seluruh barang yang ada di Inventory saat ini.
        /// </summary>
        public IReadOnlyList<InventoryEntry> GetItems()
        {
            SanitizeEntries();
            return entries;
        }

        /// <summary>
        /// Mengembalikan jumlah unit yang dimiliki untuk satu jenis furnitur tertentu.
        /// </summary>
        public int GetQuantity(FurnitureData item)
        {
            if (item == null)
            {
                return 0;
            }

            InventoryEntry entry = FindEntry(item);
            return entry != null ? entry.quantity : 0;
        }

        /// <summary>
        /// Menambahkan furnitur ke dalam Inventory.
        /// Jika jenis furnitur sudah ada, jumlahnya otomatis bertambah.
        /// </summary>
        public bool AddItem(FurnitureData item, int amount = 1)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }

            InventoryEntry existing = FindEntry(item);
            if (existing != null)
            {
                existing.quantity += amount;
            }
            else
            {
                entries.Add(new InventoryEntry(item, amount));
            }

            Debug.Log($"[InventoryManager] +{amount} {item.DisplayName} ditambahkan (Total di Inventory: {GetQuantity(item)}).");
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Mengurangi atau menghapus furnitur dari Inventory sebanyak 'amount' (default 1 unit).
        /// Jika jumlahnya mencapai 0, barang dihapus dari daftar.
        /// </summary>
        public bool RemoveItem(FurnitureData item, int amount = 1)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }

            int index = FindEntryIndex(item);
            if (index < 0)
            {
                return false;
            }

            entries[index].quantity -= amount;
            if (entries[index].quantity <= 0)
            {
                entries.RemoveAt(index);
            }

            Debug.Log($"[InventoryManager] -{amount} {item.DisplayName} dihapus (Sisa di Inventory: {GetQuantity(item)}).");
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Menghapus seluruh isi Inventory sekaligus.
        /// </summary>
        public void ClearInventory()
        {
            if (entries.Count == 0)
            {
                return;
            }

            entries.Clear();
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Meminta sistem untuk mulai menaruh barang yang dipilih dari Inventory.
        /// Mengembalikan true jika ada sistem penempatan (Tahap 4) yang menangani event ini.
        /// </summary>
        public bool RequestPlaceItem(FurnitureData item)
        {
            if (item == null || GetQuantity(item) <= 0)
            {
                return false;
            }

            if (OnItemSelectedForPlacement != null)
            {
                OnItemSelectedForPlacement.Invoke(item);
                return true;
            }

            Debug.Log($"[InventoryManager] Barang '{item.DisplayName}' dipilih untuk ditaruh (Ghost Preview & Placement aktif di Tahap 4).");
            return false;
        }

        private InventoryEntry FindEntry(FurnitureData item)
        {
            int index = FindEntryIndex(item);
            return index >= 0 ? entries[index] : null;
        }

        private int FindEntryIndex(FurnitureData item)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                InventoryEntry entry = entries[i];
                if (entry == null || entry.data == null)
                {
                    continue;
                }

                if (entry.data == item ||
                    (!string.IsNullOrEmpty(entry.data.Id) &&
                     string.Equals(entry.data.Id, item.Id, StringComparison.OrdinalIgnoreCase)))
                {
                    return i;
                }
            }

            return -1;
        }

        private void SanitizeEntries()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i] == null || entries[i].data == null || entries[i].quantity <= 0)
                {
                    entries.RemoveAt(i);
                }
            }
        }
    }
}

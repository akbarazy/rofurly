using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Rofurly.Furniture;
using Rofurly.Inventory;

namespace Rofurly.UI
{
    /// <summary>
    /// Mengendalikan panel World Space UI untuk Menu Inventory (InventoryCanvas).
    /// Mendengarkan InventoryManager.OnInventoryChanged agar tampilan daftar barang
    /// selalu ter-update otomatis setiap kali barang ditambah atau dihapus.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("Wadah Daftar Barang & Prefab Slot")]
        [Tooltip("Transform wadah grid (memiliki GridLayoutGroup) untuk kartu barang milik pengguna.")]
        [SerializeField] private Transform itemsContainer;

        [Tooltip("Prefab InventoryItemSlot dari Assets/Project/Prefabs/UI/.")]
        [SerializeField] private InventoryItemSlot slotPrefab;

        [Header("Tampilan Saat Inventory Kosong")]
        [SerializeField] private GameObject emptyStateContainer;
        [SerializeField] private WorldUIButton emptyOpenCatalogButton;

        [Header("Tombol Navigasi & Status")]
        [SerializeField] private Text headerCountText;
        [SerializeField] private WorldUIButton openCatalogButton;
        [SerializeField] private WorldUIButton closeButton;
        [SerializeField] private Text statusText;

        private readonly List<InventoryItemSlot> _spawnedSlots = new List<InventoryItemSlot>();

        private void OnEnable()
        {
            BindHeaderButtons();

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= RefreshInventoryList;
                InventoryManager.Instance.OnInventoryChanged += RefreshInventoryList;
            }

            RefreshInventoryList();
            SetDefaultStatusMessage();
        }

        private void OnDisable()
        {
            UnbindHeaderButtons();

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= RefreshInventoryList;
            }
        }

        /// <summary>
        /// Memperbarui daftar kartu barang di Menu Inventory sesuai isi terbaru InventoryManager.
        /// </summary>
        public void RefreshInventoryList()
        {
            ClearExistingSlots();

            int totalUnits = InventoryManager.Instance != null ? InventoryManager.Instance.TotalItemCount : 0;
            if (headerCountText != null)
            {
                headerCountText.text = $"Total: {totalUnits} barang";
            }

            IReadOnlyList<InventoryEntry> entries = InventoryManager.Instance != null
                ? InventoryManager.Instance.GetItems()
                : null;

            bool hasItems = entries != null && entries.Count > 0;

            if (emptyStateContainer != null)
            {
                emptyStateContainer.SetActive(!hasItems);
            }

            if (itemsContainer != null)
            {
                itemsContainer.gameObject.SetActive(hasItems);
            }

            if (hasItems && itemsContainer != null && slotPrefab != null)
            {
                int worldUILayer = LayerMask.NameToLayer("WorldUI");

                for (int i = 0; i < entries.Count; i++)
                {
                    InventoryEntry entry = entries[i];
                    if (entry == null || entry.data == null || entry.quantity <= 0)
                    {
                        continue;
                    }

                    InventoryItemSlot slot = Instantiate(slotPrefab, itemsContainer);
                    slot.name = $"InventorySlot_{entry.data.Id}";

                    if (worldUILayer >= 0)
                    {
                        SetLayerRecursively(slot.gameObject, worldUILayer);
                    }

                    slot.Bind(entry.data, entry.quantity, HandlePlaceItemClicked, HandleRemoveItemClicked);
                    _spawnedSlots.Add(slot);
                }
            }

            SyncLayoutAndColliders();
        }

        private void HandlePlaceItemClicked(FurnitureData data)
        {
            if (data == null || InventoryManager.Instance == null)
            {
                return;
            }

            bool handledByPlacement = InventoryManager.Instance.RequestPlaceItem(data);
            if (handledByPlacement)
            {
                // Pada Tahap 4, PlacementController sudah mengambil alih sehingga panel Inventory ditutup.
                if (WorldSpaceMenuController.Instance != null)
                {
                    WorldSpaceMenuController.Instance.CloseAllMenus(false);
                }
            }
            else
            {
                // Pada Tahap 3, tampilkan umpan balik jelas bahwa pemilihan barang berhasil.
                SetStatusMessage($"Dipilih: {data.DisplayName} — Penempatan Ghost Preview aktif di Tahap 4.");
            }
        }

        private void HandleRemoveItemClicked(FurnitureData data)
        {
            if (data == null || InventoryManager.Instance == null)
            {
                return;
            }

            if (InventoryManager.Instance.RemoveItem(data, 1))
            {
                int remaining = InventoryManager.Instance.GetQuantity(data);
                if (remaining > 0)
                {
                    SetStatusMessage($"- 1 {data.DisplayName} dihapus (Sisa: {remaining})");
                }
                else
                {
                    SetStatusMessage($"{data.DisplayName} dihapus dari Inventory.");
                }
            }
        }

        private void HandleOpenCatalogClicked()
        {
            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.OpenCatalog();
            }
        }

        private void HandleCloseClicked()
        {
            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.CloseAllMenus();
            }
        }

        private void BindHeaderButtons()
        {
            BindWorldButton(openCatalogButton, HandleOpenCatalogClicked);
            BindWorldButton(emptyOpenCatalogButton, HandleOpenCatalogClicked);
            BindWorldButton(closeButton, HandleCloseClicked);
        }

        private void UnbindHeaderButtons()
        {
            UnbindWorldButton(openCatalogButton, HandleOpenCatalogClicked);
            UnbindWorldButton(emptyOpenCatalogButton, HandleOpenCatalogClicked);
            UnbindWorldButton(closeButton, HandleCloseClicked);
        }

        private void ClearExistingSlots()
        {
            _spawnedSlots.Clear();

            if (itemsContainer == null)
            {
                return;
            }

            for (int i = itemsContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = itemsContainer.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        private void SyncLayoutAndColliders()
        {
            Canvas.ForceUpdateCanvases();

            if (itemsContainer is RectTransform rectTransform)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
            }

            for (int i = 0; i < _spawnedSlots.Count; i++)
            {
                if (_spawnedSlots[i] != null)
                {
                    _spawnedSlots[i].SyncButtonColliders();
                }
            }

            if (openCatalogButton != null)
            {
                openCatalogButton.SyncColliderToRect();
            }

            if (emptyOpenCatalogButton != null)
            {
                emptyOpenCatalogButton.SyncColliderToRect();
            }

            if (closeButton != null)
            {
                closeButton.SyncColliderToRect();
            }

            Physics.SyncTransforms();
        }

        private void SetDefaultStatusMessage()
        {
            int total = InventoryManager.Instance != null ? InventoryManager.Instance.TotalItemCount : 0;
            if (total > 0)
            {
                SetStatusMessage("Klik TARUH untuk memilih barang, atau HAPUS untuk mengurangi dari Inventory.");
            }
            else
            {
                SetStatusMessage("Inventory kosong. Klik tombol BUKA KATALOG untuk memilih furnitur.");
            }
        }

        private void SetStatusMessage(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }

        private static void BindWorldButton(WorldUIButton worldButton, UnityEngine.Events.UnityAction action)
        {
            if (worldButton == null)
            {
                return;
            }

            Button btn = worldButton.Button != null ? worldButton.Button : worldButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(action);
                btn.onClick.AddListener(action);
            }
        }

        private static void UnbindWorldButton(WorldUIButton worldButton, UnityEngine.Events.UnityAction action)
        {
            if (worldButton == null)
            {
                return;
            }

            Button btn = worldButton.Button != null ? worldButton.Button : worldButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(action);
            }
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }
}

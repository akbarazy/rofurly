using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Rofurly.Furniture;
using Rofurly.Inventory;

namespace Rofurly.UI
{
    /// <summary>
    /// Mengendalikan panel World Space UI untuk Menu Katalog Furnitur (CatalogCanvas).
    /// Membaca daftar furnitur dari FurnitureCatalog.asset, menampilkannya dalam kartu rapi,
    /// dan menghubungkan tombol '+ TAMBAH' ke InventoryManager.
    /// </summary>
    public class CatalogUI : MonoBehaviour
    {
        [Header("Sumber Data Katalog")]
        [Tooltip("Aset ScriptableObject FurnitureCatalog.asset yang berisi daftar semua furnitur.")]
        [SerializeField] private FurnitureCatalog catalogAsset;

        [Header("Wadah Kartu & Prefab Slot")]
        [Tooltip("Transform wadah grid (memiliki GridLayoutGroup) tempat kartu furnitur dimunculkan.")]
        [SerializeField] private Transform itemsContainer;

        [Tooltip("Prefab CatalogItemSlot dari Assets/Project/Prefabs/UI/.")]
        [SerializeField] private CatalogItemSlot slotPrefab;

        [Header("Tombol Navigasi & Status")]
        [SerializeField] private WorldUIButton openInventoryButton;
        [SerializeField] private Text openInventoryButtonLabel;
        [SerializeField] private WorldUIButton closeButton;
        [SerializeField] private Text statusText;

        private readonly List<CatalogItemSlot> _spawnedSlots = new List<CatalogItemSlot>();
        private bool _slotsBuilt;

        private void OnEnable()
        {
            BindHeaderButtons();

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= RefreshCountsAndHeader;
                InventoryManager.Instance.OnInventoryChanged += RefreshCountsAndHeader;
            }

            EnsureCatalogBuilt();
            RefreshCountsAndHeader();
            SetStatusMessage("Pilih furnitur yang ingin dimasukkan ke Inventory.");
        }

        private void OnDisable()
        {
            UnbindHeaderButtons();

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= RefreshCountsAndHeader;
            }
        }

        /// <summary>
        /// Membangun ulang seluruh kartu furnitur dari FurnitureCatalog.asset.
        /// </summary>
        public void RebuildCatalogSlots()
        {
            ClearExistingSlots();

            if (catalogAsset == null || itemsContainer == null || slotPrefab == null)
            {
                Debug.LogWarning("[CatalogUI] Referensi catalogAsset, itemsContainer, atau slotPrefab belum lengkap di Inspector!", this);
                return;
            }

            IReadOnlyList<FurnitureData> items = catalogAsset.Items;
            int worldUILayer = LayerMask.NameToLayer("WorldUI");

            for (int i = 0; i < items.Count; i++)
            {
                FurnitureData data = items[i];
                if (data == null)
                {
                    continue;
                }

                CatalogItemSlot slot = Instantiate(slotPrefab, itemsContainer);
                slot.name = $"CatalogSlot_{data.Id}";

                if (worldUILayer >= 0)
                {
                    SetLayerRecursively(slot.gameObject, worldUILayer);
                }

                int owned = InventoryManager.Instance != null ? InventoryManager.Instance.GetQuantity(data) : 0;
                slot.Bind(data, owned, HandleAddToInventory);
                _spawnedSlots.Add(slot);
            }

            _slotsBuilt = true;
            SyncLayoutAndColliders();
        }

        private void EnsureCatalogBuilt()
        {
            if (!_slotsBuilt || _spawnedSlots.Count == 0)
            {
                RebuildCatalogSlots();
            }
            else
            {
                SyncLayoutAndColliders();
            }
        }

        private void HandleAddToInventory(FurnitureData data)
        {
            if (data == null)
            {
                return;
            }

            if (InventoryManager.Instance == null)
            {
                Debug.LogError("[CatalogUI] InventoryManager tidak ditemukan di scene!", this);
                return;
            }

            if (InventoryManager.Instance.AddItem(data, 1))
            {
                int newQty = InventoryManager.Instance.GetQuantity(data);
                SetStatusMessage($"+ {data.DisplayName} ditambahkan ke Inventory (Total: {newQty})");
            }
        }

        private void RefreshCountsAndHeader()
        {
            for (int i = 0; i < _spawnedSlots.Count; i++)
            {
                CatalogItemSlot slot = _spawnedSlots[i];
                if (slot != null && slot.Data != null)
                {
                    int qty = InventoryManager.Instance != null
                        ? InventoryManager.Instance.GetQuantity(slot.Data)
                        : 0;
                    slot.UpdateOwnedCount(qty);
                }
            }

            if (openInventoryButtonLabel != null)
            {
                int total = InventoryManager.Instance != null ? InventoryManager.Instance.TotalItemCount : 0;
                openInventoryButtonLabel.text = $"INVENTORY ({total})";
            }
        }

        private void HandleOpenInventoryClicked()
        {
            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.OpenInventory();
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
            BindWorldButton(openInventoryButton, HandleOpenInventoryClicked);
            BindWorldButton(closeButton, HandleCloseClicked);
        }

        private void UnbindHeaderButtons()
        {
            UnbindWorldButton(openInventoryButton, HandleOpenInventoryClicked);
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
                    _spawnedSlots[i].SyncButtonCollider();
                }
            }

            if (openInventoryButton != null)
            {
                openInventoryButton.SyncColliderToRect();
            }

            if (closeButton != null)
            {
                closeButton.SyncColliderToRect();
            }

            Physics.SyncTransforms();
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

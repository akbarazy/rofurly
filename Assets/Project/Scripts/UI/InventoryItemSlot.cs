using System;
using UnityEngine;
using UnityEngine.UI;
using Rofurly.Furniture;

namespace Rofurly.UI
{
    /// <summary>
    /// Komponen untuk satu kartu furnitur pada Menu Inventory (InventoryItemSlot.prefab).
    /// Menampilkan nama barang, jumlah unit (xN), ukuran asli, serta tombol 'TARUH' dan 'HAPUS'.
    /// </summary>
    public class InventoryItemSlot : MonoBehaviour
    {
        [Header("Referensi Elemen Kartu")]
        [SerializeField] private Image accentStrip;
        [SerializeField] private Text nameText;
        [SerializeField] private Text quantityText;
        [SerializeField] private Text sizeText;
        [SerializeField] private WorldUIButton placeButton;
        [SerializeField] private WorldUIButton removeButton;

        private FurnitureData _data;
        private Action<FurnitureData> _onPlaceClicked;
        private Action<FurnitureData> _onRemoveClicked;

        public FurnitureData Data => _data;

        private void OnDestroy()
        {
            UnbindButtons();
        }

        /// <summary>
        /// Mengisi kartu Inventory dengan data barang dan jumlah unitnya.
        /// </summary>
        public void Bind(
            FurnitureData data,
            int quantity,
            Action<FurnitureData> onPlaceClicked,
            Action<FurnitureData> onRemoveClicked)
        {
            _data = data;
            _onPlaceClicked = onPlaceClicked;
            _onRemoveClicked = onRemoveClicked;

            if (_data == null)
            {
                return;
            }

            if (accentStrip != null)
            {
                accentStrip.color = _data.AccentColor;
            }

            if (nameText != null)
            {
                nameText.text = _data.DisplayName;
            }

            if (quantityText != null)
            {
                quantityText.text = $"×{quantity}";
            }

            if (sizeText != null)
            {
                sizeText.text = _data.SizeLabel;
            }

            BindButtons();
        }

        /// <summary>Menyamakan BoxCollider tombol Taruh & Hapus dengan ukuran RectTransform.</summary>
        public void SyncButtonColliders()
        {
            if (placeButton != null)
            {
                placeButton.SyncColliderToRect();
            }

            if (removeButton != null)
            {
                removeButton.SyncColliderToRect();
            }
        }

        private void BindButtons()
        {
            BindWorldButton(placeButton, HandlePlaceClicked);
            BindWorldButton(removeButton, HandleRemoveClicked);
        }

        private void UnbindButtons()
        {
            UnbindWorldButton(placeButton, HandlePlaceClicked);
            UnbindWorldButton(removeButton, HandleRemoveClicked);
        }

        private void HandlePlaceClicked()
        {
            if (_data != null)
            {
                _onPlaceClicked?.Invoke(_data);
            }
        }

        private void HandleRemoveClicked()
        {
            if (_data != null)
            {
                _onRemoveClicked?.Invoke(_data);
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
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;
using Rofurly.Furniture;

namespace Rofurly.UI
{
    /// <summary>
    /// Komponen untuk satu kartu furnitur pada Menu Katalog (CatalogItemSlot.prefab).
    /// Menampilkan warna aksen, nama furnitur, dimensi skala asli, jumlah di Inventory,
    /// dan tombol '+ TAMBAH' yang dapat diklik memakai reticle.
    /// </summary>
    public class CatalogItemSlot : MonoBehaviour
    {
        [Header("Referensi Elemen Kartu")]
        [SerializeField] private Image accentStrip;
        [SerializeField] private Text nameText;
        [SerializeField] private Text sizeText;
        [SerializeField] private Text ownedBadgeText;
        [SerializeField] private WorldUIButton addButton;

        private FurnitureData _data;
        private Action<FurnitureData> _onAddClicked;

        public FurnitureData Data => _data;

        private void OnDestroy()
        {
            UnbindButton();
        }

        /// <summary>
        /// Mengisi tampilan kartu dengan data satu furnitur dari FurnitureCatalog.
        /// </summary>
        public void Bind(FurnitureData data, int ownedQuantity, Action<FurnitureData> onAddClicked)
        {
            _data = data;
            _onAddClicked = onAddClicked;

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

            if (sizeText != null)
            {
                sizeText.text = _data.SizeLabel;
            }

            UpdateOwnedCount(ownedQuantity);
            BindButton();
        }

        /// <summary>
        /// Memperbarui teks jumlah barang yang sudah tersimpan di Inventory tanpa membangun ulang kartu.
        /// </summary>
        public void UpdateOwnedCount(int ownedQuantity)
        {
            if (ownedBadgeText == null)
            {
                return;
            }

            if (ownedQuantity > 0)
            {
                ownedBadgeText.text = $"Di Inventory: {ownedQuantity}";
                ownedBadgeText.color = new Color(0.42f, 0.90f, 0.56f, 1f);
            }
            else
            {
                ownedBadgeText.text = "Belum di Inventory";
                ownedBadgeText.color = new Color(0.62f, 0.68f, 0.77f, 1f);
            }
        }

        /// <summary>Menyamakan BoxCollider tombol dengan ukuran akhir RectTransform.</summary>
        public void SyncButtonCollider()
        {
            if (addButton != null)
            {
                addButton.SyncColliderToRect();
            }
        }

        private void BindButton()
        {
            if (addButton == null)
            {
                return;
            }

            Button btn = addButton.Button != null ? addButton.Button : addButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(HandleAddClicked);
                btn.onClick.AddListener(HandleAddClicked);
            }
        }

        private void UnbindButton()
        {
            if (addButton == null)
            {
                return;
            }

            Button btn = addButton.Button != null ? addButton.Button : addButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(HandleAddClicked);
            }
        }

        private void HandleAddClicked()
        {
            if (_data != null)
            {
                _onAddClicked?.Invoke(_data);
            }
        }
    }
}

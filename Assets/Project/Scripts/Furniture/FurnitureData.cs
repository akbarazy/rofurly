using UnityEngine;

namespace Rofurly.Furniture
{
    /// <summary>
    /// Menyimpan seluruh data (metadata) untuk satu jenis furnitur sebagai ScriptableObject.
    /// Dengan ScriptableObject, menambah furnitur baru di Unity cukup dengan klik kanan di folder
    /// Project -> Create -> Rofurly -> Furniture Data, tanpa perlu mengubah kode C#.
    /// </summary>
    [CreateAssetMenu(fileName = "Furniture_New", menuName = "Rofurly/Furniture Data", order = 1)]
    public class FurnitureData : ScriptableObject
    {
        [Header("Identitas Furnitur")]
        [Tooltip("Kode unik furnitur (huruf kecil tanpa spasi), mis. 'bed_single' atau 'wardrobe'.")]
        [SerializeField] private string id = "furniture_id";

        [Tooltip("Nama furnitur yang tampil di Menu Katalog dan Inventory.")]
        [SerializeField] private string displayName = "Furnitur Baru";

        [Tooltip("Kategori singkat untuk memudahkan pengelompokan, mis. 'Tidur', 'Belajar', 'Penyimpanan'.")]
        [SerializeField] private string category = "Umum";

        [Tooltip("Label dimensi skala asli yang mudah dibaca, mis. '2.00 × 1.00 × 0.55 m'.")]
        [SerializeField] private string sizeLabel = "1.00 × 1.00 × 1.00 m";

        [TextArea(2, 3)]
        [Tooltip("Deskripsi singkat mengenai fungsi atau penempatan furnitur.")]
        [SerializeField] private string description = string.Empty;

        [Header("Tampilan di Menu (Katalog & Inventory)")]
        [Tooltip("Warna aksen kartu pada Menu Katalog & Inventory agar setiap furnitur mudah dikenali.")]
        [SerializeField] private Color accentColor = new Color(0.84f, 0.45f, 0.18f, 1f);

        [Tooltip("Opsional: gambar ikon 2D furnitur (bisa diisi nanti jika sudah punya thumbnail).")]
        [SerializeField] private Sprite icon;

        [Header("Prefab & Dimensi Fisika (1 unit = 1 meter)")]
        [Tooltip("Prefab 3D furnitur dengan titik pivot tepat di tengah bawah (Y = 0) dan layer 'Furniture'.")]
        [SerializeField] private GameObject prefab;

        [Tooltip("Ukuran kotak batas (Lebar X, Tinggi Y, Kedalaman Z) dalam meter untuk BoxCollider & validasi tabrakan.")]
        [SerializeField] private Vector3 boundsSize = Vector3.one;

        public string Id => id;
        public string DisplayName => displayName;
        public string Category => category;
        public string SizeLabel => sizeLabel;
        public string Description => description;
        public Color AccentColor => accentColor;
        public Sprite Icon => icon;
        public GameObject Prefab => prefab;
        public Vector3 BoundsSize => boundsSize;

        private void OnValidate()
        {
            boundsSize.x = Mathf.Max(0.1f, boundsSize.x);
            boundsSize.y = Mathf.Max(0.1f, boundsSize.y);
            boundsSize.z = Mathf.Max(0.1f, boundsSize.z);

            if (string.IsNullOrWhiteSpace(id))
            {
                id = name.ToLowerInvariant().Replace(" ", "_");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = name;
            }
        }
    }
}

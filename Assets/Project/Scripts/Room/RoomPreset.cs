using UnityEngine;

namespace Rofurly.Room
{
    /// <summary>
    /// Komponen identitas dan metadata untuk setiap prefab ruangan (Room_3x3, Room_3x4, Room_4x4).
    /// Dipasang di GameObject paling atas (root) setiap prefab kamar.
    /// </summary>
    public class RoomPreset : MonoBehaviour
    {
        [Header("Identitas Ruangan")]
        [Tooltip("Kode singkat preset kamar, misalnya '3x3', '3x4', atau '4x4'.")]
        [SerializeField] private string roomId = "3x3";

        [Tooltip("Nama kamar yang mudah dibaca, misalnya 'Kamar 3x3 m'.")]
        [SerializeField] private string displayName = "Kamar 3×3 m";

        [Tooltip("Deskripsi singkat untuk ditampilkan di panel menu saat diarahkan.")]
        [SerializeField] private string description = "Kamar ringkas 9 m² (6×6 keramik 50 cm).";

        [Header("Ukuran Skala Dunia Nyata (1 unit = 1 meter)")]
        [Tooltip("Lebar (X) dan Panjang (Z) bagian dalam kamar dalam meter.")]
        [SerializeField] private Vector2 interiorDimensions = new Vector2(3f, 3f);

        [Tooltip("Tinggi dinding dari lantai ke plafon dalam meter.")]
        [SerializeField] private float wallHeight = 2.8f;

        [Header("Titik Referensi di Dalam Kamar")]
        [Tooltip("Titik munculnya Player saat masuk ke kamar ini. Arah panah biru (Z+) adalah arah hadap awal.")]
        [SerializeField] private Transform playerSpawnPoint;

        [Tooltip("Wadah kosong untuk menampung semua furnitur yang dipasang di kamar ini (Tahap 4 & 5).")]
        [SerializeField] private Transform furnitureContainer;

        public string RoomId => roomId;
        public string DisplayName => displayName;
        public string Description => description;
        public Vector2 InteriorDimensions => interiorDimensions;
        public float WallHeight => wallHeight;

        /// <summary>
        /// Mengembalikan Transform titik spawn pemain (mencari child 'PlayerSpawnPoint' secara otomatis jika belum diisi).
        /// </summary>
        public Transform PlayerSpawnPoint
        {
            get
            {
                if (playerSpawnPoint == null)
                {
                    playerSpawnPoint = transform.Find("PlayerSpawnPoint");
                }

                return playerSpawnPoint;
            }
        }

        /// <summary>
        /// Mengembalikan wadah furnitur terpasang; dibuat otomatis saat runtime jika belum ada.
        /// </summary>
        public Transform FurnitureContainer
        {
            get
            {
                if (furnitureContainer == null)
                {
                    Transform existing = transform.Find("FurnitureContainer");
                    if (existing != null)
                    {
                        furnitureContainer = existing;
                    }
                    else if (Application.isPlaying)
                    {
                        GameObject containerObj = new GameObject("FurnitureContainer");
                        containerObj.transform.SetParent(transform, false);
                        furnitureContainer = containerObj.transform;
                    }
                }

                return furnitureContainer;
            }
        }

        /// <summary>
        /// Menghitung jumlah furnitur yang saat ini terpasang di dalam kamar ini.
        /// </summary>
        public int GetPlacedFurnitureCount()
        {
            Transform container = FurnitureContainer;
            if (container == null)
            {
                return 0;
            }

            return container.childCount;
        }

        /// <summary>
        /// Menghapus seluruh furnitur yang ada di dalam kamar ini (dipakai fitur Reset Ruangan).
        /// Mengembalikan jumlah objek furnitur yang dihapus.
        /// </summary>
        public int ClearAllFurniture()
        {
            Transform container = FurnitureContainer;
            if (container == null)
            {
                return 0;
            }

            int removedCount = container.childCount;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            Physics.SyncTransforms();
            return removedCount;
        }

        private void OnValidate()
        {
            interiorDimensions.x = Mathf.Max(1f, interiorDimensions.x);
            interiorDimensions.y = Mathf.Max(1f, interiorDimensions.y);
            wallHeight = Mathf.Max(2f, wallHeight);
        }

        private void OnDrawGizmosSelected()
        {
            // Gambar batas lantai interior di Scene View agar mudah mengecek skala kamar.
            Gizmos.color = new Color(0.25f, 0.85f, 0.95f, 0.6f);
            Vector3 center = transform.position + new Vector3(0f, wallHeight * 0.5f, 0f);
            Vector3 size = new Vector3(interiorDimensions.x, wallHeight, interiorDimensions.y);
            Gizmos.DrawWireCube(center, size);

            // Gambar titik spawn pemain dan arah hadapnya (hijau) di Scene View.
            Transform spawn = PlayerSpawnPoint;
            if (spawn != null)
            {
                Gizmos.color = Color.green;
                Vector3 eyePos = spawn.position + Vector3.up * 1.65f;
                Gizmos.DrawWireSphere(spawn.position + Vector3.up * 0.9f, 0.3f);
                Gizmos.DrawRay(eyePos, spawn.forward * 0.9f);
            }
        }
    }
}

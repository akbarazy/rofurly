using UnityEngine;

namespace Rofurly.Furniture
{
    /// <summary>
    /// Dipasang pada objek paling atas (root) setiap Prefab Furnitur.
    /// Menyimpan referensi ke aset FurnitureData miliknya serta membantu
    /// validasi ukuran (Tahap 4) dan sorotan/edit furnitur (Tahap 5).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class PlacedFurniture : MonoBehaviour
    {
        [Header("Referensi Data")]
        [Tooltip("Aset ScriptableObject FurnitureData milik prefab furnitur ini.")]
        [SerializeField] private FurnitureData furnitureData;

        [Header("Komponen Fisika")]
        [Tooltip("BoxCollider utama pada root prefab (pivot berada di tengah bawah Y = 0).")]
        [SerializeField] private BoxCollider rootCollider;

        private bool _isHighlighted;

        public FurnitureData Data => furnitureData;
        public BoxCollider RootCollider => rootCollider != null ? rootCollider : (rootCollider = GetComponent<BoxCollider>());
        public bool IsHighlighted => _isHighlighted;

        /// <summary>Ukuran batas kotak furnitur dalam satuan meter (diambil dari FurnitureData atau BoxCollider).</summary>
        public Vector3 BoundsSize
        {
            get
            {
                if (furnitureData != null)
                {
                    return furnitureData.BoundsSize;
                }

                BoxCollider col = RootCollider;
                return col != null ? col.size : Vector3.one;
            }
        }

        /// <summary>Titik pusat kotak furnitur dalam koordinat dunia (berguna untuk OverlapBox di Tahap 4 & 5).</summary>
        public Vector3 WorldBoundsCenter
        {
            get
            {
                Vector3 size = BoundsSize;
                return transform.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f));
            }
        }

        private void Awake()
        {
            if (rootCollider == null)
            {
                rootCollider = GetComponent<BoxCollider>();
            }
        }

        private void OnValidate()
        {
            if (rootCollider == null)
            {
                rootCollider = GetComponent<BoxCollider>();
            }

            SyncColliderFromData();
        }

        /// <summary>
        /// Mengisi referensi FurnitureData saat furnitur di-spawn secara dinamis.
        /// </summary>
        public void Initialize(FurnitureData data)
        {
            furnitureData = data;
            SyncColliderFromData();
        }

        /// <summary>
        /// Menyelaraskan BoxCollider root agar selalu presisi dengan boundsSize dan menapak Y = 0.
        /// </summary>
        public void SyncColliderFromData()
        {
            if (rootCollider == null || furnitureData == null)
            {
                return;
            }

            Vector3 size = furnitureData.BoundsSize;
            rootCollider.isTrigger = false;
            rootCollider.size = size;
            rootCollider.center = new Vector3(0f, size.y * 0.5f, 0f);
        }

        /// <summary>
        /// Menandai status sorotan saat reticle membidik furnitur ini (akan dikembangkan di Tahap 5).
        /// </summary>
        public void SetHighlighted(bool highlighted)
        {
            _isHighlighted = highlighted;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 size = BoundsSize;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            // Kotak kawat hijau menunjukkan ukuran collider asli dan memastikan alas menapak Y = 0.
            Gizmos.color = new Color(0.20f, 0.90f, 0.45f, 0.85f);
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);

            // Titik kuning di (0,0,0) menandai titik pivot tengah bawah.
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(Vector3.zero, 0.04f);

            // Panah biru muda menandai arah depan (+Z) furnitur.
            Gizmos.color = Color.cyan;
            Vector3 frontStart = new Vector3(0f, size.y * 0.5f, 0f);
            Gizmos.DrawRay(frontStart, Vector3.forward * (size.z * 0.5f + 0.25f));

            Gizmos.matrix = previousMatrix;
        }
    }
}

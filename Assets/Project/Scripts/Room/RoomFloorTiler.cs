using UnityEngine;

namespace Rofurly.Room
{
    /// <summary>
    /// Mengatur pengulangan (tiling) tekstur keramik lantai secara otomatis saat Play Mode
    /// berdasarkan ukuran asli objek lantai dalam meter, sehingga setiap ubin keramik selalu presisi
    /// 50x50 cm (0.5 m) baik di kamar 3x3, 3x4, maupun 4x4 m tanpa terlihat melar.
    /// Aman untuk URP 14 / DirectX 11 dan membersihkan instance material saat objek dihancurkan.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class RoomFloorTiler : MonoBehaviour
    {
        private const string UrpBaseMapProperty = "_BaseMap";

        [Header("Ukuran Ubin Keramik")]
        [Tooltip("Ukuran 1 buah keramik dalam meter. 0.5 berarti keramik 50x50 cm.")]
        [SerializeField] private float tileSizeMeters = 0.5f;

        private Renderer _renderer;
        private Material _runtimeMaterial;

        private void Awake()
        {
            ApplyTileScale();
        }

        private void OnValidate()
        {
            tileSizeMeters = Mathf.Max(0.1f, tileSizeMeters);
        }

        private void OnDestroy()
        {
            if (_runtimeMaterial != null)
            {
                Destroy(_runtimeMaterial);
                _runtimeMaterial = null;
            }
        }

        /// <summary>
        /// Menghitung jumlah ubin pada sumbu X dan Z sesuai skala lantai dan menerapkannya ke Material runtime.
        /// </summary>
        public void ApplyTileScale()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (_renderer == null)
            {
                _renderer = GetComponent<Renderer>();
            }

            if (_renderer == null || _renderer.sharedMaterial == null)
            {
                return;
            }

            Vector3 worldScale = transform.lossyScale;
            float safeTileSize = Mathf.Max(0.1f, tileSizeMeters);
            float tilesX = Mathf.Max(1f, Mathf.Abs(worldScale.x) / safeTileSize);
            float tilesZ = Mathf.Max(1f, Mathf.Abs(worldScale.z) / safeTileSize);
            Vector2 tiling = new Vector2(tilesX, tilesZ);

            // Buat instance material runtime agar tidak mengubah aset Material utama di folder Assets.
            _runtimeMaterial = _renderer.material;
            if (_runtimeMaterial.HasProperty(UrpBaseMapProperty))
            {
                _runtimeMaterial.SetTextureScale(UrpBaseMapProperty, tiling);
            }
            _runtimeMaterial.mainTextureScale = tiling;
        }
    }
}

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

        [Header("Visual Sorotan (Tahap 5)")]
        [Tooltip("Warna campuran halus saat furnitur sedang dibidik titik bidik (reticle).")]
        [SerializeField] private Color highlightTint = new Color(1f, 0.76f, 0.36f, 1f);

        [Tooltip("Kekuatan sorotan warna saat dibidik (0 = tanpa warna, 1 = penuh).")]
        [Range(0f, 0.75f)]
        [SerializeField] private float highlightBlend = 0.32f;

        [Tooltip("Warna kilasan singkat saat furnitur tidak bisa diputar karena terhalang.")]
        [SerializeField] private Color blockedFlashTint = new Color(0.95f, 0.22f, 0.22f, 1f);

        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");

        private Renderer[] _renderers;
        private Color[] _originalBaseColors;
        private MaterialPropertyBlock _propertyBlock;
        private bool _isHighlighted;
        private float _blockedFlashTimer;
        private bool _hasActiveVisualOverride;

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

            CacheVisualRenderers();
        }

        private void OnDisable()
        {
            _blockedFlashTimer = 0f;
            _isHighlighted = false;
            ClearVisualTint();
        }

        private void Update()
        {
            if (_blockedFlashTimer > 0f)
            {
                _blockedFlashTimer -= Time.unscaledDeltaTime;
                if (_blockedFlashTimer <= 0f)
                {
                    _blockedFlashTimer = 0f;
                    RefreshVisualTint();
                }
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
        /// Menandai status sorotan saat reticle membidik furnitur ini (Tahap 5).
        /// Menggunakan MaterialPropertyBlock pada _BaseColor agar aman di URP Lit tanpa menduplikasi Material.
        /// </summary>
        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted && _blockedFlashTimer <= 0f)
            {
                return;
            }

            _isHighlighted = highlighted;
            RefreshVisualTint();
        }

        /// <summary>
        /// Menampilkan kilasan merah singkat pada furnitur jika aksi putar (R) gagal karena terhalang.
        /// </summary>
        public void TriggerBlockedFlash(float durationSeconds = 0.35f)
        {
            _blockedFlashTimer = Mathf.Max(0.1f, durationSeconds);
            RefreshVisualTint();
        }

        private void CacheVisualRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _originalBaseColors = new Color[_renderers.Length];

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                Color original = Color.white;

                if (r != null && r.sharedMaterial != null)
                {
                    Material mat = r.sharedMaterial;
                    if (mat.HasProperty(BaseColorPropertyId))
                    {
                        original = mat.GetColor(BaseColorPropertyId);
                    }
                    else if (mat.HasProperty(ColorPropertyId))
                    {
                        original = mat.GetColor(ColorPropertyId);
                    }
                }

                _originalBaseColors[i] = original;
            }
        }

        private void RefreshVisualTint()
        {
            if (_renderers == null || _originalBaseColors == null || _renderers.Length != _originalBaseColors.Length)
            {
                CacheVisualRenderers();
            }

            if (_blockedFlashTimer > 0f)
            {
                ApplyVisualTint(blockedFlashTint, 0.55f);
            }
            else if (_isHighlighted)
            {
                ApplyVisualTint(highlightTint, highlightBlend);
            }
            else
            {
                ClearVisualTint();
            }
        }

        private void ApplyVisualTint(Color tintColor, float blendAmount)
        {
            if (_renderers == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                Color blended = Color.Lerp(_originalBaseColors[i], tintColor, blendAmount);
                r.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorPropertyId, blended);
                _propertyBlock.SetColor(ColorPropertyId, blended);
                r.SetPropertyBlock(_propertyBlock);
            }

            _hasActiveVisualOverride = true;
        }

        private void ClearVisualTint()
        {
            if (!_hasActiveVisualOverride || _renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].SetPropertyBlock(null);
                }
            }

            _hasActiveVisualOverride = false;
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

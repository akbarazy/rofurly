using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rofurly.UI
{
    /// <summary>
    /// Membuat tombol Unity UI (Button) di dalam World Space Canvas dapat dibidik dan diklik
    /// menggunakan titik bidik (reticle) di tengah layar melalui Raycast fisika pada layer WorldUI.
    /// Otomatis menyamakan ukuran BoxCollider dengan RectTransform tombol.
    /// </summary>
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(BoxCollider))]
    public class WorldUIButton : MonoBehaviour
    {
        [Header("Visual Efek Hover")]
        [Tooltip("Gambar latar belakang tombol yang berubah warna saat dibidik reticle.")]
        [SerializeField] private Image targetBackground;

        [Tooltip("Opsional: garis aksen/border tombol yang menyala saat dibidik.")]
        [SerializeField] private Image accentBorder;

        [SerializeField] private Color normalColor = new Color(0.13f, 0.16f, 0.22f, 0.96f);
        [SerializeField] private Color hoverColor = new Color(0.84f, 0.41f, 0.14f, 1f);
        [SerializeField] private Color pressedColor = new Color(0.96f, 0.55f, 0.22f, 1f);
        [SerializeField] private Color normalBorderColor = new Color(1f, 1f, 1f, 0.14f);
        [SerializeField] private Color hoverBorderColor = new Color(1f, 0.78f, 0.45f, 1f);

        [Tooltip("Pembesaran halus tombol saat reticle mengarah ke tombol ini.")]
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float transitionSpeed = 12f;

        [Header("Informasi Teks Bantuan")]
        [Tooltip("Teks singkat yang tampil di HUD bawah saat tombol dibidik.")]
        [SerializeField] private string hoverHint = "[Klik Kiri] Pilih";

        [Tooltip("Deskripsi detail yang bisa dibaca panel menu (mis. detail ukuran kamar).")]
        [SerializeField] private string hoverDescription = string.Empty;

        [Header("Pengaturan Collider Raycast")]
        [Tooltip("Ketebalan BoxCollider dalam satuan lokal Canvas (otomatis mengecil mengikuti skala Canvas).")]
        [SerializeField] private float colliderThickness = 6f;

        private Button _button;
        private BoxCollider _boxCollider;
        private RectTransform _rectTransform;
        private Vector3 _baseScale = Vector3.one;
        private bool _isHovered;
        private float _pressFlashTimer;

        public Button Button => _button;
        public bool IsHovered => _isHovered;
        public string HoverHint => hoverHint;
        public string HoverDescription => hoverDescription;

        public event Action<WorldUIButton> OnHoverEntered;
        public event Action<WorldUIButton> OnHoverExited;

        private void Awake()
        {
            CacheComponents();
            _baseScale = transform.localScale;
            EnsureWorldUILayer();
            SyncColliderToRect();
            ApplyVisualImmediate(false);
        }

        private void Start()
        {
            // LayoutGroup baru menghitung ukuran akhir RectTransform di akhir frame/Start.
            Canvas.ForceUpdateCanvases();
            SyncColliderToRect();
        }

        private void OnEnable()
        {
            _isHovered = false;
            _pressFlashTimer = 0f;
            if (_rectTransform != null)
            {
                transform.localScale = _baseScale;
            }
            ApplyVisualImmediate(false);
            SyncColliderToRect();
        }

        private void OnDisable()
        {
            if (_isHovered)
            {
                _isHovered = false;
                OnHoverExited?.Invoke(this);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            SyncColliderToRect();
        }

        private void OnValidate()
        {
            CacheComponents();
            colliderThickness = Mathf.Max(1f, colliderThickness);
            hoverScale = Mathf.Clamp(hoverScale, 1f, 1.25f);
            SyncColliderToRect();
        }

        private void Update()
        {
            if (_pressFlashTimer > 0f)
            {
                _pressFlashTimer -= Time.unscaledDeltaTime;
            }

            Vector3 targetScale = _isHovered ? _baseScale * hoverScale : _baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * transitionSpeed);

            Color targetBg = _pressFlashTimer > 0f
                ? pressedColor
                : (_isHovered ? hoverColor : normalColor);

            if (targetBackground != null)
            {
                targetBackground.color = Color.Lerp(targetBackground.color, targetBg, Time.unscaledDeltaTime * transitionSpeed);
            }

            if (accentBorder != null)
            {
                Color targetBorder = _isHovered ? hoverBorderColor : normalBorderColor;
                accentBorder.color = Color.Lerp(accentBorder.color, targetBorder, Time.unscaledDeltaTime * transitionSpeed);
            }
        }

        /// <summary>
        /// Dipanggil oleh ReticleInteractor saat titik bidik masuk atau keluar dari area tombol.
        /// </summary>
        public void SetHovered(bool hovered)
        {
            if (_isHovered == hovered)
            {
                return;
            }

            _isHovered = hovered;
            if (_isHovered)
            {
                OnHoverEntered?.Invoke(this);
            }
            else
            {
                OnHoverExited?.Invoke(this);
            }
        }

        /// <summary>
        /// Memicu event OnClick milik komponen Button Unity.
        /// </summary>
        public void TriggerClick()
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            if (_button == null || !_button.interactable)
            {
                return;
            }

            _pressFlashTimer = 0.12f;
            _button.onClick.Invoke();
        }

        /// <summary>
        /// Menyamakan ukuran dan titik tengah BoxCollider dengan RectTransform tombol.
        /// </summary>
        public void SyncColliderToRect()
        {
            CacheComponents();
            if (_boxCollider == null || _rectTransform == null)
            {
                return;
            }

            Rect rect = _rectTransform.rect;
            if (rect.width <= 0.01f || rect.height <= 0.01f)
            {
                return;
            }

            // IsTrigger = true agar panel melayang tidak pernah menghalangi tubuh pemain secara fisik,
            // sementara ReticleInteractor tetap membacanya lewat QueryTriggerInteraction.Collide.
            _boxCollider.isTrigger = true;
            _boxCollider.size = new Vector3(rect.width, rect.height, colliderThickness);
            _boxCollider.center = new Vector3(rect.center.x, rect.center.y, 0f);
        }

        private void CacheComponents()
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            if (_boxCollider == null)
            {
                _boxCollider = GetComponent<BoxCollider>();
            }

            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (targetBackground == null)
            {
                targetBackground = GetComponent<Image>();
            }
        }

        private void EnsureWorldUILayer()
        {
            int worldUILayer = LayerMask.NameToLayer("WorldUI");
            if (worldUILayer >= 0 && gameObject.layer != worldUILayer)
            {
                gameObject.layer = worldUILayer;
            }
        }

        private void ApplyVisualImmediate(bool hovered)
        {
            if (targetBackground != null)
            {
                targetBackground.color = hovered ? hoverColor : normalColor;
            }

            if (accentBorder != null)
            {
                accentBorder.color = hovered ? hoverBorderColor : normalBorderColor;
            }
        }
    }
}

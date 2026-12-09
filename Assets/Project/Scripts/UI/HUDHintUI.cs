using UnityEngine;
using UnityEngine.UI;
using Rofurly.Core;

namespace Rofurly.UI
{
    /// <summary>
    /// Mengatur tampilan HUD 2D di layar:
    /// - Titik bidik (reticle) tepat di tengah layar yang berubah warna/ukuran saat membidik objek interaktif.
    /// - Teks petunjuk singkat di bagian bawah layar sesuai konteks (menu melayang, jalan di kamar, atau edit furnitur).
    /// </summary>
    public class HUDHintUI : MonoBehaviour
    {
        [Header("Komponen Reticle")]
        [Tooltip("Komponen Image yang menjadi titik bidik di tengah layar.")]
        [SerializeField] private Image reticleImage;

        [Header("Komponen Teks Petunjuk (Opsional)")]
        [Tooltip("Objek wadah bar petunjuk di bagian bawah layar.")]
        [SerializeField] private GameObject hintContainer;

        [Tooltip("Komponen Text untuk menampilkan petunjuk kontrol singkat.")]
        [SerializeField] private Text hintText;

        [Header("Tampilan Reticle")]
        [SerializeField] private Color defaultColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color highlightColor = new Color(0.95f, 0.56f, 0.22f, 1f);
        [SerializeField] private float defaultScale = 1f;
        [SerializeField] private float highlightScale = 1.45f;

        private string _customHint;
        private string _temporaryMessage;
        private float _temporaryMessageTimer;

        private void Awake()
        {
            SetReticleHighlighted(false);
        }

        private void OnEnable()
        {
            if (AppManager.Instance != null)
            {
                AppManager.Instance.OnStateChanged += HandleStateChanged;
            }

            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.OnActiveMenuChanged += HandleActiveMenuChanged;
            }
        }

        private void Start()
        {
            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.OnActiveMenuChanged -= HandleActiveMenuChanged;
                WorldSpaceMenuController.Instance.OnActiveMenuChanged += HandleActiveMenuChanged;
            }

            if (AppManager.Instance != null)
            {
                // Pastikan terdaftar jika OnEnable berjalan sebelum AppManager.Awake().
                AppManager.Instance.OnStateChanged -= HandleStateChanged;
                AppManager.Instance.OnStateChanged += HandleStateChanged;
                RefreshHintDisplay(AppManager.Instance.CurrentState);
            }
            else
            {
                RefreshHintDisplay(AppState.Explore);
            }
        }

        private void OnDisable()
        {
            if (AppManager.Instance != null)
            {
                AppManager.Instance.OnStateChanged -= HandleStateChanged;
            }

            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.OnActiveMenuChanged -= HandleActiveMenuChanged;
            }
        }

        private void HandleActiveMenuChanged(WorldMenuType activeMenu)
        {
            RefreshCurrentStateDisplay();
        }

        private void Update()
        {
            if (_temporaryMessageTimer > 0f)
            {
                _temporaryMessageTimer -= Time.unscaledDeltaTime;
                if (_temporaryMessageTimer <= 0f)
                {
                    _temporaryMessageTimer = 0f;
                    _temporaryMessage = null;
                    RefreshCurrentStateDisplay();
                }
            }
        }

        private void HandleStateChanged(AppState newState)
        {
            _customHint = null;
            if (newState == AppState.Placing || newState == AppState.RoomSelection)
            {
                _temporaryMessage = null;
                _temporaryMessageTimer = 0f;
            }
            RefreshHintDisplay(newState);
        }

        /// <summary>
        /// Mengubah warna dan ukuran reticle untuk menandai apakah sedang membidik objek interaktif.
        /// </summary>
        public void SetReticleHighlighted(bool isHighlighted)
        {
            if (reticleImage == null)
            {
                return;
            }

            reticleImage.color = isHighlighted ? highlightColor : defaultColor;
            float scale = isHighlighted ? highlightScale : defaultScale;
            reticleImage.rectTransform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Menampilkan atau menyembunyikan reticle jika diperlukan.
        /// </summary>
        public void SetReticleVisible(bool visible)
        {
            if (reticleImage != null)
            {
                reticleImage.enabled = visible;
            }
        }

        /// <summary>
        /// Menampilkan teks petunjuk khusus (misalnya saat reticle sedang menunjuk tombol UI atau furnitur).
        /// Kirim null/string kosong untuk kembali ke petunjuk default state saat ini.
        /// </summary>
        public void SetHint(string message)
        {
            _customHint = message;
            RefreshCurrentStateDisplay();
        }

        /// <summary>
        /// Menghapus petunjuk khusus dan kembali ke petunjuk bawaan state aktif.
        /// </summary>
        public void ClearHint()
        {
            SetHint(null);
        }

        /// <summary>
        /// Menampilkan pesan umpan balik singkat (notifikasi sementara) di HUD bawah selama beberapa detik,
        /// misalnya saat furnitur diputar, disimpan ke Inventory, dihapus, atau ruangan di-reset.
        /// </summary>
        public void ShowTemporaryMessage(string message, float durationSeconds = 2.0f)
        {
            if (string.IsNullOrEmpty(message))
            {
                ClearTemporaryMessage();
                return;
            }

            _temporaryMessage = message;
            _temporaryMessageTimer = Mathf.Max(0.25f, durationSeconds);
            RefreshCurrentStateDisplay();
        }

        /// <summary>
        /// Menghapus pesan umpan balik sementara lebih awal.
        /// </summary>
        public void ClearTemporaryMessage()
        {
            _temporaryMessage = null;
            _temporaryMessageTimer = 0f;
            RefreshCurrentStateDisplay();
        }

        private void RefreshCurrentStateDisplay()
        {
            AppState currentState = AppManager.Instance != null
                ? AppManager.Instance.CurrentState
                : AppState.Explore;

            RefreshHintDisplay(currentState);
        }

        private void RefreshHintDisplay(AppState state)
        {
            if (hintText == null)
            {
                return;
            }

            string finalMessage;
            if (!string.IsNullOrEmpty(_temporaryMessage) && _temporaryMessageTimer > 0f)
            {
                finalMessage = _temporaryMessage;
            }
            else if (!string.IsNullOrEmpty(_customHint))
            {
                finalMessage = _customHint;
            }
            else
            {
                finalMessage = GetDefaultHintForState(state);
            }

            bool hasMessage = !string.IsNullOrEmpty(finalMessage);
            if (hintContainer != null)
            {
                hintContainer.SetActive(hasMessage);
            }

            hintText.text = finalMessage;
        }

        private static string GetDefaultHintForState(AppState state)
        {
            switch (state)
            {
                case AppState.RoomSelection:
                    return "[Mouse] Arahkan titik bidik ke panel menu   |   [Klik Kiri] Pilih ukuran kamar";
                case AppState.Explore:
                    return "[WASD] Jalan   |   [E] Inventory   |   [Q / Esc] Pause   |   [Klik Kiri] Edit furnitur";
                case AppState.MenuOpen:
                    if (WorldSpaceMenuController.Instance != null &&
                        WorldSpaceMenuController.Instance.ActiveMenu == WorldMenuType.Pause)
                    {
                        return "[Klik Kiri] Pilih   |   [Q / Esc] Lanjut";
                    }
                    return "[Klik Kiri] Pilih   |   [E / Esc] Tutup Menu";
                case AppState.Placing:
                    return "[R] Putar 90°   |   [Klik Kiri] Taruh   |   [Klik Kanan] Batal";
                default:
                    return string.Empty;
            }
        }
    }
}

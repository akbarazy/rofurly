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
        }

        private void Start()
        {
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
        }

        private void HandleStateChanged(AppState newState)
        {
            _customHint = null;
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
            AppState currentState = AppManager.Instance != null
                ? AppManager.Instance.CurrentState
                : AppState.Explore;

            RefreshHintDisplay(currentState);
        }

        /// <summary>
        /// Menghapus petunjuk khusus dan kembali ke petunjuk bawaan state aktif.
        /// </summary>
        public void ClearHint()
        {
            SetHint(null);
        }

        private void RefreshHintDisplay(AppState state)
        {
            if (hintText == null)
            {
                return;
            }

            string finalMessage = !string.IsNullOrEmpty(_customHint)
                ? _customHint
                : GetDefaultHintForState(state);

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
                    return "[WASD] Jalan   |   [Mouse] Lihat Sekitar   |   [M] Kembali ke Pilihan Kamar";
                case AppState.MenuOpen:
                    return "[Mouse] Arahkan titik bidik ke tombol   |   [Klik Kiri] Pilih";
                case AppState.Placing:
                    return "[R] Putar 90°   |   [Klik Kiri] Taruh   |   [Klik Kanan] Batal";
                default:
                    return string.Empty;
            }
        }
    }
}

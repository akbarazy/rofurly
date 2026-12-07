using UnityEngine;
using UnityEngine.UI;

namespace Rofurly.UI
{
    /// <summary>
    /// Mengatur tampilan HUD 2D di layar: titik bidik (reticle) tepat di tengah layar.
    /// Pada tahap selanjutnya, skrip ini juga akan menampilkan perubahan warna reticle
    /// dan petunjuk tombol shortcut saat membidik menu atau furnitur.
    /// </summary>
    public class HUDHintUI : MonoBehaviour
    {
        [Header("Komponen Reticle")]
        [Tooltip("Komponen Image yang menjadi titik bidik di tengah layar.")]
        [SerializeField] private Image reticleImage;

        [Header("Tampilan Reticle")]
        [SerializeField] private Color defaultColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color highlightColor = new Color(0.25f, 0.9f, 0.55f, 1f);
        [SerializeField] private float defaultScale = 1f;
        [SerializeField] private float highlightScale = 1.4f;

        private void Awake()
        {
            SetReticleHighlighted(false);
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
    }
}

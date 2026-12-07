using UnityEngine;
using Rofurly.Core;
using Rofurly.UI;

namespace Rofurly.Player
{
    /// <summary>
    /// Menembakkan sinar tak terlihat (Raycast) tepat dari tengah kamera (titik bidik / reticle).
    /// - Di mode RoomSelection & MenuOpen: mendeteksi dan mengklik tombol pada panel World Space UI (layer WorldUI).
    /// - Di mode Explore (Tahap 5): akan dikembangkan untuk mendeteksi furnitur terpasang (E/R/Q/X).
    /// Dipasang pada objek Main Camera (child dari Player).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ReticleInteractor : MonoBehaviour
    {
        [Header("Pengaturan Raycast World UI")]
        [Tooltip("Layer yang dipakai oleh panel dan tombol 3D melayang (wajib layer 'WorldUI').")]
        [SerializeField] private LayerMask worldUILayerMask;

        [Tooltip("Jarak maksimal titik bidik bisa mengklik panel menu 3D melayang (dalam meter).")]
        [SerializeField] private float worldUIInteractDistance = 10f;

        [Header("Referensi HUD")]
        [Tooltip("Komponen HUDHintUI pada ScreenHUD untuk mengubah warna reticle dan teks bantuan.")]
        [SerializeField] private HUDHintUI hudHintUI;

        private Camera _camera;
        private WorldUIButton _currentHoveredButton;
        private bool _hasActiveHover;

        /// <summary>Tombol World Space UI yang saat ini sedang dibidik oleh reticle.</summary>
        public WorldUIButton CurrentHoveredButton => _currentHoveredButton;

        private void Awake()
        {
            _camera = GetComponent<Camera>();

            if (worldUILayerMask.value == 0)
            {
                int worldUILayer = LayerMask.NameToLayer("WorldUI");
                if (worldUILayer >= 0)
                {
                    worldUILayerMask = 1 << worldUILayer;
                }
            }

            if (hudHintUI == null)
            {
                hudHintUI = FindObjectOfType<HUDHintUI>();
            }
        }

        private void OnDisable()
        {
            ClearCurrentHover();
        }

        private void Update()
        {
            if (_camera == null)
            {
                return;
            }

            AppState currentState = AppManager.Instance != null
                ? AppManager.Instance.CurrentState
                : AppState.Explore;

            if (currentState == AppState.RoomSelection || currentState == AppState.MenuOpen)
            {
                HandleWorldUIInteraction();
            }
            else
            {
                ClearCurrentHover();
            }
        }

        private void HandleWorldUIInteraction()
        {
            // Tembakkan ray tepat dari titik tengah layar (0.5, 0.5).
            Ray centerRay = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            WorldUIButton hitButton = null;

            if (Physics.Raycast(
                centerRay,
                out RaycastHit hit,
                worldUIInteractDistance,
                worldUILayerMask,
                QueryTriggerInteraction.Collide))
            {
                hitButton = hit.collider.GetComponentInParent<WorldUIButton>();
            }

            if (hitButton != _currentHoveredButton || (_hasActiveHover && hitButton == null))
            {
                if (_currentHoveredButton != null)
                {
                    _currentHoveredButton.SetHovered(false);
                }

                _currentHoveredButton = hitButton;
                _hasActiveHover = _currentHoveredButton != null;

                if (_currentHoveredButton != null)
                {
                    _currentHoveredButton.SetHovered(true);
                }

                UpdateReticleFeedback();
            }

            // Klik Kiri mengeksekusi tombol hanya ketika kursor terkunci (bukan klik pertama saat fokus ulang layar).
            bool canClick = Cursor.lockState == CursorLockMode.Locked &&
                            (AppManager.Instance == null || !AppManager.Instance.JustRelockedCursorThisFrame);

            if (canClick && _currentHoveredButton != null && Input.GetMouseButtonDown(0))
            {
                WorldUIButton clickedButton = _currentHoveredButton;
                clickedButton.TriggerClick();
            }
        }

        private void ClearCurrentHover()
        {
            if (_currentHoveredButton != null || _hasActiveHover)
            {
                if (_currentHoveredButton != null)
                {
                    _currentHoveredButton.SetHovered(false);
                }

                _currentHoveredButton = null;
                _hasActiveHover = false;
                UpdateReticleFeedback();
            }
        }

        private void UpdateReticleFeedback()
        {
            if (hudHintUI == null)
            {
                return;
            }

            bool isTargetingButton = _currentHoveredButton != null;
            hudHintUI.SetReticleHighlighted(isTargetingButton);

            if (isTargetingButton && !string.IsNullOrEmpty(_currentHoveredButton.HoverHint))
            {
                hudHintUI.SetHint(_currentHoveredButton.HoverHint);
            }
            else if (AppManager.Instance == null || AppManager.Instance.CurrentState != AppState.Placing)
            {
                hudHintUI.ClearHint();
            }
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            if (_camera == null)
            {
                return;
            }

            // Visualisasi garis Raycast di jendela Scene agar mudah dipelajari saat Play Mode.
            Gizmos.color = _currentHoveredButton != null ? Color.green : Color.cyan;
            Ray ray = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Gizmos.DrawRay(ray.origin, ray.direction * 4f);
        }
    }
}

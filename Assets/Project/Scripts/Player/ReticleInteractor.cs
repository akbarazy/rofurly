using UnityEngine;
using Rofurly.Core;
using Rofurly.Furniture;
using Rofurly.Placement;
using Rofurly.UI;

namespace Rofurly.Player
{
    /// <summary>
    /// Menembakkan sinar tak terlihat (Raycast) tepat dari tengah kamera (titik bidik / reticle).
    /// - Di mode RoomSelection & MenuOpen: mendeteksi dan mengklik tombol pada panel World Space UI (layer WorldUI).
    /// - Di mode Explore (Tahap 5): mendeteksi furnitur terpasang (layer Furniture), memberi sorotan visual,
    ///   dan mengangkat furnitur kembali menjadi Ghost Preview saat Klik Kiri (lalu R/E/Q/Klik Kanan aktif di Ghost Preview).
    /// Dipasang pada objek Main Camera (child dari Player).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ReticleInteractor : MonoBehaviour
    {
        public static ReticleInteractor Instance { get; private set; }

        [Header("Pengaturan Raycast World UI")]
        [Tooltip("Layer yang dipakai oleh panel dan tombol 3D melayang (wajib layer 'WorldUI').")]
        [SerializeField] private LayerMask worldUILayerMask;

        [Tooltip("Jarak maksimal titik bidik bisa mengklik panel menu 3D melayang (dalam meter).")]
        [SerializeField] private float worldUIInteractDistance = 10f;

        [Header("Pengaturan Raycast Edit Furnitur (Tahap 5)")]
        [Tooltip("Layer furnitur terpasang yang bisa dibidik untuk diangkat/diedit (wajib layer 'Furniture').")]
        [SerializeField] private LayerMask furnitureLayerMask;

        [Tooltip("Layer dinding penghalang agar pemain tidak bisa membidik furnitur menembus tembok (layer 'Wall').")]
        [SerializeField] private LayerMask wallLayerMask;

        [Tooltip("Jarak maksimal titik bidik untuk memilih furnitur terpasang di dalam kamar (meter).")]
        [SerializeField] private float furnitureInteractDistance = 5.0f;

        [Header("Referensi Sistem")]
        [Tooltip("Komponen HUDHintUI pada ScreenHUD untuk mengubah warna reticle dan teks bantuan.")]
        [SerializeField] private HUDHintUI hudHintUI;

        [Tooltip("Komponen PlacementController pada Managers untuk mengangkat furnitur ke Ghost Preview.")]
        [SerializeField] private PlacementController placementController;

        private Camera _camera;
        private WorldUIButton _currentHoveredButton;
        private bool _hasActiveButtonHover;

        private PlacedFurniture _currentTargetedFurniture;
        private bool _hasActiveFurnitureTarget;

        /// <summary>Tombol World Space UI yang saat ini sedang dibidik oleh reticle.</summary>
        public WorldUIButton CurrentHoveredButton => _currentHoveredButton;

        /// <summary>Furnitur terpasang yang saat ini sedang dibidik oleh reticle di mode Explore.</summary>
        public PlacedFurniture CurrentTargetedFurniture => _currentTargetedFurniture;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[ReticleInteractor] Ditemukan lebih dari satu ReticleInteractor di scene.", this);
            }
            else
            {
                Instance = this;
            }

            _camera = GetComponent<Camera>();
            ResolveDefaultMasksAndReferences();
        }

        private void OnDisable()
        {
            ClearCurrentHover();
            ClearCurrentFurnitureTarget(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            worldUIInteractDistance = Mathf.Max(1f, worldUIInteractDistance);
            furnitureInteractDistance = Mathf.Max(1f, furnitureInteractDistance);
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
                ClearCurrentFurnitureTarget(false);
                HandleWorldUIInteraction();
            }
            else if (currentState == AppState.Explore)
            {
                ClearCurrentHover();
                HandleFurnitureExploreInteraction();
            }
            else
            {
                ClearCurrentHover();
                ClearCurrentFurnitureTarget(false);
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

            if (hitButton != _currentHoveredButton || (_hasActiveButtonHover && hitButton == null))
            {
                if (_currentHoveredButton != null)
                {
                    _currentHoveredButton.SetHovered(false);
                }

                _currentHoveredButton = hitButton;
                _hasActiveButtonHover = _currentHoveredButton != null;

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

        private void HandleFurnitureExploreInteraction()
        {
            PlacedFurniture hitFurniture = RaycastPlacedFurniture();

            if (hitFurniture != _currentTargetedFurniture || (_hasActiveFurnitureTarget && hitFurniture == null))
            {
                if (_currentTargetedFurniture != null)
                {
                    _currentTargetedFurniture.SetHighlighted(false);
                }

                _currentTargetedFurniture = hitFurniture;
                _hasActiveFurnitureTarget = _currentTargetedFurniture != null;

                if (_currentTargetedFurniture != null)
                {
                    _currentTargetedFurniture.SetHighlighted(true);
                }

                UpdateReticleFeedback();
            }

            if (_currentTargetedFurniture == null)
            {
                return;
            }

            // Cegah klik penempatan barang di frame yang sama langsung mengangkat kembali barang tersebut.
            PlacementController controller = placementController != null
                ? placementController
                : PlacementController.Instance;

            if (controller != null && controller.LastHandledActionFrame == Time.frameCount)
            {
                return;
            }

            // Klik Kiri pada furnitur terpasang mengangkatnya menjadi Ghost Preview (mode Edit/Relokasi).
            bool canClick = Cursor.lockState == CursorLockMode.Locked &&
                            (AppManager.Instance == null || !AppManager.Instance.JustRelockedCursorThisFrame);

            if (canClick && Input.GetMouseButtonDown(0))
            {
                PickupFurnitureForEdit(_currentTargetedFurniture, controller);
            }
        }

        private PlacedFurniture RaycastPlacedFurniture()
        {
            if (_camera == null || furnitureLayerMask.value == 0)
            {
                return null;
            }

            Ray centerRay = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int queryMask = furnitureLayerMask.value | wallLayerMask.value;

            if (Physics.Raycast(
                centerRay,
                out RaycastHit hit,
                furnitureInteractDistance,
                queryMask,
                QueryTriggerInteraction.Ignore))
            {
                int hitLayerBit = 1 << hit.collider.gameObject.layer;
                if ((furnitureLayerMask.value & hitLayerBit) != 0)
                {
                    return hit.collider.GetComponentInParent<PlacedFurniture>();
                }
            }

            return null;
        }

        private void PickupFurnitureForEdit(PlacedFurniture target, PlacementController controller)
        {
            if (target == null)
            {
                return;
            }

            if (controller == null)
            {
                Debug.LogError("[ReticleInteractor] PlacementController tidak ditemukan untuk mengangkat furnitur!", this);
                return;
            }

            ClearCurrentFurnitureTarget(false);
            controller.BeginRelocation(target);
        }

        private void ClearCurrentHover()
        {
            if (_currentHoveredButton != null || _hasActiveButtonHover)
            {
                if (_currentHoveredButton != null)
                {
                    _currentHoveredButton.SetHovered(false);
                }

                _currentHoveredButton = null;
                _hasActiveButtonHover = false;
                UpdateReticleFeedback();
            }
        }

        private void ClearCurrentFurnitureTarget(bool updateHudFeedback)
        {
            if (_currentTargetedFurniture != null || _hasActiveFurnitureTarget)
            {
                if (_currentTargetedFurniture != null)
                {
                    _currentTargetedFurniture.SetHighlighted(false);
                }

                _currentTargetedFurniture = null;
                _hasActiveFurnitureTarget = false;

                if (updateHudFeedback)
                {
                    UpdateReticleFeedback();
                }
                else if (hudHintUI != null && _currentHoveredButton == null)
                {
                    hudHintUI.SetReticleHighlighted(false);
                }
            }
        }

        private void UpdateReticleFeedback()
        {
            if (hudHintUI == null)
            {
                return;
            }

            bool isTargetingButton = _currentHoveredButton != null;
            bool isTargetingFurniture = _currentTargetedFurniture != null;
            hudHintUI.SetReticleHighlighted(isTargetingButton || isTargetingFurniture);

            if (isTargetingButton)
            {
                if (!string.IsNullOrEmpty(_currentHoveredButton.HoverHint))
                {
                    hudHintUI.SetHint(_currentHoveredButton.HoverHint);
                }
                else
                {
                    hudHintUI.ClearHint();
                }
            }
            else if (isTargetingFurniture)
            {
                string furnitureName = GetFurnitureDisplayName(_currentTargetedFurniture);
                hudHintUI.SetHint($"[{furnitureName}]   [Klik Kiri] Angkat & Edit Furnitur");
            }
            else if (AppManager.Instance == null || AppManager.Instance.CurrentState != AppState.Placing)
            {
                hudHintUI.ClearHint();
            }
        }

        private void ResolveDefaultMasksAndReferences()
        {
            if (worldUILayerMask.value == 0)
            {
                int worldUILayer = LayerMask.NameToLayer("WorldUI");
                if (worldUILayer >= 0)
                {
                    worldUILayerMask = 1 << worldUILayer;
                }
            }

            if (furnitureLayerMask.value == 0)
            {
                int furnitureLayer = LayerMask.NameToLayer("Furniture");
                if (furnitureLayer >= 0)
                {
                    furnitureLayerMask = 1 << furnitureLayer;
                }
            }

            if (wallLayerMask.value == 0)
            {
                int wallLayer = LayerMask.NameToLayer("Wall");
                if (wallLayer >= 0)
                {
                    wallLayerMask = 1 << wallLayer;
                }
            }

            if (hudHintUI == null)
            {
                hudHintUI = FindObjectOfType<HUDHintUI>();
            }

            if (placementController == null)
            {
                placementController = FindObjectOfType<PlacementController>();
            }
        }

        private static string GetFurnitureDisplayName(PlacedFurniture furniture)
        {
            if (furniture == null)
            {
                return "Furnitur";
            }

            if (furniture.Data != null && !string.IsNullOrEmpty(furniture.Data.DisplayName))
            {
                return furniture.Data.DisplayName;
            }

            return furniture.gameObject.name;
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
            bool hasTarget = _currentHoveredButton != null || _currentTargetedFurniture != null;
            Gizmos.color = hasTarget ? Color.green : Color.cyan;
            Ray ray = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Gizmos.DrawRay(ray.origin, ray.direction * 4f);
        }
    }
}

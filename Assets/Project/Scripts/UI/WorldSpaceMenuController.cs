using System;
using UnityEngine;
using Rofurly.Core;
using Rofurly.Placement;
using Rofurly.Room;

namespace Rofurly.UI
{
    /// <summary>
    /// Jenis panel World Space UI yang dapat dibuka oleh pemain di dalam kamar.
    /// </summary>
    public enum WorldMenuType
    {
        None,
        Catalog,
        Inventory,
        Pause
    }

    /// <summary>
    /// Mengelola buka/tutup panel 3D melayang (Katalog, Inventory, dan nantinya Pause di Tahap 5)
    /// serta menempatkannya otomatis melayang tepat di depan pandangan pemain (~1.35 m)
    /// dengan perlindungan anti-tembus dinding untuk ruangan kecil seperti 3x3 m.
    /// Dipasang pada objek WorldMenus di MainScene.unity.
    /// </summary>
    public class WorldSpaceMenuController : MonoBehaviour
    {
        public static WorldSpaceMenuController Instance { get; private set; }

        [Header("Referensi Panel 3D Melayang")]
        [Tooltip("Root objek panel CatalogCanvas (World Space UI).")]
        [SerializeField] private GameObject catalogPanel;

        [Tooltip("Root objek panel InventoryCanvas (World Space UI).")]
        [SerializeField] private GameObject inventoryPanel;

        [Tooltip("Opsional (Tahap 5): Root objek panel PauseCanvas.")]
        [SerializeField] private GameObject pausePanel;

        [Header("Referensi Kamera & Penempatan Melayang")]
        [Tooltip("Main Camera milik Player untuk menghitung posisi melayang di depan pandangan.")]
        [SerializeField] private Transform playerCamera;

        [Tooltip("Jarak ideal panel melayang di depan mata pemain (meter).")]
        [SerializeField] private float menuDistance = 1.35f;

        [Tooltip("Jarak minimal jika pemain berdiri sangat dekat dengan dinding (meter).")]
        [SerializeField] private float minMenuDistance = 0.72f;

        [Tooltip("Jarak aman tambahan dari dinding agar panel tidak menembus tembok (meter).")]
        [SerializeField] private float wallClearance = 0.16f;

        [Tooltip("Offset vertikal terhadap tinggi mata kamera (sedikit ke bawah terasa paling nyaman).")]
        [SerializeField] private float verticalOffset = -0.04f;

        [Tooltip("Aktifkan jika scene memakai URP Overlay Camera (WorldUICamera) agar menu tidak pernah terpotong dinding.")]
        [SerializeField] private bool useOverlayCameraRendering = true;

        [Tooltip("Layer penghalang (Wall) — hanya dipakai jika useOverlayCameraRendering dimatikan.")]
        [SerializeField] private LayerMask wallObstructionMask;

        [Header("Tombol Pintas Keyboard")]
        [Tooltip("Tombol buka/tutup Menu Inventory saat tidak membawa Ghost Preview (default: E).")]
        [SerializeField] private KeyCode inventoryToggleKey = KeyCode.E;

        [Tooltip("Tombol utama buka/tutup Menu Pause (atau menutup menu yang sedang terbuka). Default: Escape.")]
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

        [Tooltip("Tombol alternatif buka/tutup Menu Pause saat tidak membawa Ghost Preview (default: Q).")]
        [SerializeField] private KeyCode alternatePauseKey = KeyCode.Q;

        /// <summary>Panel menu yang sedang aktif terbuka saat ini.</summary>
        public WorldMenuType ActiveMenu { get; private set; } = WorldMenuType.None;

        /// <summary>True jika ada panel 3D melayang yang sedang terbuka.</summary>
        public bool IsAnyMenuOpen => ActiveMenu != WorldMenuType.None;

        /// <summary>Dipicu setiap kali panel aktif berubah (termasuk saat semua menu ditutup).</summary>
        public event Action<WorldMenuType> OnActiveMenuChanged;

        private bool _hasAnchorPose;
        private Vector3 _anchorPosition;
        private Quaternion _anchorRotation = Quaternion.identity;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (playerCamera == null && Camera.main != null)
            {
                playerCamera = Camera.main.transform;
            }

            if (wallObstructionMask.value == 0)
            {
                int wallLayer = LayerMask.NameToLayer("Wall");
                if (wallLayer >= 0)
                {
                    wallObstructionMask = 1 << wallLayer;
                }
            }

            SetPanelVisibility(WorldMenuType.None);
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            if (playerCamera == null && Camera.main != null)
            {
                playerCamera = Camera.main.transform;
            }

            SubscribeEvents();
            SetPanelVisibility(WorldMenuType.None);
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (AppManager.Instance == null)
            {
                return;
            }

            AppState state = AppManager.Instance.CurrentState;

            // Menu 3D melayang (Inventory, Katalog, Pause) hanya boleh dibuka saat TIDAK sedang membawa Ghost Preview (Explore / MenuOpen).
            if (state != AppState.Explore && state != AppState.MenuOpen)
            {
                return;
            }

            // Cegah tombol E (Simpan ke Inventory) atau Q (Hapus Permanen) yang baru selesai dipakai di mode Ghost Preview
            // langsung memicu buka Inventory atau Pause di frame yang sama.
            if (PlacementController.Instance != null && PlacementController.Instance.LastHandledActionFrame == Time.frameCount)
            {
                return;
            }

            // 1. Tombol Esc: tutup menu aktif (jika sedang MenuOpen) atau buka Menu Pause (jika Explore).
            if (pauseKey != KeyCode.None && Input.GetKeyDown(pauseKey))
            {
                if (state == AppState.MenuOpen)
                {
                    CloseAllMenus();
                }
                else
                {
                    OpenPause();
                }

                return;
            }

            // 2. Tombol Q: buka Menu Pause saat Explore, atau tutup Menu Pause saat Pause sedang terbuka.
            if (alternatePauseKey != KeyCode.None && Input.GetKeyDown(alternatePauseKey))
            {
                if (state == AppState.Explore)
                {
                    OpenPause();
                }
                else if (ActiveMenu == WorldMenuType.Pause)
                {
                    CloseAllMenus();
                }

                return;
            }

            // 3. Tombol E: buka Menu Inventory saat Explore, atau tutup Katalog/Inventory saat sedang terbuka.
            if (inventoryToggleKey != KeyCode.None && Input.GetKeyDown(inventoryToggleKey))
            {
                if (state == AppState.Explore)
                {
                    OpenInventory();
                }
                else if (ActiveMenu == WorldMenuType.Catalog || ActiveMenu == WorldMenuType.Inventory)
                {
                    CloseAllMenus();
                }
            }
        }

        /// <summary>Membuka Menu Katalog (atau menutupnya jika Katalog sedang terbuka).</summary>
        public void ToggleCatalog() => ToggleMenu(WorldMenuType.Catalog);

        /// <summary>Membuka Menu Inventory (atau menutupnya jika Inventory sedang terbuka).</summary>
        public void ToggleInventory() => ToggleMenu(WorldMenuType.Inventory);

        /// <summary>Membuka Menu Pause (atau menutupnya jika Pause sedang terbuka).</summary>
        public void TogglePause() => ToggleMenu(WorldMenuType.Pause);

        /// <summary>Membuka langsung Menu Katalog.</summary>
        public void OpenCatalog() => OpenMenu(WorldMenuType.Catalog);

        /// <summary>Membuka langsung Menu Inventory.</summary>
        public void OpenInventory() => OpenMenu(WorldMenuType.Inventory);

        /// <summary>Membuka langsung Menu Pause.</summary>
        public void OpenPause() => OpenMenu(WorldMenuType.Pause);

        /// <summary>
        /// Membuka menu pilihan jika belum terbuka, atau menutupnya jika menu yang sama sedang aktif.
        /// </summary>
        public void ToggleMenu(WorldMenuType menuType)
        {
            if (menuType == WorldMenuType.None)
            {
                CloseAllMenus();
                return;
            }

            if (ActiveMenu == menuType)
            {
                CloseAllMenus();
            }
            else
            {
                OpenMenu(menuType);
            }
        }

        /// <summary>
        /// Membuka panel 3D melayang tertentu di depan pandangan pemain dan memindahkan state ke MenuOpen.
        /// </summary>
        public void OpenMenu(WorldMenuType menuType)
        {
            if (menuType == WorldMenuType.None)
            {
                CloseAllMenus();
                return;
            }

            // Kunci penuh: jangan pernah izinkan menu 3D apa pun terbuka saat sedang membawa furnitur (Placing)
            // atau saat masih berada di Layar Awal (RoomSelection).
            if (AppManager.Instance != null &&
                AppManager.Instance.CurrentState != AppState.Explore &&
                AppManager.Instance.CurrentState != AppState.MenuOpen)
            {
                return;
            }

            GameObject targetPanel = GetPanelObject(menuType);
            if (targetPanel == null)
            {
                Debug.LogWarning($"[WorldSpaceMenuController] Panel untuk '{menuType}' belum dipasang di Inspector!", this);
                return;
            }

            // Jika baru membuka menu dari mode Explore, hitung posisi melayang tepat di depan kamera.
            // Jika sedang berpindah antar tab (mis. Katalog -> Inventory), pertahankan posisi panel agar mulus.
            if (!IsAnyMenuOpen || !_hasAnchorPose)
            {
                ComputeMenuPoseInFrontOfCamera(out _anchorPosition, out _anchorRotation);
                _hasAnchorPose = true;
            }

            ActiveMenu = menuType;
            ApplyAnchorPoseToPanel(targetPanel);
            SetPanelVisibility(menuType);

            if (AppManager.Instance != null && AppManager.Instance.CurrentState != AppState.MenuOpen)
            {
                AppManager.Instance.SetState(AppState.MenuOpen);
            }

            // Sinkronkan transform dan collider agar tombol langsung bisa dibidik reticle di frame yang sama.
            Canvas.ForceUpdateCanvases();
            SyncWorldButtonsInPanel(targetPanel);
            Physics.SyncTransforms();

            OnActiveMenuChanged?.Invoke(ActiveMenu);
        }

        /// <summary>
        /// Menutup seluruh panel 3D melayang dan mengembalikan pemain ke mode Explore (jika sebelumnya MenuOpen).
        /// </summary>
        public void CloseAllMenus(bool returnToExploreState = true)
        {
            bool wasOpen = IsAnyMenuOpen;
            ActiveMenu = WorldMenuType.None;
            _hasAnchorPose = false;
            SetPanelVisibility(WorldMenuType.None);

            if (returnToExploreState &&
                AppManager.Instance != null &&
                AppManager.Instance.CurrentState == AppState.MenuOpen)
            {
                AppManager.Instance.SetState(AppState.Explore);
            }

            if (wasOpen)
            {
                OnActiveMenuChanged?.Invoke(ActiveMenu);
            }
        }

        private void ComputeMenuPoseInFrontOfCamera(out Vector3 position, out Quaternion rotation)
        {
            if (playerCamera == null && Camera.main != null)
            {
                playerCamera = Camera.main.transform;
            }

            if (playerCamera == null)
            {
                position = new Vector3(0f, 1.6f, menuDistance);
                rotation = Quaternion.identity;
                return;
            }

            // Proyeksikan arah pandangan kamera ke bidang datar (XZ) agar panel selalu berdiri tegak rapi.
            Vector3 horizontalForward = Vector3.ProjectOnPlane(playerCamera.forward, Vector3.up);
            if (horizontalForward.sqrMagnitude < 0.001f)
            {
                horizontalForward = playerCamera.parent != null
                    ? Vector3.ProjectOnPlane(playerCamera.parent.forward, Vector3.up)
                    : Vector3.forward;
            }

            horizontalForward.Normalize();

            float finalDistance = menuDistance;

            // Jika tidak memakai Overlay Camera, tarik panel menjauh dari dinding di depan kamera.
            if (!useOverlayCameraRendering && wallObstructionMask.value != 0)
            {
                float checkDistance = menuDistance + wallClearance;
                if (Physics.Raycast(
                    playerCamera.position,
                    horizontalForward,
                    out RaycastHit wallHit,
                    checkDistance,
                    wallObstructionMask,
                    QueryTriggerInteraction.Ignore))
                {
                    finalDistance = Mathf.Clamp(wallHit.distance - wallClearance, minMenuDistance, menuDistance);
                }
            }

            position = playerCamera.position + horizontalForward * finalDistance;
            position.y = playerCamera.position.y + verticalOffset;

            // Di Unity uGUI, World Space Canvas menghadap ke pemain ketika forward (+Z) searah pandangan kamera.
            rotation = Quaternion.LookRotation(horizontalForward, Vector3.up);
        }

        private void ApplyAnchorPoseToPanel(GameObject panel)
        {
            if (panel == null)
            {
                return;
            }

            panel.transform.SetPositionAndRotation(_anchorPosition, _anchorRotation);
        }

        private void SetPanelVisibility(WorldMenuType activeType)
        {
            if (catalogPanel != null)
            {
                catalogPanel.SetActive(activeType == WorldMenuType.Catalog);
            }

            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(activeType == WorldMenuType.Inventory);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(activeType == WorldMenuType.Pause);
            }
        }

        private GameObject GetPanelObject(WorldMenuType menuType)
        {
            switch (menuType)
            {
                case WorldMenuType.Catalog:
                    return catalogPanel;
                case WorldMenuType.Inventory:
                    return inventoryPanel;
                case WorldMenuType.Pause:
                    return pausePanel;
                default:
                    return null;
            }
        }

        private static void SyncWorldButtonsInPanel(GameObject panel)
        {
            if (panel == null)
            {
                return;
            }

            WorldUIButton[] buttons = panel.GetComponentsInChildren<WorldUIButton>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].SyncColliderToRect();
            }
        }

        private void SubscribeEvents()
        {
            if (AppManager.Instance != null)
            {
                AppManager.Instance.OnStateChanged -= HandleAppStateChanged;
                AppManager.Instance.OnStateChanged += HandleAppStateChanged;
            }

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.OnReturnedToLobby -= HandleReturnedToLobby;
                RoomManager.Instance.OnReturnedToLobby += HandleReturnedToLobby;
            }
        }

        private void UnsubscribeEvents()
        {
            if (AppManager.Instance != null)
            {
                AppManager.Instance.OnStateChanged -= HandleAppStateChanged;
            }

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.OnReturnedToLobby -= HandleReturnedToLobby;
            }
        }

        private void HandleAppStateChanged(AppState newState)
        {
            if (newState != AppState.MenuOpen && IsAnyMenuOpen)
            {
                CloseAllMenus(false);
            }
        }

        private void HandleReturnedToLobby()
        {
            CloseAllMenus(false);
        }
    }
}

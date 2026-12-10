using System;
using System.Collections.Generic;
using UnityEngine;
using Rofurly.Core;
using Rofurly.Furniture;
using Rofurly.Inventory;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Placement
{
    /// <summary>
    /// Menjelaskan penyebab mengapa Ghost Preview berwarna Merah (tidak bisa ditaruh).
    /// Dipakai untuk menampilkan petunjuk yang jelas di HUD bawah layar.
    /// </summary>
    public enum PlacementInvalidReason
    {
        None,
        NoFloorHit,
        BlockedByWall,
        BlockedByFurniture,
        BlockedByDoorZone,
        BlockedByPlayer
    }

    /// <summary>
    /// Pengelola utama mode penempatan furnitur (Tahap 4) dan siap dipakai untuk
    /// memindahkan furnitur yang sudah terpasang (Tahap 5):
    /// - Mendengarkan InventoryManager.OnItemSelectedForPlacement saat tombol 'TARUH' diklik.
    /// - Menembakkan Raycast dari tengah kamera (reticle) ke layer 'Floor' untuk memindahkan Ghost Preview.
    /// - Melakukan cek tabrakan via Physics.OverlapBox terhadap layer 'Wall | Furniture | DoorZone'
    ///   (termasuk Trigger DoorClearanceZone) serta mencegah pemasangan menimpa tubuh pemain.
    /// - Mengubah warna Ghost Preview menjadi Hijau (aman) atau Merah (terhalang).
    /// - Tombol R memutar 90°, Klik Kiri memasang (jika Hijau), Klik Kanan / Esc membatalkan.
    /// Dipasang pada objek Managers di MainScene.unity.
    /// </summary>
    public class PlacementController : MonoBehaviour
    {
        public static PlacementController Instance { get; private set; }

        [Header("Referensi Scene")]
        [Tooltip("Main Camera milik Player (sumber sinar Raycast tepat dari tengah layar / reticle).")]
        [SerializeField] private Camera playerCamera;

        [Tooltip("CharacterController milik Player agar furnitur tidak bisa ditaruh tepat menimpa tubuh pemain.")]
        [SerializeField] private CharacterController playerCharacterController;

        [Tooltip("Komponen HUDHintUI pada ScreenHUD untuk menampilkan status Hijau/Merah dan tombol kontrol.")]
        [SerializeField] private HUDHintUI hudHintUI;

        [Header("Material Ghost Preview (URP Transparent)")]
        [Tooltip("Material hijau transparan saat posisi aman dipasang (Assets/Project/Art/Materials/Mat_GhostValid.mat).")]
        [SerializeField] private Material validGhostMaterial;

        [Tooltip("Material merah transparan saat posisi terhalang (Assets/Project/Art/Materials/Mat_GhostInvalid.mat).")]
        [SerializeField] private Material invalidGhostMaterial;

        [Header("Pengaturan Layer Raycast & Validasi")]
        [Tooltip("Layer target permukaan lantai (wajib centang hanya layer 'Floor').")]
        [SerializeField] private LayerMask floorLayerMask;

        [Tooltip("Layer penghalang yang membuat Ghost Preview berwarna Merah (wajib centang: 'Wall' dan 'Furniture').")]
        [SerializeField] private LayerMask obstructionLayerMask;

        [Tooltip("Jika aktif, furnitur tidak bisa dipasang di depan area bukaan pintu (DoorZone). Nonaktif sesuai ketentuan Rofurly saat ini.")]
        [SerializeField] private bool blockPlacementInDoorZone = false;

        [Tooltip("Jika aktif, furnitur tidak bisa dipasang tepat mengenai posisi berdiri pemain.")]
        [SerializeField] private bool blockPlacementOnPlayer = true;

        [Header("Pengaturan Penempatan & Rotasi")]
        [Tooltip("Jarak maksimal Raycast dari kamera ke lantai kamar (dalam meter).")]
        [SerializeField] private float maxPlacementDistance = 6.0f;

        [Tooltip("Jarak tampilan bayangan Merah saat pemain sedang tidak mengarah ke lantai (mis. melihat tembok/plafon).")]
        [SerializeField] private float fallbackPreviewDistance = 2.2f;

        [Tooltip("Besar sudut putaran setiap kali tombol R ditekan (standar 90 derajat).")]
        [SerializeField] private float rotationStepDegrees = 90f;

        [Tooltip("Toleransi kecil (meter) agar dua furnitur bisa dipasang rapat berdampingan tanpa kedip merah.")]
        [SerializeField] private float validationPadding = 0.015f;

        [Tooltip("Jika aktif, Ghost Preview otomatis mentok rapi di batas dinding kamar (tidak bisa tembus dinding).")]
        [SerializeField] private bool clampToRoomBounds = true;

        [Tooltip("Jarak tipis (meter) dari permukaan dinding saat mentok agar tetap rapi dan bebas dari kusen jendela/pintu.")]
        [SerializeField] private float wallClampMargin = 0.01f;

        [Tooltip("Tinggi maksimal titik bidik pada dinding (meter) yang masih memproyeksikan furnitur rapat ke dinding.")]
        [SerializeField] private float maxWallSlideHeight = 1.5f;

        [Tooltip("Jika aktif, Ghost Preview otomatis mentok rapi di sisi furnitur lain yang sudah terpasang (seperti saat merapat ke dinding).")]
        [SerializeField] private bool clampToOtherFurniture = true;

        [Tooltip("Jarak tipis (meter) antar furnitur saat mentok rapat agar tetap rapi dan bebas dari kedip merah.")]
        [SerializeField] private float furnitureClampMargin = 0.005f;

        [Tooltip("Opsional: 0 = gerak bebas mulus. Isi mis. 0.25 atau 0.5 jika ingin mencoba snap sejajar garis keramik 50 cm.")]
        [SerializeField] private float gridSnapSize = 0f;

        [Header("Tombol Kontrol Mode Placing")]
        [SerializeField] private KeyCode rotateKey = KeyCode.R;

        [Tooltip("Kembalikan furnitur yang sedang diangkat dari kamar ke Inventory (khusus mode edit/relokasi).")]
        [SerializeField] private KeyCode returnToInventoryKey = KeyCode.E;

        private struct LocalForbiddenRect
        {
            public float MinX;
            public float MaxX;
            public float MinZ;
            public float MaxZ;
        }

        private const float ClampBoundaryEpsilon = 0.0001f;

        // Buffer tetap untuk OverlapBoxNonAlloc & perhitungan clamp furnitur agar tidak memicu alokasi memori tiap frame.
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private readonly List<PlacedFurniture> _placedFurnitureBuffer = new List<PlacedFurniture>(16);
        private readonly List<LocalForbiddenRect> _forbiddenRectsBuffer = new List<LocalForbiddenRect>(16);
        private readonly List<float> _candidateXBuffer = new List<float>(36);
        private readonly List<float> _candidateZBuffer = new List<float>(36);

        private FurnitureData _activeData;
        private GhostPreview _ghostPreview;
        private PlacedFurniture _relocatingFurniture;
        private Vector3 _relocateOriginalPosition;
        private Quaternion _relocateOriginalRotation;

        private Vector3 _currentPosition;
        private float _currentRotationY;
        private float _lastFloorY;
        private bool _hasFloorHit;
        private bool _isValid;
        private PlacementInvalidReason _invalidReason = PlacementInvalidReason.None;
        private int _placementStartFrame = -1;
        private int _lastHandledActionFrame = -1;
        private string _lastDisplayedHint;

        // Data bantu untuk menggambar Gizmos di jendela Scene saat Play Mode.
        private Vector3 _debugRayOrigin;
        private Vector3 _debugRayEnd;
        private Vector3 _debugBoxCenter;
        private Vector3 _debugBoxSize;
        private Quaternion _debugBoxRotation = Quaternion.identity;

        private int _wallLayer = -1;
        private int _furnitureLayer = -1;
        private int _doorZoneLayer = -1;

        /// <summary>True jika pemain sedang aktif membawa Ghost Preview.</summary>
        public bool IsPlacing => _activeData != null && _ghostPreview != null;

        /// <summary>True jika mode Placing saat ini sedang memindahkan furnitur yang sudah terpasang.</summary>
        public bool IsRelocating => _relocatingFurniture != null;

        /// <summary>Nomor frame saat mode Placing terakhir kali menyelesaikan/membatalkan aksi (mencegah bentrok tombol di frame yang sama).</summary>
        public int LastHandledActionFrame => _lastHandledActionFrame;

        /// <summary>Data furnitur yang sedang dibawa dalam mode Placing.</summary>
        public FurnitureData ActiveFurnitureData => _activeData;

        /// <summary>True jika posisi Ghost Preview saat ini valid (Hijau) dan siap dipasang.</summary>
        public bool IsCurrentPositionValid => _isValid;

        /// <summary>Alasan mengapa posisi saat ini berwarna Merah (atau None jika Hijau).</summary>
        public PlacementInvalidReason CurrentInvalidReason => _invalidReason;

        /// <summary>Dipicu setelah furnitur berhasil dipasang atau selesai dipindahkan.</summary>
        public event Action<PlacedFurniture> OnFurniturePlaced;

        /// <summary>Dipicu ketika penempatan dibatalkan (Klik Kanan / Esc).</summary>
        public event Action<FurnitureData> OnPlacementCancelled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CacheLayerIndices();
            ResolveDefaultReferences();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            ResolveDefaultReferences();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            CleanupGhostObject();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            maxPlacementDistance = Mathf.Max(1.0f, maxPlacementDistance);
            fallbackPreviewDistance = Mathf.Clamp(fallbackPreviewDistance, 0.8f, maxPlacementDistance);
            rotationStepDegrees = Mathf.Clamp(rotationStepDegrees, 15f, 180f);
            validationPadding = Mathf.Clamp(validationPadding, 0f, 0.05f);
            wallClampMargin = Mathf.Clamp(wallClampMargin, 0f, 0.10f);
            maxWallSlideHeight = Mathf.Clamp(maxWallSlideHeight, 0.2f, 2.5f);
            furnitureClampMargin = Mathf.Clamp(furnitureClampMargin, 0f, 0.10f);
            gridSnapSize = Mathf.Max(0f, gridSnapSize);
        }

        private void Update()
        {
            if (!IsPlacing)
            {
                return;
            }

            if (AppManager.Instance != null && AppManager.Instance.CurrentState != AppState.Placing)
            {
                return;
            }

            // 1. Putar Ghost Preview 90 derajat setiap kali tombol R ditekan.
            if (rotateKey != KeyCode.None && Input.GetKeyDown(rotateKey))
            {
                _currentRotationY = Mathf.Repeat(_currentRotationY + rotationStepDegrees, 360f);
            }

            // 2. Hitung posisi dari Raycast lantai + cek tabrakan OverlapBox + update warna Hijau/Merah.
            UpdateGhostPoseAndValidation();

            // Abaikan klik/aksi pada frame yang sama saat tombol 'TARUH' di Inventory atau 'Klik Kiri' pada furnitur baru saja ditekan,
            // agar klik tersebut tidak langsung memasang barang di frame yang sama.
            if (Time.frameCount <= _placementStartFrame)
            {
                return;
            }

            // 3. Khusus furnitur lama yang diangkat dari kamar (Klik Kiri):
            //    [E] kembalikan ke Inventory (tombol Q khusus Pause di Explore dan tidak aktif saat Ghost Preview).
            if (_relocatingFurniture != null &&
                returnToInventoryKey != KeyCode.None &&
                Input.GetKeyDown(returnToInventoryKey))
            {
                ReturnRelocatingFurnitureToInventory();
                return;
            }

            // 4. Batal penempatan/edit dengan Klik Kanan (barang baru tetap di Inventory; barang lama kembali ke posisi semula).
            if (Input.GetMouseButtonDown(1))
            {
                _lastHandledActionFrame = Time.frameCount;
                CancelPlacement(true);
                return;
            }

            // 5. Konfirmasi pasang dengan Klik Kiri (hanya saat kursor terkunci & bukan klik fokus ulang layar).
            bool canConfirmClick = Cursor.lockState == CursorLockMode.Locked &&
                                   (AppManager.Instance == null || !AppManager.Instance.JustRelockedCursorThisFrame);

            if (canConfirmClick && Input.GetMouseButtonDown(0))
            {
                if (_isValid)
                {
                    ConfirmPlacement();
                }
                else
                {
                    Debug.Log($"[PlacementController] Tidak bisa ditaruh di posisi ini: {GetInvalidReasonLabel(_invalidReason)}");
                }
            }
        }

        /// <summary>
        /// Memulai mode Placing untuk menaruh barang baru dari Inventory.
        /// </summary>
        public bool BeginPlacement(FurnitureData data)
        {
            if (data == null || data.Prefab == null)
            {
                Debug.LogWarning("[PlacementController] FurnitureData atau Prefab kosong, penempatan dibatalkan.", this);
                return false;
            }

            if (RoomManager.Instance != null && RoomManager.Instance.CurrentRoom == null)
            {
                Debug.LogWarning("[PlacementController] Masuk ke salah satu kamar terlebih dahulu sebelum menaruh furnitur.", this);
                return false;
            }

            ResolveDefaultReferences();

            if (IsPlacing)
            {
                CancelPlacement(false);
            }

            _activeData = data;
            _relocatingFurniture = null;
            _placementStartFrame = Time.frameCount;
            _lastDisplayedHint = null;
            _lastFloorY = RoomManager.Instance != null && RoomManager.Instance.CurrentRoom != null
                ? RoomManager.Instance.CurrentRoom.transform.position.y
                : 0f;

            // Arahkan sisi depan furnitur (+Z) menghadap pemain saat pertama kali muncul (kelipatan 90°).
            float cameraYaw = playerCamera != null ? playerCamera.transform.eulerAngles.y : 0f;
            _currentRotationY = Mathf.Repeat(Mathf.Round((cameraYaw + 180f) / rotationStepDegrees) * rotationStepDegrees, 360f);

            SpawnGhostPreview(data);

            if (AppManager.Instance != null)
            {
                AppManager.Instance.SetState(AppState.Placing);
            }

            // Langsung hitung posisi & validasi di frame yang sama agar tidak muncul sekilas di (0,0,0).
            UpdateGhostPoseAndValidation();

            Debug.Log($"[PlacementController] Mode Placing aktif untuk '{data.DisplayName}'. Tekan [R] Putar, [Klik Kiri] Taruh, [Klik Kanan] Batal.");
            return true;
        }

        /// <summary>
        /// Memulai mode Placing untuk memindahkan furnitur yang sudah terpasang di kamar (digunakan Tahap 5).
        /// Jika dibatalkan, furnitur otomatis kembali ke posisi & rotasi awalnya.
        /// </summary>
        public bool BeginRelocation(PlacedFurniture existingFurniture)
        {
            if (existingFurniture == null || existingFurniture.Data == null || existingFurniture.Data.Prefab == null)
            {
                return false;
            }

            ResolveDefaultReferences();

            if (IsPlacing)
            {
                CancelPlacement(false);
            }

            _activeData = existingFurniture.Data;
            _relocatingFurniture = existingFurniture;
            _relocateOriginalPosition = existingFurniture.transform.position;
            _relocateOriginalRotation = existingFurniture.transform.rotation;
            _currentRotationY = Mathf.Repeat(existingFurniture.transform.eulerAngles.y, 360f);
            _placementStartFrame = Time.frameCount;
            _lastDisplayedHint = null;
            _lastFloorY = _relocateOriginalPosition.y;

            // Matikan sorotan & sembunyikan sementara objek asli agar collider-nya tidak memblokir pemindahannya sendiri.
            _relocatingFurniture.SetHighlighted(false);
            _relocatingFurniture.gameObject.SetActive(false);
            Physics.SyncTransforms();

            SpawnGhostPreview(_activeData);

            if (AppManager.Instance != null)
            {
                AppManager.Instance.SetState(AppState.Placing);
            }

            UpdateGhostPoseAndValidation();
            Debug.Log($"[PlacementController] Mode Edit aktif untuk '{_activeData.DisplayName}'. [R] Putar, [Klik Kiri] Taruh, [Klik Kanan] Batal, [E] Simpan ke Inventory.");
            return true;
        }

        /// <summary>
        /// Mengembalikan furnitur lama yang sedang diangkat (Ghost Preview) ke Inventory lalu menghapusnya dari kamar.
        /// </summary>
        public void ReturnRelocatingFurnitureToInventory()
        {
            if (_relocatingFurniture == null || _activeData == null)
            {
                return;
            }

            if (InventoryManager.Instance == null)
            {
                Debug.LogWarning("[PlacementController] InventoryManager tidak ditemukan untuk menyimpan furnitur!", this);
                return;
            }

            _lastHandledActionFrame = Time.frameCount;

            FurnitureData data = _activeData;
            PlacedFurniture target = _relocatingFurniture;
            string furnitureName = data.DisplayName;

            if (!InventoryManager.Instance.AddItem(data, 1))
            {
                return;
            }

            int newQty = InventoryManager.Instance.GetQuantity(data);

            _relocatingFurniture = null;
            target.transform.SetParent(null, false);
            Destroy(target.gameObject);
            CleanupGhostObject();

            _activeData = null;
            _isValid = false;
            _invalidReason = PlacementInvalidReason.None;
            _lastDisplayedHint = null;

            Physics.SyncTransforms();

            if (AppManager.Instance != null && AppManager.Instance.CurrentState == AppState.Placing)
            {
                AppManager.Instance.SetState(AppState.Explore);
            }

            if (hudHintUI != null)
            {
                hudHintUI.ShowTemporaryMessage($"{furnitureName} dikembalikan ke Inventory (Total: {newQty}).", 1.8f);
            }

            Debug.Log($"[PlacementController] '{furnitureName}' dikembalikan ke Inventory (Total: {newQty}).");
        }

        /// <summary>
        /// Mencoba memutar furnitur yang sudah terpasang di tempatnya (Tahap 5 — tombol R saat Explore).
        /// Rotasi hanya diterapkan jika posisi baru tidak menabrak dinding, furnitur lain, DoorZone, atau pemain.
        /// </summary>
        public bool TryRotatePlacedFurniture(
            PlacedFurniture furniture,
            float angleDegrees,
            out PlacementInvalidReason invalidReason)
        {
            invalidReason = PlacementInvalidReason.None;

            if (furniture == null)
            {
                return false;
            }

            ResolveDefaultReferences();
            CacheLayerIndices();

            Vector3 currentPos = furniture.transform.position;
            float nextYaw = Mathf.Repeat(furniture.transform.eulerAngles.y + angleDegrees, 360f);
            Quaternion nextRotation = Quaternion.Euler(0f, nextYaw, 0f);
            Vector3 boundsSize = Vector3.Scale(furniture.BoundsSize, AbsVector(furniture.transform.lossyScale));

            if (clampToRoomBounds && RoomManager.Instance != null && RoomManager.Instance.CurrentRoom != null)
            {
                RoomPreset room = RoomManager.Instance.CurrentRoom;
                Transform roomTransform = room.transform;
                Vector3 localPos = roomTransform.InverseTransformPoint(currentPos);
                GetProjectedHalfExtents(boundsSize, nextYaw, roomTransform, out float furnHalfX, out float furnHalfZ);

                float halfRoomX = room.InteriorDimensions.x * 0.5f;
                float halfRoomZ = room.InteriorDimensions.y * 0.5f;
                const float tolerance = 0.005f;

                if (Mathf.Abs(localPos.x) + furnHalfX > halfRoomX + tolerance ||
                    Mathf.Abs(localPos.z) + furnHalfZ > halfRoomZ + tolerance)
                {
                    invalidReason = PlacementInvalidReason.BlockedByWall;
                    return false;
                }
            }

            bool isValid = EvaluatePlacementValidity(
                currentPos,
                nextRotation,
                boundsSize,
                out invalidReason,
                furniture);

            if (!isValid)
            {
                return false;
            }

            furniture.transform.rotation = nextRotation;
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>
        /// Membatalkan mode Placing, menghapus Ghost Preview, dan menjaga barang tetap aman di Inventory.
        /// </summary>
        public void CancelPlacement(bool returnToExploreState = true)
        {
            FurnitureData cancelledData = _activeData;
            bool wasRelocating = _relocatingFurniture != null;
            bool wasPlacing = IsPlacing || wasRelocating;

            // Jika sedang memindahkan furnitur lama (Tahap 5), kembalikan ke posisi semula.
            if (_relocatingFurniture != null)
            {
                _relocatingFurniture.transform.SetPositionAndRotation(_relocateOriginalPosition, _relocateOriginalRotation);
                _relocatingFurniture.gameObject.SetActive(true);
                Physics.SyncTransforms();
                _relocatingFurniture = null;
            }

            CleanupGhostObject();
            _activeData = null;
            _isValid = false;
            _invalidReason = PlacementInvalidReason.None;
            _lastDisplayedHint = null;

            if (hudHintUI != null)
            {
                hudHintUI.ClearHint();
            }

            if (returnToExploreState &&
                AppManager.Instance != null &&
                AppManager.Instance.CurrentState == AppState.Placing)
            {
                AppManager.Instance.SetState(AppState.Explore);
            }

            if (wasPlacing && cancelledData != null)
            {
                string logDetail = wasRelocating
                    ? $"Pemindahan '{cancelledData.DisplayName}' dibatalkan (dikembalikan ke posisi semula)."
                    : $"Penempatan '{cancelledData.DisplayName}' dibatalkan (barang tetap di Inventory).";
                Debug.Log($"[PlacementController] {logDetail}");
                OnPlacementCancelled?.Invoke(cancelledData);
            }
        }

        private void ConfirmPlacement()
        {
            if (_activeData == null || !_isValid)
            {
                return;
            }

            Quaternion finalRotation = Quaternion.Euler(0f, _currentRotationY, 0f);
            PlacedFurniture placedResult;

            if (_relocatingFurniture != null)
            {
                // Mode pindah furnitur lama (Tahap 5): cukup pindahkan objek aslinya tanpa mengurangi Inventory.
                _relocatingFurniture.transform.SetPositionAndRotation(_currentPosition, finalRotation);
                _relocatingFurniture.gameObject.SetActive(true);
                placedResult = _relocatingFurniture;
                _relocatingFurniture = null;
            }
            else
            {
                // Mode taruh barang baru dari Inventory (Tahap 4).
                if (InventoryManager.Instance != null && InventoryManager.Instance.GetQuantity(_activeData) <= 0)
                {
                    Debug.LogWarning($"[PlacementController] Stok '{_activeData.DisplayName}' di Inventory sudah habis.");
                    CancelPlacement(true);
                    return;
                }

                Transform parentContainer = RoomManager.Instance != null && RoomManager.Instance.CurrentRoom != null
                    ? RoomManager.Instance.CurrentRoom.FurnitureContainer
                    : null;

                GameObject spawnedObj = Instantiate(_activeData.Prefab, _currentPosition, finalRotation, parentContainer);
                spawnedObj.name = _activeData.Prefab.name;

                if (_furnitureLayer >= 0)
                {
                    SetLayerRecursively(spawnedObj, _furnitureLayer);
                }

                placedResult = spawnedObj.GetComponent<PlacedFurniture>();
                if (placedResult != null)
                {
                    placedResult.Initialize(_activeData);
                }

                // Kurangi 1 unit dari Inventory setelah barang berhasil terpasang di kamar.
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.RemoveItem(_activeData, 1);
                }
            }

            // Sinkronkan Physics agar BoxCollider furnitur yang baru dipasang langsung aktif untuk pengecekan berikutnya.
            Physics.SyncTransforms();

            _lastHandledActionFrame = Time.frameCount;

            string placedName = _activeData.DisplayName;
            CleanupGhostObject();
            _activeData = null;
            _isValid = false;
            _invalidReason = PlacementInvalidReason.None;
            _lastDisplayedHint = null;

            if (hudHintUI != null)
            {
                hudHintUI.ClearHint();
            }

            if (AppManager.Instance != null && AppManager.Instance.CurrentState == AppState.Placing)
            {
                AppManager.Instance.SetState(AppState.Explore);
            }

            Debug.Log($"[PlacementController] '{placedName}' berhasil dipasang di posisi {_currentPosition:F2} (rotasi {_currentRotationY:F0}°).");
            OnFurniturePlaced?.Invoke(placedResult);
        }

        private void SpawnGhostPreview(FurnitureData data)
        {
            CleanupGhostObject();

            if (validGhostMaterial == null || invalidGhostMaterial == null)
            {
                Debug.LogWarning("[PlacementController] Valid/Invalid Ghost Material belum dipasang di Inspector PlacementController!", this);
            }

            GameObject ghostObj = Instantiate(data.Prefab);
            ghostObj.name = $"GhostPreview_{data.Id}";

            _ghostPreview = ghostObj.GetComponent<GhostPreview>();
            if (_ghostPreview == null)
            {
                _ghostPreview = ghostObj.AddComponent<GhostPreview>();
            }

            _ghostPreview.Initialize(validGhostMaterial, invalidGhostMaterial);
        }

        private void CleanupGhostObject()
        {
            if (_ghostPreview != null)
            {
                Destroy(_ghostPreview.gameObject);
                _ghostPreview = null;
            }
        }

        private void UpdateGhostPoseAndValidation()
        {
            if (_ghostPreview == null || _activeData == null || playerCamera == null)
            {
                return;
            }

            // Tembakkan Ray tepat dari tengah layar (titik bidik / reticle).
            Ray centerRay = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            _debugRayOrigin = centerRay.origin;

            bool hitFloor = Physics.Raycast(
                centerRay,
                out RaycastHit floorHit,
                maxPlacementDistance,
                floorLayerMask,
                QueryTriggerInteraction.Ignore);

            RaycastHit furnitureHit = default;
            bool hitFurnitureSurface = clampToOtherFurniture &&
                                       _furnitureLayer >= 0 &&
                                       Physics.Raycast(
                                           centerRay,
                                           out furnitureHit,
                                           maxPlacementDistance,
                                           1 << _furnitureLayer,
                                           QueryTriggerInteraction.Ignore);

            bool useFurnitureSlide = hitFurnitureSurface &&
                                     ((hitFloor && furnitureHit.distance < floorHit.distance) ||
                                      (!hitFloor && furnitureHit.point.y <= _lastFloorY + maxWallSlideHeight));

            if (hitFloor)
            {
                _lastFloorY = floorHit.point.y;
            }

            if (useFurnitureSlide)
            {
                // Ketika membidik furnitur lain yang sudah terpasang, proyeksikan ke lantai
                // lalu rapatkan Ghost Preview ke sisi furnitur tersebut (serupa perilaku merapat ke dinding).
                _hasFloorHit = true;
                Vector3 projectedToFloor = BuildFurnitureSlideTarget(furnitureHit, out float extraPushAllowance);
                _currentPosition = ApplyPlacementPositionConstraints(projectedToFloor, extraPushAllowance);
                _debugRayEnd = furnitureHit.point;
            }
            else if (hitFloor)
            {
                _hasFloorHit = true;
                _currentPosition = ApplyPlacementPositionConstraints(floorHit.point);
                _debugRayEnd = floorHit.point;
            }
            else if (clampToRoomBounds &&
                     Physics.Raycast(
                         centerRay,
                         out RaycastHit wallSlideHit,
                         maxPlacementDistance,
                         _wallLayer >= 0 ? (1 << _wallLayer) : obstructionLayerMask,
                         QueryTriggerInteraction.Ignore) &&
                     Mathf.Abs(wallSlideHit.normal.y) < 0.3f &&
                     wallSlideHit.point.y <= _lastFloorY + maxWallSlideHeight)
            {
                // Ketika membidik bagian bawah dinding untuk merapatkan furnitur ke tembok,
                // proyeksikan titik ke lantai lalu mentokkan rapi di batas dinding kamar.
                _hasFloorHit = true;
                Vector3 projectedToFloor = new Vector3(wallSlideHit.point.x, _lastFloorY, wallSlideHit.point.z);
                _currentPosition = ApplyPlacementPositionConstraints(projectedToFloor);
                _debugRayEnd = wallSlideHit.point;
            }
            else
            {
                // Jika reticle tidak mengenai lantai (mis. menengok plafon / dinding bagian atas),
                // tampilkan bayangan tetap terlihat di ketinggian lantai dalam warna MERAH agar jelas.
                _hasFloorHit = false;
                Vector3 fallbackPoint;

                if (Physics.Raycast(
                    centerRay,
                    out RaycastHit wallHit,
                    maxPlacementDistance,
                    obstructionLayerMask,
                    QueryTriggerInteraction.Ignore))
                {
                    fallbackPoint = new Vector3(wallHit.point.x, _lastFloorY, wallHit.point.z);
                    _debugRayEnd = wallHit.point;
                }
                else
                {
                    Vector3 projected = centerRay.origin + centerRay.direction * fallbackPreviewDistance;
                    fallbackPoint = new Vector3(projected.x, _lastFloorY, projected.z);
                    _debugRayEnd = projected;
                }

                _currentPosition = ApplyPlacementPositionConstraints(fallbackPoint);
            }

            Quaternion targetRotation = Quaternion.Euler(0f, _currentRotationY, 0f);
            _ghostPreview.SetPose(_currentPosition, targetRotation);

            if (!_hasFloorHit)
            {
                _isValid = false;
                _invalidReason = PlacementInvalidReason.NoFloorHit;
                CacheDebugBox(_currentPosition, targetRotation, _activeData.BoundsSize);
            }
            else
            {
                _isValid = EvaluatePlacementValidity(_currentPosition, targetRotation, _activeData.BoundsSize, out _invalidReason);
            }

            _ghostPreview.SetValid(_isValid);
            UpdatePlacementHUDHint();
        }

        private bool EvaluatePlacementValidity(
            Vector3 worldPosition,
            Quaternion worldRotation,
            Vector3 boundsSize,
            out PlacementInvalidReason reason,
            PlacedFurniture ignoreFurniture = null)
        {
            Vector3 boxCenter = worldPosition + worldRotation * new Vector3(0f, boundsSize.y * 0.5f, 0f);
            Vector3 halfExtents = new Vector3(
                Mathf.Max(0.02f, boundsSize.x * 0.5f - validationPadding),
                Mathf.Max(0.02f, boundsSize.y * 0.5f - validationPadding),
                Mathf.Max(0.02f, boundsSize.z * 0.5f - validationPadding)
            );

            _debugBoxCenter = boxCenter;
            _debugBoxSize = halfExtents * 2f;
            _debugBoxRotation = worldRotation;

            // WAJIB memakai QueryTriggerInteraction.Collide agar DoorClearanceZone (IsTrigger = true) ikut terdeteksi!
            int hitCount = Physics.OverlapBoxNonAlloc(
                boxCenter,
                halfExtents,
                _overlapBuffer,
                worldRotation,
                obstructionLayerMask,
                QueryTriggerInteraction.Collide
            );

            bool hitDoorZone = false;
            bool hitWall = false;
            bool hitFurniture = false;
            bool hitOtherObstruction = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                // Jangan hitung tabrakan dengan furnitur lama yang sedang dipindahkan/diputar (Tahap 5).
                if (_relocatingFurniture != null && col.transform.IsChildOf(_relocatingFurniture.transform))
                {
                    continue;
                }

                if (ignoreFurniture != null && col.transform.IsChildOf(ignoreFurniture.transform))
                {
                    continue;
                }

                int colLayer = col.gameObject.layer;
                if (colLayer == _doorZoneLayer)
                {
                    if (blockPlacementInDoorZone)
                    {
                        hitDoorZone = true;
                    }
                    continue;
                }
                else if (colLayer == _wallLayer)
                {
                    hitWall = true;
                }
                else if (colLayer == _furnitureLayer)
                {
                    hitFurniture = true;
                }
                else
                {
                    hitOtherObstruction = true;
                }
            }

            if (hitDoorZone)
            {
                reason = PlacementInvalidReason.BlockedByDoorZone;
                return false;
            }

            if (hitWall || hitOtherObstruction)
            {
                reason = PlacementInvalidReason.BlockedByWall;
                return false;
            }

            if (hitFurniture)
            {
                reason = PlacementInvalidReason.BlockedByFurniture;
                return false;
            }

            // Cegah furnitur dipasang tepat di atas tubuh pemain agar pemain tidak terjebak di dalam collider.
            if (blockPlacementOnPlayer && IsOverlappingPlayer(boxCenter, halfExtents, worldRotation))
            {
                reason = PlacementInvalidReason.BlockedByPlayer;
                return false;
            }

            reason = PlacementInvalidReason.None;
            return true;
        }

        private bool IsOverlappingPlayer(Vector3 boxCenter, Vector3 halfExtents, Quaternion boxRotation)
        {
            if (playerCharacterController == null || !playerCharacterController.enabled)
            {
                return false;
            }

            Vector3 playerWorldCenter = playerCharacterController.transform.TransformPoint(playerCharacterController.center);
            Vector3 localDelta = Quaternion.Inverse(boxRotation) * (playerWorldCenter - boxCenter);

            float playerHalfHeight = playerCharacterController.height * 0.5f;
            if (Mathf.Abs(localDelta.y) >= (halfExtents.y + playerHalfHeight - 0.05f))
            {
                return false;
            }

            float clampedX = Mathf.Clamp(localDelta.x, -halfExtents.x, halfExtents.x);
            float clampedZ = Mathf.Clamp(localDelta.z, -halfExtents.z, halfExtents.z);
            float dx = localDelta.x - clampedX;
            float dz = localDelta.z - clampedZ;
            float checkRadius = Mathf.Max(0.10f, playerCharacterController.radius - 0.02f);

            return (dx * dx + dz * dz) < (checkRadius * checkRadius);
        }

        private Vector3 BuildFurnitureSlideTarget(RaycastHit furnitureHit, out float extraPushAllowance)
        {
            extraPushAllowance = 0f;
            Vector3 projected = new Vector3(furnitureHit.point.x, _lastFloorY, furnitureHit.point.z);

            if (_activeData == null)
            {
                return projected;
            }

            Transform roomTransform = RoomManager.Instance != null && RoomManager.Instance.CurrentRoom != null
                ? RoomManager.Instance.CurrentRoom.transform
                : null;

            // Jika reticle mengenai sisi samping furnitur, geser titik target tepat keluar sejauh setengah dimensi
            // Ghost Preview searah normal permukaan agar bayangan menempel mulus tanpa melompat.
            if (Mathf.Abs(furnitureHit.normal.y) < 0.5f)
            {
                Vector3 horizontalNormal = new Vector3(furnitureHit.normal.x, 0f, furnitureHit.normal.z);
                if (horizontalNormal.sqrMagnitude > 0.0001f)
                {
                    horizontalNormal.Normalize();
                    GetProjectedHalfExtents(_activeData.BoundsSize, _currentRotationY, roomTransform, out float furnHalfX, out float furnHalfZ);

                    Vector3 localNormal = roomTransform != null
                        ? roomTransform.InverseTransformDirection(horizontalNormal)
                        : horizontalNormal;
                    localNormal.y = 0f;
                    if (localNormal.sqrMagnitude > 0.0001f)
                    {
                        localNormal.Normalize();
                    }

                    float supportExtent = Mathf.Abs(localNormal.x) * furnHalfX + Mathf.Abs(localNormal.z) * furnHalfZ;
                    projected += horizontalNormal * (supportExtent + furnitureClampMargin);
                }

                return projected;
            }

            // Jika reticle mengenai permukaan atas furnitur (mis. atas kasur/meja), izinkan solver
            // mendorong keluar sejauh setengah sisi terpendek furnitur tersebut agar mulus keluar ke tepi terdekat.
            PlacedFurniture hitFurniture = furnitureHit.collider != null
                ? furnitureHit.collider.GetComponentInParent<PlacedFurniture>()
                : null;
            if (hitFurniture != null)
            {
                Vector3 otherSize = Vector3.Scale(hitFurniture.BoundsSize, AbsVector(hitFurniture.transform.lossyScale));
                GetProjectedHalfExtents(otherSize, hitFurniture.transform.eulerAngles.y, roomTransform, out float otherHalfX, out float otherHalfZ);
                extraPushAllowance = Mathf.Min(otherHalfX, otherHalfZ);
            }

            return projected;
        }

        private Vector3 ApplyPlacementPositionConstraints(Vector3 point, float extraFurniturePushAllowance = 0f)
        {
            Vector3 result = ApplyOptionalGridSnap(point);

            if (_activeData == null || RoomManager.Instance == null || RoomManager.Instance.CurrentRoom == null)
            {
                return result;
            }

            RoomPreset room = RoomManager.Instance.CurrentRoom;
            Transform roomTransform = room.transform;
            Vector3 localPos = roomTransform.InverseTransformPoint(result);

            GetProjectedHalfExtents(_activeData.BoundsSize, _currentRotationY, roomTransform, out float furnHalfX, out float furnHalfZ);

            float roomMinX = float.NegativeInfinity;
            float roomMaxX = float.PositiveInfinity;
            float roomMinZ = float.NegativeInfinity;
            float roomMaxZ = float.PositiveInfinity;

            if (clampToRoomBounds)
            {
                Vector2 interior = room.InteriorDimensions;
                float maxX = Mathf.Max(0f, interior.x * 0.5f - furnHalfX - wallClampMargin);
                float maxZ = Mathf.Max(0f, interior.y * 0.5f - furnHalfZ - wallClampMargin);

                roomMinX = -maxX;
                roomMaxX = maxX;
                roomMinZ = -maxZ;
                roomMaxZ = maxZ;

                localPos.x = Mathf.Clamp(localPos.x, roomMinX, roomMaxX);
                localPos.z = Mathf.Clamp(localPos.z, roomMinZ, roomMaxZ);
            }

            if (clampToOtherFurniture)
            {
                Vector2 resolvedXZ = ResolveFurnitureCollisionInRoomSpace(
                    room,
                    new Vector2(localPos.x, localPos.z),
                    localPos.y,
                    furnHalfX,
                    furnHalfZ,
                    _activeData.BoundsSize.y,
                    roomMinX,
                    roomMaxX,
                    roomMinZ,
                    roomMaxZ,
                    extraFurniturePushAllowance);

                localPos.x = resolvedXZ.x;
                localPos.z = resolvedXZ.y;
            }

            return roomTransform.TransformPoint(localPos);
        }

        private Vector2 ResolveFurnitureCollisionInRoomSpace(
            RoomPreset room,
            Vector2 targetXZ,
            float ghostLocalY,
            float furnHalfX,
            float furnHalfZ,
            float ghostHeight,
            float roomMinX,
            float roomMaxX,
            float roomMinZ,
            float roomMaxZ,
            float extraPushAllowance)
        {
            _placedFurnitureBuffer.Clear();
            room.GetComponentsInChildren(false, _placedFurnitureBuffer);

            if (_placedFurnitureBuffer.Count == 0)
            {
                return targetXZ;
            }

            Transform roomTransform = room.transform;
            _forbiddenRectsBuffer.Clear();

            float ghostMinY = ghostLocalY;
            float ghostMaxY = ghostLocalY + ghostHeight;

            for (int i = 0; i < _placedFurnitureBuffer.Count; i++)
            {
                PlacedFurniture other = _placedFurnitureBuffer[i];
                if (other == null || other == _relocatingFurniture || !other.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (_furnitureLayer >= 0 && other.gameObject.layer != _furnitureLayer)
                {
                    continue;
                }

                Vector3 otherSize = Vector3.Scale(other.BoundsSize, AbsVector(other.transform.lossyScale));
                Vector3 otherLocalCenter = roomTransform.InverseTransformPoint(other.WorldBoundsCenter);

                float otherMinY = otherLocalCenter.y - otherSize.y * 0.5f;
                float otherMaxY = otherLocalCenter.y + otherSize.y * 0.5f;
                if (ghostMaxY <= otherMinY + 0.01f || ghostMinY >= otherMaxY - 0.01f)
                {
                    continue;
                }

                GetProjectedHalfExtents(otherSize, other.transform.eulerAngles.y, roomTransform, out float otherHalfX, out float otherHalfZ);

                float expandX = otherHalfX + furnHalfX + furnitureClampMargin;
                float expandZ = otherHalfZ + furnHalfZ + furnitureClampMargin;

                _forbiddenRectsBuffer.Add(new LocalForbiddenRect
                {
                    MinX = otherLocalCenter.x - expandX,
                    MaxX = otherLocalCenter.x + expandX,
                    MinZ = otherLocalCenter.z - expandZ,
                    MaxZ = otherLocalCenter.z + expandZ
                });
            }

            if (_forbiddenRectsBuffer.Count == 0 || !IsInsideAnyForbiddenRect(targetXZ.x, targetXZ.y))
            {
                return targetXZ;
            }

            // Kumpulkan seluruh garis batas X & Z yang valid (batas ruangan + sisi-sisi furnitur terpasang).
            // Titik bebas terdekat dari target pada ruang persegi panjang selalu berada pada proyeksi sisi atau sudut perpotongannya.
            _candidateXBuffer.Clear();
            _candidateZBuffer.Clear();

            if (clampToRoomBounds)
            {
                _candidateXBuffer.Add(roomMinX);
                _candidateXBuffer.Add(roomMaxX);
                _candidateZBuffer.Add(roomMinZ);
                _candidateZBuffer.Add(roomMaxZ);
            }

            for (int i = 0; i < _forbiddenRectsBuffer.Count; i++)
            {
                LocalForbiddenRect rect = _forbiddenRectsBuffer[i];

                if (rect.MinX >= roomMinX - ClampBoundaryEpsilon && rect.MinX <= roomMaxX + ClampBoundaryEpsilon)
                {
                    _candidateXBuffer.Add(Mathf.Clamp(rect.MinX, roomMinX, roomMaxX));
                }

                if (rect.MaxX >= roomMinX - ClampBoundaryEpsilon && rect.MaxX <= roomMaxX + ClampBoundaryEpsilon)
                {
                    _candidateXBuffer.Add(Mathf.Clamp(rect.MaxX, roomMinX, roomMaxX));
                }

                if (rect.MinZ >= roomMinZ - ClampBoundaryEpsilon && rect.MinZ <= roomMaxZ + ClampBoundaryEpsilon)
                {
                    _candidateZBuffer.Add(Mathf.Clamp(rect.MinZ, roomMinZ, roomMaxZ));
                }

                if (rect.MaxZ >= roomMinZ - ClampBoundaryEpsilon && rect.MaxZ <= roomMaxZ + ClampBoundaryEpsilon)
                {
                    _candidateZBuffer.Add(Mathf.Clamp(rect.MaxZ, roomMinZ, roomMaxZ));
                }
            }

            float maxPushDistance = Mathf.Sqrt(furnHalfX * furnHalfX + furnHalfZ * furnHalfZ) +
                                    furnitureClampMargin + 0.05f + Mathf.Max(0f, extraPushAllowance);
            float bestDistSq = maxPushDistance * maxPushDistance;
            Vector2 bestPos = targetXZ;
            bool foundBest = false;

            // 1. Cek proyeksi tegak lurus ke tiap sisi vertikal (x = cx, z = target.z).
            for (int i = 0; i < _candidateXBuffer.Count; i++)
            {
                TryEvaluateClampCandidate(_candidateXBuffer[i], targetXZ.y, targetXZ, roomMinX, roomMaxX, roomMinZ, roomMaxZ, ref bestDistSq, ref bestPos, ref foundBest);
            }

            // 2. Cek proyeksi tegak lurus ke tiap sisi horizontal (x = target.x, z = cz).
            for (int j = 0; j < _candidateZBuffer.Count; j++)
            {
                TryEvaluateClampCandidate(targetXZ.x, _candidateZBuffer[j], targetXZ, roomMinX, roomMaxX, roomMinZ, roomMaxZ, ref bestDistSq, ref bestPos, ref foundBest);
            }

            // 3. Cek seluruh sudut perpotongan (berguna saat merapat di sudut antara 2 furnitur atau furnitur + dinding).
            for (int i = 0; i < _candidateXBuffer.Count; i++)
            {
                float cx = _candidateXBuffer[i];
                float dx = cx - targetXZ.x;
                if (dx * dx > bestDistSq)
                {
                    continue;
                }

                for (int j = 0; j < _candidateZBuffer.Count; j++)
                {
                    TryEvaluateClampCandidate(cx, _candidateZBuffer[j], targetXZ, roomMinX, roomMaxX, roomMinZ, roomMaxZ, ref bestDistSq, ref bestPos, ref foundBest);
                }
            }

            return foundBest ? bestPos : targetXZ;
        }

        private void TryEvaluateClampCandidate(
            float cx,
            float cz,
            Vector2 targetXZ,
            float roomMinX,
            float roomMaxX,
            float roomMinZ,
            float roomMaxZ,
            ref float bestDistSq,
            ref Vector2 bestPos,
            ref bool foundBest)
        {
            if (cx < roomMinX - ClampBoundaryEpsilon || cx > roomMaxX + ClampBoundaryEpsilon ||
                cz < roomMinZ - ClampBoundaryEpsilon || cz > roomMaxZ + ClampBoundaryEpsilon)
            {
                return;
            }

            float dx = cx - targetXZ.x;
            float dz = cz - targetXZ.y;
            float distSq = dx * dx + dz * dz;
            if (distSq > bestDistSq)
            {
                return;
            }

            if (IsInsideAnyForbiddenRect(cx, cz))
            {
                return;
            }

            bestDistSq = distSq;
            bestPos = new Vector2(cx, cz);
            foundBest = true;
        }

        private bool IsInsideAnyForbiddenRect(float x, float z)
        {
            for (int i = 0; i < _forbiddenRectsBuffer.Count; i++)
            {
                LocalForbiddenRect rect = _forbiddenRectsBuffer[i];
                if (x > rect.MinX + ClampBoundaryEpsilon &&
                    x < rect.MaxX - ClampBoundaryEpsilon &&
                    z > rect.MinZ + ClampBoundaryEpsilon &&
                    z < rect.MaxZ - ClampBoundaryEpsilon)
                {
                    return true;
                }
            }

            return false;
        }

        private static void GetProjectedHalfExtents(
            Vector3 boundsSize,
            float worldRotationY,
            Transform referenceTransform,
            out float halfX,
            out float halfZ)
        {
            float referenceYaw = referenceTransform != null ? referenceTransform.eulerAngles.y : 0f;
            float localYaw = Mathf.DeltaAngle(referenceYaw, worldRotationY);
            float rad = localYaw * Mathf.Deg2Rad;
            float absCos = Mathf.Abs(Mathf.Cos(rad));
            float absSin = Mathf.Abs(Mathf.Sin(rad));

            halfX = (boundsSize.x * 0.5f) * absCos + (boundsSize.z * 0.5f) * absSin;
            halfZ = (boundsSize.x * 0.5f) * absSin + (boundsSize.z * 0.5f) * absCos;
        }

        private static Vector3 AbsVector(Vector3 value)
        {
            return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        }

        private Vector3 ApplyOptionalGridSnap(Vector3 point)
        {
            if (gridSnapSize <= 0.001f)
            {
                return point;
            }

            point.x = Mathf.Round(point.x / gridSnapSize) * gridSnapSize;
            point.z = Mathf.Round(point.z / gridSnapSize) * gridSnapSize;
            return point;
        }

        private void CacheDebugBox(Vector3 worldPosition, Quaternion worldRotation, Vector3 boundsSize)
        {
            _debugBoxCenter = worldPosition + worldRotation * new Vector3(0f, boundsSize.y * 0.5f, 0f);
            _debugBoxSize = new Vector3(
                Mathf.Max(0.04f, boundsSize.x - validationPadding * 2f),
                Mathf.Max(0.04f, boundsSize.y - validationPadding * 2f),
                Mathf.Max(0.04f, boundsSize.z - validationPadding * 2f)
            );
            _debugBoxRotation = worldRotation;
        }

        private void UpdatePlacementHUDHint()
        {
            if (hudHintUI == null || _activeData == null)
            {
                return;
            }

            string hint;
            if (_relocatingFurniture != null)
            {
                if (_isValid)
                {
                    hint = $"[HIJAU — Edit {_activeData.DisplayName}]   [R] Putar 90°   |   [Klik Kiri] Taruh   |   [Klik Kanan] Batal   |   [E] Simpan ke Inventory";
                }
                else
                {
                    hint = $"[MERAH — {GetInvalidReasonLabel(_invalidReason)}]   [R] Putar 90°   |   [Klik Kanan] Batal   |   [E] Simpan ke Inventory";
                }
            }
            else
            {
                if (_isValid)
                {
                    hint = $"[HIJAU — {_activeData.DisplayName} Siap Dipasang]   [R] Putar 90°   |   [Klik Kiri] Taruh   |   [Klik Kanan] Batal";
                }
                else
                {
                    hint = $"[MERAH — {GetInvalidReasonLabel(_invalidReason)}]   [R] Putar 90°   |   [Klik Kanan] Batal";
                }
            }

            if (hint != _lastDisplayedHint)
            {
                _lastDisplayedHint = hint;
                hudHintUI.SetHint(hint);
            }
        }

        /// <summary>
        /// Mengembalikan teks penjelasan bahasa Indonesia untuk penyebab posisi/rotasi furnitur tidak valid.
        /// </summary>
        public static string GetInvalidReasonLabel(PlacementInvalidReason reason)
        {
            switch (reason)
            {
                case PlacementInvalidReason.NoFloorHit:
                    return "Arahkan titik bidik ke lantai kamar";
                case PlacementInvalidReason.BlockedByWall:
                    return "Menabrak dinding kamar";
                case PlacementInvalidReason.BlockedByFurniture:
                    return "Bertumpukan dengan furnitur lain";
                case PlacementInvalidReason.BlockedByDoorZone:
                    return "Menghalangi area bukaan pintu";
                case PlacementInvalidReason.BlockedByPlayer:
                    return "Terlalu dekat dengan posisi Anda";
                default:
                    return "Posisi tidak valid";
            }
        }

        private static string GetShortReasonLabel(PlacementInvalidReason reason) => GetInvalidReasonLabel(reason);

        private void HandleItemSelectedForPlacement(FurnitureData data)
        {
            BeginPlacement(data);
        }

        private void HandleReturnedToLobby()
        {
            if (IsPlacing)
            {
                CancelPlacement(false);
            }
        }

        private void HandleAppStateChanged(AppState newState)
        {
            if (newState != AppState.Placing && IsPlacing)
            {
                CancelPlacement(false);
            }
        }

        private void SubscribeEvents()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnItemSelectedForPlacement -= HandleItemSelectedForPlacement;
                InventoryManager.Instance.OnItemSelectedForPlacement += HandleItemSelectedForPlacement;
            }

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.OnReturnedToLobby -= HandleReturnedToLobby;
                RoomManager.Instance.OnReturnedToLobby += HandleReturnedToLobby;
            }

            if (AppManager.Instance != null)
            {
                AppManager.Instance.OnStateChanged -= HandleAppStateChanged;
                AppManager.Instance.OnStateChanged += HandleAppStateChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnItemSelectedForPlacement -= HandleItemSelectedForPlacement;
            }

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.OnReturnedToLobby -= HandleReturnedToLobby;
            }

            if (AppManager.Instance != null)
            {
                AppManager.Instance.OnStateChanged -= HandleAppStateChanged;
            }
        }

        private void CacheLayerIndices()
        {
            _wallLayer = LayerMask.NameToLayer("Wall");
            _furnitureLayer = LayerMask.NameToLayer("Furniture");
            _doorZoneLayer = LayerMask.NameToLayer("DoorZone");
        }

        private void ResolveDefaultReferences()
        {
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }

            if (playerCharacterController == null)
            {
                playerCharacterController = FindObjectOfType<CharacterController>();
            }

            if (hudHintUI == null)
            {
                hudHintUI = FindObjectOfType<HUDHintUI>();
            }

            if (floorLayerMask.value == 0)
            {
                int floorLayer = LayerMask.NameToLayer("Floor");
                if (floorLayer >= 0)
                {
                    floorLayerMask = 1 << floorLayer;
                }
            }

            if (obstructionLayerMask.value == 0)
            {
                int mask = 0;
                if (_wallLayer >= 0) mask |= (1 << _wallLayer);
                if (_furnitureLayer >= 0) mask |= (1 << _furnitureLayer);
                if (blockPlacementInDoorZone && _doorZoneLayer >= 0) mask |= (1 << _doorZoneLayer);
                obstructionLayerMask = mask;
            }
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || !IsPlacing)
            {
                return;
            }

            // Visualisasi garis Raycast ke lantai di jendela Scene agar mudah dipelajari saat Play Mode.
            Gizmos.color = _hasFloorHit ? Color.cyan : Color.yellow;
            Gizmos.DrawLine(_debugRayOrigin, _debugRayEnd);
            Gizmos.DrawSphere(_debugRayEnd, 0.03f);

            // Visualisasi kotak cek tabrakan (Physics.OverlapBox) berwarna Hijau atau Merah.
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(_debugBoxCenter, _debugBoxRotation, Vector3.one);
            Gizmos.color = _isValid ? new Color(0.15f, 0.95f, 0.35f, 0.9f) : new Color(0.95f, 0.20f, 0.20f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, _debugBoxSize);
            Gizmos.matrix = previousMatrix;
        }
    }
}

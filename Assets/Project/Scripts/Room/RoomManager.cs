using System;
using System.Collections.Generic;
using UnityEngine;
using Rofurly.Core;
using Rofurly.Player;

namespace Rofurly.Room
{
    /// <summary>
    /// Mengelola proses pemilihan kamar, pemunculan (spawn) prefab ruangan,
    /// perpindahan Player dari Lobby ke dalam kamar, serta kembali ke Layar Awal.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        public static RoomManager Instance { get; private set; }

        [Header("Daftar Preset Ruangan (Urutan: 3x3, 3x4, 4x4)")]
        [Tooltip("Isi dengan 3 prefab ruangan dari Assets/Project/Prefabs/Rooms/.")]
        [SerializeField] private RoomPreset[] roomPresets = Array.Empty<RoomPreset>();

        [Header("Referensi Scene")]
        [Tooltip("Empty GameObject di Hierarchy tempat prefab kamar akan dimunculkan.")]
        [SerializeField] private Transform roomContainer;

        [Tooltip("Objek LobbyArea (lantai lobby + StartMenuCanvas World Space).")]
        [SerializeField] private GameObject lobbyArea;

        [Tooltip("Titik berdiri pemain di Lobby saat menghadap panel menu pilih kamar.")]
        [SerializeField] private Transform lobbySpawnPoint;

        [Tooltip("Komponen FirstPersonController pada objek Player.")]
        [SerializeField] private FirstPersonController playerController;

        [Tooltip("Opsional: TestArena dari Tahap 1 akan dimatikan otomatis agar tidak mengganggu.")]
        [SerializeField] private GameObject legacyTestArena;

        [Header("Pintasan Ganti Ukuran Kamar (Opsional)")]
        [Tooltip("Mulai Tahap 5, Ganti Ruangan berada di Menu Pause (Q / Esc) agar tombol Q tidak bentrok.")]
        [SerializeField] private KeyCode returnToLobbyKey = KeyCode.None;

        /// <summary>Ruangan yang saat ini sedang aktif di scene (null jika masih di Lobby).</summary>
        public RoomPreset CurrentRoom { get; private set; }

        /// <summary>Daftar preset ruangan yang tersedia.</summary>
        public IReadOnlyList<RoomPreset> AvailablePresets => roomPresets;

        /// <summary>Dipicu setiap kali ruangan baru berhasil dimuat dan Player masuk ke dalamnya.</summary>
        public event Action<RoomPreset> OnRoomLoaded;

        /// <summary>Dipicu setiap kali pemain kembali ke Layar Awal (Lobby).</summary>
        public event Action OnReturnedToLobby;

        /// <summary>Dipicu setelah seluruh furnitur di ruangan aktif dibersihkan (Reset Ruangan).</summary>
        public event Action<int> OnRoomFurnitureCleared;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (playerController == null)
            {
                playerController = FindObjectOfType<FirstPersonController>();
            }
        }

        private void Start()
        {
            // Nonaktifkan TestArena bekas Tahap 1 jika masih ada di scene.
            if (legacyTestArena != null)
            {
                legacyTestArena.SetActive(false);
            }

            // Jika aplikasi mulai dari RoomSelection (Layar Awal), aktifkan Lobby dan posisikan pemain.
            if (AppManager.Instance == null || AppManager.Instance.CurrentState == AppState.RoomSelection)
            {
                EnterLobbyState();
            }
        }

        private void Update()
        {
            if (AppManager.Instance == null)
            {
                return;
            }

            // Pintasan opsional kembali ke Lobby (dinonaktifkan di Tahap 5 karena pindah ke Menu Pause).
            if (AppManager.Instance.CurrentState == AppState.Explore &&
                returnToLobbyKey != KeyCode.None &&
                Input.GetKeyDown(returnToLobbyKey))
            {
                ReturnToLobby();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Memilih ruangan berdasarkan urutan indeks di daftar roomPresets (0 = 3x3, 1 = 3x4, 2 = 4x4).
        /// </summary>
        public void SelectRoom(int presetIndex)
        {
            if (roomPresets == null || presetIndex < 0 || presetIndex >= roomPresets.Length)
            {
                Debug.LogError($"[RoomManager] Indeks preset kamar tidak valid: {presetIndex}", this);
                return;
            }

            SelectRoom(roomPresets[presetIndex]);
        }

        /// <summary>
        /// Memilih ruangan berdasarkan kode roomId ('3x3', '3x4', atau '4x4').
        /// </summary>
        public void SelectRoomById(string roomId)
        {
            if (roomPresets == null)
            {
                return;
            }

            foreach (RoomPreset preset in roomPresets)
            {
                if (preset != null && string.Equals(preset.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    SelectRoom(preset);
                    return;
                }
            }

            Debug.LogError($"[RoomManager] Preset kamar dengan ID '{roomId}' tidak ditemukan!", this);
        }

        /// <summary>
        /// Memunculkan prefab ruangan pilihan, menyembunyikan Lobby, dan memindahkan Player ke dalam kamar.
        /// </summary>
        public void SelectRoom(RoomPreset presetPrefab)
        {
            if (presetPrefab == null)
            {
                Debug.LogError("[RoomManager] Prefab kamar belum dipasang di Inspector RoomManager!", this);
                return;
            }

            EnsureRoomContainerExists();
            if (Placement.PlacementController.Instance != null && Placement.PlacementController.Instance.IsPlacing)
            {
                Placement.PlacementController.Instance.CancelPlacement(false);
            }
            ClearSpawnedRoom();

            if (lobbyArea != null)
            {
                lobbyArea.SetActive(false);
            }

            if (legacyTestArena != null)
            {
                legacyTestArena.SetActive(false);
            }

            CurrentRoom = Instantiate(presetPrefab, roomContainer);
            CurrentRoom.name = presetPrefab.name;
            CurrentRoom.transform.localPosition = Vector3.zero;
            CurrentRoom.transform.localRotation = Quaternion.identity;

            // Sinkronkan Physics agar collider lantai & dinding kamar baru langsung aktif sebelum teleport.
            Physics.SyncTransforms();

            TeleportPlayerToCurrentRoom();

            if (AppManager.Instance != null)
            {
                AppManager.Instance.SetState(AppState.Explore);
            }

            OnRoomLoaded?.Invoke(CurrentRoom);
            Debug.Log($"[RoomManager] Masuk ke {CurrentRoom.DisplayName} ({CurrentRoom.InteriorDimensions.x}×{CurrentRoom.InteriorDimensions.y} m).");
        }

        /// <summary>
        /// Menutup kamar aktif dan mengembalikan pemain ke Layar Awal pemilihan ukuran kamar.
        /// </summary>
        public void ReturnToLobby()
        {
            if (Placement.PlacementController.Instance != null && Placement.PlacementController.Instance.IsPlacing)
            {
                Placement.PlacementController.Instance.CancelPlacement(false);
            }

            ClearSpawnedRoom();
            EnterLobbyState();

            if (AppManager.Instance != null)
            {
                AppManager.Instance.SetState(AppState.RoomSelection);
            }

            OnReturnedToLobby?.Invoke();
        }

        /// <summary>
        /// Mengembalikan jumlah furnitur yang saat ini terpasang di ruangan aktif.
        /// </summary>
        public int GetCurrentRoomFurnitureCount()
        {
            return CurrentRoom != null ? CurrentRoom.GetPlacedFurnitureCount() : 0;
        }

        /// <summary>
        /// Mengosongkan semua furnitur yang sudah ditaruh di ruangan saat ini (Tahap 5 — Reset Ruangan).
        /// Mengembalikan jumlah furnitur yang dihapus.
        /// </summary>
        public int ClearCurrentRoomFurniture()
        {
            if (CurrentRoom == null)
            {
                return 0;
            }

            int removedCount = CurrentRoom.ClearAllFurniture();
            OnRoomFurnitureCleared?.Invoke(removedCount);
            return removedCount;
        }

        private void EnterLobbyState()
        {
            if (lobbyArea != null)
            {
                lobbyArea.SetActive(true);
            }

            Physics.SyncTransforms();

            if (playerController != null && lobbySpawnPoint != null)
            {
                playerController.TeleportTo(lobbySpawnPoint.position, lobbySpawnPoint.rotation);
            }
        }

        private void TeleportPlayerToCurrentRoom()
        {
            if (playerController == null || CurrentRoom == null)
            {
                return;
            }

            Transform spawn = CurrentRoom.PlayerSpawnPoint;
            if (spawn != null)
            {
                playerController.TeleportTo(spawn.position, spawn.rotation);
            }
            else
            {
                Vector3 fallbackPos = CurrentRoom.transform.position + new Vector3(0f, 0.05f, 0f);
                playerController.TeleportTo(fallbackPos, Quaternion.identity);
            }
        }

        private void ClearSpawnedRoom()
        {
            if (CurrentRoom != null)
            {
                Destroy(CurrentRoom.gameObject);
                CurrentRoom = null;
            }

            if (roomContainer != null)
            {
                for (int i = roomContainer.childCount - 1; i >= 0; i--)
                {
                    Destroy(roomContainer.GetChild(i).gameObject);
                }
            }
        }

        private void EnsureRoomContainerExists()
        {
            if (roomContainer == null)
            {
                GameObject existing = GameObject.Find("RoomContainer");
                if (existing != null)
                {
                    roomContainer = existing.transform;
                }
                else
                {
                    GameObject containerObj = new GameObject("RoomContainer");
                    roomContainer = containerObj.transform;
                }
            }
        }
    }
}

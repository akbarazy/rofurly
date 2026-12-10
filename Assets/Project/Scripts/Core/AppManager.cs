using System;
using UnityEngine;

namespace Rofurly.Core
{
    /// <summary>
    /// Pengelola pusat status (state) aplikasi dan penguncian kursor mouse.
    /// Menggunakan pola Singleton agar skrip lain mudah membaca state saat ini.
    /// </summary>
    public class AppManager : MonoBehaviour
    {
        public static AppManager Instance { get; private set; }

        [Header("Pengaturan Awal")]
        [Tooltip("State awal saat Play Mode dimulai. Mulai Tahap 2 kita mulai di RoomSelection (Layar Awal).")]
        [SerializeField] private AppState initialState = AppState.RoomSelection;

        /// <summary>State awal yang dikonfigurasi di Inspector.</summary>
        public AppState InitialState => initialState;

        /// <summary>State aplikasi yang sedang aktif saat ini.</summary>
        public AppState CurrentState { get; private set; }

        /// <summary>
        /// True tepat pada frame saat kursor baru saja dikunci kembali oleh klik layar,
        /// agar klik tersebut tidak tidak sengaja memicu tombol UI di belakang reticle.
        /// </summary>
        public bool JustRelockedCursorThisFrame => _lastRelockFrame == Time.frameCount;

        private int _lastRelockFrame = -1;

        /// <summary>
        /// Event yang otomatis memberi tahu skrip lain setiap kali AppState berubah.
        /// </summary>
        public event Action<AppState> OnStateChanged;

        /// <summary>True jika pemain boleh berjalan menggunakan WASD.</summary>
        public bool CanPlayerMove =>
            CurrentState == AppState.Explore || CurrentState == AppState.Placing;

        /// <summary>True jika pemain boleh memutar pandangan kamera dengan mouse.</summary>
        public bool CanPlayerLook =>
            CurrentState == AppState.Explore ||
            CurrentState == AppState.Placing ||
            CurrentState == AppState.RoomSelection ||
            CurrentState == AppState.MenuOpen;

        /// <summary>
        /// True jika kursor seharusnya terkunci di tengah layar.
        /// Di Rofurly, menu 3D melayang (World Space UI) juga dibidik memakai reticle tengah layar,
        /// sehingga kursor tetap terkunci agar gerakan mouse selalu menggerakkan pandangan.
        /// </summary>
        public bool ShouldLockCursor => true;

        private void Awake()
        {
            // Pastikan hanya ada satu AppManager di scene (Singleton pattern).
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CurrentState = initialState;
        }

        private void Start()
        {
            SetState(initialState);
        }

        private void Update()
        {
            // Di Unity Editor maupun Build Windows, jika kursor terlepas (mis. karena Alt+Tab atau Esc di Editor),
            // pengguna cukup klik kiri di jendela aplikasi untuk mengunci kursor kembali.
            if (ShouldLockCursor && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                ApplyCursorState(true);
                _lastRelockFrame = Time.frameCount;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && ShouldLockCursor)
            {
                bool wasUnlocked = Cursor.lockState != CursorLockMode.Locked;
                ApplyCursorState(true);
                if (wasUnlocked)
                {
                    // Cegah klik saat kembali dari Alt+Tab langsung memicu tombol UI / angkat furnitur.
                    _lastRelockFrame = Time.frameCount;
                }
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
        /// Mengubah state aplikasi dan menyesuaikan kondisi kursor mouse.
        /// </summary>
        public void SetState(AppState newState)
        {
            CurrentState = newState;
            ApplyCursorState(ShouldLockCursor);
            OnStateChanged?.Invoke(CurrentState);
        }

        /// <summary>
        /// Mengunci atau membebaskan kursor mouse.
        /// </summary>
        private void ApplyCursorState(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>
        /// Mengosongkan seluruh furnitur di ruangan aktif melalui RoomManager.
        /// Mengembalikan jumlah furnitur yang berhasil dihapus.
        /// </summary>
        public int ResetRoom()
        {
            if (Placement.PlacementController.Instance != null && Placement.PlacementController.Instance.IsPlacing)
            {
                Placement.PlacementController.Instance.CancelPlacement(false);
            }

            if (Room.RoomManager.Instance == null)
            {
                Debug.LogWarning("[AppManager] RoomManager tidak ditemukan untuk ResetRoom().", this);
                return 0;
            }

            int removedCount = Room.RoomManager.Instance.ClearCurrentRoomFurniture();
            Debug.Log($"[AppManager] Reset ruangan selesai ({removedCount} furnitur dihapus).");
            return removedCount;
        }

        /// <summary>
        /// Menutup aplikasi dengan aman (bekerja baik di Unity Editor maupun hasil build .exe).
        /// </summary>
        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

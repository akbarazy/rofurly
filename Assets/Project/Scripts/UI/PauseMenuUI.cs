using UnityEngine;
using UnityEngine.UI;
using Rofurly.Core;
using Rofurly.Room;

namespace Rofurly.UI
{
    /// <summary>
    /// Mengendalikan panel 3D melayang Menu Pause (PauseCanvas — Tahap 5).
    /// Menyediakan tombol Reset Ruangan, Ganti Ruangan, dan Keluar Aplikasi (Exit).
    /// Menu Pause dibuka & ditutup secara toggle melalui tombol Q (atau Esc).
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Informasi Ruangan Aktif")]
        [Tooltip("Teks ringkas di bawah judul yang menampilkan nama kamar & jumlah furnitur terpasang.")]
        [SerializeField] private Text roomInfoText;

        [Header("Tombol Menu Pause")]
        [SerializeField] private WorldUIButton buttonResetRoom;
        [SerializeField] private WorldUIButton buttonChangeRoom;
        [SerializeField] private WorldUIButton buttonExit;

        [Header("Teks Status / Penjelasan Tombol")]
        [SerializeField] private Text statusText;

        [SerializeField] private string defaultStatusMessage =
            "Tekan [Q] atau [Esc] untuk kembali ke kamar.";

        private HUDHintUI _hudHintUI;

        private void Awake()
        {
            _hudHintUI = FindObjectOfType<HUDHintUI>();
        }

        private void OnEnable()
        {
            if (_hudHintUI == null)
            {
                _hudHintUI = FindObjectOfType<HUDHintUI>();
            }

            BindButton(buttonResetRoom, HandleResetRoomClicked);
            BindButton(buttonChangeRoom, HandleChangeRoomClicked);
            BindButton(buttonExit, HandleExitClicked);

            RefreshRoomInfo();
            SetStatusText(defaultStatusMessage);
            SyncAllButtonColliders();
        }

        private void OnDisable()
        {
            UnbindButton(buttonResetRoom, HandleResetRoomClicked);
            UnbindButton(buttonChangeRoom, HandleChangeRoomClicked);
            UnbindButton(buttonExit, HandleExitClicked);
        }

        /// <summary>Mengosongkan seluruh furnitur di dalam kamar aktif sekaligus.</summary>
        public void HandleResetRoomClicked()
        {
            int removedCount = 0;
            if (AppManager.Instance != null)
            {
                removedCount = AppManager.Instance.ResetRoom();
            }
            else if (RoomManager.Instance != null)
            {
                removedCount = RoomManager.Instance.ClearCurrentRoomFurniture();
            }

            RefreshRoomInfo();

            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.CloseAllMenus();
            }

            string feedback = removedCount > 0
                ? $"Ruangan di-reset! {removedCount} furnitur telah dihapus."
                : "Ruangan sudah kosong.";

            if (_hudHintUI != null)
            {
                _hudHintUI.ShowTemporaryMessage(feedback, 2.2f);
            }
        }

        /// <summary>Menutup kamar saat ini dan kembali ke Layar Awal pemilihan ukuran kamar.</summary>
        public void HandleChangeRoomClicked()
        {
            if (WorldSpaceMenuController.Instance != null)
            {
                WorldSpaceMenuController.Instance.CloseAllMenus(false);
            }

            if (RoomManager.Instance != null)
            {
                RoomManager.Instance.ReturnToLobby();
            }
            else
            {
                Debug.LogError("[PauseMenuUI] RoomManager tidak ditemukan untuk kembali ke pemilihan ruangan!", this);
            }
        }

        /// <summary>Menutup aplikasi Rofurly dengan aman.</summary>
        public void HandleExitClicked()
        {
            if (AppManager.Instance != null)
            {
                AppManager.Instance.QuitApplication();
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        private void RefreshRoomInfo()
        {
            if (roomInfoText == null)
            {
                return;
            }

            if (RoomManager.Instance != null && RoomManager.Instance.CurrentRoom != null)
            {
                RoomPreset room = RoomManager.Instance.CurrentRoom;
                int count = room.GetPlacedFurnitureCount();
                roomInfoText.text = $"{room.DisplayName}   •   {count} furnitur terpasang";
            }
            else
            {
                roomInfoText.text = "Simulasi Dijeda";
            }
        }

        private void SyncAllButtonColliders()
        {
            Canvas.ForceUpdateCanvases();
            SyncSingleButton(buttonResetRoom);
            SyncSingleButton(buttonChangeRoom);
            SyncSingleButton(buttonExit);
            Physics.SyncTransforms();
        }

        private static void SyncSingleButton(WorldUIButton button)
        {
            if (button != null)
            {
                button.SyncColliderToRect();
            }
        }

        private void BindButton(WorldUIButton worldButton, UnityEngine.Events.UnityAction clickAction)
        {
            if (worldButton == null)
            {
                return;
            }

            Button btn = worldButton.Button != null ? worldButton.Button : worldButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(clickAction);
                btn.onClick.AddListener(clickAction);
            }

            worldButton.OnHoverEntered -= HandleButtonHoverEntered;
            worldButton.OnHoverEntered += HandleButtonHoverEntered;
            worldButton.OnHoverExited -= HandleButtonHoverExited;
            worldButton.OnHoverExited += HandleButtonHoverExited;
        }

        private void UnbindButton(WorldUIButton worldButton, UnityEngine.Events.UnityAction clickAction)
        {
            if (worldButton == null)
            {
                return;
            }

            Button btn = worldButton.Button != null ? worldButton.Button : worldButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(clickAction);
            }

            worldButton.OnHoverEntered -= HandleButtonHoverEntered;
            worldButton.OnHoverExited -= HandleButtonHoverExited;
        }

        private void HandleButtonHoverEntered(WorldUIButton button)
        {
            if (button != null && !string.IsNullOrEmpty(button.HoverDescription))
            {
                SetStatusText(button.HoverDescription);
            }
        }

        private void HandleButtonHoverExited(WorldUIButton button)
        {
            SetStatusText(defaultStatusMessage);
        }

        private void SetStatusText(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }
    }
}

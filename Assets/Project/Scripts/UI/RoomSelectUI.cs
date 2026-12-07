using UnityEngine;
using UnityEngine.UI;
using Rofurly.Core;
using Rofurly.Room;

namespace Rofurly.UI
{
    /// <summary>
    /// Mengendalikan panel World Space UI pada Layar Awal (StartMenuCanvas).
    /// Menghubungkan tombol pilihan ukuran kamar (3x3, 3x4, 4x4) dan tombol Exit
    /// dengan RoomManager dan AppManager, serta menampilkan informasi pratinjau saat tombol dibidik.
    /// </summary>
    public class RoomSelectUI : MonoBehaviour
    {
        [Header("Tombol Pilihan Ukuran Kamar")]
        [SerializeField] private WorldUIButton buttonRoom3x3;
        [SerializeField] private WorldUIButton buttonRoom3x4;
        [SerializeField] private WorldUIButton buttonRoom4x4;

        [Header("Tombol Keluar")]
        [SerializeField] private WorldUIButton buttonExit;

        [Header("Teks Info Pratinjau (Opsional)")]
        [Tooltip("Teks di bawah deretan tombol yang otomatis berubah saat reticle diarahkan ke tiap ukuran kamar.")]
        [SerializeField] private Text previewInfoText;

        [SerializeField] private string defaultInfoMessage =
            "Arahkan titik bidik ke salah satu ukuran kamar, lalu Klik Kiri untuk masuk.";

        private void OnEnable()
        {
            BindButton(buttonRoom3x3, SelectRoom3x3);
            BindButton(buttonRoom3x4, SelectRoom3x4);
            BindButton(buttonRoom4x4, SelectRoom4x4);
            BindButton(buttonExit, QuitApplication);

            SetPreviewText(defaultInfoMessage);
        }

        private void OnDisable()
        {
            UnbindButton(buttonRoom3x3, SelectRoom3x3);
            UnbindButton(buttonRoom3x4, SelectRoom3x4);
            UnbindButton(buttonRoom4x4, SelectRoom4x4);
            UnbindButton(buttonExit, QuitApplication);
        }

        /// <summary>Masuk ke preset kamar 3×3 meter.</summary>
        public void SelectRoom3x3()
        {
            SelectPreset("3x3", 0);
        }

        /// <summary>Masuk ke preset kamar 3×4 meter.</summary>
        public void SelectRoom3x4()
        {
            SelectPreset("3x4", 1);
        }

        /// <summary>Masuk ke preset kamar 4×4 meter.</summary>
        public void SelectRoom4x4()
        {
            SelectPreset("4x4", 2);
        }

        /// <summary>Menutup aplikasi Rofurly.</summary>
        public void QuitApplication()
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

        private void SelectPreset(string roomId, int fallbackIndex)
        {
            if (RoomManager.Instance == null)
            {
                Debug.LogError("[RoomSelectUI] RoomManager tidak ditemukan di scene! Pastikan komponen RoomManager terpasang di Managers.", this);
                return;
            }

            if (HasRoomId(roomId))
            {
                RoomManager.Instance.SelectRoomById(roomId);
            }
            else
            {
                RoomManager.Instance.SelectRoom(fallbackIndex);
            }
        }

        private static bool HasRoomId(string roomId)
        {
            if (RoomManager.Instance == null || RoomManager.Instance.AvailablePresets == null)
            {
                return false;
            }

            foreach (RoomPreset preset in RoomManager.Instance.AvailablePresets)
            {
                if (preset != null && string.Equals(preset.RoomId, roomId, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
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
                SetPreviewText(button.HoverDescription);
            }
        }

        private void HandleButtonHoverExited(WorldUIButton button)
        {
            SetPreviewText(defaultInfoMessage);
        }

        private void SetPreviewText(string message)
        {
            if (previewInfoText != null)
            {
                previewInfoText.text = message;
            }
        }
    }
}

using UnityEngine;
using Rofurly.Core;

namespace Rofurly.Player
{
    /// <summary>
    /// Mengatur pergerakan karakter sudut pandang orang pertama (First-Person):
    /// - Berjalan dengan tombol W, A, S, D melalui CharacterController (anti tembus dinding).
    /// - Menoleh ke segala arah menggunakan Mouse dengan batas atas-bawah yang nyaman.
    /// - Gravitasi ringan agar pemain selalu menapak lantai.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Referensi")]
        [Tooltip("Transform dari Main Camera yang berada di dalam objek Player (tinggi mata ~1.65 m).")]
        [SerializeField] private Transform cameraTransform;

        [Header("Pergerakan (Skala 1 unit = 1 meter)")]
        [Tooltip("Kecepatan berjalan dalam meter per detik. 2.0 m/s terasa nyaman dan natural di dalam kamar 3x3 sampai 4x4 m.")]
        [SerializeField] private float moveSpeed = 2.0f;

        [Tooltip("Percepatan gravitasi standar bumi (-9.81 m/s^2).")]
        [SerializeField] private float gravity = -9.81f;

        [Header("Kamera & Mouse")]
        [Tooltip("Sensitivitas gerakan mouse saat menoleh.")]
        [SerializeField] private float mouseSensitivity = 2.0f;

        [Tooltip("Batas maksimal menunduk ke bawah (derajat).")]
        [SerializeField] private float minPitch = -85f;

        [Tooltip("Batas maksimal mendongak ke atas (derajat).")]
        [SerializeField] private float maxPitch = 85f;

        private CharacterController _characterController;
        private float _verticalVelocity;
        private float _pitch;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();

            // Jika cameraTransform belum diisi manual di Inspector, cari otomatis pada child.
            if (cameraTransform == null)
            {
                Camera childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                {
                    cameraTransform = childCamera.transform;
                }
            }
        }

        private void Start()
        {
            if (cameraTransform == null)
            {
                Debug.LogError("[FirstPersonController] Main Camera tidak ditemukan sebagai child Player!", this);
                return;
            }

            // Ambil sudut kemiringan awal kamera agar tidak terjadi sentakan di frame pertama.
            float initialX = cameraTransform.localEulerAngles.x;
            _pitch = initialX > 180f ? initialX - 360f : initialX;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }

        private void Update()
        {
            HandleLook();
            HandleMovement();
        }

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
            mouseSensitivity = Mathf.Max(0.1f, mouseSensitivity);
            minPitch = Mathf.Clamp(minPitch, -89f, 0f);
            maxPitch = Mathf.Clamp(maxPitch, 0f, 89f);
        }

        /// <summary>
        /// Memutar tubuh pemain (kiri-kanan / Yaw) dan kamera (atas-bawah / Pitch) berdasarkan gerakan mouse.
        /// </summary>
        private void HandleLook()
        {
            if (cameraTransform == null)
            {
                return;
            }

            bool canLook = AppManager.Instance == null || AppManager.Instance.CanPlayerLook;
            if (!canLook || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            // Mouse X/Y sudah berupa perpindahan per frame, jadi TIDAK perlu dikali Time.deltaTime.
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            // Putar seluruh tubuh Player ke kiri/kanan pada sumbu Y.
            transform.Rotate(Vector3.up * mouseX);

            // Putar kamera ke atas/bawah pada sumbu X dan batasi agar tidak bisa berputar terbalik.
            _pitch -= mouseY;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
            cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <summary>
        /// Menggerakkan pemain dengan WASD dan menerapkan gravitasi via CharacterController.
        /// </summary>
        private void HandleMovement()
        {
            bool canMove = AppManager.Instance == null || AppManager.Instance.CanPlayerMove;
            Vector3 horizontalMove = Vector3.zero;

            if (canMove)
            {
                // GetAxisRaw terasa lebih responsif dan tidak licin di dalam ruangan sempit.
                float inputX = Input.GetAxisRaw("Horizontal"); // A / D
                float inputZ = Input.GetAxisRaw("Vertical");   // W / S

                Vector3 moveDirection = transform.right * inputX + transform.forward * inputZ;

                // Normalisasi vektor agar berjalan diagonal (mis. W+D) tidak lebih cepat dari jalan lurus.
                if (moveDirection.sqrMagnitude > 1f)
                {
                    moveDirection.Normalize();
                }

                horizontalMove = moveDirection * moveSpeed;
            }

            // Pastikan pemain tetap menapak lantai tanpa melayang atau jatuh menembus lantai.
            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 finalVelocity = horizontalMove + Vector3.up * _verticalVelocity;
            _characterController.Move(finalVelocity * Time.deltaTime);
        }

        /// <summary>
        /// Memindahkan pemain ke posisi dan arah pandang baru dengan aman.
        /// CharacterController wajib dimatikan sesaat saat mengubah transform.position secara langsung.
        /// (Akan dipakai oleh RoomManager di Tahap 2 saat masuk ke ruangan.)
        /// </summary>
        public void TeleportTo(Vector3 targetPosition, Quaternion targetRotation)
        {
            _characterController.enabled = false;
            transform.SetPositionAndRotation(targetPosition, targetRotation);
            _verticalVelocity = 0f;
            _pitch = 0f;

            if (cameraTransform != null)
            {
                cameraTransform.localRotation = Quaternion.identity;
            }

            _characterController.enabled = true;
        }
    }
}

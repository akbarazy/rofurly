using UnityEngine;
using UnityEngine.Rendering;
using Rofurly.Furniture;

namespace Rofurly.Placement
{
    /// <summary>
    /// Mengelola tampilan bayangan transparan (Ghost Preview) dari sebuah prefab furnitur
    /// saat pemain sedang memilih posisi peletakan di dalam kamar:
    /// - Mematikan seluruh Collider dan memindahkan layer ke 'Ignore Raycast' agar tidak
    ///   memblokir raycast lantai maupun mendorong karakter pemain.
    /// - Mengganti material seluruh bagian furnitur menjadi Hijau (valid) atau Merah (tidak valid).
    /// - Mematikan bayangan (shadow casting) agar tampil bersih sebagai hologram pratinjau.
    /// </summary>
    public class GhostPreview : MonoBehaviour
    {
        private Renderer[] _renderers;
        private Material[][] _validMaterialSets;
        private Material[][] _invalidMaterialSets;
        private bool _hasAppliedValidity;
        private bool _isValid;

        /// <summary>Status validitas tampilan Ghost Preview saat ini (True = Hijau, False = Merah).</summary>
        public bool IsValid => _isValid;

        /// <summary>
        /// Menyiapkan objek Ghost Preview segera setelah dibuat dari Prefab furnitur.
        /// </summary>
        public void Initialize(Material validMaterial, Material invalidMaterial)
        {
            // Hapus komponen PlacedFurniture agar bayangan tidak pernah dianggap furnitur terpasang.
            PlacedFurniture[] placedComponents = GetComponentsInChildren<PlacedFurniture>(true);
            for (int i = 0; i < placedComponents.Length; i++)
            {
                Destroy(placedComponents[i]);
            }

            // Matikan & hapus semua Collider agar Ghost Preview tidak menghalangi Raycast,
            // tidak terdeteksi OverlapBox, dan tidak menabrak tubuh pemain.
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
                Destroy(colliders[i]);
            }

            // Pindahkan seluruh objek & anaknya ke layer 'Ignore Raycast' (bawaan Unity indeks 2).
            int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreRaycastLayer < 0)
            {
                ignoreRaycastLayer = 2;
            }
            SetLayerRecursively(gameObject, ignoreRaycastLayer);

            // Kumpulkan seluruh Renderer lalu siapkan array material Hijau & Merah sekali di awal
            // agar perubahan warna setiap frame berjalan ringan tanpa membuat sampah memori (GC).
            _renderers = GetComponentsInChildren<Renderer>(true);
            _validMaterialSets = new Material[_renderers.Length][];
            _invalidMaterialSets = new Material[_renderers.Length][];

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                int matCount = Mathf.Max(1, r.sharedMaterials != null ? r.sharedMaterials.Length : 1);
                Material[] validSet = new Material[matCount];
                Material[] invalidSet = new Material[matCount];

                for (int m = 0; m < matCount; m++)
                {
                    validSet[m] = validMaterial;
                    invalidSet[m] = invalidMaterial;
                }

                _validMaterialSets[i] = validSet;
                _invalidMaterialSets[i] = invalidSet;
            }

            _hasAppliedValidity = false;
            SetValid(false);
        }

        /// <summary>
        /// Memindahkan posisi dan rotasi Ghost Preview di ruang dunia.
        /// </summary>
        public void SetPose(Vector3 worldPosition, Quaternion worldRotation)
        {
            transform.SetPositionAndRotation(worldPosition, worldRotation);
        }

        /// <summary>
        /// Mengubah warna Ghost Preview menjadi Hijau (valid = true) atau Merah (valid = false).
        /// </summary>
        public void SetValid(bool isValid)
        {
            if (_hasAppliedValidity && _isValid == isValid)
            {
                return;
            }

            _isValid = isValid;
            _hasAppliedValidity = true;

            if (_renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material[] targetSet = isValid ? _validMaterialSets[i] : _invalidMaterialSets[i];
                if (targetSet != null && targetSet.Length > 0 && targetSet[0] != null)
                {
                    r.sharedMaterials = targetSet;
                }
            }
        }

        /// <summary>
        /// Menampilkan atau menyembunyikan seluruh visual Ghost Preview.
        /// </summary>
        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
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
    }
}

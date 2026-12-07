using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Rofurly.Placement;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor untuk Tahap 4 Rofurly (Penempatan Furnitur & Ghost Preview Hijau/Merah):
    /// 1. Memeriksa/merapikan material URP Transparent (Mat_GhostValid & Mat_GhostInvalid).
    /// 2. Memverifikasi hasil praktik setup manual mahasiswa di MainScene.unity (Checklist ✅/❌).
    /// 3. Menyediakan opsi Auto-Setup 1 klik jika ingin langsung menyambungkan PlacementController.
    /// </summary>
    public static class Stage4SetupTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string MaterialsFolder = "Assets/Project/Art/Materials";
        private const string ValidGhostMatPath = "Assets/Project/Art/Materials/Mat_GhostValid.mat";
        private const string InvalidGhostMatPath = "Assets/Project/Art/Materials/Mat_GhostInvalid.mat";

        [MenuItem("Rofurly/Tahap 4/1. Cek & Rapikan Material Ghost (Hijau & Merah)", false, 60)]
        public static void RunStep1VerifyGhostMaterials()
        {
            EnsureMaterialsFolderExists();
            CreateOrUpdateGhostMaterial(
                ValidGhostMatPath,
                new Color(0.14f, 0.88f, 0.36f, 0.45f),
                new Color(0.06f, 0.42f, 0.16f, 1f)
            );
            CreateOrUpdateGhostMaterial(
                InvalidGhostMatPath,
                new Color(0.94f, 0.20f, 0.20f, 0.45f),
                new Color(0.45f, 0.06f, 0.06f, 1f)
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Mat_GhostValid & Mat_GhostInvalid (URP Transparent) siap digunakan!");
            EditorUtility.DisplayDialog(
                "Tahap 4 — Material Ghost Siap",
                "Kedua material Ghost Preview (URP Transparent + cahaya tipis agar jelas di sudut kamar) sudah siap di:\n\n" +
                "• Assets/Project/Art/Materials/Mat_GhostValid.mat (Hijau)\n" +
                "• Assets/Project/Art/Materials/Mat_GhostInvalid.mat (Merah)\n\n" +
                "Silakan klik kedua material tersebut di jendela Project untuk melihat pengaturan Surface Type: Transparent dan Base Map Color di Inspector!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 4/2. Cek Hasil Praktik Setup Tahap 4 (Verifikasi)", false, 61)]
        public static void RunStep2VerifyManualSetup()
        {
            Scene scene = EnsureMainSceneOpen();
            if (!scene.IsValid())
            {
                EditorUtility.DisplayDialog("Tahap 4 — Verifikasi", "File MainScene.unity tidak ditemukan!", "OK");
                return;
            }

            StringBuilder report = new StringBuilder();
            bool allPassed = true;

            GameObject managersObj = GameObject.Find("Managers");
            PlacementController placement = managersObj != null
                ? managersObj.GetComponent<PlacementController>()
                : Object.FindObjectOfType<PlacementController>();

            if (placement == null)
            {
                allPassed = false;
                report.AppendLine("❌ Komponen PlacementController belum dipasang pada objek Managers.");
                report.AppendLine("   → Pilih objek 'Managers' di Hierarchy, klik Add Component → ketik 'PlacementController'.");
            }
            else
            {
                bool onManagers = managersObj != null && placement.gameObject == managersObj;
                report.AppendLine(onManagers
                    ? "✅ PlacementController sudah terpasang pada objek Managers."
                    : "⚠️ PlacementController ditemukan, tapi bukan di objek Managers (disarankan di Managers).");

                SerializedObject so = new SerializedObject(placement);

                Material validMat = so.FindProperty("validGhostMaterial").objectReferenceValue as Material;
                Material invalidMat = so.FindProperty("invalidGhostMaterial").objectReferenceValue as Material;
                Camera cam = so.FindProperty("playerCamera").objectReferenceValue as Camera;
                CharacterController cc = so.FindProperty("playerCharacterController").objectReferenceValue as CharacterController;
                HUDHintUI hud = so.FindProperty("hudHintUI").objectReferenceValue as HUDHintUI;
                int floorMask = so.FindProperty("floorLayerMask").intValue;
                int obstructionMask = so.FindProperty("obstructionLayerMask").intValue;

                if (validMat != null && invalidMat != null)
                {
                    report.AppendLine("✅ Valid & Invalid Ghost Material sudah terpasang.");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine("❌ Valid Ghost Material atau Invalid Ghost Material masih kosong (None).");
                    report.AppendLine("   → Tarik Mat_GhostValid & Mat_GhostInvalid dari Assets/Project/Art/Materials/ ke Inspector.");
                }

                int floorLayer = LayerMask.NameToLayer("Floor");
                int wallLayer = LayerMask.NameToLayer("Wall");
                int furnitureLayer = LayerMask.NameToLayer("Furniture");

                bool floorMaskOk = floorLayer >= 0 && floorMask == (1 << floorLayer);
                if (floorMaskOk)
                {
                    report.AppendLine("✅ Floor Layer Mask sudah tepat (hanya layer 'Floor').");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine("❌ Floor Layer Mask belum tepat.");
                    report.AppendLine("   → Di Inspector PlacementController, ubah Floor Layer Mask ke 'Nothing' dulu, lalu centang 'Floor' saja.");
                }

                bool hasWall = wallLayer >= 0 && (obstructionMask & (1 << wallLayer)) != 0;
                bool hasFurniture = furnitureLayer >= 0 && (obstructionMask & (1 << furnitureLayer)) != 0;

                if (hasWall && hasFurniture)
                {
                    report.AppendLine("✅ Obstruction Layer Mask sudah mencakup Wall dan Furniture.");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine("❌ Obstruction Layer Mask belum lengkap (wajib centang: Wall dan Furniture).");
                }

                if (cam != null && cc != null && hud != null)
                {
                    report.AppendLine("✅ Referensi Scene (Main Camera, Player CharacterController, HUDHintUI) lengkap.");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine("❌ Ada Referensi Scene yang masih kosong (cek Player Camera, Player Character Controller, atau Hud Hint UI).");
                }
            }

            report.AppendLine();
            report.AppendLine(allPassed
                ? "🎉 MANTAP! Semua setup Tahap 4 sudah benar. Simpan scene (Ctrl+S), lalu tekan Play (▶) untuk uji coba!"
                : "💡 Lengkapi bagian bertanda ❌ di atas (atau gunakan menu '3. Auto-Setup Tahap 4' jika butuh bantuan cepat).");

            Debug.Log($"[Rofurly — Verifikasi Tahap 4]\n{report}");
            EditorUtility.DisplayDialog(
                allPassed ? "Tahap 4 — Verifikasi Berhasil!" : "Tahap 4 — Hasil Cek Setup",
                report.ToString(),
                "OK"
            );
        }

        [MenuItem("Rofurly/Tahap 4/3. Auto-Setup Tahap 4 (Bantuan 1 Klik)", false, 70)]
        public static void RunStep3AutoSetupStage4()
        {
            EnsureMaterialsFolderExists();

            Material validMat = CreateOrUpdateGhostMaterial(
                ValidGhostMatPath,
                new Color(0.14f, 0.88f, 0.36f, 0.45f),
                new Color(0.06f, 0.42f, 0.16f, 1f)
            );
            Material invalidMat = CreateOrUpdateGhostMaterial(
                InvalidGhostMatPath,
                new Color(0.94f, 0.20f, 0.20f, 0.45f),
                new Color(0.45f, 0.06f, 0.06f, 1f)
            );

            Scene scene = EnsureMainSceneOpen();
            if (!scene.IsValid())
            {
                EditorUtility.DisplayDialog("Tahap 4 — Auto-Setup", "File MainScene.unity tidak ditemukan!", "OK");
                return;
            }

            GameObject managersObj = GameObject.Find("Managers");
            if (managersObj == null)
            {
                managersObj = new GameObject("Managers");
            }

            PlacementController placement = managersObj.GetComponent<PlacementController>();
            if (placement == null)
            {
                placement = managersObj.AddComponent<PlacementController>();
            }

            // Cari referensi di MainScene.
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = GameObject.Find("Main Camera");
                if (camObj != null)
                {
                    mainCam = camObj.GetComponent<Camera>();
                }
            }

            CharacterController playerCC = Object.FindObjectOfType<CharacterController>();
            HUDHintUI hudHintUI = Object.FindObjectOfType<HUDHintUI>();

            int floorLayer = ResolveLayerIndex("Floor");
            int wallLayer = ResolveLayerIndex("Wall");
            int furnitureLayer = ResolveLayerIndex("Furniture");

            int floorMask = floorLayer >= 0 ? (1 << floorLayer) : 0;
            int obstructionMask = 0;
            if (wallLayer >= 0) obstructionMask |= (1 << wallLayer);
            if (furnitureLayer >= 0) obstructionMask |= (1 << furnitureLayer);

            SerializedObject so = new SerializedObject(placement);
            so.FindProperty("playerCamera").objectReferenceValue = mainCam;
            so.FindProperty("playerCharacterController").objectReferenceValue = playerCC;
            so.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
            so.FindProperty("validGhostMaterial").objectReferenceValue = validMat;
            so.FindProperty("invalidGhostMaterial").objectReferenceValue = invalidMat;
            so.FindProperty("floorLayerMask").intValue = floorMask;
            so.FindProperty("obstructionLayerMask").intValue = obstructionMask;
            so.FindProperty("blockPlacementInDoorZone").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(placement);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Auto-Setup Tahap 4 selesai! PlacementController terpasang pada Managers dan tersimpan di MainScene.unity.");
            EditorUtility.DisplayDialog(
                "Tahap 4 — Auto-Setup Selesai",
                "PlacementController berhasil dipasang di objek Managers dan seluruh referensi + LayerMask sudah tersambung:\n\n" +
                "• Floor Layer Mask: Floor\n" +
                "• Obstruction Layer Mask: Wall, Furniture (+ proteksi posisi Player)\n" +
                "• Material Ghost: Mat_GhostValid (Hijau) & Mat_GhostInvalid (Merah)\n\n" +
                "Sekarang tekan Play (▶), masuk kamar → tekan [E] buka Inventory → tambah barang dari Katalog → klik TARUH!",
                "Siap!"
            );
        }

        private static Scene EnsureMainSceneOpen()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path != MainScenePath && File.Exists(MainScenePath))
            {
                active = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }
            return active;
        }

        private static void EnsureMaterialsFolderExists()
        {
            if (!Directory.Exists(MaterialsFolder))
            {
                Directory.CreateDirectory(MaterialsFolder);
            }
        }

        private static Material CreateOrUpdateGhostMaterial(string assetPath, Color baseColor, Color emissionColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[Stage4SetupTool] Shader 'Universal Render Pipeline/Lit' tidak ditemukan.");
                return mat;
            }

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;

            // Emisi lembut agar warna Hijau & Merah tetap terlihat jelas meski di sudut kamar yang agak teduh.
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static int ResolveLayerIndex(string layerName)
        {
            int index = LayerMask.NameToLayer(layerName);
            if (index >= 0)
            {
                return index;
            }

            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets != null && tagManagerAssets.Length > 0)
            {
                SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
                SerializedProperty layersProp = tagManager.FindProperty("layers");
                for (int i = 0; i < layersProp.arraySize; i++)
                {
                    if (layersProp.GetArrayElementAtIndex(i).stringValue == layerName)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }
    }
}

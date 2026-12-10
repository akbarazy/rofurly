using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Rofurly.Core;
using Rofurly.Furniture;
using Rofurly.Inventory;
using Rofurly.Placement;
using Rofurly.Player;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor untuk Tahap 6 Rofurly (Uji Coba Akhir & Build Aplikasi Windows .exe):
    /// 1. Mengonfigurasi PlayerSettings & Build Settings untuk rilis Versi 1.0.0 Desktop Windows.
    /// 2. Menjalankan audit otomatis menyeluruh (Scene, Prefab, Layer, ScriptableObject, URP, Missing Scripts).
    /// 3. Membangun aplikasi desktop Windows 64-bit ke Builds/Windows/Rofurly.exe dalam satu klik.
    /// </summary>
    public static class Stage6BuildTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string CatalogAssetPath = "Assets/Project/ScriptableObjects/FurnitureCatalog.asset";
        private const string BuildOutputDirectory = "Builds/Windows";
        private const string BuildExecutableName = "Rofurly.exe";

        [MenuItem("Rofurly/Tahap 6/1. Siapkan Pengaturan Build Windows (v1.0.0)", false, 90)]
        public static void RunStep1ConfigureBuildSettings()
        {
            ConfigureBuildAndPlayerSettings();

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Tahap 6 — Pengaturan Build Siap!",
                    "Pengaturan Build & Player Settings berhasil diperbarui untuk Rofurly Versi 1.0.0:\n\n" +
                    "• Product Name: Rofurly\n" +
                    "• Company Name: Rofurly\n" +
                    "• Version: 1.0.0\n" +
                    "• Scene Aktif di Build: Assets/Project/Scenes/MainScene.unity\n" +
                    "• Layar: Fullscreen Window (Native Resolution) + Alt+Enter didukung (1280×720 resizable)\n\n" +
                    "Langkah selanjutnya: jalankan 'Rofurly > Tahap 6 > 2. Audit Kesiapan Build' atau langsung '3. Build Aplikasi Windows (.exe)'.",
                    "OK"
                );
            }
        }

        [MenuItem("Rofurly/Tahap 6/2. Audit Kesiapan Build (Cek Menyeluruh)", false, 91)]
        public static void RunStep2AuditBuildReadiness()
        {
            bool passed = RunFullAudit(out string report);
            Debug.Log($"[Rofurly — Audit Tahap 6]\n{report}");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    passed ? "Tahap 6 — Audit Berhasil! Siap Build" : "Tahap 6 — Ditemukan Masalah pada Audit",
                    report,
                    "OK"
                );
            }
        }

        [MenuItem("Rofurly/Tahap 6/3. Build Aplikasi Windows 64-bit (.exe)", false, 92)]
        public static void RunStep3BuildWindows64()
        {
            BuildWindows64(showDialogs: !Application.isBatchMode);
        }

        /// <summary>
        /// Entry point non-interaktif untuk otomatisasi CLI (-batchmode -quit -executeMethod).
        /// Mengatur PlayerSettings, menjalankan audit menyeluruh, lalu membuild Builds/Windows/Rofurly.exe.
        /// </summary>
        public static void RunBatchConfigureAndBuildWindows()
        {
            Debug.Log("[Stage6BuildTool] Memulai konfigurasi, audit, dan build Windows 64-bit (Batch Mode)...");
            ConfigureBuildAndPlayerSettings();

            bool success = BuildWindows64(showDialogs: false);
            if (!success)
            {
                Debug.LogError("[Stage6BuildTool] Proses build Windows 64-bit GAGAL! Cek log di atas.");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[Stage6BuildTool] Proses build Windows 64-bit SELESAI TANPA ERROR!");
        }

        public static void ConfigureBuildAndPlayerSettings()
        {
            // 1. Pastikan MainScene.unity terdaftar dan aktif di EditorBuildSettings.
            if (File.Exists(MainScenePath))
            {
                EditorBuildSettingsScene[] scenes =
                {
                    new EditorBuildSettingsScene(MainScenePath, true)
                };
                EditorBuildSettings.scenes = scenes;
            }
            else
            {
                Debug.LogError($"[Stage6BuildTool] Scene utama tidak ditemukan: {MainScenePath}");
            }

            // 2. Identitas aplikasi desktop Rofurly v1.0.0.
            PlayerSettings.companyName = "Rofurly";
            PlayerSettings.productName = "Rofurly";
            PlayerSettings.bundleVersion = "1.0.0";

            // 3. Pengaturan tampilan desktop Windows (nyaman untuk Alt+Tab & mendukung Alt+Enter).
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[Stage6BuildTool] PlayerSettings & EditorBuildSettings berhasil dikonfigurasi untuk Rofurly v1.0.0.");
        }

        public static bool RunFullAudit(out string reportText)
        {
            StringBuilder report = new StringBuilder();
            bool allPassed = true;

            // 1. Cek Build Settings
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            bool mainSceneInBuild = false;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                if (buildScenes[i].enabled && string.Equals(buildScenes[i].path, MainScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    mainSceneInBuild = true;
                    break;
                }
            }

            AppendCheck(
                report,
                ref allPassed,
                mainSceneInBuild,
                "MainScene.unity terdaftar dan aktif di Build Settings.",
                "MainScene.unity belum terdaftar atau belum dicentang di File > Build Settings."
            );

            // 2. Cek PlayerSettings & URP
            bool identityOk = !string.IsNullOrWhiteSpace(PlayerSettings.productName) &&
                              !string.Equals(PlayerSettings.companyName, "DefaultCompany", StringComparison.OrdinalIgnoreCase);
            AppendCheck(
                report,
                ref allPassed,
                identityOk,
                $"Identitas aplikasi rapi: '{PlayerSettings.productName}' v{PlayerSettings.bundleVersion} ({PlayerSettings.companyName}).",
                $"PlayerSettings masih default (Product: '{PlayerSettings.productName}', Company: '{PlayerSettings.companyName}'). Jalankan langkah 1."
            );

            bool urpOk = GraphicsSettings.defaultRenderPipeline != null;
            AppendCheck(
                report,
                ref allPassed,
                urpOk,
                $"URP Render Pipeline aktif ({GraphicsSettings.defaultRenderPipeline?.name}).",
                "GraphicsSettings.defaultRenderPipeline kosong! Objek bisa tampil merah muda (magenta) di hasil build."
            );

            // 3. Cek 5 Layer Kustom
            string[] requiredLayers = { "Floor", "Wall", "Furniture", "DoorZone", "WorldUI" };
            List<string> missingLayers = new List<string>();
            for (int i = 0; i < requiredLayers.Length; i++)
            {
                if (LayerMask.NameToLayer(requiredLayers[i]) < 0)
                {
                    missingLayers.Add(requiredLayers[i]);
                }
            }

            AppendCheck(
                report,
                ref allPassed,
                missingLayers.Count == 0,
                "Semua 5 layer kustom (Floor, Wall, Furniture, DoorZone, WorldUI) tersedia.",
                $"Layer belum lengkap: {string.Join(", ", missingLayers)}."
            );

            // 4. Buka MainScene dan periksa seluruh sistem utama
            Scene scene = EnsureMainSceneOpen();
            if (!scene.IsValid())
            {
                allPassed = false;
                report.AppendLine("❌ Gagal membuka MainScene.unity.");
                reportText = report.ToString();
                return false;
            }

            // 4a. Cek Missing Scripts di seluruh scene
            int missingScriptsInScene = CountMissingScriptsInScene(scene);
            AppendCheck(
                report,
                ref allPassed,
                missingScriptsInScene == 0,
                "Tidak ditemukan komponen script yang hilang (Missing Script) di MainScene.unity.",
                $"Ditemukan {missingScriptsInScene} komponen Missing Script di MainScene.unity!"
            );

            // 4b. Cek Managers
            AppManager appManager = UnityEngine.Object.FindObjectOfType<AppManager>(true);
            RoomManager roomManager = UnityEngine.Object.FindObjectOfType<RoomManager>(true);
            InventoryManager inventoryManager = UnityEngine.Object.FindObjectOfType<InventoryManager>(true);
            PlacementController placementController = UnityEngine.Object.FindObjectOfType<PlacementController>(true);

            bool managersOk = appManager != null &&
                              roomManager != null &&
                              inventoryManager != null &&
                              placementController != null &&
                              appManager.InitialState == AppState.RoomSelection;
            AppendCheck(
                report,
                ref allPassed,
                managersOk,
                "Seluruh Manager inti lengkap (AppManager=RoomSelection, RoomManager, InventoryManager, PlacementController).",
                "Ada Manager inti yang hilang atau InitialState AppManager bukan RoomSelection."
            );

            // 4c. Cek 3 Preset Kamar & Prefab-nya
            int validRooms = 0;
            int missingRoomScripts = 0;
            if (roomManager != null && roomManager.AvailablePresets != null)
            {
                for (int i = 0; i < roomManager.AvailablePresets.Count; i++)
                {
                    RoomPreset preset = roomManager.AvailablePresets[i];
                    if (preset != null)
                    {
                        validRooms++;
                        missingRoomScripts += CountMissingScriptsInGameObject(preset.gameObject);
                    }
                }
            }

            AppendCheck(
                report,
                ref allPassed,
                validRooms >= 3 && missingRoomScripts == 0,
                $"3 Preset Kamar ({validRooms} terpasang) lengkap dan bebas Missing Script.",
                $"Preset kamar kurang dari 3 ({validRooms}) atau ada Missing Script ({missingRoomScripts})."
            );

            // 4d. Cek Katalog & Prefab Furnitur
            FurnitureCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogAssetPath);
            int validFurniture = 0;
            int invalidFurniture = 0;
            int furnitureLayer = LayerMask.NameToLayer("Furniture");

            if (catalog != null && catalog.Items != null)
            {
                for (int i = 0; i < catalog.Items.Count; i++)
                {
                    FurnitureData item = catalog.Items[i];
                    if (item == null || item.Prefab == null)
                    {
                        invalidFurniture++;
                        continue;
                    }

                    PlacedFurniture pf = item.Prefab.GetComponent<PlacedFurniture>();
                    BoxCollider box = item.Prefab.GetComponent<BoxCollider>();
                    bool layerOk = furnitureLayer < 0 || item.Prefab.layer == furnitureLayer;
                    int brokenScripts = CountMissingScriptsInGameObject(item.Prefab);

                    if (pf != null && box != null && layerOk && brokenScripts == 0)
                    {
                        validFurniture++;
                    }
                    else
                    {
                        invalidFurniture++;
                    }
                }
            }

            AppendCheck(
                report,
                ref allPassed,
                catalog != null && validFurniture >= 6 && invalidFurniture == 0,
                $"FurnitureCatalog.asset valid ({validFurniture} furnitur lengkap dengan Prefab, Collider & Layer Furniture).",
                $"FurnitureCatalog bermasalah (valid: {validFurniture}, invalid: {invalidFurniture})."
            );

            // 4e. Cek Player, Camera, Reticle & Ghost Materials
            FirstPersonController fps = UnityEngine.Object.FindObjectOfType<FirstPersonController>(true);
            ReticleInteractor reticle = UnityEngine.Object.FindObjectOfType<ReticleInteractor>(true);
            bool ghostMaterialsOk = false;
            if (placementController != null)
            {
                SerializedObject placeSo = new SerializedObject(placementController);
                Material validMat = placeSo.FindProperty("validGhostMaterial").objectReferenceValue as Material;
                Material invalidMat = placeSo.FindProperty("invalidGhostMaterial").objectReferenceValue as Material;
                ghostMaterialsOk = validMat != null && invalidMat != null;
            }

            AppendCheck(
                report,
                ref allPassed,
                fps != null && reticle != null && ghostMaterialsOk,
                "Player (FPS Controller), ReticleInteractor, dan Material Ghost Preview (Hijau/Merah) terpasang.",
                "Komponen Player, ReticleInteractor, atau Material Ghost Preview belum lengkap."
            );

            // 4f. Cek Seluruh Panel UI (Start, Catalog, Inventory, Pause, ScreenHUD)
            RoomSelectUI roomSelectUI = UnityEngine.Object.FindObjectOfType<RoomSelectUI>(true);
            WorldSpaceMenuController menuCtrl = UnityEngine.Object.FindObjectOfType<WorldSpaceMenuController>(true);
            CatalogUI catalogUI = UnityEngine.Object.FindObjectOfType<CatalogUI>(true);
            InventoryUI inventoryUI = UnityEngine.Object.FindObjectOfType<InventoryUI>(true);
            PauseMenuUI pauseMenuUI = UnityEngine.Object.FindObjectOfType<PauseMenuUI>(true);
            HUDHintUI hudHintUI = UnityEngine.Object.FindObjectOfType<HUDHintUI>(true);

            bool allUIOk = roomSelectUI != null &&
                           menuCtrl != null &&
                           catalogUI != null &&
                           inventoryUI != null &&
                           pauseMenuUI != null &&
                           hudHintUI != null;

            AppendCheck(
                report,
                ref allPassed,
                allUIOk,
                "Seluruh antarmuka siap (Layar Awal, Katalog, Inventory, Pause, dan ScreenHUD Reticle).",
                "Ada panel UI yang belum ditemukan di MainScene.unity."
            );

            report.AppendLine();
            report.AppendLine(allPassed
                ? "🎉 AUDIT LOLOS 100%! Proyek Rofurly siap dikemas menjadi aplikasi Windows (.exe)."
                : "⚠️ Perbaiki item bertanda ❌ di atas sebelum melanjutkan proses Build.");

            reportText = report.ToString();
            return allPassed;
        }

        public static bool BuildWindows64(bool showDialogs)
        {
            ConfigureBuildAndPlayerSettings();

            if (!RunFullAudit(out string auditReport))
            {
                Debug.LogError($"[Stage6BuildTool] Build dibatalkan karena audit belum lolos:\n{auditReport}");
                if (showDialogs)
                {
                    EditorUtility.DisplayDialog("Build Dibatalkan — Audit Belum Lolos", auditReport, "OK");
                }
                return false;
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDirFullPath = Path.Combine(projectRoot, BuildOutputDirectory);
            string outputExeFullPath = Path.Combine(outputDirFullPath, BuildExecutableName);

            Directory.CreateDirectory(outputDirFullPath);

            // Pastikan scene yang aktif tersimpan sebelum build.
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputExeFullPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[Stage6BuildTool] Memulai build Windows 64-bit ke: {outputExeFullPath}");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double totalSizeMb = summary.totalSize / (1024.0 * 1024.0);
                string successMsg =
                    $"Build Windows 64-bit BERHASIL!\n\n" +
                    $"• File Aplikasi : {outputExeFullPath}\n" +
                    $"• Total Ukuran  : {totalSizeMb:F1} MB\n" +
                    $"• Waktu Build   : {summary.totalTime.TotalSeconds:F1} detik\n" +
                    $"• Error / Warn  : {summary.totalErrors} error, {summary.totalWarnings} warning\n\n" +
                    $"Untuk menjalankan aplikasi, klik ganda file Rofurly.exe di folder Builds/Windows/ " +
                    $"(pastikan seluruh folder beserta Rofurly_Data & UnityPlayer.dll tetap dalam satu folder saat dipindahkan).";

                Debug.Log($"[Stage6BuildTool] {successMsg}");

                if (showDialogs)
                {
                    bool openFolder = EditorUtility.DisplayDialog(
                        "Tahap 6 — Build .exe Berhasil!",
                        successMsg,
                        "Buka Folder Build",
                        "Tutup"
                    );

                    if (openFolder)
                    {
                        EditorUtility.RevealInFinder(outputExeFullPath);
                    }
                }

                return true;
            }

            string failMsg =
                $"Build Windows 64-bit GAGAL (Status: {summary.result}).\n" +
                $"Total Error: {summary.totalErrors}, Warning: {summary.totalWarnings}.\n" +
                $"Periksa jendela Console untuk detail error.";
            Debug.LogError($"[Stage6BuildTool] {failMsg}");

            if (showDialogs)
            {
                EditorUtility.DisplayDialog("Tahap 6 — Build Gagal", failMsg, "OK");
            }

            return false;
        }

        private static void AppendCheck(StringBuilder sb, ref bool allPassed, bool condition, string passMessage, string failMessage)
        {
            if (condition)
            {
                sb.AppendLine($"✅ {passMessage}");
            }
            else
            {
                allPassed = false;
                sb.AppendLine($"❌ {failMessage}");
            }
        }

        private static Scene EnsureMainSceneOpen()
        {
            Scene active = SceneManager.GetActiveScene();
            if (!string.Equals(active.path, MainScenePath, StringComparison.OrdinalIgnoreCase) && File.Exists(MainScenePath))
            {
                active = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }
            return active;
        }

        private static int CountMissingScriptsInScene(Scene scene)
        {
            int missingCount = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                missingCount += CountMissingScriptsInGameObject(roots[i]);
            }
            return missingCount;
        }

        private static int CountMissingScriptsInGameObject(GameObject root)
        {
            if (root == null)
            {
                return 0;
            }

            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            foreach (Transform child in root.transform)
            {
                count += CountMissingScriptsInGameObject(child.gameObject);
            }
            return count;
        }
    }
}

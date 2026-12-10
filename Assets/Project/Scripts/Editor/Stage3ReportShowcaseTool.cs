using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Rofurly.Core;
using Rofurly.Furniture;
using Rofurly.Inventory;
using Rofurly.Player;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor khusus dokumentasi/laporan Tahap 3 Rofurly.
    /// Membuat 3 scene terpisah di Assets/Project/Scenes/Dokumentasi_Tahap3/ yang merepresentasikan
    /// garis besar proses perancangan Tahap 3 tanpa menyentuh MainScene.unity atau prefab asli:
    ///   1. Langkah 1 — 6 Aset Furnitur Dasar Berskala Asli (Kasur, Nakas, Lemari, Meja, Kursi, Rak Buku)
    ///   2. Langkah 2 — Perancangan Panel Menu 3D Melayang Katalog & Inventory (World Space UI)
    ///   3. Langkah 3 — Integrasi InventoryManager, URP Overlay Camera & Uji Coba Play Mode
    /// </summary>
    public static class Stage3ReportShowcaseTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string DocFolderPath = "Assets/Project/Scenes/Dokumentasi_Tahap3";
        private const string Step1ScenePath = DocFolderPath + "/Tahap3_01_Aset6Furnitur.unity";
        private const string Step2ScenePath = DocFolderPath + "/Tahap3_02_MenuKatalogDanInventory.unity";
        private const string Step3ScenePath = DocFolderPath + "/Tahap3_03_IntegrasiDanUjiCoba.unity";

        private const string FurniturePrefabFolder = "Assets/Project/Prefabs/Furniture";
        private const string CatalogAssetPath = "Assets/Project/ScriptableObjects/FurnitureCatalog.asset";
        private const string CatalogSlotPrefabPath = "Assets/Project/Prefabs/UI/CatalogItemSlot.prefab";
        private const string InventorySlotPrefabPath = "Assets/Project/Prefabs/UI/InventoryItemSlot.prefab";

        private const string Room3x3PrefabPath = "Assets/Project/Prefabs/Rooms/Room_3x3.prefab";
        private const string Room3x4PrefabPath = "Assets/Project/Prefabs/Rooms/Room_3x4.prefab";
        private const string Room4x4PrefabPath = "Assets/Project/Prefabs/Rooms/Room_4x4.prefab";

        private const string MatFloorPath = "Assets/Project/Art/Materials/Mat_Floor.mat";
        private const string MatLobbyFloorPath = "Assets/Project/Art/Materials/Mat_LobbyFloor.mat";
        private const string MatLobbyBackdropPath = "Assets/Project/Art/Materials/Mat_LobbyBackdrop.mat";
        private const string VolumeProfilePath = "Assets/Settings/SampleSceneProfile.asset";

        private static readonly (string PrefabName, Vector3 Position)[] ShowcaseFurnitureLayout =
        {
            ("Furn_BedSingle",  new Vector3(-3.55f, 0f, 0.00f)),
            ("Furn_Nightstand", new Vector3(-2.20f, 0f, 0.25f)),
            ("Furn_Wardrobe",   new Vector3(-0.85f, 0f, 0.20f)),
            ("Furn_StudyDesk",  new Vector3( 0.85f, 0f, 0.20f)),
            ("Furn_StudyChair", new Vector3( 2.15f, 0f, 0.15f)),
            ("Furn_Bookshelf",  new Vector3( 3.35f, 0f, 0.25f))
        };

        [MenuItem("Rofurly/Dokumentasi Tahap 3/1. Buat 3 Scene Proses Tahap 3", false, 240)]
        public static void GenerateAllStage3DocScenes()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            CreateDocScenesInternal();
            OpenStep1SceneInternal();

            EditorUtility.DisplayDialog(
                "Dokumentasi Tahap 3 Siap!",
                "3 scene proses perancangan Tahap 3 berhasil dibuat di:\n" +
                DocFolderPath + "\n\n" +
                "• Langkah 1: 6 Prefab Furnitur Berskala Asli (Kasur, Nakas, Lemari, Meja, Kursi, Rak Buku)\n" +
                "• Langkah 2: Perancangan Panel Menu 3D Melayang Katalog & Inventory\n" +
                "• Langkah 3: Integrasi InventoryManager, URP Overlay Camera & Uji Play Mode\n\n" +
                "MainScene.unity dan aset asli Anda tetap aman (tidak diubah).\n" +
                "Saat ini Langkah 1 sudah dibuka dan siap di-screenshot!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 3/2. Buka Langkah 1 — 6 Aset Furnitur Dasar", false, 241)]
        public static void OpenStep1Scene()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureDocScenesExist();
            OpenStep1SceneInternal();
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 3/3. Buka Langkah 2 — Menu 3D Katalog & Inventory", false, 242)]
        public static void OpenStep2Scene()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureDocScenesExist();
            OpenStep2SceneInternal();
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 3/4. Buka Langkah 3 — Integrasi & Uji Play Mode", false, 243)]
        public static void OpenStep3Scene()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureDocScenesExist();
            OpenStep3SceneInternal();
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 3/5. Kembali ke MainScene (Proyek Utama)", false, 254)]
        public static void ReturnToMainScene()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            if (!File.Exists(MainScenePath))
            {
                EditorUtility.DisplayDialog(
                    "MainScene Tidak Ditemukan",
                    $"File tidak ditemukan di {MainScenePath}.",
                    "OK"
                );
                return;
            }

            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Debug.Log("[Dokumentasi Tahap 3] Kembali ke MainScene.unity.");
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 3/6. Hapus Folder Dokumentasi Tahap 3 (Bersih-bersih)", false, 255)]
        public static void CleanupDocScenes()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            if (!AssetDatabase.IsValidFolder(DocFolderPath))
            {
                EditorUtility.DisplayDialog(
                    "Sudah Bersih",
                    "Folder Dokumentasi_Tahap3 sudah tidak ada.",
                    "OK"
                );
                return;
            }

            bool confirm = EditorUtility.DisplayDialog(
                "Hapus Scene Dokumentasi Tahap 3?",
                "Folder sementara berikut akan dihapus:\n" +
                DocFolderPath + "\n\n" +
                "MainScene.unity dan proyek utama Anda tidak akan terpengaruh.",
                "Hapus",
                "Batal"
            );

            if (!confirm)
            {
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(activeScene.path) &&
                activeScene.path.StartsWith(DocFolderPath) &&
                File.Exists(MainScenePath))
            {
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.DeleteAsset(DocFolderPath);
            AssetDatabase.Refresh();
            Debug.Log("[Dokumentasi Tahap 3] Folder dokumentasi sementara berhasil dihapus.");
        }

        private static bool RejectIfPlaying()
        {
            if (!EditorApplication.isPlaying)
            {
                return false;
            }

            EditorUtility.DisplayDialog(
                "Hentikan Play Mode Terlebih Dahulu",
                "Silakan tekan tombol Stop (■) untuk keluar dari Play Mode sebelum berpindah scene dokumentasi.",
                "OK"
            );
            return true;
        }

        private static void EnsureDocScenesExist()
        {
            if (!File.Exists(Step1ScenePath) || !File.Exists(Step2ScenePath) || !File.Exists(Step3ScenePath))
            {
                CreateDocScenesInternal();
            }
        }

        private static void CreateDocScenesInternal()
        {
            if (!Directory.Exists(DocFolderPath))
            {
                Directory.CreateDirectory(DocFolderPath);
                AssetDatabase.Refresh();
            }

            FurnitureCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogAssetPath);
            GameObject catalogSlotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(CatalogSlotPrefabPath);
            GameObject inventorySlotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(InventorySlotPrefabPath);

            CatalogItemSlot catalogSlotPrefab = catalogSlotPrefabGo != null ? catalogSlotPrefabGo.GetComponent<CatalogItemSlot>() : null;
            InventoryItemSlot inventorySlotPrefab = inventorySlotPrefabGo != null ? inventorySlotPrefabGo.GetComponent<InventoryItemSlot>() : null;

            GameObject prefab3x3 = AssetDatabase.LoadAssetAtPath<GameObject>(Room3x3PrefabPath);
            GameObject prefab3x4 = AssetDatabase.LoadAssetAtPath<GameObject>(Room3x4PrefabPath);
            GameObject prefab4x4 = AssetDatabase.LoadAssetAtPath<GameObject>(Room4x4PrefabPath);

            RoomPreset[] roomPresets =
            {
                prefab3x3 != null ? prefab3x3.GetComponent<RoomPreset>() : null,
                prefab3x4 != null ? prefab3x4.GetComponent<RoomPreset>() : null,
                prefab4x4 != null ? prefab4x4.GetComponent<RoomPreset>() : null
            };

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>(MatFloorPath);
            Material matLobbyFloor = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyFloorPath);
            Material matLobbyBackdrop = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyBackdropPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            BuildStep1Scene(matFloor, volumeProfile);
            BuildStep2Scene(matLobbyFloor, volumeProfile);
            BuildStep3Scene(
                roomPresets,
                catalog,
                catalogSlotPrefab,
                inventorySlotPrefab,
                matLobbyFloor,
                matLobbyBackdrop,
                volumeProfile
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Dokumentasi Tahap 3] 3 scene proses Tahap 3 berhasil dibuat di " + DocFolderPath);
        }

        /// <summary>
        /// Langkah 1: Memajang 6 prefab furnitur dasar berskala nyata (1 unit = 1 meter)
        /// sejajar di atas lantai keramik agar bentuk, warna material, dan proporsi ukuran tampak jelas.
        /// </summary>
        private static void BuildStep1Scene(Material matFloor, VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureLightingAndVolume(volumeProfile, Quaternion.Euler(45f, 150f, 0f));

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                EnsureUrpCameraData(mainCam);
                mainCam.transform.position = new Vector3(1.6f, 3.1f, 6.8f);
                mainCam.transform.LookAt(new Vector3(0f, 0.85f, 0.15f));
            }

            int floorLayer = ResolveLayerOrDefault("Floor");
            CreateBox(null, "ShowcaseFloor", new Vector3(0f, -0.05f, 0.15f), new Vector3(10f, 0.1f, 5f), floorLayer, matFloor, true);

            GameObject showcaseRoot = new GameObject("FurnitureShowcase_6Items");

            for (int i = 0; i < ShowcaseFurnitureLayout.Length; i++)
            {
                var entry = ShowcaseFurnitureLayout[i];
                string prefabPath = $"{FurniturePrefabFolder}/{entry.PrefabName}.prefab";
                GameObject prefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefabGo == null)
                {
                    Debug.LogError($"[Dokumentasi Tahap 3] Prefab furnitur tidak ditemukan: {prefabPath}");
                    continue;
                }

                GameObject instance = Object.Instantiate(prefabGo, showcaseRoot.transform);
                instance.name = prefabGo.name;
                instance.transform.position = entry.Position;
                instance.transform.rotation = Quaternion.identity;
            }

            EditorSceneManager.SaveScene(scene, Step1ScenePath);
        }

        /// <summary>
        /// Langkah 2: Menampilkan rancangan kedua panel 3D melayang (CatalogCanvas & InventoryCanvas)
        /// berdampingan lengkap dengan pratinjau kartu slot furnitur agar langsung terlihat jelas di Scene View.
        /// </summary>
        private static void BuildStep2Scene(
            Material matLobbyFloor,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureLightingAndVolume(volumeProfile, Quaternion.Euler(50f, -30f, 0f));

            // Muat ulang aset setelah NewScene agar referensi ScriptableObject & prefab selalu segar.
            FurnitureCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogAssetPath);
            GameObject catalogSlotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(CatalogSlotPrefabPath);
            GameObject inventorySlotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(InventorySlotPrefabPath);
            CatalogItemSlot catalogSlotPrefab = catalogSlotPrefabGo != null ? catalogSlotPrefabGo.GetComponent<CatalogItemSlot>() : null;
            InventoryItemSlot inventorySlotPrefab = inventorySlotPrefabGo != null ? inventorySlotPrefabGo.GetComponent<InventoryItemSlot>() : null;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                EnsureUrpCameraData(mainCam);
                mainCam.transform.position = new Vector3(0f, 1.56f, -3.5f);
                mainCam.transform.LookAt(new Vector3(0f, 1.56f, 0f));
                mainCam.fieldOfView = 48f;
            }

            int floorLayer = ResolveLayerOrDefault("Floor");
            int worldUILayer = ResolveLayerOrDefault("WorldUI");

            CreateBox(null, "StudioFloor", new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 10f), floorLayer, matLobbyFloor, true);

            GameObject worldMenusObj = new GameObject("WorldMenus");

            GameObject catalogCanvas = BuildCatalogCanvas(
                worldMenusObj.transform,
                catalog,
                catalogSlotPrefab,
                worldUILayer,
                out Transform catalogGrid,
                out Text catalogOpenInvLabel
            );
            SetWorldCanvasPose(catalogCanvas, new Vector3(-0.88f, 1.56f, 0f), Quaternion.Euler(0f, -10f, 0f));

            GameObject inventoryCanvas = BuildInventoryCanvas(
                worldMenusObj.transform,
                inventorySlotPrefab,
                worldUILayer,
                out Transform inventoryGrid,
                out GameObject emptyStateObj,
                out Text inventoryCountText
            );
            SetWorldCanvasPose(inventoryCanvas, new Vector3(0.88f, 1.56f, 0f), Quaternion.Euler(0f, 10f, 0f));

            // Isi pratinjau kartu pada kedua panel di Edit Mode agar tampil penuh saat di-screenshot.
            PopulateShowcaseMenuCards(
                catalog,
                catalogSlotPrefabGo,
                inventorySlotPrefabGo,
                catalogGrid,
                catalogOpenInvLabel,
                inventoryGrid,
                emptyStateObj,
                inventoryCountText,
                worldUILayer
            );

            WorldSpaceMenuController menuController = worldMenusObj.AddComponent<WorldSpaceMenuController>();
            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("catalogPanel").objectReferenceValue = catalogCanvas;
            menuSo.FindProperty("inventoryPanel").objectReferenceValue = inventoryCanvas;
            menuSo.FindProperty("playerCamera").objectReferenceValue = mainCam != null ? mainCam.transform : null;
            menuSo.FindProperty("menuDistance").floatValue = 1.32f;
            menuSo.FindProperty("useOverlayCameraRendering").boolValue = true;
            menuSo.FindProperty("inventoryToggleKey").intValue = (int)KeyCode.E;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, Step2ScenePath);
        }

        /// <summary>
        /// Langkah 3: Kondisi lengkap Tahap 3 siap Play Mode (tanpa Placement Tahap 4 & Pause Tahap 5):
        /// pilih kamar -> masuk kamar -> tekan E untuk Inventory -> buka Katalog -> tambah & hapus barang.
        /// </summary>
        private static void BuildStep3Scene(
            RoomPreset[] roomPresets,
            FurnitureCatalog catalog,
            CatalogItemSlot catalogSlotPrefab,
            InventoryItemSlot inventorySlotPrefab,
            Material matLobbyFloor,
            Material matLobbyBackdrop,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureLightingAndVolume(volumeProfile, Quaternion.Euler(50f, -30f, 0f));

            int worldUILayer = ResolveLayerOrDefault("WorldUI");
            int wallLayer = ResolveLayerOrDefault("Wall");

            GameObject roomContainer = new GameObject("RoomContainer");
            GameObject lobbyArea = BuildLobbyArea(matLobbyFloor, matLobbyBackdrop, out Transform lobbySpawnPoint);
            HUDHintUI hudHintUI = BuildScreenHudWithReticleAndHintBar();
            FirstPersonController playerController = BuildPlayerWithOverlayCamera(
                lobbySpawnPoint,
                hudHintUI,
                worldUILayer,
                out Transform playerCameraTransform
            );

            // Panel 3D melayang Katalog & Inventory di bawah WorldMenus (nonaktif saat awal di Lobby)
            GameObject worldMenusObj = new GameObject("WorldMenus");
            GameObject catalogCanvas = BuildCatalogCanvas(
                worldMenusObj.transform,
                catalog,
                catalogSlotPrefab,
                worldUILayer,
                out _,
                out _
            );
            GameObject inventoryCanvas = BuildInventoryCanvas(
                worldMenusObj.transform,
                inventorySlotPrefab,
                worldUILayer,
                out _,
                out _,
                out _
            );
            catalogCanvas.SetActive(false);
            inventoryCanvas.SetActive(false);

            WorldSpaceMenuController menuController = worldMenusObj.AddComponent<WorldSpaceMenuController>();
            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("catalogPanel").objectReferenceValue = catalogCanvas;
            menuSo.FindProperty("inventoryPanel").objectReferenceValue = inventoryCanvas;
            menuSo.FindProperty("pausePanel").objectReferenceValue = null;
            menuSo.FindProperty("playerCamera").objectReferenceValue = playerCameraTransform;
            menuSo.FindProperty("menuDistance").floatValue = 1.32f;
            menuSo.FindProperty("minMenuDistance").floatValue = 0.72f;
            menuSo.FindProperty("wallClearance").floatValue = 0.16f;
            menuSo.FindProperty("verticalOffset").floatValue = -0.04f;
            menuSo.FindProperty("useOverlayCameraRendering").boolValue = true;
            menuSo.FindProperty("wallObstructionMask").intValue = wallLayer >= 0 ? (1 << wallLayer) : 0;
            menuSo.FindProperty("inventoryToggleKey").intValue = (int)KeyCode.E;
            menuSo.FindProperty("pauseKey").intValue = (int)KeyCode.Escape;
            menuSo.FindProperty("alternatePauseKey").intValue = (int)KeyCode.None;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            BuildManagers(roomPresets, roomContainer.transform, lobbyArea, lobbySpawnPoint, playerController);

            EditorSceneManager.SaveScene(scene, Step3ScenePath);
        }

        private static void SetWorldCanvasPose(GameObject canvasObj, Vector3 localPosition, Quaternion localRotation)
        {
            if (canvasObj == null)
            {
                return;
            }

            RectTransform rect = canvasObj.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchoredPosition3D = localPosition;
                rect.localPosition = localPosition;
                rect.localRotation = localRotation;
            }
            else
            {
                canvasObj.transform.localPosition = localPosition;
                canvasObj.transform.localRotation = localRotation;
            }
        }

        private static List<FurnitureData> LoadAllFurnitureDataForShowcase(FurnitureCatalog catalog)
        {
            List<FurnitureData> result = new List<FurnitureData>();
            if (catalog != null && catalog.Items != null)
            {
                for (int i = 0; i < catalog.Items.Count; i++)
                {
                    if (catalog.Items[i] != null)
                    {
                        result.Add(catalog.Items[i]);
                    }
                }
            }

            // Fallback: cari langsung aset FurnitureData di folder ScriptableObjects/Catalog
            if (result.Count == 0)
            {
                string[] guids = AssetDatabase.FindAssets("t:FurnitureData", new[] { "Assets/Project/ScriptableObjects" });
                for (int i = 0; i < guids.Length; i++)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    FurnitureData data = AssetDatabase.LoadAssetAtPath<FurnitureData>(assetPath);
                    if (data != null)
                    {
                        result.Add(data);
                    }
                }
            }

            return result;
        }

        private static void PopulateShowcaseMenuCards(
            FurnitureCatalog catalog,
            GameObject catalogSlotPrefabGo,
            GameObject inventorySlotPrefabGo,
            Transform catalogGrid,
            Text catalogOpenInvLabel,
            Transform inventoryGrid,
            GameObject emptyStateObj,
            Text inventoryCountText,
            int worldUILayer)
        {
            List<FurnitureData> items = LoadAllFurnitureDataForShowcase(catalog);
            if (items.Count == 0)
            {
                Debug.LogWarning("[Dokumentasi Tahap 3] Tidak ada aset FurnitureData yang ditemukan untuk pratinjau Langkah 2.");
                return;
            }

            if (catalogSlotPrefabGo != null && catalogGrid != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    FurnitureData data = items[i];
                    GameObject slotGo = Object.Instantiate(catalogSlotPrefabGo, catalogGrid);
                    slotGo.name = $"CatalogSlot_{data.Id}";
                    CatalogItemSlot slot = slotGo.GetComponent<CatalogItemSlot>();
                    if (slot != null)
                    {
                        slot.Bind(data, i < 3 ? 1 : 0, null);
                    }
                    SetLayerRecursively(slotGo, worldUILayer);
                }
            }

            if (catalogOpenInvLabel != null)
            {
                catalogOpenInvLabel.text = "INVENTORY (3)";
            }

            if (emptyStateObj != null)
            {
                emptyStateObj.SetActive(false);
            }

            if (inventorySlotPrefabGo != null && inventoryGrid != null)
            {
                int previewCount = Mathf.Min(3, items.Count);
                for (int i = 0; i < previewCount; i++)
                {
                    FurnitureData data = items[i];
                    GameObject slotGo = Object.Instantiate(inventorySlotPrefabGo, inventoryGrid);
                    slotGo.name = $"InventorySlot_{data.Id}";
                    InventoryItemSlot slot = slotGo.GetComponent<InventoryItemSlot>();
                    if (slot != null)
                    {
                        slot.Bind(data, 1, null, null);
                    }
                    SetLayerRecursively(slotGo, worldUILayer);
                }

                if (inventoryCountText != null)
                {
                    inventoryCountText.text = $"Total: {previewCount} barang";
                }
            }

            Canvas.ForceUpdateCanvases();
            if (catalogGrid is RectTransform catalogRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(catalogRect);
            }
            if (inventoryGrid is RectTransform invRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(invRect);
            }
        }

        private static void OpenStep1SceneInternal()
        {
            EditorSceneManager.OpenScene(Step1ScenePath, OpenSceneMode.Single);
            GameObject bed = GameObject.Find("Furn_BedSingle");
            if (bed != null)
            {
                Selection.activeGameObject = bed;
                EditorGUIUtility.PingObject(bed);
            }

            // Arahkan kamera Scene View ke sisi depan (+Z) keenam furnitur agar pintu lemari, laci, dan rak terlihat jelas.
            FocusSceneView(
                new Vector3(0.0f, 0.85f, 0.15f),
                Quaternion.Euler(20f, 168f, 0f),
                4.6f
            );
        }

        private static void OpenStep2SceneInternal()
        {
            EditorSceneManager.OpenScene(Step2ScenePath, OpenSceneMode.Single);
            GameObject worldMenus = GameObject.Find("WorldMenus");
            if (worldMenus != null)
            {
                Selection.activeGameObject = worldMenus;
                EditorGUIUtility.PingObject(worldMenus);
            }

            FocusSceneView(
                new Vector3(0f, 1.56f, 0f),
                Quaternion.Euler(8f, 0f, 0f),
                2.05f
            );
        }

        private static void OpenStep3SceneInternal()
        {
            EditorSceneManager.OpenScene(Step3ScenePath, OpenSceneMode.Single);
            GameObject managers = GameObject.Find("Managers");
            if (managers != null)
            {
                Selection.activeGameObject = managers;
                EditorGUIUtility.PingObject(managers);
            }

            FocusSceneView(
                new Vector3(0.05f, 1.52f, -25.95f),
                Quaternion.Euler(9f, 16f, 0f),
                1.40f
            );
        }

        private static void FocusSceneView(Vector3 pivot, Quaternion rotation, float size)
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null && SceneView.sceneViews.Count > 0)
            {
                sceneView = SceneView.sceneViews[0] as SceneView;
            }

            if (sceneView != null)
            {
                sceneView.in2DMode = false;
                sceneView.orthographic = false;
                sceneView.LookAt(pivot, rotation, size);
                sceneView.Repaint();
            }
        }

        private static void ConfigureLightingAndVolume(VolumeProfile volumeProfile, Quaternion lightRotation)
        {
            Light dirLight = Object.FindObjectOfType<Light>();
            if (dirLight != null)
            {
                dirLight.type = LightType.Directional;
                dirLight.transform.position = new Vector3(0f, 4f, 0f);
                dirLight.transform.rotation = lightRotation;
                dirLight.color = new Color(1f, 0.96f, 0.88f, 1f);
                dirLight.intensity = 1.2f;
                dirLight.shadows = LightShadows.Soft;
            }

            if (volumeProfile != null)
            {
                GameObject volumeObj = new GameObject("Global Volume");
                Volume volume = volumeObj.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = volumeProfile;
            }
        }

        private static void EnsureUrpCameraData(Camera cam)
        {
            if (cam == null)
            {
                return;
            }

            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;
        }

        private static GameObject BuildCatalogCanvas(
            Transform parent,
            FurnitureCatalog catalog,
            CatalogItemSlot slotPrefab,
            int worldUILayer,
            out Transform itemsGridTransform,
            out Text openInvLabel)
        {
            Font uiFont = GetDefaultUIFont();

            GameObject canvasObj = CreateWorldMenuCanvasRoot("CatalogCanvas", parent, new Vector2(1040f, 680f), 0.00142f);
            GameObject panelObj = CreateMenuPanelShell(canvasObj.transform, new Vector2(1040f, 680f));

            CreateUIText("TitleText", panelObj.transform, uiFont, "KATALOG FURNITUR", 40, FontStyle.Bold, Color.white, new Vector2(460f, 52f), new Vector2(-250f, 280f), TextAnchor.MiddleLeft);

            WorldUIButton openInvBtn = CreateSimpleWorldButton(
                panelObj.transform,
                uiFont,
                "Btn_OpenInventory",
                new Vector2(250f, 280f),
                new Vector2(210f, 54f),
                "INVENTORY (0)",
                21,
                new Color(0.16f, 0.22f, 0.32f, 0.98f),
                new Color(0.84f, 0.41f, 0.14f, 1f),
                "[Klik Kiri] Buka Menu Inventory",
                out openInvLabel
            );

            WorldUIButton closeBtn = CreateSimpleWorldButton(
                panelObj.transform,
                uiFont,
                "Btn_CloseCatalog",
                new Vector2(432f, 280f),
                new Vector2(126f, 54f),
                "TUTUP",
                21,
                new Color(0.28f, 0.16f, 0.18f, 0.98f),
                new Color(0.76f, 0.22f, 0.22f, 1f),
                "[Klik Kiri] Tutup Katalog",
                out _
            );

            GameObject topDivider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, 236f));
            topDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            GameObject gridObj = CreateUIElement("ItemsGrid", panelObj.transform, new Vector2(944f, 512f), new Vector2(0f, -28f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(460f, 118f);
            grid.spacing = new Vector2(24f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;
            itemsGridTransform = gridObj.transform;

            GameObject botDivider = CreateUIElement("FooterDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, -290f));
            botDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            Text statusText = CreateUIText(
                "StatusText",
                panelObj.transform,
                uiFont,
                "Pilih furnitur yang ingin dimasukkan ke Inventory.",
                21,
                FontStyle.Normal,
                new Color(0.80f, 0.87f, 0.95f, 1f),
                new Vector2(944f, 36f),
                new Vector2(0f, -314f),
                TextAnchor.MiddleCenter
            );

            CatalogUI catalogUI = canvasObj.AddComponent<CatalogUI>();
            SerializedObject so = new SerializedObject(catalogUI);
            so.FindProperty("catalogAsset").objectReferenceValue = catalog;
            so.FindProperty("itemsContainer").objectReferenceValue = gridObj.transform;
            so.FindProperty("slotPrefab").objectReferenceValue = slotPrefab;
            so.FindProperty("openInventoryButton").objectReferenceValue = openInvBtn;
            so.FindProperty("openInventoryButtonLabel").objectReferenceValue = openInvLabel;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(canvasObj, worldUILayer);
            openInvBtn.SyncColliderToRect();
            closeBtn.SyncColliderToRect();

            return canvasObj;
        }

        private static GameObject BuildInventoryCanvas(
            Transform parent,
            InventoryItemSlot slotPrefab,
            int worldUILayer,
            out Transform itemsGridTransform,
            out GameObject emptyStateObj,
            out Text countText)
        {
            Font uiFont = GetDefaultUIFont();

            GameObject canvasObj = CreateWorldMenuCanvasRoot("InventoryCanvas", parent, new Vector2(1040f, 680f), 0.00142f);
            GameObject panelObj = CreateMenuPanelShell(canvasObj.transform, new Vector2(1040f, 680f));

            CreateUIText("TitleText", panelObj.transform, uiFont, "INVENTORY", 40, FontStyle.Bold, Color.white, new Vector2(280f, 52f), new Vector2(-340f, 280f), TextAnchor.MiddleLeft);

            countText = CreateUIText("HeaderCountText", panelObj.transform, uiFont, "Total: 0 barang", 22, FontStyle.Normal, new Color(0.75f, 0.82f, 0.90f, 1f), new Vector2(220f, 38f), new Vector2(-95f, 278f), TextAnchor.MiddleLeft);

            WorldUIButton openCatalogBtn = CreateSimpleWorldButton(
                panelObj.transform,
                uiFont,
                "Btn_OpenCatalog",
                new Vector2(250f, 280f),
                new Vector2(210f, 54f),
                "KATALOG",
                21,
                new Color(0.16f, 0.22f, 0.32f, 0.98f),
                new Color(0.84f, 0.41f, 0.14f, 1f),
                "[Klik Kiri] Buka Menu Katalog",
                out _
            );

            WorldUIButton closeBtn = CreateSimpleWorldButton(
                panelObj.transform,
                uiFont,
                "Btn_CloseInventory",
                new Vector2(432f, 280f),
                new Vector2(126f, 54f),
                "TUTUP",
                21,
                new Color(0.28f, 0.16f, 0.18f, 0.98f),
                new Color(0.76f, 0.22f, 0.22f, 1f),
                "[Klik Kiri] Tutup Inventory",
                out _
            );

            GameObject topDivider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, 236f));
            topDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            emptyStateObj = CreateUIElement("EmptyStateContainer", panelObj.transform, new Vector2(880f, 360f), new Vector2(0f, -20f));
            CreateUIText(
                "EmptyMessage",
                emptyStateObj.transform,
                uiFont,
                "Inventory masih kosong.\nTambahkan furnitur terlebih dahulu dari Menu Katalog.",
                28,
                FontStyle.Normal,
                new Color(0.80f, 0.85f, 0.92f, 1f),
                new Vector2(780f, 100f),
                new Vector2(0f, 54f),
                TextAnchor.MiddleCenter
            );

            WorldUIButton emptyOpenCatalogBtn = CreateSimpleWorldButton(
                emptyStateObj.transform,
                uiFont,
                "Btn_EmptyOpenCatalog",
                new Vector2(0f, -64f),
                new Vector2(300f, 70f),
                "BUKA KATALOG",
                25,
                new Color(0.78f, 0.39f, 0.14f, 0.98f),
                new Color(0.95f, 0.52f, 0.20f, 1f),
                "[Klik Kiri] Buka Katalog Furnitur",
                out _
            );

            GameObject gridObj = CreateUIElement("ItemsGrid", panelObj.transform, new Vector2(944f, 512f), new Vector2(0f, -28f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(460f, 118f);
            grid.spacing = new Vector2(24f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;
            itemsGridTransform = gridObj.transform;

            GameObject botDivider = CreateUIElement("FooterDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, -290f));
            botDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            Text statusText = CreateUIText(
                "StatusText",
                panelObj.transform,
                uiFont,
                "Inventory kosong. Klik tombol BUKA KATALOG untuk memilih furnitur.",
                21,
                FontStyle.Normal,
                new Color(0.80f, 0.87f, 0.95f, 1f),
                new Vector2(944f, 36f),
                new Vector2(0f, -314f),
                TextAnchor.MiddleCenter
            );

            InventoryUI inventoryUI = canvasObj.AddComponent<InventoryUI>();
            SerializedObject so = new SerializedObject(inventoryUI);
            so.FindProperty("itemsContainer").objectReferenceValue = gridObj.transform;
            so.FindProperty("slotPrefab").objectReferenceValue = slotPrefab;
            so.FindProperty("emptyStateContainer").objectReferenceValue = emptyStateObj;
            so.FindProperty("emptyOpenCatalogButton").objectReferenceValue = emptyOpenCatalogBtn;
            so.FindProperty("headerCountText").objectReferenceValue = countText;
            so.FindProperty("openCatalogButton").objectReferenceValue = openCatalogBtn;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(canvasObj, worldUILayer);
            openCatalogBtn.SyncColliderToRect();
            emptyOpenCatalogBtn.SyncColliderToRect();
            closeBtn.SyncColliderToRect();

            return canvasObj;
        }

        private static GameObject BuildLobbyArea(
            Material matLobbyFloor,
            Material matLobbyBackdrop,
            out Transform lobbySpawnPoint)
        {
            int floorLayer = ResolveLayerOrDefault("Floor");
            int worldUILayer = ResolveLayerOrDefault("WorldUI");

            GameObject lobbyArea = new GameObject("LobbyArea");
            lobbyArea.transform.position = new Vector3(0f, 0f, -25f);
            lobbyArea.transform.rotation = Quaternion.identity;

            CreateBox(lobbyArea.transform, "LobbyFloor", new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 10f), floorLayer, matLobbyFloor, true);
            CreateBox(lobbyArea.transform, "LobbyCeiling", new Vector3(0f, 4.55f, 0f), new Vector3(10f, 0.1f, 10f), 0, matLobbyBackdrop, false);
            CreateBox(lobbyArea.transform, "LobbyWall_Front", new Vector3(0f, 2.25f, 4.9f), new Vector3(10f, 4.5f, 0.2f), 0, matLobbyBackdrop, false);
            CreateBox(lobbyArea.transform, "LobbyWall_Back", new Vector3(0f, 2.25f, -4.9f), new Vector3(10f, 4.5f, 0.2f), 0, matLobbyBackdrop, false);
            CreateBox(lobbyArea.transform, "LobbyWall_Left", new Vector3(-4.9f, 2.25f, 0f), new Vector3(0.2f, 4.5f, 10f), 0, matLobbyBackdrop, false);
            CreateBox(lobbyArea.transform, "LobbyWall_Right", new Vector3(4.9f, 2.25f, 0f), new Vector3(0.2f, 4.5f, 10f), 0, matLobbyBackdrop, false);

            GameObject lightObj = new GameObject("LobbyLight");
            lightObj.transform.SetParent(lobbyArea.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 3.2f, -1.0f);
            Light lobbyLight = lightObj.AddComponent<Light>();
            lobbyLight.type = LightType.Point;
            lobbyLight.color = new Color(0.85f, 0.90f, 1f);
            lobbyLight.intensity = 2.4f;
            lobbyLight.range = 10f;

            GameObject spawnObj = new GameObject("LobbySpawnPoint");
            spawnObj.transform.SetParent(lobbyArea.transform, false);
            spawnObj.transform.localPosition = new Vector3(0f, 0.05f, -2.1f);
            spawnObj.transform.localRotation = Quaternion.identity;
            lobbySpawnPoint = spawnObj.transform;

            BuildStartMenuCanvas(lobbyArea.transform, worldUILayer);

            return lobbyArea;
        }

        private static void BuildStartMenuCanvas(Transform parent, int worldUILayer)
        {
            Font uiFont = GetDefaultUIFont();

            GameObject canvasObj = new GameObject("StartMenuCanvas");
            canvasObj.transform.SetParent(parent, false);
            canvasObj.transform.localPosition = new Vector3(0f, 1.62f, -0.70f);
            canvasObj.transform.localRotation = Quaternion.identity;
            canvasObj.transform.localScale = Vector3.one * 0.00185f;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(980f, 540f);

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;

            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject panelObj = CreateMenuPanelShell(canvasObj.transform, new Vector2(980f, 540f));

            CreateUIText("TitleText", panelObj.transform, uiFont, "ROFURLY", 58, FontStyle.Bold, Color.white, new Vector2(880f, 72f), new Vector2(0f, 204f), TextAnchor.MiddleCenter);
            CreateUIText("SubtitleText", panelObj.transform, uiFont, "PILIH UKURAN KAMAR", 26, FontStyle.Normal, new Color(0.72f, 0.78f, 0.87f, 1f), new Vector2(880f, 40f), new Vector2(0f, 144f), TextAnchor.MiddleCenter);

            GameObject divider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(880f, 2f), new Vector2(0f, 108f));
            divider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            WorldUIButton btn3x3 = CreateRoomCardButton(panelObj.transform, uiFont, "Btn_Room3x3", new Vector2(-302f, -12f), "3 × 3 m", "[Klik Kiri] Masuk Kamar 3×3 m");
            WorldUIButton btn3x4 = CreateRoomCardButton(panelObj.transform, uiFont, "Btn_Room3x4", new Vector2(0f, -12f), "3 × 4 m", "[Klik Kiri] Masuk Kamar 3×4 m");
            WorldUIButton btn4x4 = CreateRoomCardButton(panelObj.transform, uiFont, "Btn_Room4x4", new Vector2(302f, -12f), "4 × 4 m", "[Klik Kiri] Masuk Kamar 4×4 m");

            WorldUIButton btnExit = CreateSimpleWorldButton(
                panelObj.transform,
                uiFont,
                "Btn_Exit",
                new Vector2(0f, -196f),
                new Vector2(320f, 72f),
                "KELUAR",
                28,
                new Color(0.22f, 0.14f, 0.16f, 0.96f),
                new Color(0.76f, 0.22f, 0.22f, 1f),
                "[Klik Kiri] Keluar",
                out _
            );

            RoomSelectUI selectUI = canvasObj.AddComponent<RoomSelectUI>();
            SerializedObject so = new SerializedObject(selectUI);
            so.FindProperty("buttonRoom3x3").objectReferenceValue = btn3x3;
            so.FindProperty("buttonRoom3x4").objectReferenceValue = btn3x4;
            so.FindProperty("buttonRoom4x4").objectReferenceValue = btn4x4;
            so.FindProperty("buttonExit").objectReferenceValue = btnExit;
            so.FindProperty("previewInfoText").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(canvasObj, worldUILayer);

            btn3x3.SyncColliderToRect();
            btn3x4.SyncColliderToRect();
            btn4x4.SyncColliderToRect();
            btnExit.SyncColliderToRect();
        }

        private static WorldUIButton CreateRoomCardButton(
            Transform parent,
            Font font,
            string name,
            Vector2 anchoredPos,
            string sizeLabel,
            string hoverHint)
        {
            Vector2 cardSize = new Vector2(276f, 186f);
            GameObject btnObj = CreateUIElement(name, parent, cardSize, anchoredPos);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = new Color(0.13f, 0.16f, 0.22f, 0.96f);

            Button button = btnObj.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            GameObject borderObj = CreateUIElement("AccentBar", btnObj.transform, new Vector2(276f, 6f), new Vector2(0f, 90f));
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = new Color(1f, 1f, 1f, 0.16f);
            borderImg.raycastTarget = false;

            CreateUIText("SizeText", btnObj.transform, font, sizeLabel, 64, FontStyle.Bold, Color.white, new Vector2(260f, 96f), Vector2.zero, TextAnchor.MiddleCenter);

            WorldUIButton worldBtn = btnObj.AddComponent<WorldUIButton>();
            SerializedObject so = new SerializedObject(worldBtn);
            so.FindProperty("targetBackground").objectReferenceValue = bg;
            so.FindProperty("accentBorder").objectReferenceValue = borderImg;
            so.FindProperty("hoverHint").stringValue = hoverHint;
            so.FindProperty("hoverDescription").stringValue = string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();

            return worldBtn;
        }

        private static HUDHintUI BuildScreenHudWithReticleAndHintBar()
        {
            GameObject hudObj = new GameObject("ScreenHUD");

            Canvas canvas = hudObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = hudObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            hudObj.AddComponent<GraphicRaycaster>();

            GameObject reticleObj = new GameObject("Reticle");
            reticleObj.transform.SetParent(hudObj.transform, false);

            RectTransform rect = reticleObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(10f, 10f);

            Image reticleImage = reticleObj.AddComponent<Image>();
            Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            if (knobSprite != null)
            {
                reticleImage.sprite = knobSprite;
            }
            reticleImage.color = new Color(1f, 1f, 1f, 0.9f);
            reticleImage.raycastTarget = false;

            Outline outline = reticleObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(1f, -1f);

            Font uiFont = GetDefaultUIFont();

            GameObject hintBarObj = new GameObject("HintBar");
            hintBarObj.transform.SetParent(hudObj.transform, false);
            RectTransform barRect = hintBarObj.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 34f);
            barRect.sizeDelta = new Vector2(880f, 44f);

            Image barBg = hintBarObj.AddComponent<Image>();
            barBg.color = new Color(0.06f, 0.08f, 0.12f, 0.72f);
            barBg.raycastTarget = false;

            Text hintText = CreateUIText(
                "HintText",
                hintBarObj.transform,
                uiFont,
                "[Mouse] Arahkan titik bidik ke panel menu   |   [Klik Kiri] Pilih ukuran kamar",
                20,
                FontStyle.Normal,
                new Color(0.95f, 0.96f, 0.98f, 1f),
                new Vector2(840f, 36f),
                Vector2.zero,
                TextAnchor.MiddleCenter
            );

            HUDHintUI hudHintUI = hudObj.AddComponent<HUDHintUI>();
            SerializedObject so = new SerializedObject(hudHintUI);
            so.FindProperty("reticleImage").objectReferenceValue = reticleImage;
            so.FindProperty("hintContainer").objectReferenceValue = hintBarObj;
            so.FindProperty("hintText").objectReferenceValue = hintText;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hudHintUI;
        }

        private static FirstPersonController BuildPlayerWithOverlayCamera(
            Transform spawnPoint,
            HUDHintUI hudHintUI,
            int worldUILayer,
            out Transform playerCameraTransform)
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.layer = 0;
            playerObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

            CharacterController cc = playerObj.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.02f;
            cc.stepOffset = 0.25f;
            cc.minMoveDistance = 0.001f;

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            mainCam.transform.SetParent(playerObj.transform, false);
            mainCam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            mainCam.transform.localRotation = Quaternion.identity;
            mainCam.nearClipPlane = 0.08f;
            mainCam.fieldOfView = 72f;

            int worldUIMask = 1 << worldUILayer;
            mainCam.cullingMask &= ~worldUIMask;

            // URP Overlay Camera (WorldUICamera) agar menu 3D tidak pernah terpotong dinding
            GameObject overlayObj = new GameObject("WorldUICamera");
            overlayObj.transform.SetParent(mainCam.transform, false);
            overlayObj.transform.localPosition = Vector3.zero;
            overlayObj.transform.localRotation = Quaternion.identity;

            Camera overlayCam = overlayObj.AddComponent<Camera>();
            overlayCam.fieldOfView = mainCam.fieldOfView;
            overlayCam.nearClipPlane = 0.05f;
            overlayCam.farClipPlane = 15f;
            overlayCam.cullingMask = worldUIMask;
            overlayCam.allowHDR = mainCam.allowHDR;
            overlayCam.allowMSAA = mainCam.allowMSAA;

            UniversalAdditionalCameraData mainCamData = mainCam.GetUniversalAdditionalCameraData();
            mainCamData.renderType = CameraRenderType.Base;
            mainCamData.renderPostProcessing = true;

            UniversalAdditionalCameraData overlayCamData = overlayCam.GetUniversalAdditionalCameraData();
            overlayCamData.renderType = CameraRenderType.Overlay;
            overlayCamData.renderShadows = false;
            overlayCamData.renderPostProcessing = false;

            mainCamData.cameraStack.RemoveAll(c => c == null);
            if (!mainCamData.cameraStack.Contains(overlayCam))
            {
                mainCamData.cameraStack.Add(overlayCam);
            }

            ReticleInteractor interactor = mainCam.gameObject.AddComponent<ReticleInteractor>();
            SerializedObject rSo = new SerializedObject(interactor);
            rSo.FindProperty("worldUILayerMask").intValue = worldUIMask;
            rSo.FindProperty("worldUIInteractDistance").floatValue = 10f;
            rSo.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
            rSo.ApplyModifiedPropertiesWithoutUndo();

            FirstPersonController fps = playerObj.AddComponent<FirstPersonController>();
            SerializedObject fpsSo = new SerializedObject(fps);
            fpsSo.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
            fpsSo.FindProperty("moveSpeed").floatValue = 2.0f;
            fpsSo.ApplyModifiedPropertiesWithoutUndo();

            playerCameraTransform = mainCam.transform;
            return fps;
        }

        private static void BuildManagers(
            RoomPreset[] roomPresets,
            Transform roomContainer,
            GameObject lobbyArea,
            Transform lobbySpawnPoint,
            FirstPersonController playerController)
        {
            GameObject managersObj = new GameObject("Managers");

            AppManager appManager = managersObj.AddComponent<AppManager>();
            SerializedObject appSo = new SerializedObject(appManager);
            appSo.FindProperty("initialState").enumValueIndex = (int)AppState.RoomSelection;
            appSo.ApplyModifiedPropertiesWithoutUndo();

            RoomManager roomManager = managersObj.AddComponent<RoomManager>();
            SerializedObject roomSo = new SerializedObject(roomManager);
            SerializedProperty presetsProp = roomSo.FindProperty("roomPresets");
            presetsProp.arraySize = roomPresets.Length;
            for (int i = 0; i < roomPresets.Length; i++)
            {
                presetsProp.GetArrayElementAtIndex(i).objectReferenceValue = roomPresets[i];
            }

            roomSo.FindProperty("roomContainer").objectReferenceValue = roomContainer;
            roomSo.FindProperty("lobbyArea").objectReferenceValue = lobbyArea;
            roomSo.FindProperty("lobbySpawnPoint").objectReferenceValue = lobbySpawnPoint;
            roomSo.FindProperty("playerController").objectReferenceValue = playerController;
            roomSo.FindProperty("legacyTestArena").objectReferenceValue = null;
            roomSo.FindProperty("returnToLobbyKey").intValue = (int)KeyCode.Q;
            roomSo.ApplyModifiedPropertiesWithoutUndo();

            managersObj.AddComponent<InventoryManager>();
        }

        private static GameObject CreateWorldMenuCanvasRoot(string name, Transform parent, Vector2 sizeDelta, float scale)
        {
            GameObject canvasObj = new GameObject(name);
            canvasObj.transform.SetParent(parent, false);
            canvasObj.transform.localPosition = new Vector3(0f, 1.60f, 1.35f);
            canvasObj.transform.localRotation = Quaternion.identity;
            canvasObj.transform.localScale = Vector3.one * scale;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = canvasObj.GetComponent<RectTransform>();
            rect.sizeDelta = sizeDelta;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static GameObject CreateMenuPanelShell(Transform canvasParent, Vector2 size)
        {
            GameObject panelObj = CreateUIElement("PanelBackground", canvasParent, size, Vector2.zero);
            Image panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.07f, 0.09f, 0.13f, 0.95f);
            panelImg.raycastTarget = false;

            GameObject topBar = CreateUIElement("AccentTopBar", panelObj.transform, new Vector2(size.x, 7f), new Vector2(0f, size.y * 0.5f - 3.5f));
            Image topBarImg = topBar.AddComponent<Image>();
            topBarImg.color = new Color(0.88f, 0.45f, 0.16f, 1f);
            topBarImg.raycastTarget = false;

            return panelObj;
        }

        private static WorldUIButton CreateSimpleWorldButton(
            Transform parent,
            Font font,
            string name,
            Vector2 anchoredPos,
            Vector2 size,
            string label,
            int fontSize,
            Color normalColor,
            Color hoverColor,
            string hoverHint,
            out Text labelText)
        {
            GameObject btnObj = CreateUIElement(name, parent, size, anchoredPos);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = normalColor;

            Button button = btnObj.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            labelText = CreateUIText("Label", btnObj.transform, font, label, fontSize, FontStyle.Bold, Color.white, size - new Vector2(14f, 8f), Vector2.zero, TextAnchor.MiddleCenter);

            WorldUIButton worldBtn = btnObj.AddComponent<WorldUIButton>();
            SerializedObject so = new SerializedObject(worldBtn);
            so.FindProperty("targetBackground").objectReferenceValue = bg;
            so.FindProperty("normalColor").colorValue = normalColor;
            so.FindProperty("hoverColor").colorValue = hoverColor;
            so.FindProperty("hoverHint").stringValue = hoverHint;
            so.FindProperty("hoverDescription").stringValue = string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();

            return worldBtn;
        }

        private static GameObject CreateBox(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            int layer,
            Material material,
            bool keepCollider)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            if (parent != null)
            {
                cube.transform.SetParent(parent, false);
            }
            cube.transform.localPosition = localPosition;
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = localScale;
            cube.layer = layer;

            Renderer renderer = cube.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!keepCollider)
            {
                Collider col = cube.GetComponent<Collider>();
                if (col != null)
                {
                    Object.DestroyImmediate(col);
                }
            }

            return cube;
        }

        private static GameObject CreateUIElement(string name, Transform parent, Vector2 size, Vector2 anchoredPos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;
            return obj;
        }

        private static Text CreateUIText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            Vector2 size,
            Vector2 anchoredPos,
            TextAnchor alignment)
        {
            GameObject obj = CreateUIElement(name, parent, size, anchoredPos);
            Text text = obj.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Font GetDefaultUIFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static int ResolveLayerOrDefault(string layerName)
        {
            int index = LayerMask.NameToLayer(layerName);
            return index >= 0 ? index : 0;
        }
    }
}

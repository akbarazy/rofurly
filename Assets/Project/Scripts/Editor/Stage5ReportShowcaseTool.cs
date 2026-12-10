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
using Rofurly.Placement;
using Rofurly.Player;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor khusus dokumentasi/laporan Tahap 5 Rofurly.
    /// Membuat 3 scene terpisah di Assets/Project/Scenes/Dokumentasi_Tahap5/ yang merepresentasikan
    /// garis besar proses perancangan Tahap 5 tanpa menyentuh MainScene.unity atau aset asli:
    ///   1. Langkah 1 — Setup Edit Furnitur Terpasang (ReticleInteractor Furniture/Wall Mask & PlacementController)
    ///   2. Langkah 2 — Perancangan Panel 3D Melayang Menu Pause (PauseCanvas: Reset, Ganti Ruangan, Keluar)
    ///   3. Langkah 3 — Integrasi Lengkap Tahap 5 & Uji Coba Play Mode (Edit Furnitur, Pause Q/Esc, Reset)
    /// </summary>
    public static class Stage5ReportShowcaseTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string DocFolderPath = "Assets/Project/Scenes/Dokumentasi_Tahap5";
        private const string Step1ScenePath = DocFolderPath + "/Tahap5_01_EditFurniturTerpasang.unity";
        private const string Step2ScenePath = DocFolderPath + "/Tahap5_02_MenuPause3D.unity";
        private const string Step3ScenePath = DocFolderPath + "/Tahap5_03_IntegrasiDanUjiCoba.unity";

        private const string BedPrefabPath = "Assets/Project/Prefabs/Furniture/Furn_BedSingle.prefab";
        private const string WardrobePrefabPath = "Assets/Project/Prefabs/Furniture/Furn_Wardrobe.prefab";
        private const string DeskPrefabPath = "Assets/Project/Prefabs/Furniture/Furn_StudyDesk.prefab";

        private const string CatalogAssetPath = "Assets/Project/ScriptableObjects/FurnitureCatalog.asset";
        private const string CatalogSlotPrefabPath = "Assets/Project/Prefabs/UI/CatalogItemSlot.prefab";
        private const string InventorySlotPrefabPath = "Assets/Project/Prefabs/UI/InventoryItemSlot.prefab";

        private const string Room3x3PrefabPath = "Assets/Project/Prefabs/Rooms/Room_3x3.prefab";
        private const string Room3x4PrefabPath = "Assets/Project/Prefabs/Rooms/Room_3x4.prefab";
        private const string Room4x4PrefabPath = "Assets/Project/Prefabs/Rooms/Room_4x4.prefab";

        private const string MatGhostValidPath = "Assets/Project/Art/Materials/Mat_GhostValid.mat";
        private const string MatGhostInvalidPath = "Assets/Project/Art/Materials/Mat_GhostInvalid.mat";
        private const string MatLobbyFloorPath = "Assets/Project/Art/Materials/Mat_LobbyFloor.mat";
        private const string MatLobbyBackdropPath = "Assets/Project/Art/Materials/Mat_LobbyBackdrop.mat";
        private const string VolumeProfilePath = "Assets/Settings/SampleSceneProfile.asset";

        [MenuItem("Rofurly/Dokumentasi Tahap 5/1. Buat 3 Scene Proses Tahap 5", false, 280)]
        public static void GenerateAllStage5DocScenes()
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
                "Dokumentasi Tahap 5 Siap!",
                "3 scene proses perancangan Tahap 5 berhasil dibuat di:\n" +
                DocFolderPath + "\n\n" +
                "• Langkah 1: Konfigurasi Edit Furnitur Terpasang (ReticleInteractor & PlacementController)\n" +
                "• Langkah 2: Perancangan Panel 3D Melayang Menu Pause (Reset, Ganti Ruangan, Keluar)\n" +
                "• Langkah 3: Integrasi Lengkap & Uji Coba Play Mode (Edit, Pause Q/Esc, Reset Ruangan)\n\n" +
                "MainScene.unity dan proyek utama Anda tetap aman (tidak diubah).\n" +
                "Saat ini Langkah 1 sudah dibuka dan siap di-screenshot!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 5/2. Buka Langkah 1 — Setup Edit Furnitur Terpasang", false, 281)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 5/3. Buka Langkah 2 — Perancangan Menu Pause 3D", false, 282)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 5/4. Buka Langkah 3 — Integrasi & Uji Play Mode", false, 283)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 5/5. Kembali ke MainScene (Proyek Utama)", false, 294)]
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
            Debug.Log("[Dokumentasi Tahap 5] Kembali ke MainScene.unity.");
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 5/6. Hapus Folder Dokumentasi Tahap 5 (Bersih-bersih)", false, 295)]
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
                    "Folder Dokumentasi_Tahap5 sudah tidak ada.",
                    "OK"
                );
                return;
            }

            bool confirm = EditorUtility.DisplayDialog(
                "Hapus Scene Dokumentasi Tahap 5?",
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
            Debug.Log("[Dokumentasi Tahap 5] Folder dokumentasi sementara berhasil dihapus.");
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

            BuildStep1Scene();
            BuildStep2Scene();
            BuildStep3Scene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Dokumentasi Tahap 5] 3 scene proses Tahap 5 berhasil dibuat di " + DocFolderPath);
        }

        /// <summary>
        /// Langkah 1: Menampilkan kamar cutaway berisi 3 furnitur terpasang dan Player,
        /// dengan ReticleInteractor pada Main Camera dikonfigurasi lengkap untuk fitur edit Tahap 5
        /// (Furniture LayerMask, Wall LayerMask, jarak interaksi, & referensi PlacementController).
        /// </summary>
        private static void BuildStep1Scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject room3x4Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Room3x4PrefabPath);
            GameObject bedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BedPrefabPath);
            GameObject wardrobePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardrobePrefabPath);
            GameObject deskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DeskPrefabPath);
            Material matGhostValid = AssetDatabase.LoadAssetAtPath<Material>(MatGhostValidPath);
            Material matGhostInvalid = AssetDatabase.LoadAssetAtPath<Material>(MatGhostInvalidPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            ConfigureLightingAndVolume(volumeProfile);

            GameObject roomContainer = new GameObject("RoomContainer");
            if (room3x4Prefab != null)
            {
                GameObject roomInstance = Object.Instantiate(room3x4Prefab, roomContainer.transform);
                roomInstance.name = "Room_3x4_Terisi";
                roomInstance.transform.position = Vector3.zero;
                roomInstance.transform.rotation = Quaternion.identity;

                Transform ceiling = roomInstance.transform.Find("Ceiling");
                if (ceiling != null) ceiling.gameObject.SetActive(false);

                Transform lamp = roomInstance.transform.Find("CeilingLamp");
                if (lamp != null) lamp.gameObject.SetActive(false);

                Transform furnRoot = roomInstance.transform.Find("FurnitureContainer");
                Transform targetParent = furnRoot != null ? furnRoot : roomInstance.transform;

                if (bedPrefab != null)
                {
                    GameObject bed = Object.Instantiate(bedPrefab, targetParent);
                    bed.name = "Furn_BedSingle";
                    bed.transform.localPosition = new Vector3(-0.96f, 0f, 0.94f);
                    bed.transform.localRotation = Quaternion.identity;
                }

                if (wardrobePrefab != null)
                {
                    GameObject wardrobe = Object.Instantiate(wardrobePrefab, targetParent);
                    wardrobe.name = "Furn_Wardrobe";
                    wardrobe.transform.localPosition = new Vector3(0.84f, 0f, 1.62f);
                    wardrobe.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }

                if (deskPrefab != null)
                {
                    GameObject desk = Object.Instantiate(deskPrefab, targetParent);
                    desk.name = "Furn_StudyDesk";
                    desk.transform.localPosition = new Vector3(0.84f, 0f, -0.10f);
                    desk.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                }
            }

            HUDHintUI hudHintUI = BuildScreenHudWithReticleAndHintBar();

            GameObject spawnTemp = new GameObject("SpawnTemp");
            spawnTemp.transform.position = new Vector3(-0.20f, 0.05f, -1.05f);
            spawnTemp.transform.rotation = Quaternion.Euler(0f, 36f, 0f);

            int worldUILayer = ResolveLayerOrDefault("WorldUI");
            FirstPersonController playerController = BuildPlayerWithOverlayCamera(
                spawnTemp.transform,
                hudHintUI,
                worldUILayer,
                out Camera mainCam,
                out CharacterController playerCC,
                out ReticleInteractor reticleInteractor
            );
            Object.DestroyImmediate(spawnTemp);

            GameObject managersObj = new GameObject("Managers");
            AppManager appManager = managersObj.AddComponent<AppManager>();
            SerializedObject appSo = new SerializedObject(appManager);
            appSo.FindProperty("initialState").enumValueIndex = (int)AppState.Explore;
            appSo.ApplyModifiedPropertiesWithoutUndo();

            managersObj.AddComponent<InventoryManager>();
            PlacementController placement = AttachAndConfigurePlacementController(
                managersObj,
                mainCam,
                playerCC,
                hudHintUI,
                matGhostValid,
                matGhostInvalid
            );

            WireReticleForStage5Edit(reticleInteractor, hudHintUI, placement);

            EditorSceneManager.SaveScene(scene, Step1ScenePath);
        }

        /// <summary>
        /// Langkah 2: Menampilkan perancangan panel 3D melayang Menu Pause (PauseCanvas)
        /// dengan 3 tombol utama (Reset Ruangan, Ganti Ruangan, Keluar Aplikasi) dan komponen PauseMenuUI.
        /// </summary>
        private static void BuildStep2Scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Material matLobbyFloor = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyFloorPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            ConfigureLightingAndVolume(volumeProfile);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                EnsureUrpCameraData(mainCam);
                mainCam.transform.position = new Vector3(0f, 1.56f, -3.1f);
                mainCam.transform.LookAt(new Vector3(0f, 1.56f, 0f));
                mainCam.fieldOfView = 45f;
            }

            int floorLayer = ResolveLayerOrDefault("Floor");
            int worldUILayer = ResolveLayerOrDefault("WorldUI");

            CreateBox(null, "StudioFloor", new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 10f), floorLayer, matLobbyFloor, true);

            GameObject worldMenusObj = new GameObject("WorldMenus");
            GameObject pauseCanvas = BuildPauseCanvas(
                worldMenusObj.transform,
                worldUILayer,
                "Kamar 3×4 m   •   3 furnitur terpasang"
            );
            SetWorldCanvasPose(pauseCanvas, new Vector3(0f, 1.56f, 0f), Quaternion.identity);

            WorldSpaceMenuController menuController = worldMenusObj.AddComponent<WorldSpaceMenuController>();
            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("pausePanel").objectReferenceValue = pauseCanvas;
            menuSo.FindProperty("playerCamera").objectReferenceValue = mainCam != null ? mainCam.transform : null;
            menuSo.FindProperty("menuDistance").floatValue = 1.32f;
            menuSo.FindProperty("useOverlayCameraRendering").boolValue = true;
            menuSo.FindProperty("inventoryToggleKey").intValue = (int)KeyCode.E;
            menuSo.FindProperty("pauseKey").intValue = (int)KeyCode.Escape;
            menuSo.FindProperty("alternatePauseKey").intValue = (int)KeyCode.Q;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, Step2ScenePath);
        }

        /// <summary>
        /// Langkah 3: Kondisi lengkap Tahap 5 siap Play Mode (seluruh fitur Versi 1 lengkap:
        /// pilih kamar, Katalog & Inventory [E], taruh & edit furnitur [Klik Kiri, R, E, Klik Kanan],
        /// serta Menu Pause 3D [Q / Esc] dengan Reset Ruangan, Ganti Ruangan, dan Keluar Aplikasi).
        /// </summary>
        private static void BuildStep3Scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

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

            Material matLobbyFloor = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyFloorPath);
            Material matLobbyBackdrop = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyBackdropPath);
            Material matGhostValid = AssetDatabase.LoadAssetAtPath<Material>(MatGhostValidPath);
            Material matGhostInvalid = AssetDatabase.LoadAssetAtPath<Material>(MatGhostInvalidPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            ConfigureLightingAndVolume(volumeProfile);

            int worldUILayer = ResolveLayerOrDefault("WorldUI");
            int wallLayer = ResolveLayerOrDefault("Wall");

            GameObject roomContainer = new GameObject("RoomContainer");
            GameObject lobbyArea = BuildLobbyArea(matLobbyFloor, matLobbyBackdrop, out Transform lobbySpawnPoint);
            HUDHintUI hudHintUI = BuildScreenHudWithReticleAndHintBar();
            FirstPersonController playerController = BuildPlayerWithOverlayCamera(
                lobbySpawnPoint,
                hudHintUI,
                worldUILayer,
                out Camera mainCam,
                out CharacterController playerCC,
                out ReticleInteractor reticleInteractor
            );

            // 3 Panel 3D Melayang: Katalog, Inventory, dan Menu Pause
            GameObject worldMenusObj = new GameObject("WorldMenus");
            GameObject catalogCanvas = BuildCatalogCanvas(worldMenusObj.transform, catalog, catalogSlotPrefab, worldUILayer);
            GameObject inventoryCanvas = BuildInventoryCanvas(worldMenusObj.transform, inventorySlotPrefab, worldUILayer);
            GameObject pauseCanvas = BuildPauseCanvas(worldMenusObj.transform, worldUILayer, "Kamar Aktif   •   0 furnitur terpasang");

            catalogCanvas.SetActive(false);
            inventoryCanvas.SetActive(false);
            pauseCanvas.SetActive(false);

            WorldSpaceMenuController menuController = worldMenusObj.AddComponent<WorldSpaceMenuController>();
            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("catalogPanel").objectReferenceValue = catalogCanvas;
            menuSo.FindProperty("inventoryPanel").objectReferenceValue = inventoryCanvas;
            menuSo.FindProperty("pausePanel").objectReferenceValue = pauseCanvas;
            menuSo.FindProperty("playerCamera").objectReferenceValue = mainCam.transform;
            menuSo.FindProperty("menuDistance").floatValue = 1.32f;
            menuSo.FindProperty("minMenuDistance").floatValue = 0.72f;
            menuSo.FindProperty("wallClearance").floatValue = 0.16f;
            menuSo.FindProperty("verticalOffset").floatValue = -0.04f;
            menuSo.FindProperty("useOverlayCameraRendering").boolValue = true;
            menuSo.FindProperty("wallObstructionMask").intValue = wallLayer >= 0 ? (1 << wallLayer) : 0;
            menuSo.FindProperty("inventoryToggleKey").intValue = (int)KeyCode.E;
            menuSo.FindProperty("pauseKey").intValue = (int)KeyCode.Escape;
            menuSo.FindProperty("alternatePauseKey").intValue = (int)KeyCode.Q;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            PlacementController placement = BuildManagersForStage5(
                roomPresets,
                catalog,
                roomContainer.transform,
                lobbyArea,
                lobbySpawnPoint,
                playerController,
                mainCam,
                playerCC,
                hudHintUI,
                matGhostValid,
                matGhostInvalid
            );

            WireReticleForStage5Edit(reticleInteractor, hudHintUI, placement);

            EditorSceneManager.SaveScene(scene, Step3ScenePath);
        }

        private static void WireReticleForStage5Edit(
            ReticleInteractor reticle,
            HUDHintUI hudHintUI,
            PlacementController placement)
        {
            if (reticle == null)
            {
                return;
            }

            int worldUILayer = ResolveLayerOrDefault("WorldUI");
            int furnitureLayer = ResolveLayerOrDefault("Furniture");
            int wallLayer = ResolveLayerOrDefault("Wall");

            SerializedObject rSo = new SerializedObject(reticle);
            rSo.FindProperty("worldUILayerMask").intValue = 1 << worldUILayer;
            rSo.FindProperty("worldUIInteractDistance").floatValue = 10f;
            rSo.FindProperty("furnitureLayerMask").intValue = 1 << furnitureLayer;
            rSo.FindProperty("wallLayerMask").intValue = 1 << wallLayer;
            rSo.FindProperty("furnitureInteractDistance").floatValue = 5.0f;
            rSo.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
            rSo.FindProperty("placementController").objectReferenceValue = placement;
            rSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PlacementController AttachAndConfigurePlacementController(
            GameObject managersObj,
            Camera mainCam,
            CharacterController playerCC,
            HUDHintUI hudHintUI,
            Material validMat,
            Material invalidMat)
        {
            PlacementController placement = managersObj.AddComponent<PlacementController>();

            int floorLayer = ResolveLayerOrDefault("Floor");
            int wallLayer = ResolveLayerOrDefault("Wall");
            int furnitureLayer = ResolveLayerOrDefault("Furniture");

            SerializedObject so = new SerializedObject(placement);
            so.FindProperty("playerCamera").objectReferenceValue = mainCam;
            so.FindProperty("playerCharacterController").objectReferenceValue = playerCC;
            so.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
            so.FindProperty("validGhostMaterial").objectReferenceValue = validMat;
            so.FindProperty("invalidGhostMaterial").objectReferenceValue = invalidMat;
            so.FindProperty("floorLayerMask").intValue = 1 << floorLayer;
            so.FindProperty("obstructionLayerMask").intValue = (1 << wallLayer) | (1 << furnitureLayer);
            so.FindProperty("blockPlacementInDoorZone").boolValue = false;
            so.FindProperty("blockPlacementOnPlayer").boolValue = true;
            so.FindProperty("clampToRoomBounds").boolValue = true;
            so.FindProperty("clampToOtherFurniture").boolValue = true;
            so.FindProperty("rotateKey").intValue = (int)KeyCode.R;
            so.FindProperty("returnToInventoryKey").intValue = (int)KeyCode.E;
            so.ApplyModifiedPropertiesWithoutUndo();

            return placement;
        }

        private static PlacementController BuildManagersForStage5(
            RoomPreset[] roomPresets,
            FurnitureCatalog catalog,
            Transform roomContainer,
            GameObject lobbyArea,
            Transform lobbySpawnPoint,
            FirstPersonController playerController,
            Camera mainCam,
            CharacterController playerCC,
            HUDHintUI hudHintUI,
            Material validMat,
            Material invalidMat)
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
            // Di Tahap 5, Ganti Ruangan pindah ke Menu Pause (Q / Esc) agar Q tidak bentrok.
            roomSo.FindProperty("returnToLobbyKey").intValue = (int)KeyCode.None;
            roomSo.ApplyModifiedPropertiesWithoutUndo();

            // Pre-isi 4 furnitur di Inventory agar mudah langsung menaruh, mengedit, dan menguji Reset Ruangan.
            InventoryManager inventoryManager = managersObj.AddComponent<InventoryManager>();
            if (catalog != null && catalog.Items != null && catalog.Items.Count > 0)
            {
                SerializedObject invSo = new SerializedObject(inventoryManager);
                SerializedProperty entriesProp = invSo.FindProperty("entries");
                int starterCount = Mathf.Min(4, catalog.Items.Count);
                entriesProp.arraySize = starterCount;
                for (int i = 0; i < starterCount; i++)
                {
                    SerializedProperty entryProp = entriesProp.GetArrayElementAtIndex(i);
                    entryProp.FindPropertyRelative("data").objectReferenceValue = catalog.Items[i];
                    entryProp.FindPropertyRelative("quantity").intValue = 1;
                }
                invSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return AttachAndConfigurePlacementController(managersObj, mainCam, playerCC, hudHintUI, validMat, invalidMat);
        }

        private static GameObject BuildPauseCanvas(Transform parent, int worldUILayer, string initialRoomInfo)
        {
            Font uiFont = GetDefaultUIFont();

            Vector2 panelSize = new Vector2(680f, 540f);
            GameObject canvasObj = CreateWorldMenuCanvasRoot("PauseCanvas", parent, panelSize, 0.00142f);
            GameObject panelObj = CreateMenuPanelShell(canvasObj.transform, panelSize);

            CreateUIText("TitleText", panelObj.transform, uiFont, "MENU PAUSE", 42, FontStyle.Bold, Color.white, new Vector2(560f, 56f), new Vector2(0f, 204f), TextAnchor.MiddleCenter);
            Text roomInfoText = CreateUIText("RoomInfoText", panelObj.transform, uiFont, initialRoomInfo, 22, FontStyle.Normal, new Color(0.75f, 0.83f, 0.92f, 1f), new Vector2(560f, 34f), new Vector2(0f, 156f), TextAnchor.MiddleCenter);

            GameObject topDivider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(580f, 2f), new Vector2(0f, 126f));
            topDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            Vector2 btnSize = new Vector2(520f, 76f);

            WorldUIButton btnResetRoom = CreatePauseButton(
                panelObj.transform,
                uiFont,
                "Btn_ResetRoom",
                new Vector2(0f, 58f),
                btnSize,
                "RESET RUANGAN",
                new Color(0.24f, 0.20f, 0.14f, 0.98f),
                new Color(0.88f, 0.50f, 0.14f, 1f),
                "[Klik Kiri] Kosongkan semua furnitur di ruangan",
                "Menghapus seluruh furnitur yang terpasang di kamar ini sekaligus."
            );

            WorldUIButton btnChangeRoom = CreatePauseButton(
                panelObj.transform,
                uiFont,
                "Btn_ChangeRoom",
                new Vector2(0f, -34f),
                btnSize,
                "GANTI RUANGAN",
                new Color(0.14f, 0.19f, 0.26f, 0.98f),
                new Color(0.24f, 0.54f, 0.82f, 1f),
                "[Klik Kiri] Kembali ke pilihan ukuran kamar",
                "Keluar dari kamar ini dan kembali ke Layar Awal (3×3, 3×4, atau 4×4 m)."
            );

            WorldUIButton btnExit = CreatePauseButton(
                panelObj.transform,
                uiFont,
                "Btn_ExitApp",
                new Vector2(0f, -126f),
                btnSize,
                "KELUAR APLIKASI",
                new Color(0.30f, 0.14f, 0.16f, 0.98f),
                new Color(0.80f, 0.20f, 0.20f, 1f),
                "[Klik Kiri] Tutup aplikasi Rofurly",
                "Menutup aplikasi Rofurly dengan aman."
            );

            GameObject botDivider = CreateUIElement("FooterDivider", panelObj.transform, new Vector2(580f, 2f), new Vector2(0f, -186f));
            botDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            Text statusText = CreateUIText(
                "StatusText",
                panelObj.transform,
                uiFont,
                "Tekan [Q] atau [Esc] untuk kembali ke kamar.",
                20,
                FontStyle.Normal,
                new Color(0.80f, 0.87f, 0.95f, 1f),
                new Vector2(580f, 50f),
                new Vector2(0f, -224f),
                TextAnchor.MiddleCenter
            );

            PauseMenuUI pauseMenuUI = canvasObj.AddComponent<PauseMenuUI>();
            SerializedObject so = new SerializedObject(pauseMenuUI);
            so.FindProperty("roomInfoText").objectReferenceValue = roomInfoText;
            so.FindProperty("buttonResetRoom").objectReferenceValue = btnResetRoom;
            so.FindProperty("buttonChangeRoom").objectReferenceValue = btnChangeRoom;
            so.FindProperty("buttonExit").objectReferenceValue = btnExit;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(canvasObj, worldUILayer);
            btnResetRoom.SyncColliderToRect();
            btnChangeRoom.SyncColliderToRect();
            btnExit.SyncColliderToRect();

            return canvasObj;
        }

        private static WorldUIButton CreatePauseButton(
            Transform parent,
            Font font,
            string name,
            Vector2 anchoredPos,
            Vector2 size,
            string label,
            Color normalColor,
            Color hoverColor,
            string hoverHint,
            string hoverDescription)
        {
            GameObject btnObj = CreateUIElement(name, parent, size, anchoredPos);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = normalColor;

            GameObject accentObj = CreateUIElement("AccentBar", btnObj.transform, new Vector2(6f, size.y), new Vector2(-size.x * 0.5f + 3f, 0f));
            Image accentImg = accentObj.AddComponent<Image>();
            accentImg.color = new Color(1f, 1f, 1f, 0.18f);
            accentImg.raycastTarget = false;

            Button button = btnObj.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            CreateUIText("Label", btnObj.transform, font, label, 26, FontStyle.Bold, Color.white, size - new Vector2(36f, 12f), Vector2.zero, TextAnchor.MiddleCenter);

            WorldUIButton worldBtn = btnObj.AddComponent<WorldUIButton>();
            SerializedObject so = new SerializedObject(worldBtn);
            so.FindProperty("targetBackground").objectReferenceValue = bg;
            so.FindProperty("accentBorder").objectReferenceValue = accentImg;
            so.FindProperty("normalColor").colorValue = normalColor;
            so.FindProperty("hoverColor").colorValue = hoverColor;
            so.FindProperty("hoverHint").stringValue = hoverHint;
            so.FindProperty("hoverDescription").stringValue = hoverDescription;
            so.ApplyModifiedPropertiesWithoutUndo();

            return worldBtn;
        }

        private static void OpenStep1SceneInternal()
        {
            EditorSceneManager.OpenScene(Step1ScenePath, OpenSceneMode.Single);
            GameObject mainCamObj = GameObject.Find("Main Camera");
            if (mainCamObj != null)
            {
                Selection.activeGameObject = mainCamObj;
                EditorGUIUtility.PingObject(mainCamObj);
            }

            FocusSceneView(
                new Vector3(0.0f, 0.90f, 0.10f),
                Quaternion.Euler(38f, 22f, 0f),
                4.4f
            );
        }

        private static void OpenStep2SceneInternal()
        {
            EditorSceneManager.OpenScene(Step2ScenePath, OpenSceneMode.Single);
            GameObject pauseCanvas = GameObject.Find("PauseCanvas");
            if (pauseCanvas != null)
            {
                Selection.activeGameObject = pauseCanvas;
                EditorGUIUtility.PingObject(pauseCanvas);
            }

            FocusSceneView(
                new Vector3(0f, 1.56f, 0f),
                Quaternion.Euler(6f, 0f, 0f),
                1.20f
            );
        }

        private static void OpenStep3SceneInternal()
        {
            EditorSceneManager.OpenScene(Step3ScenePath, OpenSceneMode.Single);
            GameObject worldMenus = GameObject.Find("WorldMenus");
            if (worldMenus != null)
            {
                Selection.activeGameObject = worldMenus;
                EditorGUIUtility.PingObject(worldMenus);
            }

            FocusSceneView(
                new Vector3(0.05f, 1.52f, -25.95f),
                Quaternion.Euler(9f, 16f, 0f),
                1.40f
            );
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

        private static void ConfigureLightingAndVolume(VolumeProfile volumeProfile)
        {
            Light dirLight = Object.FindObjectOfType<Light>();
            if (dirLight != null)
            {
                dirLight.type = LightType.Directional;
                dirLight.transform.position = new Vector3(0f, 4f, 0f);
                dirLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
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
            int worldUILayer)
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
                out Text openInvLabel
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
            int worldUILayer)
        {
            Font uiFont = GetDefaultUIFont();

            GameObject canvasObj = CreateWorldMenuCanvasRoot("InventoryCanvas", parent, new Vector2(1040f, 680f), 0.00142f);
            GameObject panelObj = CreateMenuPanelShell(canvasObj.transform, new Vector2(1040f, 680f));

            CreateUIText("TitleText", panelObj.transform, uiFont, "INVENTORY", 40, FontStyle.Bold, Color.white, new Vector2(280f, 52f), new Vector2(-340f, 280f), TextAnchor.MiddleLeft);
            Text countText = CreateUIText("HeaderCountText", panelObj.transform, uiFont, "Total: 0 barang", 22, FontStyle.Normal, new Color(0.75f, 0.82f, 0.90f, 1f), new Vector2(220f, 38f), new Vector2(-95f, 278f), TextAnchor.MiddleLeft);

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

            GameObject emptyStateObj = CreateUIElement("EmptyStateContainer", panelObj.transform, new Vector2(880f, 360f), new Vector2(0f, -20f));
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

            GameObject botDivider = CreateUIElement("FooterDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, -290f));
            botDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            Text statusText = CreateUIText(
                "StatusText",
                panelObj.transform,
                uiFont,
                "Klik TARUH untuk memasang furnitur, atau HAPUS untuk membuang dari Inventory.",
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
            canvasRect.anchoredPosition3D = new Vector3(0f, 1.62f, -0.70f);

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
            barRect.sizeDelta = new Vector2(960f, 44f);

            Image barBg = hintBarObj.AddComponent<Image>();
            barBg.color = new Color(0.06f, 0.08f, 0.12f, 0.72f);
            barBg.raycastTarget = false;

            Text hintText = CreateUIText(
                "HintText",
                hintBarObj.transform,
                uiFont,
                "[WASD] Jalan   |   [E] Inventory   |   [Q / Esc] Pause   |   [Klik Kiri] Edit furnitur",
                20,
                FontStyle.Normal,
                new Color(0.95f, 0.96f, 0.98f, 1f),
                new Vector2(920f, 36f),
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
            out Camera mainCam,
            out CharacterController playerCC,
            out ReticleInteractor reticleInteractor)
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.layer = 0;
            playerObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

            playerCC = playerObj.AddComponent<CharacterController>();
            playerCC.height = 1.8f;
            playerCC.radius = 0.22f;
            playerCC.center = new Vector3(0f, 0.9f, 0f);
            playerCC.skinWidth = 0.02f;
            playerCC.stepOffset = 0.25f;
            playerCC.minMoveDistance = 0.001f;

            mainCam = Camera.main;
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

            reticleInteractor = mainCam.gameObject.AddComponent<ReticleInteractor>();

            FirstPersonController fps = playerObj.AddComponent<FirstPersonController>();
            SerializedObject fpsSo = new SerializedObject(fps);
            fpsSo.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
            fpsSo.FindProperty("moveSpeed").floatValue = 2.0f;
            fpsSo.ApplyModifiedPropertiesWithoutUndo();

            return fps;
        }

        private static GameObject CreateWorldMenuCanvasRoot(string name, Transform parent, Vector2 sizeDelta, float scale)
        {
            GameObject canvasObj = new GameObject(name);
            canvasObj.transform.SetParent(parent, false);
            canvasObj.transform.localPosition = new Vector3(0f, 1.60f, 1.32f);
            canvasObj.transform.localRotation = Quaternion.identity;
            canvasObj.transform.localScale = Vector3.one * scale;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = canvasObj.GetComponent<RectTransform>();
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition3D = new Vector3(0f, 1.60f, 1.32f);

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

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Rofurly.Core;
using Rofurly.Player;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor khusus dokumentasi/laporan Tahap 2 Rofurly.
    /// Membuat 3 scene terpisah di Assets/Project/Scenes/Dokumentasi_Tahap2/ yang merepresentasikan
    /// garis besar proses perancangan Tahap 2 tanpa menyentuh MainScene.unity atau prefab asli:
    ///   1. Langkah 1 — 3 Preset Ukuran Kamar (Room_3x3, Room_3x4, Room_4x4 berjajar skala asli)
    ///   2. Langkah 2 — Lobby & Layar Awal Menu 3D Melayang (StartMenuCanvas World Space UI)
    ///   3. Langkah 3 — Integrasi ReticleInteractor, RoomManager & Uji Coba Play Mode
    /// </summary>
    public static class Stage2ReportShowcaseTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string DocFolderPath = "Assets/Project/Scenes/Dokumentasi_Tahap2";
        private const string Step1ScenePath = DocFolderPath + "/Tahap2_01_PresetKamar3Ukuran.unity";
        private const string Step2ScenePath = DocFolderPath + "/Tahap2_02_LayarAwalMenu3D.unity";
        private const string Step3ScenePath = DocFolderPath + "/Tahap2_03_IntegrasiDanUjiCoba.unity";

        private const string Room3x3PrefabPath = "Assets/Project/Prefabs/Rooms/Room_3x3.prefab";
        private const string Room3x4PrefabPath = "Assets/Project/Prefabs/Rooms/Room_3x4.prefab";
        private const string Room4x4PrefabPath = "Assets/Project/Prefabs/Rooms/Room_4x4.prefab";

        private const string MatLobbyFloorPath = "Assets/Project/Art/Materials/Mat_LobbyFloor.mat";
        private const string MatLobbyBackdropPath = "Assets/Project/Art/Materials/Mat_LobbyBackdrop.mat";
        private const string VolumeProfilePath = "Assets/Settings/SampleSceneProfile.asset";

        [MenuItem("Rofurly/Dokumentasi Tahap 2/1. Buat 3 Scene Proses Tahap 2", false, 220)]
        public static void GenerateAllStage2DocScenes()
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
                "Dokumentasi Tahap 2 Siap!",
                "3 scene proses perancangan Tahap 2 berhasil dibuat di:\n" +
                DocFolderPath + "\n\n" +
                "• Langkah 1: 3 Preset Ukuran Kamar (3×3 m, 3×4 m, 4×4 m) berjajar\n" +
                "• Langkah 2: Lobby & Panel Menu 3D Melayang (World Space UI)\n" +
                "• Langkah 3: Integrasi ReticleInteractor, RoomManager & Uji Play Mode\n\n" +
                "MainScene.unity dan prefab asli Anda tetap aman (tidak diubah).\n" +
                "Saat ini Langkah 1 sudah dibuka dan siap di-screenshot!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 2/2. Buka Langkah 1 — 3 Preset Ukuran Kamar", false, 221)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 2/3. Buka Langkah 2 — Layar Awal (Menu 3D Melayang)", false, 222)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 2/4. Buka Langkah 3 — Integrasi & Uji Play Mode", false, 223)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 2/5. Kembali ke MainScene (Proyek Utama)", false, 234)]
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
            Debug.Log("[Dokumentasi Tahap 2] Kembali ke MainScene.unity.");
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 2/6. Hapus Folder Dokumentasi Tahap 2 (Bersih-bersih)", false, 235)]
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
                    "Folder Dokumentasi_Tahap2 sudah tidak ada.",
                    "OK"
                );
                return;
            }

            bool confirm = EditorUtility.DisplayDialog(
                "Hapus Scene Dokumentasi Tahap 2?",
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
            Debug.Log("[Dokumentasi Tahap 2] Folder dokumentasi sementara berhasil dihapus.");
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

            GameObject prefab3x3 = AssetDatabase.LoadAssetAtPath<GameObject>(Room3x3PrefabPath);
            GameObject prefab3x4 = AssetDatabase.LoadAssetAtPath<GameObject>(Room3x4PrefabPath);
            GameObject prefab4x4 = AssetDatabase.LoadAssetAtPath<GameObject>(Room4x4PrefabPath);

            RoomPreset preset3x3 = prefab3x3 != null ? prefab3x3.GetComponent<RoomPreset>() : null;
            RoomPreset preset3x4 = prefab3x4 != null ? prefab3x4.GetComponent<RoomPreset>() : null;
            RoomPreset preset4x4 = prefab4x4 != null ? prefab4x4.GetComponent<RoomPreset>() : null;

            if (prefab3x3 == null || prefab3x4 == null || prefab4x4 == null)
            {
                Debug.LogError("[Dokumentasi Tahap 2] Salah satu prefab kamar di Assets/Project/Prefabs/Rooms/ tidak ditemukan.");
            }

            Material matLobbyFloor = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyFloorPath);
            Material matLobbyBackdrop = AssetDatabase.LoadAssetAtPath<Material>(MatLobbyBackdropPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            BuildStep1Scene(prefab3x3, prefab3x4, prefab4x4, volumeProfile);
            BuildStep2Scene(matLobbyFloor, matLobbyBackdrop, volumeProfile);
            BuildStep3Scene(
                new[] { preset3x3, preset3x4, preset4x4 },
                matLobbyFloor,
                matLobbyBackdrop,
                volumeProfile
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Dokumentasi Tahap 2] 3 scene proses Tahap 2 berhasil dibuat di " + DocFolderPath);
        }

        /// <summary>
        /// Langkah 1: Menampilkan 3 prefab kamar (3x3, 3x4, 4x4) berjajar dengan atap terbuka
        /// khusus di scene dokumentasi agar isi kamar (keramik 50x50 cm, pintu, jendela, skala)
        /// terlihat jelas dalam satu tangkapan layar.
        /// </summary>
        private static void BuildStep1Scene(
            GameObject prefab3x3,
            GameObject prefab3x4,
            GameObject prefab4x4,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureLightingAndVolume(volumeProfile);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                EnsureUrpCameraData(mainCam);
                mainCam.transform.position = new Vector3(-2.6f, 8.2f, -10.8f);
                mainCam.transform.LookAt(new Vector3(0.5f, 1.0f, 0.0f));
            }

            GameObject showcaseRoot = new GameObject("RoomPresets_Showcase");

            InstantiateRoomCutaway(prefab3x3, showcaseRoot.transform, new Vector3(-5.0f, 0f, 0f));
            InstantiateRoomCutaway(prefab3x4, showcaseRoot.transform, new Vector3(0f, 0f, 0f));
            InstantiateRoomCutaway(prefab4x4, showcaseRoot.transform, new Vector3(5.5f, 0f, 0f));

            EditorSceneManager.SaveScene(scene, Step1ScenePath);
        }

        /// <summary>
        /// Langkah 2: Menampilkan perancangan LobbyArea dan panel World Space UI (StartMenuCanvas)
        /// melayang tepat di depan posisi awal Player.
        /// </summary>
        private static void BuildStep2Scene(
            Material matLobbyFloor,
            Material matLobbyBackdrop,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureLightingAndVolume(volumeProfile);

            BuildLobbyArea(matLobbyFloor, matLobbyBackdrop, out Transform lobbySpawnPoint);
            BuildPlayer(lobbySpawnPoint, null, addReticleInteractor: false);

            EditorSceneManager.SaveScene(scene, Step2ScenePath);
        }

        /// <summary>
        /// Langkah 3: Kondisi lengkap Tahap 2 siap Play Mode — AppManager (RoomSelection),
        /// RoomManager dengan 3 preset kamar, LobbyArea + StartMenuCanvas, Player + ReticleInteractor,
        /// serta ScreenHUD (Reticle + HintBar).
        /// </summary>
        private static void BuildStep3Scene(
            RoomPreset[] roomPresets,
            Material matLobbyFloor,
            Material matLobbyBackdrop,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureLightingAndVolume(volumeProfile);

            GameObject roomContainer = new GameObject("RoomContainer");
            GameObject lobbyArea = BuildLobbyArea(matLobbyFloor, matLobbyBackdrop, out Transform lobbySpawnPoint);
            HUDHintUI hudHintUI = BuildScreenHudWithReticleAndHintBar();
            FirstPersonController playerController = BuildPlayer(lobbySpawnPoint, hudHintUI, addReticleInteractor: true);

            BuildManagers(roomPresets, roomContainer.transform, lobbyArea, lobbySpawnPoint, playerController);

            EditorSceneManager.SaveScene(scene, Step3ScenePath);
        }

        private static void InstantiateRoomCutaway(GameObject prefabGo, Transform parent, Vector3 position)
        {
            if (prefabGo == null)
            {
                Debug.LogError("[Dokumentasi Tahap 2] Prefab kamar bernilai null saat membuat Langkah 1.");
                return;
            }

            GameObject instance = Object.Instantiate(prefabGo, parent);
            if (instance == null)
            {
                Debug.LogError($"[Dokumentasi Tahap 2] Gagal meng-instantiate prefab {prefabGo.name}.");
                return;
            }

            instance.name = prefabGo.name;
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.identity;

            // Sembunyikan atap & lampu plafon pada salinan di scene dokumentasi saja (prefab asli tetap utuh)
            // agar lantai keramik 50x50 cm, pintu, jendela, dan perbandingan ukuran terlihat jelas dari atas.
            Transform ceiling = instance.transform.Find("Ceiling");
            if (ceiling != null)
            {
                ceiling.gameObject.SetActive(false);
            }

            Transform ceilingLamp = instance.transform.Find("CeilingLamp");
            if (ceilingLamp != null)
            {
                ceilingLamp.gameObject.SetActive(false);
            }
        }

        private static void OpenStep1SceneInternal()
        {
            EditorSceneManager.OpenScene(Step1ScenePath, OpenSceneMode.Single);
            GameObject room3x4 = GameObject.Find("Room_3x4");
            if (room3x4 != null)
            {
                Selection.activeGameObject = room3x4;
                EditorGUIUtility.PingObject(room3x4);
            }

            FocusSceneView(
                new Vector3(0.5f, 1.0f, 0.0f),
                Quaternion.Euler(38f, 16f, 0f),
                9.5f
            );
        }

        private static void OpenStep2SceneInternal()
        {
            EditorSceneManager.OpenScene(Step2ScenePath, OpenSceneMode.Single);
            GameObject startMenu = GameObject.Find("StartMenuCanvas");
            if (startMenu != null)
            {
                Selection.activeGameObject = startMenu;
                EditorGUIUtility.PingObject(startMenu);
            }

            // Posisi kamera berada di dalam LobbyArea di belakang-kiri Player menghadap langsung ke StartMenuCanvas.
            FocusSceneView(
                new Vector3(0.1f, 1.48f, -26.05f),
                Quaternion.Euler(11f, 22f, 0f),
                1.45f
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

        private static void ConfigureLightingAndVolume(VolumeProfile volumeProfile)
        {
            Light dirLight = Object.FindObjectOfType<Light>();
            if (dirLight != null)
            {
                dirLight.type = LightType.Directional;
                dirLight.transform.position = new Vector3(0f, 3f, 0f);
                dirLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                dirLight.color = new Color(1f, 0.96f, 0.88f, 1f);
                dirLight.intensity = 1.15f;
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

            GameObject panelObj = CreateUIElement("PanelBackground", canvasObj.transform, new Vector2(980f, 540f), Vector2.zero);
            Image panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.07f, 0.09f, 0.13f, 0.94f);

            GameObject topBar = CreateUIElement("AccentTopBar", panelObj.transform, new Vector2(980f, 7f), new Vector2(0f, 266.5f));
            topBar.AddComponent<Image>().color = new Color(0.88f, 0.45f, 0.16f, 1f);

            CreateUIText("TitleText", panelObj.transform, uiFont, "ROFURLY", 58, FontStyle.Bold, Color.white, new Vector2(880f, 72f), new Vector2(0f, 204f));
            CreateUIText("SubtitleText", panelObj.transform, uiFont, "PILIH UKURAN KAMAR", 26, FontStyle.Normal, new Color(0.72f, 0.78f, 0.87f, 1f), new Vector2(880f, 40f), new Vector2(0f, 144f));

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
                new Color(0.22f, 0.14f, 0.16f, 0.96f),
                new Color(0.76f, 0.22f, 0.22f, 1f),
                "[Klik Kiri] Keluar"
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

            CreateUIText("SizeText", btnObj.transform, font, sizeLabel, 64, FontStyle.Bold, Color.white, new Vector2(260f, 96f), Vector2.zero);

            WorldUIButton worldBtn = btnObj.AddComponent<WorldUIButton>();
            SerializedObject so = new SerializedObject(worldBtn);
            so.FindProperty("targetBackground").objectReferenceValue = bg;
            so.FindProperty("accentBorder").objectReferenceValue = borderImg;
            so.FindProperty("hoverHint").stringValue = hoverHint;
            so.FindProperty("hoverDescription").stringValue = string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();

            return worldBtn;
        }

        private static WorldUIButton CreateSimpleWorldButton(
            Transform parent,
            Font font,
            string name,
            Vector2 anchoredPos,
            Vector2 size,
            string label,
            Color normalColor,
            Color hoverColor,
            string hoverHint)
        {
            GameObject btnObj = CreateUIElement(name, parent, size, anchoredPos);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = normalColor;

            Button button = btnObj.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            CreateUIText("Label", btnObj.transform, font, label, 28, FontStyle.Bold, Color.white, size - new Vector2(20f, 10f), Vector2.zero);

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
                Vector2.zero
            );

            HUDHintUI hudHintUI = hudObj.AddComponent<HUDHintUI>();
            SerializedObject so = new SerializedObject(hudHintUI);
            so.FindProperty("reticleImage").objectReferenceValue = reticleImage;
            so.FindProperty("hintContainer").objectReferenceValue = hintBarObj;
            so.FindProperty("hintText").objectReferenceValue = hintText;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hudHintUI;
        }

        private static FirstPersonController BuildPlayer(
            Transform spawnPoint,
            HUDHintUI hudHintUI,
            bool addReticleInteractor)
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.layer = 0;

            if (spawnPoint != null)
            {
                playerObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            }
            else
            {
                playerObj.transform.position = new Vector3(0f, 0.05f, -27.1f);
                playerObj.transform.rotation = Quaternion.identity;
            }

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

            EnsureUrpCameraData(mainCam);
            mainCam.transform.SetParent(playerObj.transform, false);
            mainCam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            mainCam.transform.localRotation = Quaternion.identity;
            mainCam.nearClipPlane = 0.08f;
            mainCam.fieldOfView = 72f;

            if (addReticleInteractor)
            {
                ReticleInteractor interactor = mainCam.gameObject.AddComponent<ReticleInteractor>();
                int worldUILayer = ResolveLayerOrDefault("WorldUI");
                SerializedObject rSo = new SerializedObject(interactor);
                rSo.FindProperty("worldUILayerMask").intValue = 1 << worldUILayer;
                rSo.FindProperty("worldUIInteractDistance").floatValue = 10f;
                rSo.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
                rSo.ApplyModifiedPropertiesWithoutUndo();
            }

            FirstPersonController fps = playerObj.AddComponent<FirstPersonController>();
            SerializedObject fpsSo = new SerializedObject(fps);
            fpsSo.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
            fpsSo.FindProperty("moveSpeed").floatValue = 2.0f;
            fpsSo.ApplyModifiedPropertiesWithoutUndo();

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
            // Pintasan tombol M di dalam kamar agar mudah kembali ke Layar Awal saat mengambil screenshot uji coba Tahap 2.
            roomSo.FindProperty("returnToLobbyKey").intValue = (int)KeyCode.M;
            roomSo.ApplyModifiedPropertiesWithoutUndo();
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
            cube.transform.SetParent(parent, false);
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
            Vector2 anchoredPos)
        {
            GameObject obj = CreateUIElement(name, parent, size, anchoredPos);
            Text text = obj.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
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

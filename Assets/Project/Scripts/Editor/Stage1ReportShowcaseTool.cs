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
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor khusus dokumentasi/laporan Tahap 1 Rofurly.
    /// Membuat 3 scene terpisah di Assets/Project/Scenes/Dokumentasi_Tahap1/ yang merepresentasikan
    /// garis besar proses perancangan Tahap 1 tanpa menyentuh MainScene.unity atau progres Tahap 6:
    ///   1. Langkah 1 — Arena Uji Coba (Lantai 10x10 m, Dinding 2.8 m, Kubus Skala 1x1x1 m)
    ///   2. Langkah 2 — Karakter First-Person (CharacterController 1.8 m, Kamera 1.65 m, FirstPersonController)
    ///   3. Langkah 3 — Reticle HUD & Uji Coba Play Mode (Kondisi lengkap selesai Tahap 1)
    /// </summary>
    public static class Stage1ReportShowcaseTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string DocFolderPath = "Assets/Project/Scenes/Dokumentasi_Tahap1";
        private const string Step1ScenePath = DocFolderPath + "/Tahap1_01_ArenaUjiCoba.unity";
        private const string Step2ScenePath = DocFolderPath + "/Tahap1_02_PlayerDanKamera.unity";
        private const string Step3ScenePath = DocFolderPath + "/Tahap1_03_ReticleDanUjiCoba.unity";

        private const string MatFloorPath = "Assets/Project/Art/Materials/Mat_Floor.mat";
        private const string MatWallPath = "Assets/Project/Art/Materials/Mat_Wall.mat";
        private const string MatTestBoxPath = "Assets/Project/Art/Materials/Mat_TestBox.mat";
        private const string VolumeProfilePath = "Assets/Settings/SampleSceneProfile.asset";

        [MenuItem("Rofurly/Dokumentasi Tahap 1/1. Buat 3 Scene Proses Tahap 1", false, 200)]
        public static void GenerateAllStage1DocScenes()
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
                "Dokumentasi Tahap 1 Siap!",
                "3 scene proses perancangan Tahap 1 berhasil dibuat di:\n" +
                DocFolderPath + "\n\n" +
                "• Langkah 1: Arena Uji Coba (lantai, dinding, kubus skala 1 m)\n" +
                "• Langkah 2: Player & Kamera (tinggi mata 1.65 m + CharacterController)\n" +
                "• Langkah 3: Reticle HUD & Uji Coba Play Mode\n\n" +
                "MainScene.unity dan proyek utama Anda tetap aman (tidak diubah).\n" +
                "Saat ini Langkah 1 sudah dibuka dan siap di-screenshot!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 1/2. Buka Langkah 1 — Arena Uji Coba", false, 201)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 1/3. Buka Langkah 2 — Player & Kamera (1.65 m)", false, 202)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 1/4. Buka Langkah 3 — Reticle HUD & Uji Play", false, 203)]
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

        [MenuItem("Rofurly/Dokumentasi Tahap 1/5. Kembali ke MainScene (Proyek Utama)", false, 214)]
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
            Debug.Log("[Dokumentasi Tahap 1] Kembali ke MainScene.unity.");
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 1/6. Hapus Folder Dokumentasi Tahap 1 (Bersih-bersih)", false, 215)]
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
                    "Folder Dokumentasi_Tahap1 sudah tidak ada.",
                    "OK"
                );
                return;
            }

            bool confirm = EditorUtility.DisplayDialog(
                "Hapus Scene Dokumentasi Tahap 1?",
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
            Debug.Log("[Dokumentasi Tahap 1] Folder dokumentasi sementara berhasil dihapus.");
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

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>(MatFloorPath);
            Material matWall = AssetDatabase.LoadAssetAtPath<Material>(MatWallPath);
            Material matTestBox = AssetDatabase.LoadAssetAtPath<Material>(MatTestBoxPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            BuildStep1Scene(matFloor, matWall, matTestBox, volumeProfile);
            BuildStep2Scene(matFloor, matWall, matTestBox, volumeProfile);
            BuildStep3Scene(matFloor, matWall, matTestBox, volumeProfile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Dokumentasi Tahap 1] 3 scene proses Tahap 1 berhasil dibuat di " + DocFolderPath);
        }

        private static void BuildStep1Scene(
            Material matFloor,
            Material matWall,
            Material matTestBox,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ConfigureLightingAndVolume(volumeProfile);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                EnsureUrpCameraData(mainCam);
                mainCam.transform.position = new Vector3(-4.2f, 3.8f, -4.8f);
                mainCam.transform.LookAt(new Vector3(0.2f, 1.0f, 0.8f));
            }

            BuildTestArena(matFloor, matWall, matTestBox);

            EditorSceneManager.SaveScene(scene, Step1ScenePath);
        }

        private static void BuildStep2Scene(
            Material matFloor,
            Material matWall,
            Material matTestBox,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ConfigureLightingAndVolume(volumeProfile);
            BuildManagers();
            BuildPlayerWithMainCamera();
            BuildTestArena(matFloor, matWall, matTestBox);

            EditorSceneManager.SaveScene(scene, Step2ScenePath);
        }

        private static void BuildStep3Scene(
            Material matFloor,
            Material matWall,
            Material matTestBox,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ConfigureLightingAndVolume(volumeProfile);
            BuildManagers();
            BuildPlayerWithMainCamera();
            BuildScreenHudWithReticle();
            BuildTestArena(matFloor, matWall, matTestBox);

            EditorSceneManager.SaveScene(scene, Step3ScenePath);
        }

        private static void OpenStep1SceneInternal()
        {
            EditorSceneManager.OpenScene(Step1ScenePath, OpenSceneMode.Single);
            GameObject arena = GameObject.Find("TestArena");
            if (arena != null)
            {
                Selection.activeGameObject = arena;
                EditorGUIUtility.PingObject(arena);
            }

            FocusSceneView(
                new Vector3(0.2f, 1.0f, 0.5f),
                Quaternion.Euler(26f, 36f, 0f),
                7.2f
            );
        }

        private static void OpenStep2SceneInternal()
        {
            EditorSceneManager.OpenScene(Step2ScenePath, OpenSceneMode.Single);
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                Selection.activeGameObject = player;
                EditorGUIUtility.PingObject(player);
            }

            FocusSceneView(
                new Vector3(-0.2f, 1.15f, -1.7f),
                Quaternion.Euler(16f, 34f, 0f),
                3.6f
            );
        }

        private static void OpenStep3SceneInternal()
        {
            EditorSceneManager.OpenScene(Step3ScenePath, OpenSceneMode.Single);
            GameObject reticle = GameObject.Find("Reticle");
            if (reticle != null)
            {
                Selection.activeGameObject = reticle;
                EditorGUIUtility.PingObject(reticle);
            }

            FocusSceneView(
                new Vector3(0f, 1.2f, -0.6f),
                Quaternion.Euler(20f, 28f, 0f),
                5.4f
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

        private static void BuildManagers()
        {
            GameObject managersObj = new GameObject("Managers");
            AppManager appManager = managersObj.AddComponent<AppManager>();

            SerializedObject so = new SerializedObject(appManager);
            SerializedProperty initialStateProp = so.FindProperty("initialState");
            if (initialStateProp != null)
            {
                initialStateProp.enumValueIndex = (int)AppState.Explore;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildPlayerWithMainCamera()
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.layer = 0; // Default
            playerObj.transform.position = new Vector3(0f, 0.05f, -2.5f);
            playerObj.transform.rotation = Quaternion.identity;

            // Pembatas tubuh skala manusia: tinggi 1.8 m, radius 0.22 m, pusat Y = 0.9 m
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
            mainCam.transform.localPosition = new Vector3(0f, 1.65f, 0f); // Tinggi mata manusia ~165 cm
            mainCam.transform.localRotation = Quaternion.identity;
            mainCam.nearClipPlane = 0.08f;

            FirstPersonController fps = playerObj.AddComponent<FirstPersonController>();
            SerializedObject so = new SerializedObject(fps);
            SerializedProperty camProp = so.FindProperty("cameraTransform");
            if (camProp != null)
            {
                camProp.objectReferenceValue = mainCam.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildScreenHudWithReticle()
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

            HUDHintUI hudHintUI = hudObj.AddComponent<HUDHintUI>();
            SerializedObject so = new SerializedObject(hudHintUI);
            SerializedProperty reticleProp = so.FindProperty("reticleImage");
            if (reticleProp != null)
            {
                reticleProp.objectReferenceValue = reticleImage;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildTestArena(Material matFloor, Material matWall, Material matTestBox)
        {
            GameObject arenaObj = new GameObject("TestArena");

            int floorLayer = ResolveLayerOrDefault("Floor");
            int wallLayer = ResolveLayerOrDefault("Wall");
            int furnitureLayer = ResolveLayerOrDefault("Furniture");

            // Lantai uji coba 10x10 m, permukaan atas tepat di Y = 0
            CreateCube(
                arenaObj.transform,
                "TestFloor",
                new Vector3(0f, -0.05f, 0f),
                new Vector3(10f, 0.1f, 10f),
                floorLayer,
                matFloor
            );

            // Dinding uji depan (lebar 6 m, tinggi 2.8 m sesuai GDD)
            CreateCube(
                arenaObj.transform,
                "TestWall_Front",
                new Vector3(0f, 1.4f, 3f),
                new Vector3(6f, 2.8f, 0.2f),
                wallLayer,
                matWall
            );

            // Dinding uji samping kanan untuk menguji sudut ruangan
            CreateCube(
                arenaObj.transform,
                "TestWall_Right",
                new Vector3(3f, 1.4f, 0f),
                new Vector3(0.2f, 2.8f, 6f),
                wallLayer,
                matWall
            );

            // Kubus referensi skala 1x1x1 m untuk merasakan tinggi mata 1.65 m
            CreateCube(
                arenaObj.transform,
                "TestBox_1m",
                new Vector3(-1.8f, 0.5f, 1.5f),
                new Vector3(1f, 1f, 1f),
                furnitureLayer,
                matTestBox
            );
        }

        private static int ResolveLayerOrDefault(string layerName)
        {
            int index = LayerMask.NameToLayer(layerName);
            return index >= 0 ? index : 0;
        }

        private static void CreateCube(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            int layer,
            Material material)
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
        }
    }
}

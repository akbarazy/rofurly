using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Rofurly.Core;
using Rofurly.Player;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor untuk menyiapkan fondasi Tahap 1 secara otomatis dan konsisten:
    /// - 5 Layer proyek (Floor, Wall, Furniture, DoorZone, WorldUI) + Physics Collision Matrix.
    /// - Folder proyek dan Material dasar URP.
    /// - Struktur MainScene.unity (Managers, Player 1.65 m, ScreenHUD + Reticle, dan TestArena).
    /// Aman dijalankan ulang (tidak menduplikasi objek yang sudah ada).
    /// </summary>
    public static class Stage1SetupTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string MaterialsFolder = "Assets/Project/Art/Materials";

        private static readonly string[] RequiredLayers =
        {
            "Floor",
            "Wall",
            "Furniture",
            "DoorZone",
            "WorldUI"
        };

        private static readonly string[] RequiredFolders =
        {
            "Assets/Project/Art/Materials",
            "Assets/Project/Art/Models",
            "Assets/Project/Art/Icons",
            "Assets/Project/Prefabs/Rooms",
            "Assets/Project/Prefabs/Furniture",
            "Assets/Project/Prefabs/UI",
            "Assets/Project/ScriptableObjects/Catalog",
            "Assets/Project/Scripts/Core",
            "Assets/Project/Scripts/Player",
            "Assets/Project/Scripts/Room",
            "Assets/Project/Scripts/Furniture",
            "Assets/Project/Scripts/Inventory",
            "Assets/Project/Scripts/Placement",
            "Assets/Project/Scripts/UI"
        };

        [MenuItem("Rofurly/Setup Tahap 1 (Layers, Materials, & Scene)")]
        public static void RunStage1Setup()
        {
            EnsureFoldersExist();
            SetupLayersAndPhysicsMatrix();

            Material matFloor = CreateOrUpdateUrpMaterial("Mat_Floor.mat", new Color(0.82f, 0.75f, 0.65f, 1f), false);
            Material matWall = CreateOrUpdateUrpMaterial("Mat_Wall.mat", new Color(0.93f, 0.92f, 0.90f, 1f), false);
            CreateOrUpdateUrpMaterial("Mat_Door.mat", new Color(0.49f, 0.32f, 0.20f, 1f), false);
            CreateOrUpdateUrpMaterial("Mat_Window.mat", new Color(0.60f, 0.82f, 0.96f, 0.45f), true);
            Material matTestBox = CreateOrUpdateUrpMaterial("Mat_TestBox.mat", new Color(0.36f, 0.50f, 0.64f, 1f), false);
            CreateOrUpdateUrpMaterial("Mat_GhostValid.mat", new Color(0.15f, 0.85f, 0.35f, 0.45f), true);
            CreateOrUpdateUrpMaterial("Mat_GhostInvalid.mat", new Color(0.90f, 0.20f, 0.20f, 0.45f), true);

            SetupMainScene(matFloor, matWall, matTestBox);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Setup Tahap 1 selesai! Silakan tekan tombol Play di Unity Editor untuk mencoba.");
            EditorUtility.DisplayDialog(
                "Rofurly — Setup Tahap 1 Selesai",
                "Fondasi Tahap 1 berhasil disiapkan:\n\n" +
                "1. 5 Layer proyek (Floor, Wall, Furniture, DoorZone, WorldUI) + Physics Matrix\n" +
                "2. Material dasar URP (termasuk Ghost Hijau & Merah)\n" +
                "3. MainScene.unity: Managers, Player (tinggi mata 1.65 m), ScreenHUD (Reticle), dan TestArena\n\n" +
                "Sekarang Anda bisa langsung menekan tombol Play (▶) untuk uji coba!",
                "Siap!"
            );
        }

        private static void EnsureFoldersExist()
        {
            foreach (string folder in RequiredFolders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }

            AssetDatabase.Refresh();
        }

        private static void SetupLayersAndPhysicsMatrix()
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogError("[Stage1SetupTool] Gagal memuat ProjectSettings/TagManager.asset.");
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            foreach (string layerName in RequiredLayers)
            {
                if (LayerExists(layersProp, layerName))
                {
                    continue;
                }

                // Slot 0..5 adalah bawaan Unity; layer buatan kita mulai dari slot 6.
                bool assigned = false;
                for (int i = 6; i < layersProp.arraySize; i++)
                {
                    SerializedProperty slot = layersProp.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(slot.stringValue))
                    {
                        slot.stringValue = layerName;
                        assigned = true;
                        break;
                    }
                }

                if (!assigned)
                {
                    Debug.LogWarning($"[Stage1SetupTool] Tidak ada slot kosong untuk layer '{layerName}'.");
                }
            }

            tagManager.ApplyModifiedProperties();

            // Pastikan layer pemain (Default = 0) tidak tertahan oleh DoorZone.
            int doorZoneLayer = GetLayerIndex(layersProp, "DoorZone");
            if (doorZoneLayer >= 0)
            {
                Physics.IgnoreLayerCollision(0, doorZoneLayer, true);
                Object[] dynamicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
                if (dynamicsAssets != null && dynamicsAssets.Length > 0)
                {
                    EditorUtility.SetDirty(dynamicsAssets[0]);
                }
            }
        }

        private static bool LayerExists(SerializedProperty layersProp, string layerName)
        {
            return GetLayerIndex(layersProp, layerName) >= 0;
        }

        private static int GetLayerIndex(SerializedProperty layersProp, string layerName)
        {
            for (int i = 0; i < layersProp.arraySize; i++)
            {
                if (layersProp.GetArrayElementAtIndex(i).stringValue == layerName)
                {
                    return i;
                }
            }

            return -1;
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
                index = GetLayerIndex(layersProp, layerName);
            }

            return Mathf.Max(0, index);
        }

        private static Material CreateOrUpdateUrpMaterial(string fileName, Color baseColor, bool isTransparent)
        {
            string assetPath = $"{MaterialsFolder}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[Stage1SetupTool] Shader 'Universal Render Pipeline/Lit' tidak ditemukan.");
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
            mat.SetFloat("_Smoothness", isTransparent ? 0.25f : 0.15f);

            if (isTransparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetupMainScene(Material matFloor, Material matWall, Material matTestBox)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            SetupManagers();
            SetupPlayer();
            SetupScreenHUD();
            SetupTestArena(matFloor, matWall, matTestBox);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetupManagers()
        {
            GameObject managersObj = GameObject.Find("Managers");
            if (managersObj == null)
            {
                managersObj = new GameObject("Managers");
            }

            AppManager appManager = managersObj.GetComponent<AppManager>();
            if (appManager == null)
            {
                appManager = managersObj.AddComponent<AppManager>();
            }

            SerializedObject so = new SerializedObject(appManager);
            SerializedProperty initialStateProp = so.FindProperty("initialState");
            if (initialStateProp != null)
            {
                initialStateProp.enumValueIndex = (int)AppState.Explore;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetupPlayer()
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                playerObj = new GameObject("Player");
            }

            playerObj.layer = 0; // Default
            playerObj.transform.position = new Vector3(0f, 0.05f, -2.5f);
            playerObj.transform.rotation = Quaternion.identity;

            // Pembatas tubuh (Skala manusia: tinggi 1.8 m, radius 0.3 m, pusat di Y = 0.9 m)
            CharacterController cc = playerObj.GetComponent<CharacterController>();
            if (cc == null)
            {
                cc = playerObj.AddComponent<CharacterController>();
            }

            cc.height = 1.8f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.02f;
            cc.stepOffset = 0.25f;
            cc.minMoveDistance = 0.001f;

            // Cari Main Camera yang ada di scene dan jadikan child dari Player di tinggi mata 1.65 m
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = GameObject.Find("Main Camera");
                if (camObj != null)
                {
                    mainCam = camObj.GetComponent<Camera>();
                }
            }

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
            mainCam.nearClipPlane = 0.08f; // Mencegah dinding terlihat tembus saat berdiri sangat dekat

            FirstPersonController fps = playerObj.GetComponent<FirstPersonController>();
            if (fps == null)
            {
                fps = playerObj.AddComponent<FirstPersonController>();
            }

            SerializedObject so = new SerializedObject(fps);
            SerializedProperty camProp = so.FindProperty("cameraTransform");
            if (camProp != null)
            {
                camProp.objectReferenceValue = mainCam.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetupScreenHUD()
        {
            GameObject hudObj = GameObject.Find("ScreenHUD");
            if (hudObj == null)
            {
                hudObj = new GameObject("ScreenHUD");
            }

            Canvas canvas = hudObj.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = hudObj.AddComponent<Canvas>();
            }
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = hudObj.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = hudObj.AddComponent<CanvasScaler>();
            }
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (hudObj.GetComponent<GraphicRaycaster>() == null)
            {
                hudObj.AddComponent<GraphicRaycaster>();
            }

            // Buat atau perbarui titik Reticle tepat di tengah layar
            Transform reticleTransform = hudObj.transform.Find("Reticle");
            GameObject reticleObj;
            if (reticleTransform == null)
            {
                reticleObj = new GameObject("Reticle");
                reticleObj.transform.SetParent(hudObj.transform, false);
            }
            else
            {
                reticleObj = reticleTransform.gameObject;
            }

            RectTransform rect = reticleObj.GetComponent<RectTransform>();
            if (rect == null)
            {
                rect = reticleObj.AddComponent<RectTransform>();
            }

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(10f, 10f);

            Image reticleImage = reticleObj.GetComponent<Image>();
            if (reticleImage == null)
            {
                reticleImage = reticleObj.AddComponent<Image>();
            }

            Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            if (knobSprite != null)
            {
                reticleImage.sprite = knobSprite;
            }
            reticleImage.color = new Color(1f, 1f, 1f, 0.9f);
            reticleImage.raycastTarget = false;

            // Outline gelap tipis agar titik bidik tetap terlihat jelas di depan dinding putih
            Outline outline = reticleObj.GetComponent<Outline>();
            if (outline == null)
            {
                outline = reticleObj.AddComponent<Outline>();
            }
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(1f, -1f);

            HUDHintUI hudHintUI = hudObj.GetComponent<HUDHintUI>();
            if (hudHintUI == null)
            {
                hudHintUI = hudObj.AddComponent<HUDHintUI>();
            }

            SerializedObject so = new SerializedObject(hudHintUI);
            SerializedProperty reticleProp = so.FindProperty("reticleImage");
            if (reticleProp != null)
            {
                reticleProp.objectReferenceValue = reticleImage;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetupTestArena(Material matFloor, Material matWall, Material matTestBox)
        {
            GameObject arenaObj = GameObject.Find("TestArena");
            if (arenaObj == null)
            {
                arenaObj = new GameObject("TestArena");
            }

            int floorLayer = ResolveLayerIndex("Floor");
            int wallLayer = ResolveLayerIndex("Wall");
            int furnitureLayer = ResolveLayerIndex("Furniture");

            // Lantai uji coba 10x10 m, permukaan atas tepat di Y = 0
            CreateOrUpdateCube(
                arenaObj.transform,
                "TestFloor",
                new Vector3(0f, -0.05f, 0f),
                new Vector3(10f, 0.1f, 10f),
                floorLayer,
                matFloor
            );

            // Dinding uji depan (lebar 6 m, tinggi 2.8 m sesuai standar kamar di GDD)
            CreateOrUpdateCube(
                arenaObj.transform,
                "TestWall_Front",
                new Vector3(0f, 1.4f, 3f),
                new Vector3(6f, 2.8f, 0.2f),
                wallLayer,
                matWall
            );

            // Dinding uji samping kanan untuk mencoba berjalan ke sudut ruangan
            CreateOrUpdateCube(
                arenaObj.transform,
                "TestWall_Right",
                new Vector3(3f, 1.4f, 0f),
                new Vector3(0.2f, 2.8f, 6f),
                wallLayer,
                matWall
            );

            // Kubus referensi skala 1x1x1 meter untuk merasakan proporsi tinggi mata 1.65 m
            CreateOrUpdateCube(
                arenaObj.transform,
                "TestBox_1m",
                new Vector3(-1.8f, 0.5f, 1.5f),
                new Vector3(1f, 1f, 1f),
                furnitureLayer,
                matTestBox
            );
        }

        private static void CreateOrUpdateCube(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            int layer,
            Material material)
        {
            Transform existing = parent.Find(name);
            GameObject cube;
            if (existing == null)
            {
                cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = name;
                cube.transform.SetParent(parent, false);
            }
            else
            {
                cube = existing.gameObject;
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
        }
    }
}

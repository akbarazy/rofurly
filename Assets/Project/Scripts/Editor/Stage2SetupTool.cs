using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Rofurly.Core;
using Rofurly.Player;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor untuk Tahap 2 Rofurly:
    /// 1. Membuat tekstur keramik 50x50 cm & material arsitektur URP.
    /// 2. Menghasilkan 3 prefab kamar berskala asli (Room_3x3, Room_3x4, Room_4x4)
    ///    lengkap dengan keramik 50x50 cm, dinding, jendela, pintu, DoorClearanceZone, & PlayerSpawnPoint.
    /// 3. Menyiapkan LobbyArea, panel 3D melayang (StartMenuCanvas World Space UI),
    ///    ReticleInteractor, RoomManager, dan HUDHintUI di MainScene.unity.
    /// </summary>
    public static class Stage2SetupTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string MaterialsFolder = "Assets/Project/Art/Materials";
        private const string TexturesFolder = "Assets/Project/Art/Textures";
        private const string RoomsPrefabFolder = "Assets/Project/Prefabs/Rooms";
        private const string CeramicTexturePath = "Assets/Project/Art/Textures/Tex_CeramicTile_50cm.png";

        private const float WallHeight = 2.8f;
        private const float WallThickness = 0.16f;
        private const float DoorWidth = 1.00f;
        private const float DoorHeight = 2.00f;
        private const float WindowSillHeight = 0.90f;
        private const float WindowTopHeight = 2.10f;

        private struct RoomMaterialSet
        {
            public Material Floor3x3;
            public Material Floor3x4;
            public Material Floor4x4;
            public Material Wall;
            public Material Ceiling;
            public Material Baseboard;
            public Material Door;
            public Material DoorFrame;
            public Material WindowFrame;
            public Material WindowGlass;
            public Material Lamp;
            public Material LobbyFloor;
            public Material LobbyBackdrop;
        }

        [MenuItem("Rofurly/Tahap 2/1. Buat Tekstur & Material Keramik 50x50 cm", false, 20)]
        public static void RunStep1MaterialsOnly()
        {
            EnsureFoldersAndLayers();
            CreateOrUpdateStage2Materials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Tekstur keramik 50x50 cm & material Tahap 2 berhasil dibuat.");
            EditorUtility.DisplayDialog(
                "Tahap 2 — Material Keramik Siap",
                "Tekstur keramik 50×50 cm (Tex_CeramicTile_50cm.png) dan seluruh material kamar URP telah dibuat di:\n" +
                "• Assets/Project/Art/Textures/\n" +
                "• Assets/Project/Art/Materials/",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 2/2. Generate 3 Prefab Kamar (3x3, 3x4, 4x4)", false, 21)]
        public static void RunStep2PrefabsOnly()
        {
            EnsureFoldersAndLayers();
            RoomMaterialSet mats = CreateOrUpdateStage2Materials();
            GenerateAllRoomPrefabs(mats);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] 3 Prefab kamar (Room_3x3, Room_3x4, Room_4x4) berhasil dibuat di Assets/Project/Prefabs/Rooms/.");
            EditorUtility.DisplayDialog(
                "Tahap 2 — Prefab Kamar Siap",
                "3 Prefab kamar berskala asli (1 unit = 1 meter) dengan keramik 50×50 cm berhasil dibuat:\n\n" +
                "• Room_3x3.prefab (6×6 keramik)\n" +
                "• Room_3x4.prefab (6×8 keramik)\n" +
                "• Room_4x4.prefab (8×8 keramik)\n\n" +
                "Cek di folder Assets/Project/Prefabs/Rooms/.",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 2/3. Setup MainScene (Lobby, Menu 3D, & Wiring)", false, 22)]
        public static void RunStep3SceneOnly()
        {
            EnsureFoldersAndLayers();
            RoomMaterialSet mats = CreateOrUpdateStage2Materials();
            RoomPreset[] presets = LoadExistingOrCreatePrefabs(mats);
            SetupMainSceneForStage2(mats, presets);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] MainScene.unity berhasil disiapkan untuk Tahap 2!");
            EditorUtility.DisplayDialog(
                "Tahap 2 — MainScene Siap",
                "LobbyArea, panel 3D melayang (StartMenuCanvas), ReticleInteractor, dan RoomManager berhasil disiapkan.\n\n" +
                "Silakan tekan tombol Play (▶) untuk mencoba memilih ukuran kamar!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 2/Auto-Setup Semua Tahap 2 (1 Klik)", false, 35)]
        public static void RunFullStage2Setup()
        {
            EnsureFoldersAndLayers();
            RoomMaterialSet mats = CreateOrUpdateStage2Materials();
            RoomPreset[] presets = GenerateAllRoomPrefabs(mats);
            SetupMainSceneForStage2(mats, presets);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Setup Tahap 2 lengkap selesai! Tekan Play untuk mencoba Layar Awal & 3 ukuran kamar.");
            EditorUtility.DisplayDialog(
                "Rofurly — Setup Tahap 2 Selesai",
                "Seluruh komponen Tahap 2 berhasil disiapkan:\n\n" +
                "1. Tekstur & Material Keramik 50×50 cm (Mat_Floor) + Material Kamar\n" +
                "2. 3 Prefab Kamar skala asli: Room_3x3, Room_3x4, dan Room_4x4\n" +
                "3. LobbyArea + Panel Menu 3D Melayang (World Space UI)\n" +
                "4. ReticleInteractor untuk membidik & mengklik tombol menu 3D\n" +
                "5. RoomManager & AppManager (mulai dari RoomSelection)\n\n" +
                "Tekan Play (▶) untuk mencoba memilih kamar! Di dalam kamar, tekan [M] untuk kembali memilih ukuran kamar lain.",
                "Siap!"
            );
        }

        private static void EnsureFoldersAndLayers()
        {
            string[] folders =
            {
                MaterialsFolder,
                TexturesFolder,
                RoomsPrefabFolder
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }

            // Pastikan collision Default vs DoorZone tetap diabaikan agar pemain tidak tertahan di depan pintu.
            int doorZoneLayer = ResolveLayerIndex("DoorZone");
            if (doorZoneLayer >= 0)
            {
                Physics.IgnoreLayerCollision(0, doorZoneLayer, true);
            }

            AssetDatabase.Refresh();
        }

        private static RoomMaterialSet CreateOrUpdateStage2Materials()
        {
            Texture2D ceramicTex = CreateOrUpdateCeramicTileTexture();

            // Perbarui Mat_Floor utama (default 6x6 keramik untuk kamar 3x3 m) sekaligus siapkan
            // varian tiling presisi per ukuran kamar agar tampil akurat 50x50 cm baik di Edit Mode maupun Play Mode.
            CreateOrUpdateUrpMaterial("Mat_Floor.mat", Color.white, false, 0.42f, ceramicTex, new Vector2(6f, 6f));

            RoomMaterialSet mats = new RoomMaterialSet
            {
                Floor3x3 = CreateOrUpdateUrpMaterial("Mat_Floor_3x3.mat", Color.white, false, 0.42f, ceramicTex, new Vector2(6f, 6f)),
                Floor3x4 = CreateOrUpdateUrpMaterial("Mat_Floor_3x4.mat", Color.white, false, 0.42f, ceramicTex, new Vector2(6f, 8f)),
                Floor4x4 = CreateOrUpdateUrpMaterial("Mat_Floor_4x4.mat", Color.white, false, 0.42f, ceramicTex, new Vector2(8f, 8f)),
                Wall = CreateOrUpdateUrpMaterial("Mat_Wall.mat", new Color(0.94f, 0.93f, 0.90f, 1f), false, 0.08f),
                Ceiling = CreateOrUpdateUrpMaterial("Mat_Ceiling.mat", new Color(0.97f, 0.97f, 0.96f, 1f), false, 0.05f),
                Baseboard = CreateOrUpdateUrpMaterial("Mat_Baseboard.mat", new Color(0.76f, 0.72f, 0.66f, 1f), false, 0.18f),
                Door = CreateOrUpdateUrpMaterial("Mat_Door.mat", new Color(0.50f, 0.33f, 0.21f, 1f), false, 0.25f),
                DoorFrame = CreateOrUpdateUrpMaterial("Mat_DoorFrame.mat", new Color(0.35f, 0.23f, 0.15f, 1f), false, 0.22f),
                WindowFrame = CreateOrUpdateUrpMaterial("Mat_WindowFrame.mat", new Color(0.26f, 0.28f, 0.32f, 1f), false, 0.35f),
                WindowGlass = CreateOrUpdateUrpMaterial("Mat_Window.mat", new Color(0.62f, 0.84f, 0.98f, 0.38f), true, 0.85f),
                Lamp = CreateOrUpdateUrpMaterial("Mat_CeilingLamp.mat", new Color(1f, 0.98f, 0.92f, 1f), false, 0.2f),
                LobbyFloor = CreateOrUpdateUrpMaterial("Mat_LobbyFloor.mat", new Color(0.11f, 0.13f, 0.17f, 1f), false, 0.35f),
                LobbyBackdrop = CreateOrUpdateUrpMaterial("Mat_LobbyBackdrop.mat", new Color(0.06f, 0.07f, 0.10f, 1f), false, 0.05f)
            };

            // Tambahkan sedikit emisi lembut pada lampu plafon agar terasa terang.
            if (mats.Lamp != null)
            {
                mats.Lamp.EnableKeyword("_EMISSION");
                mats.Lamp.SetColor("_EmissionColor", new Color(1f, 0.96f, 0.86f) * 1.2f);
                EditorUtility.SetDirty(mats.Lamp);
            }

            return mats;
        }

        /// <summary>
        /// Menghasilkan tekstur PNG 512x512 untuk 1 buah keramik 50x50 cm
        /// lengkap dengan nat (grout) tipis dan variasi permukaan halus.
        /// </summary>
        private static Texture2D CreateOrUpdateCeramicTileTexture()
        {
            const int size = 512;
            const int groutHalfWidth = 5; // ~1 cm garis nat per sisi antar keramik
            const int bevelWidth = 10;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseTileColor = new Color(0.91f, 0.89f, 0.85f, 1f);
            Color bevelHighlight = new Color(0.95f, 0.94f, 0.91f, 1f);
            Color bevelShadow = new Color(0.84f, 0.82f, 0.78f, 1f);
            Color groutColor = new Color(0.62f, 0.60f, 0.57f, 1f);

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int distLeft = x;
                    int distRight = size - 1 - x;
                    int distBottom = y;
                    int distTop = size - 1 - y;
                    int minEdge = Mathf.Min(Mathf.Min(distLeft, distRight), Mathf.Min(distBottom, distTop));

                    Color pixel;
                    if (minEdge < groutHalfWidth)
                    {
                        pixel = groutColor;
                    }
                    else if (minEdge < groutHalfWidth + bevelWidth)
                    {
                        float t = (minEdge - groutHalfWidth) / (float)bevelWidth;
                        bool isLightSide = (distTop < distBottom || distLeft < distRight);
                        Color edgeTarget = isLightSide ? bevelHighlight : bevelShadow;
                        pixel = Color.Lerp(edgeTarget, baseTileColor, t);
                    }
                    else
                    {
                        // Corak marmer/keramik amat halus agar lantai tidak terlihat polos datar.
                        float n1 = Mathf.PerlinNoise(x * 0.015f + 3.1f, y * 0.015f + 1.7f);
                        float n2 = Mathf.PerlinNoise(x * 0.05f + 8.4f, y * 0.05f + 4.2f);
                        float shade = (n1 * 0.65f + n2 * 0.35f - 0.5f) * 0.045f;
                        pixel = new Color(
                            Mathf.Clamp01(baseTileColor.r + shade),
                            Mathf.Clamp01(baseTileColor.g + shade),
                            Mathf.Clamp01(baseTileColor.b + shade * 0.9f),
                            1f
                        );
                    }

                    pixels[y * size + x] = pixel;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            File.WriteAllBytes(CeramicTexturePath, pngBytes);
            AssetDatabase.ImportAsset(CeramicTexturePath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(CeramicTexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(CeramicTexturePath);
        }

        private static Material CreateOrUpdateUrpMaterial(
            string fileName,
            Color baseColor,
            bool isTransparent,
            float smoothness,
            Texture2D baseMap = null,
            Vector2? tiling = null)
        {
            string assetPath = $"{MaterialsFolder}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[Stage2SetupTool] Shader 'Universal Render Pipeline/Lit' tidak ditemukan.");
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
            mat.SetFloat("_Smoothness", smoothness);
            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
            }
            if (tiling.HasValue)
            {
                mat.SetTextureScale("_BaseMap", tiling.Value);
                mat.mainTextureScale = tiling.Value;
            }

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

        private static RoomPreset[] LoadExistingOrCreatePrefabs(RoomMaterialSet mats)
        {
            RoomPreset p3x3 = AssetDatabase.LoadAssetAtPath<RoomPreset>($"{RoomsPrefabFolder}/Room_3x3.prefab");
            RoomPreset p3x4 = AssetDatabase.LoadAssetAtPath<RoomPreset>($"{RoomsPrefabFolder}/Room_3x4.prefab");
            RoomPreset p4x4 = AssetDatabase.LoadAssetAtPath<RoomPreset>($"{RoomsPrefabFolder}/Room_4x4.prefab");

            if (p3x3 != null && p3x4 != null && p4x4 != null)
            {
                return new[] { p3x3, p3x4, p4x4 };
            }

            return GenerateAllRoomPrefabs(mats);
        }

        private static RoomPreset[] GenerateAllRoomPrefabs(RoomMaterialSet mats)
        {
            RoomPreset r3x3 = BuildAndSaveRoomPrefab(
                "Room_3x3",
                "3x3",
                "Kamar 3×3 m",
                "Kamar ringkas 9 m² (6×6 keramik 50×50 cm) — cocok untuk kamar kos/minimalis.",
                3f,
                3f,
                1.2f,
                mats.Floor3x3,
                mats
            );

            RoomPreset r3x4 = BuildAndSaveRoomPrefab(
                "Room_3x4",
                "3x4",
                "Kamar 3×4 m",
                "Kamar standar 12 m² (6×8 keramik 50×50 cm) — lega untuk kasur, lemari, & meja belajar.",
                3f,
                4f,
                1.3f,
                mats.Floor3x4,
                mats
            );

            RoomPreset r4x4 = BuildAndSaveRoomPrefab(
                "Room_4x4",
                "4x4",
                "Kamar 4×4 m",
                "Kamar luas 16 m² (8×8 keramik 50×50 cm) — ruang gerak ekstra lega untuk tata letak bebas.",
                4f,
                4f,
                1.6f,
                mats.Floor4x4,
                mats
            );

            return new[] { r3x3, r3x4, r4x4 };
        }

        private static RoomPreset BuildAndSaveRoomPrefab(
            string prefabName,
            string roomId,
            string displayName,
            string description,
            float width,
            float length,
            float windowWidth,
            Material floorMaterial,
            RoomMaterialSet mats)
        {
            int floorLayer = ResolveLayerIndex("Floor");
            int wallLayer = ResolveLayerIndex("Wall");
            int doorZoneLayer = ResolveLayerIndex("DoorZone");

            float halfW = width * 0.5f;
            float halfL = length * 0.5f;
            float halfT = WallThickness * 0.5f;

            GameObject root = new GameObject(prefabName);
            RoomPreset preset = root.AddComponent<RoomPreset>();

            // 1. Lantai keramik 50x50 cm (permukaan atas tepat Y = 0)
            GameObject floor = CreateBox(
                root.transform,
                "Floor",
                new Vector3(0f, -0.05f, 0f),
                new Vector3(width, 0.1f, length),
                floorLayer,
                floorMaterial,
                true
            );
            floor.AddComponent<RoomFloorTiler>();

            // 2. Plafon + Lampu & Pencahayaan lembut dalam kamar
            GameObject ceiling = CreateBox(
                root.transform,
                "Ceiling",
                new Vector3(0f, WallHeight + 0.05f, 0f),
                new Vector3(width + WallThickness * 2f, 0.1f, length + WallThickness * 2f),
                wallLayer,
                mats.Ceiling,
                true
            );
            Renderer ceilingRenderer = ceiling.GetComponent<Renderer>();
            if (ceilingRenderer != null)
            {
                // Plafon memblokir Directional Light matahari agar tidak timbul garis bayangan diagonal aneh dari atap.
                ceilingRenderer.shadowCastingMode = ShadowCastingMode.On;
            }

            GameObject ceilingLamp = CreateBox(
                root.transform,
                "CeilingLamp",
                new Vector3(0f, WallHeight - 0.025f, 0f),
                new Vector3(0.42f, 0.04f, 0.42f),
                0,
                mats.Lamp,
                false
            );
            Renderer lampRenderer = ceilingLamp.GetComponent<Renderer>();
            if (lampRenderer != null)
            {
                // Matikan bayangan lampu plafon agar tidak melempar kotak bayangan ke dinding.
                lampRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            GameObject roomLightObj = new GameObject("RoomLight");
            roomLightObj.transform.SetParent(root.transform, false);
            roomLightObj.transform.localPosition = new Vector3(0f, WallHeight - 0.25f, 0f);
            Light roomLight = roomLightObj.AddComponent<Light>();
            roomLight.type = LightType.Point;
            roomLight.color = new Color(1f, 0.97f, 0.92f);
            roomLight.intensity = 4.8f;
            roomLight.range = Mathf.Max(width, length) * 2.5f;
            roomLight.shadows = LightShadows.None;

            // 3. Grup Dinding
            GameObject wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(root.transform, false);

            // Dinding Kiri (-X) & Kanan (+X) penuh
            CreateBox(
                wallsRoot.transform,
                "Wall_West",
                new Vector3(-halfW - halfT, WallHeight * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight, length + WallThickness * 2f),
                wallLayer,
                mats.Wall,
                true
            );

            CreateBox(
                wallsRoot.transform,
                "Wall_East",
                new Vector3(halfW + halfT, WallHeight * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight, length + WallThickness * 2f),
                wallLayer,
                mats.Wall,
                true
            );

            // 4. Dinding Depan (+Z) dengan bukaan Jendela
            float zNorth = halfL + halfT;
            float winHeight = WindowTopHeight - WindowSillHeight;
            float winCenterY = WindowSillHeight + winHeight * 0.5f;
            float winPierW = (width - windowWidth) * 0.5f;

            CreateBox(
                wallsRoot.transform,
                "Wall_North_Bottom",
                new Vector3(0f, WindowSillHeight * 0.5f, zNorth),
                new Vector3(width, WindowSillHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            CreateBox(
                wallsRoot.transform,
                "Wall_North_Top",
                new Vector3(0f, WindowTopHeight + (WallHeight - WindowTopHeight) * 0.5f, zNorth),
                new Vector3(width, WallHeight - WindowTopHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            CreateBox(
                wallsRoot.transform,
                "Wall_North_Left",
                new Vector3(-halfW + winPierW * 0.5f, winCenterY, zNorth),
                new Vector3(winPierW, winHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            CreateBox(
                wallsRoot.transform,
                "Wall_North_Right",
                new Vector3(halfW - winPierW * 0.5f, winCenterY, zNorth),
                new Vector3(winPierW, winHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            // Kusen & Kaca Jendela
            GameObject windowRoot = new GameObject("Window");
            windowRoot.transform.SetParent(root.transform, false);
            float frameThickness = 0.05f;
            float frameDepth = WallThickness + 0.02f;

            CreateBox(windowRoot.transform, "Frame_Top", new Vector3(0f, WindowTopHeight - frameThickness * 0.5f, zNorth), new Vector3(windowWidth, frameThickness, frameDepth), wallLayer, mats.WindowFrame, true);
            CreateBox(windowRoot.transform, "Frame_Bottom", new Vector3(0f, WindowSillHeight + frameThickness * 0.5f, zNorth), new Vector3(windowWidth, frameThickness, frameDepth), wallLayer, mats.WindowFrame, true);
            CreateBox(windowRoot.transform, "Frame_Left", new Vector3(-windowWidth * 0.5f + frameThickness * 0.5f, winCenterY, zNorth), new Vector3(frameThickness, winHeight - frameThickness * 2f, frameDepth), wallLayer, mats.WindowFrame, true);
            CreateBox(windowRoot.transform, "Frame_Right", new Vector3(windowWidth * 0.5f - frameThickness * 0.5f, winCenterY, zNorth), new Vector3(frameThickness, winHeight - frameThickness * 2f, frameDepth), wallLayer, mats.WindowFrame, true);
            CreateBox(windowRoot.transform, "Frame_Mullion", new Vector3(0f, winCenterY, zNorth), new Vector3(0.04f, winHeight - frameThickness * 2f, frameDepth * 0.65f), wallLayer, mats.WindowFrame, true);

            GameObject glass = CreateBox(
                windowRoot.transform,
                "WindowGlass",
                new Vector3(0f, winCenterY, zNorth),
                new Vector3(windowWidth - frameThickness * 2f, winHeight - frameThickness * 2f, 0.02f),
                wallLayer,
                mats.WindowGlass,
                true
            );
            Renderer glassRenderer = glass.GetComponent<Renderer>();
            if (glassRenderer != null)
            {
                glassRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            // 5. Dinding Belakang (-Z) dengan Pintu berskala asli (lebar 1.00 m = 2 keramik, tinggi 2.00 m)
            float zSouth = -halfL - halfT;
            float leftDoorPierW = 0.50f; // Pas 1 keramik dari sudut kiri agar pintu sejajar garis keramik
            float doorLeftX = -halfW + leftDoorPierW;
            float doorRightX = doorLeftX + DoorWidth;
            float doorCenterX = doorLeftX + DoorWidth * 0.5f;
            float rightDoorPierW = width - leftDoorPierW - DoorWidth;

            CreateBox(
                wallsRoot.transform,
                "Wall_South_Left",
                new Vector3(-halfW + leftDoorPierW * 0.5f, DoorHeight * 0.5f, zSouth),
                new Vector3(leftDoorPierW, DoorHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            CreateBox(
                wallsRoot.transform,
                "Wall_South_Right",
                new Vector3(doorRightX + rightDoorPierW * 0.5f, DoorHeight * 0.5f, zSouth),
                new Vector3(rightDoorPierW, DoorHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            CreateBox(
                wallsRoot.transform,
                "Wall_South_Top",
                new Vector3(0f, DoorHeight + (WallHeight - DoorHeight) * 0.5f, zSouth),
                new Vector3(width, WallHeight - DoorHeight, WallThickness),
                wallLayer,
                mats.Wall,
                true
            );

            // Kusen, Daun Pintu & Gagang
            GameObject doorRoot = new GameObject("Door");
            doorRoot.transform.SetParent(root.transform, false);
            float jambW = 0.05f;
            float jambD = WallThickness + 0.02f;

            CreateBox(doorRoot.transform, "DoorFrame_Left", new Vector3(doorLeftX + jambW * 0.5f, DoorHeight * 0.5f, zSouth), new Vector3(jambW, DoorHeight, jambD), wallLayer, mats.DoorFrame, true);
            CreateBox(doorRoot.transform, "DoorFrame_Right", new Vector3(doorRightX - jambW * 0.5f, DoorHeight * 0.5f, zSouth), new Vector3(jambW, DoorHeight, jambD), wallLayer, mats.DoorFrame, true);
            CreateBox(doorRoot.transform, "DoorFrame_Top", new Vector3(doorCenterX, DoorHeight - jambW * 0.5f, zSouth), new Vector3(DoorWidth - jambW * 2f, jambW, jambD), wallLayer, mats.DoorFrame, true);

            CreateBox(
                doorRoot.transform,
                "DoorLeaf",
                new Vector3(doorCenterX, (DoorHeight - jambW) * 0.5f, zSouth),
                new Vector3(DoorWidth - jambW * 2f, DoorHeight - jambW, 0.045f),
                wallLayer,
                mats.Door,
                true
            );

            CreateBox(
                doorRoot.transform,
                "DoorHandle",
                new Vector3(doorRightX - 0.14f, 1.00f, zSouth + 0.05f),
                new Vector3(0.11f, 0.03f, 0.05f),
                0,
                mats.WindowFrame,
                false
            );

            // 6. Plint / Baseboard dekoratif (tanpa collider agar tidak mengganggu validasi furnitur)
            GameObject trimRoot = new GameObject("Baseboards");
            trimRoot.transform.SetParent(root.transform, false);
            float trimH = 0.08f;
            float trimT = 0.014f;

            CreateBox(trimRoot.transform, "Trim_West", new Vector3(-halfW + trimT * 0.5f, trimH * 0.5f, 0f), new Vector3(trimT, trimH, length), 0, mats.Baseboard, false);
            CreateBox(trimRoot.transform, "Trim_East", new Vector3(halfW - trimT * 0.5f, trimH * 0.5f, 0f), new Vector3(trimT, trimH, length), 0, mats.Baseboard, false);
            CreateBox(trimRoot.transform, "Trim_North", new Vector3(0f, trimH * 0.5f, halfL - trimT * 0.5f), new Vector3(width, trimH, trimT), 0, mats.Baseboard, false);
            CreateBox(trimRoot.transform, "Trim_South_Left", new Vector3(-halfW + leftDoorPierW * 0.5f, trimH * 0.5f, -halfL + trimT * 0.5f), new Vector3(leftDoorPierW, trimH, trimT), 0, mats.Baseboard, false);
            CreateBox(trimRoot.transform, "Trim_South_Right", new Vector3(doorRightX + rightDoorPierW * 0.5f, trimH * 0.5f, -halfL + trimT * 0.5f), new Vector3(rightDoorPierW, trimH, trimT), 0, mats.Baseboard, false);

            // 7. DoorClearanceZone (Area larangan menaruh furnitur di depan pintu, layer DoorZone, IsTrigger = true)
            GameObject doorZoneObj = new GameObject("DoorClearanceZone");
            doorZoneObj.transform.SetParent(root.transform, false);
            doorZoneObj.transform.localPosition = new Vector3(doorCenterX, 1.0f, -halfL + 0.50f);
            doorZoneObj.layer = doorZoneLayer;
            BoxCollider doorZoneCollider = doorZoneObj.AddComponent<BoxCollider>();
            doorZoneCollider.size = new Vector3(1.0f, 2.0f, 1.0f);
            doorZoneCollider.isTrigger = true;
            doorZoneObj.AddComponent<DoorClearanceGizmo>();

            // 8. PlayerSpawnPoint (berdiri di sisi dalam kamar menghadap jendela/+Z)
            GameObject spawnPointObj = new GameObject("PlayerSpawnPoint");
            spawnPointObj.transform.SetParent(root.transform, false);
            spawnPointObj.transform.localPosition = new Vector3(0.20f, 0.05f, -halfL + 0.85f);
            spawnPointObj.transform.localRotation = Quaternion.identity;

            // 9. Wadah furnitur terpasang (untuk Tahap 4 & 5)
            GameObject furnitureContainerObj = new GameObject("FurnitureContainer");
            furnitureContainerObj.transform.SetParent(root.transform, false);
            furnitureContainerObj.transform.localPosition = Vector3.zero;

            // Isi field Serialized di RoomPreset
            SerializedObject so = new SerializedObject(preset);
            so.FindProperty("roomId").stringValue = roomId;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("interiorDimensions").vector2Value = new Vector2(width, length);
            so.FindProperty("wallHeight").floatValue = WallHeight;
            so.FindProperty("playerSpawnPoint").objectReferenceValue = spawnPointObj.transform;
            so.FindProperty("furnitureContainer").objectReferenceValue = furnitureContainerObj.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = $"{RoomsPrefabFolder}/{prefabName}.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return savedPrefab.GetComponent<RoomPreset>();
        }

        private static void SetupMainSceneForStage2(RoomMaterialSet mats, RoomPreset[] roomPresets)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            // 1. Siapkan RoomContainer di (0,0,0)
            GameObject roomContainerObj = GameObject.Find("RoomContainer");
            if (roomContainerObj == null)
            {
                roomContainerObj = new GameObject("RoomContainer");
            }
            roomContainerObj.transform.position = Vector3.zero;
            roomContainerObj.transform.rotation = Quaternion.identity;

            // 2. Nonaktifkan TestArena bekas Tahap 1 agar tidak bentrok dengan kamar asli
            GameObject testArenaObj = GameObject.Find("TestArena");
            if (testArenaObj != null)
            {
                testArenaObj.SetActive(false);
            }

            // 3. Siapkan LobbyArea + Panel 3D Melayang (StartMenuCanvas)
            GameObject lobbyAreaObj = SetupLobbyArea(mats, out Transform lobbySpawnPoint);

            // 4. Perbarui ScreenHUD agar punya teks petunjuk di bagian bawah layar
            HUDHintUI hudHintUI = SetupHUDHintBar();

            // 5. Pasang & hubungkan ReticleInteractor di Main Camera (child dari Player)
            FirstPersonController playerController = SetupPlayerAndReticle(hudHintUI, lobbySpawnPoint);

            // 6. Perbarui Managers (AppManager initialState = RoomSelection + RoomManager)
            SetupManagers(roomPresets, roomContainerObj.transform, lobbyAreaObj, lobbySpawnPoint, playerController, testArenaObj);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject SetupLobbyArea(RoomMaterialSet mats, out Transform lobbySpawnPoint)
        {
            GameObject existingLobby = GameObject.Find("LobbyArea");
            if (existingLobby != null)
            {
                Object.DestroyImmediate(existingLobby);
            }

            int floorLayer = ResolveLayerIndex("Floor");
            int worldUILayer = ResolveLayerIndex("WorldUI");

            GameObject lobbyArea = new GameObject("LobbyArea");
            lobbyArea.transform.position = new Vector3(0f, 0f, -25f);
            lobbyArea.transform.rotation = Quaternion.identity;

            // Lantai & ruangan gelap elegan bergaya ruang VR (mengacu pada GDD halaman 4)
            CreateBox(
                lobbyArea.transform,
                "LobbyFloor",
                new Vector3(0f, -0.05f, 0f),
                new Vector3(10f, 0.1f, 10f),
                floorLayer,
                mats.LobbyFloor,
                true
            );

            CreateBox(
                lobbyArea.transform,
                "LobbyCeiling",
                new Vector3(0f, 4.55f, 0f),
                new Vector3(10f, 0.1f, 10f),
                0,
                mats.LobbyBackdrop,
                false
            );

            CreateBox(
                lobbyArea.transform,
                "LobbyWall_Front",
                new Vector3(0f, 2.25f, 4.9f),
                new Vector3(10f, 4.5f, 0.2f),
                0,
                mats.LobbyBackdrop,
                false
            );

            CreateBox(
                lobbyArea.transform,
                "LobbyWall_Back",
                new Vector3(0f, 2.25f, -4.9f),
                new Vector3(10f, 4.5f, 0.2f),
                0,
                mats.LobbyBackdrop,
                false
            );

            CreateBox(
                lobbyArea.transform,
                "LobbyWall_Left",
                new Vector3(-4.9f, 2.25f, 0f),
                new Vector3(0.2f, 4.5f, 10f),
                0,
                mats.LobbyBackdrop,
                false
            );

            CreateBox(
                lobbyArea.transform,
                "LobbyWall_Right",
                new Vector3(4.9f, 2.25f, 0f),
                new Vector3(0.2f, 4.5f, 10f),
                0,
                mats.LobbyBackdrop,
                false
            );

            // Pencahayaan lembut di area Lobby
            GameObject lightObj = new GameObject("LobbyLight");
            lightObj.transform.SetParent(lobbyArea.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 3.2f, -1.0f);
            Light lobbyLight = lightObj.AddComponent<Light>();
            lobbyLight.type = LightType.Point;
            lobbyLight.color = new Color(0.85f, 0.90f, 1f);
            lobbyLight.intensity = 2.4f;
            lobbyLight.range = 10f;

            // Titik berdiri pemain menghadap langsung ke StartMenuCanvas (+Z)
            GameObject spawnObj = new GameObject("LobbySpawnPoint");
            spawnObj.transform.SetParent(lobbyArea.transform, false);
            spawnObj.transform.localPosition = new Vector3(0f, 0.05f, -2.1f);
            spawnObj.transform.localRotation = Quaternion.identity;
            lobbySpawnPoint = spawnObj.transform;

            // Panel Menu 3D Melayang (World Space Canvas)
            BuildStartMenuCanvas(lobbyArea.transform, worldUILayer);

            return lobbyArea;
        }

        private static void BuildStartMenuCanvas(Transform parent, int worldUILayer)
        {
            Font uiFont = GetDefaultUIFont();

            GameObject canvasObj = new GameObject("StartMenuCanvas");
            canvasObj.transform.SetParent(parent, false);
            canvasObj.transform.localPosition = new Vector3(0f, 1.62f, -0.70f); // Jarak 1.40 m tepat di depan pemain
            canvasObj.transform.localRotation = Quaternion.identity;
            canvasObj.transform.localScale = Vector3.one * 0.00185f; // 980 x 540 px = ~1.81 x 1.00 meter

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(980f, 540f);

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Latar belakang panel utama (dark translucent slate, minimalis ala referensi GDD)
            GameObject panelObj = CreateUIElement("PanelBackground", canvasObj.transform, new Vector2(980f, 540f), Vector2.zero);
            Image panelImg = panelObj.AddComponent<Image>();
            panelImg.color = new Color(0.07f, 0.09f, 0.13f, 0.94f);

            // Garis aksen tipis di sisi atas panel
            GameObject topBar = CreateUIElement("AccentTopBar", panelObj.transform, new Vector2(980f, 7f), new Vector2(0f, 266.5f));
            Image topBarImg = topBar.AddComponent<Image>();
            topBarImg.color = new Color(0.88f, 0.45f, 0.16f, 1f);

            // Judul ringkas & jelas
            CreateUIText(
                "TitleText",
                panelObj.transform,
                uiFont,
                "ROFURLY",
                58,
                FontStyle.Bold,
                Color.white,
                new Vector2(880f, 72f),
                new Vector2(0f, 204f)
            );

            CreateUIText(
                "SubtitleText",
                panelObj.transform,
                uiFont,
                "PILIH UKURAN KAMAR",
                26,
                FontStyle.Normal,
                new Color(0.72f, 0.78f, 0.87f, 1f),
                new Vector2(880f, 40f),
                new Vector2(0f, 144f)
            );

            // Garis pemisah tipis
            GameObject divider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(880f, 2f), new Vector2(0f, 108f));
            divider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            // 3 Kartu Pilihan Ukuran Kamar (bersih, langsung fokus ke ukuran dengan font besar)
            WorldUIButton btn3x3 = CreateRoomCardButton(
                panelObj.transform,
                uiFont,
                "Btn_Room3x3",
                new Vector2(-302f, -12f),
                "3 × 3 m",
                "[Klik Kiri] Masuk Kamar 3×3 m"
            );

            WorldUIButton btn3x4 = CreateRoomCardButton(
                panelObj.transform,
                uiFont,
                "Btn_Room3x4",
                new Vector2(0f, -12f),
                "3 × 4 m",
                "[Klik Kiri] Masuk Kamar 3×4 m"
            );

            WorldUIButton btn4x4 = CreateRoomCardButton(
                panelObj.transform,
                uiFont,
                "Btn_Room4x4",
                new Vector2(302f, -12f),
                "4 × 4 m",
                "[Klik Kiri] Masuk Kamar 4×4 m"
            );

            // Tombol Keluar (Exit)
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

            // Pasang RoomSelectUI di StartMenuCanvas & hubungkan referensinya
            RoomSelectUI selectUI = canvasObj.AddComponent<RoomSelectUI>();
            SerializedObject so = new SerializedObject(selectUI);
            so.FindProperty("buttonRoom3x3").objectReferenceValue = btn3x3;
            so.FindProperty("buttonRoom3x4").objectReferenceValue = btn3x4;
            so.FindProperty("buttonRoom4x4").objectReferenceValue = btn4x4;
            so.FindProperty("buttonExit").objectReferenceValue = btnExit;
            so.FindProperty("previewInfoText").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(canvasObj, worldUILayer);

            // Pastikan ukuran BoxCollider semua tombol langsung sinkron di Edit Mode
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

            // Garis aksen atas kartu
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

        private static HUDHintUI SetupHUDHintBar()
        {
            GameObject hudObj = GameObject.Find("ScreenHUD");
            if (hudObj == null)
            {
                Debug.LogWarning("[Stage2SetupTool] ScreenHUD tidak ditemukan. Jalankan Setup Tahap 1 terlebih dahulu jika Reticle belum ada.");
                return null;
            }

            HUDHintUI hudHintUI = hudObj.GetComponent<HUDHintUI>();
            if (hudHintUI == null)
            {
                hudHintUI = hudObj.AddComponent<HUDHintUI>();
            }

            Transform existingHintBar = hudObj.transform.Find("HintBar");
            if (existingHintBar != null)
            {
                Object.DestroyImmediate(existingHintBar.gameObject);
            }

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

            SerializedObject so = new SerializedObject(hudHintUI);
            so.FindProperty("hintContainer").objectReferenceValue = hintBarObj;
            so.FindProperty("hintText").objectReferenceValue = hintText;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hudHintUI;
        }

        private static FirstPersonController SetupPlayerAndReticle(HUDHintUI hudHintUI, Transform lobbySpawnPoint)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                Debug.LogError("[Stage2SetupTool] Objek 'Player' tidak ditemukan di MainScene.unity!");
                return null;
            }

            if (lobbySpawnPoint != null)
            {
                playerObj.transform.SetPositionAndRotation(lobbySpawnPoint.position, lobbySpawnPoint.rotation);
            }

            // Lebar tubuh setara manusia (~48-50 cm diameter: radius 0.22 + skinWidth 0.02 = 0.24 m per sisi)
            CharacterController cc = playerObj.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.radius = 0.22f;
                cc.skinWidth = 0.02f;
            }

            FirstPersonController fps = playerObj.GetComponent<FirstPersonController>();
            if (fps != null)
            {
                // Kecepatan jalan 2.0 m/s agar nyaman dan tetap menjaga persepsi skala ruang.
                SerializedObject fpsSo = new SerializedObject(fps);
                SerializedProperty speedProp = fpsSo.FindProperty("moveSpeed");
                if (speedProp != null)
                {
                    speedProp.floatValue = 2.0f;
                    fpsSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Camera mainCam = playerObj.GetComponentInChildren<Camera>();
            if (mainCam != null)
            {
                // FOV vertikal 72 derajat (~104 derajat horizontal di layar 16:9) agar ruang 3x3 m
                // tidak terasa seperti "teropong/zoom" dan proporsinya lebih mendekati mata manusia.
                mainCam.fieldOfView = 72f;

                ReticleInteractor interactor = mainCam.GetComponent<ReticleInteractor>();
                if (interactor == null)
                {
                    interactor = mainCam.gameObject.AddComponent<ReticleInteractor>();
                }

                int worldUILayer = ResolveLayerIndex("WorldUI");
                SerializedObject so = new SerializedObject(interactor);
                so.FindProperty("worldUILayerMask").intValue = 1 << worldUILayer;
                so.FindProperty("worldUIInteractDistance").floatValue = 10f;
                so.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return fps;
        }

        private static void SetupManagers(
            RoomPreset[] roomPresets,
            Transform roomContainer,
            GameObject lobbyArea,
            Transform lobbySpawnPoint,
            FirstPersonController playerController,
            GameObject testArena)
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

            // Mulai aplikasi dari Layar Awal pemilihan ukuran kamar (RoomSelection)
            SerializedObject appSo = new SerializedObject(appManager);
            appSo.FindProperty("initialState").enumValueIndex = (int)AppState.RoomSelection;
            appSo.ApplyModifiedPropertiesWithoutUndo();

            RoomManager roomManager = managersObj.GetComponent<RoomManager>();
            if (roomManager == null)
            {
                roomManager = managersObj.AddComponent<RoomManager>();
            }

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
            roomSo.FindProperty("legacyTestArena").objectReferenceValue = testArena;
            roomSo.FindProperty("returnToLobbyKey").intValue = (int)KeyCode.Q;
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

            return 0;
        }
    }
}

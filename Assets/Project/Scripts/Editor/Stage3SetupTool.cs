using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Rofurly.Furniture;
using Rofurly.Inventory;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor untuk Tahap 3 Rofurly:
    /// 1. Membuat material & 6 prefab furnitur blockout berskala asli (pivot tengah bawah Y = 0, layer Furniture).
    /// 2. Membuat 6 aset ScriptableObject FurnitureData & 1 aset FurnitureCatalog.asset.
    /// 3. Membuat prefab slot kartu UI (CatalogItemSlot & InventoryItemSlot) serta menyiapkan
    ///    InventoryManager dan panel 3D melayang (WorldMenus: CatalogCanvas & InventoryCanvas) di MainScene.unity.
    /// </summary>
    public static class Stage3SetupTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string MaterialsFolder = "Assets/Project/Art/Materials";
        private const string FurniturePrefabFolder = "Assets/Project/Prefabs/Furniture";
        private const string UIPrefabFolder = "Assets/Project/Prefabs/UI";
        private const string ScriptableObjectsFolder = "Assets/Project/ScriptableObjects";
        private const string CatalogDataFolder = "Assets/Project/ScriptableObjects/Catalog";
        private const string FurnitureCatalogAssetPath = "Assets/Project/ScriptableObjects/FurnitureCatalog.asset";

        private struct FurnitureMaterialSet
        {
            public Material WoodWarm;
            public Material WoodDark;
            public Material Mattress;
            public Material Blanket;
            public Material Fabric;
            public Material Metal;
        }

        private struct FurnitureSpec
        {
            public string AssetFileName;
            public string PrefabName;
            public string Id;
            public string DisplayName;
            public string Category;
            public string SizeLabel;
            public string Description;
            public Color AccentColor;
            public Vector3 BoundsSize;
        }

        private static readonly FurnitureSpec[] DefaultSpecs =
        {
            new FurnitureSpec
            {
                AssetFileName = "Furniture_BedSingle",
                PrefabName = "Furn_BedSingle",
                Id = "bed_single",
                DisplayName = "Kasur Single",
                Category = "Tidur",
                SizeLabel = "2.00 × 1.00 × 0.55 m",
                Description = "Kasur single lengkap dengan dipan kayu, sandaran kepala, bantal, dan selimut.",
                AccentColor = new Color(0.28f, 0.55f, 0.85f, 1f),
                BoundsSize = new Vector3(1.00f, 0.55f, 2.00f)
            },
            new FurnitureSpec
            {
                AssetFileName = "Furniture_Wardrobe",
                PrefabName = "Furn_Wardrobe",
                Id = "wardrobe",
                DisplayName = "Lemari Pakaian",
                Category = "Penyimpanan",
                SizeLabel = "1.20 × 0.60 × 2.00 m",
                Description = "Lemari pakaian 2 pintu berskala standar tinggi 2 meter.",
                AccentColor = new Color(0.76f, 0.49f, 0.25f, 1f),
                BoundsSize = new Vector3(1.20f, 2.00f, 0.60f)
            },
            new FurnitureSpec
            {
                AssetFileName = "Furniture_StudyDesk",
                PrefabName = "Furn_StudyDesk",
                Id = "study_desk",
                DisplayName = "Meja Belajar",
                Category = "Belajar",
                SizeLabel = "1.20 × 0.60 × 0.75 m",
                Description = "Meja belajar/kerja dilengkapi laci samping 3 tingkat.",
                AccentColor = new Color(0.86f, 0.62f, 0.24f, 1f),
                BoundsSize = new Vector3(1.20f, 0.75f, 0.60f)
            },
            new FurnitureSpec
            {
                AssetFileName = "Furniture_StudyChair",
                PrefabName = "Furn_StudyChair",
                Id = "study_chair",
                DisplayName = "Kursi Belajar",
                Category = "Belajar",
                SizeLabel = "0.50 × 0.50 × 0.90 m",
                Description = "Kursi belajar kompak dengan bantalan dudukan dan sandaran punggung.",
                AccentColor = new Color(0.32f, 0.72f, 0.58f, 1f),
                BoundsSize = new Vector3(0.50f, 0.90f, 0.50f)
            },
            new FurnitureSpec
            {
                AssetFileName = "Furniture_Nightstand",
                PrefabName = "Furn_Nightstand",
                Id = "nightstand",
                DisplayName = "Nakas",
                Category = "Penyimpanan",
                SizeLabel = "0.45 × 0.45 × 0.55 m",
                Description = "Meja kecil samping kasur dengan 2 laci penyimpanan.",
                AccentColor = new Color(0.72f, 0.42f, 0.58f, 1f),
                BoundsSize = new Vector3(0.45f, 0.55f, 0.45f)
            },
            new FurnitureSpec
            {
                AssetFileName = "Furniture_Bookshelf",
                PrefabName = "Furn_Bookshelf",
                Id = "bookshelf",
                DisplayName = "Rak Buku",
                Category = "Penyimpanan",
                SizeLabel = "0.80 × 0.35 × 1.60 m",
                Description = "Rak buku vertikal tipis dengan 4 kompartemen susun.",
                AccentColor = new Color(0.55f, 0.48f, 0.84f, 1f),
                BoundsSize = new Vector3(0.80f, 1.60f, 0.35f)
            }
        };

        [MenuItem("Rofurly/Tahap 3/1. Buat Material & 6 Prefab Furnitur (Skala Asli)", false, 40)]
        public static void RunStep1FurniturePrefabs()
        {
            EnsureFoldersExist();
            FurnitureMaterialSet mats = CreateOrUpdateFurnitureMaterials();
            GenerateAllFurniturePrefabs(mats);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] 6 Prefab furnitur skala asli berhasil dibuat di Assets/Project/Prefabs/Furniture/.");
            EditorUtility.DisplayDialog(
                "Tahap 3 — 6 Prefab Furnitur Siap",
                "Material dan 6 Prefab furnitur berskala asli (pivot tepat di tengah bawah Y = 0, layer Furniture, BoxCollider presisi) telah dibuat:\n\n" +
                "• Furn_BedSingle (2.00 × 1.00 × 0.55 m)\n" +
                "• Furn_Wardrobe (1.20 × 0.60 × 2.00 m)\n" +
                "• Furn_StudyDesk (1.20 × 0.60 × 0.75 m)\n" +
                "• Furn_StudyChair (0.50 × 0.50 × 0.90 m)\n" +
                "• Furn_Nightstand (0.45 × 0.45 × 0.55 m)\n" +
                "• Furn_Bookshelf (0.80 × 0.35 × 1.60 m)\n\n" +
                "Cek di folder Assets/Project/Prefabs/Furniture/.",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 3/2. Buat Aset ScriptableObject (6 FurnitureData & Catalog)", false, 41)]
        public static void RunStep2ScriptableObjects()
        {
            EnsureFoldersExist();
            FurnitureMaterialSet mats = CreateOrUpdateFurnitureMaterials();
            Dictionary<string, GameObject> prefabs = LoadOrCreateFurniturePrefabs(mats);
            GenerateFurnitureDataAndCatalog(prefabs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] 6 FurnitureData & FurnitureCatalog.asset berhasil dibuat.");
            EditorUtility.DisplayDialog(
                "Tahap 3 — ScriptableObject Katalog Siap",
                "6 aset FurnitureData telah dibuat di:\n" +
                "• Assets/Project/ScriptableObjects/Catalog/\n\n" +
                "Dan seluruhnya sudah dimasukkan ke:\n" +
                "• Assets/Project/ScriptableObjects/FurnitureCatalog.asset",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 3/3. Setup Menu 3D Katalog, Inventory & Wiring MainScene", false, 42)]
        public static void RunStep3MenusAndScene()
        {
            EnsureFoldersExist();
            FurnitureCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogAssetPath);
            if (catalog == null)
            {
                FurnitureMaterialSet mats = CreateOrUpdateFurnitureMaterials();
                Dictionary<string, GameObject> prefabs = LoadOrCreateFurniturePrefabs(mats);
                catalog = GenerateFurnitureDataAndCatalog(prefabs);
            }

            CatalogItemSlot catalogSlotPrefab = BuildCatalogItemSlotPrefab();
            InventoryItemSlot inventorySlotPrefab = BuildInventoryItemSlotPrefab();
            FixRoomPrefabsShadowLighting();
            SetupMainSceneForStage3(catalog, catalogSlotPrefab, inventorySlotPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Menu 3D Katalog, Inventory, URP Overlay Camera, & tombol E/Q berhasil disiapkan!");
            EditorUtility.DisplayDialog(
                "Tahap 3 — Menu Katalog & Inventory Siap",
                "InventoryManager, panel 3D melayang (CatalogCanvas & InventoryCanvas), URP Overlay Camera (anti-tembus dinding), perbaikan bayangan kamar, dan kontrol E/Q berhasil disiapkan.\n\n" +
                "Silakan tekan Play (▶), masuk ke salah satu kamar, lalu coba:\n" +
                "• [E] untuk buka/tutup Menu Inventory (lalu klik KATALOG di dalam Inventory)\n" +
                "• [Q] untuk kembali ke pilihan ukuran kamar",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 3/4. Terapkan Perbaikan (Anti-Tembus Dinding, Bayangan & Tombol E-Q)", false, 43)]
        public static void RunStep4ApplyPolishFixes()
        {
            FixRoomPrefabsShadowLighting();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            SetupWorldUIOverlayCamera();
            UpdateMainSceneKeybindsAndMenuSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Perbaikan URP Overlay Camera, bayangan plafon/lampu, dan tombol E/Q berhasil diterapkan!");
            EditorUtility.DisplayDialog(
                "Tahap 3 — Perbaikan Diterapkan",
                "Seluruh perbaikan berhasil diterapkan:\n\n" +
                "1. URP Camera Stacking (WorldUICamera Overlay) → Menu 3D tidak lagi terpotong dinding!\n" +
                "2. Bayangan plafon & lampu kamar diperbaiki (tidak ada lagi garis diagonal & kotak bayangan aneh)\n" +
                "3. Kontrol diperbarui:\n" +
                "   • [E] = Buka/Tutup Inventory (Katalog dibuka dari tombol di dalam Inventory)\n" +
                "   • [Q] = Ganti ukuran kamar\n\n" +
                "Silakan tekan Play (▶) untuk menguji!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 3/Auto-Setup Semua Tahap 3 (1 Klik)", false, 55)]
        public static void RunFullStage3Setup()
        {
            EnsureFoldersExist();
            FurnitureMaterialSet mats = CreateOrUpdateFurnitureMaterials();
            Dictionary<string, GameObject> prefabs = GenerateAllFurniturePrefabs(mats);
            FurnitureCatalog catalog = GenerateFurnitureDataAndCatalog(prefabs);
            CatalogItemSlot catalogSlotPrefab = BuildCatalogItemSlotPrefab();
            InventoryItemSlot inventorySlotPrefab = BuildInventoryItemSlotPrefab();
            FixRoomPrefabsShadowLighting();
            SetupMainSceneForStage3(catalog, catalogSlotPrefab, inventorySlotPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Setup Tahap 3 lengkap selesai! Tekan Play untuk mencoba Inventory [E], Katalog, & Ganti Kamar [Q].");
            EditorUtility.DisplayDialog(
                "Rofurly — Setup Tahap 3 Selesai",
                "Seluruh komponen Tahap 3 berhasil disiapkan:\n\n" +
                "1. 6 Prefab Furnitur skala asli di Assets/Project/Prefabs/Furniture/\n" +
                "2. 6 Aset FurnitureData & FurnitureCatalog.asset (ScriptableObject)\n" +
                "3. Prefab kartu CatalogItemSlot & InventoryItemSlot di Assets/Project/Prefabs/UI/\n" +
                "4. InventoryManager pada Managers di MainScene.unity\n" +
                "5. WorldMenus + URP WorldUICamera Overlay (anti-tembus dinding)\n" +
                "6. Kontrol: [E] Inventory (Katalog di dalam Inventory), [Q] Ganti Kamar\n\n" +
                "Tekan Play (▶) untuk mencoba!",
                "Siap!"
            );
        }

        private static void EnsureFoldersExist()
        {
            string[] folders =
            {
                MaterialsFolder,
                FurniturePrefabFolder,
                UIPrefabFolder,
                ScriptableObjectsFolder,
                CatalogDataFolder
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }

            AssetDatabase.Refresh();
        }

        private static FurnitureMaterialSet CreateOrUpdateFurnitureMaterials()
        {
            return new FurnitureMaterialSet
            {
                WoodWarm = CreateOrUpdateUrpMaterial("Mat_Furn_WoodWarm.mat", new Color(0.68f, 0.50f, 0.32f, 1f), 0.28f),
                WoodDark = CreateOrUpdateUrpMaterial("Mat_Furn_WoodDark.mat", new Color(0.41f, 0.28f, 0.19f, 1f), 0.24f),
                Mattress = CreateOrUpdateUrpMaterial("Mat_Furn_Mattress.mat", new Color(0.95f, 0.94f, 0.91f, 1f), 0.08f),
                Blanket = CreateOrUpdateUrpMaterial("Mat_Furn_Blanket.mat", new Color(0.24f, 0.42f, 0.62f, 1f), 0.10f),
                Fabric = CreateOrUpdateUrpMaterial("Mat_Furn_Fabric.mat", new Color(0.22f, 0.27f, 0.34f, 1f), 0.12f),
                Metal = CreateOrUpdateUrpMaterial("Mat_Furn_Metal.mat", new Color(0.22f, 0.24f, 0.28f, 1f), 0.65f, 0.55f)
            };
        }

        private static Material CreateOrUpdateUrpMaterial(
            string fileName,
            Color baseColor,
            float smoothness,
            float metallic = 0f)
        {
            string assetPath = $"{MaterialsFolder}/{fileName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            if (urpLit == null)
            {
                Debug.LogError("[Stage3SetupTool] Shader 'Universal Render Pipeline/Lit' tidak ditemukan.");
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
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Surface", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Geometry;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Dictionary<string, GameObject> LoadOrCreateFurniturePrefabs(FurnitureMaterialSet mats)
        {
            Dictionary<string, GameObject> result = new Dictionary<string, GameObject>();
            bool missingAny = false;

            for (int i = 0; i < DefaultSpecs.Length; i++)
            {
                FurnitureSpec spec = DefaultSpecs[i];
                string prefabPath = $"{FurniturePrefabFolder}/{spec.PrefabName}.prefab";
                GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (existing == null)
                {
                    missingAny = true;
                    break;
                }
                result[spec.Id] = existing;
            }

            return missingAny ? GenerateAllFurniturePrefabs(mats) : result;
        }

        private static Dictionary<string, GameObject> GenerateAllFurniturePrefabs(FurnitureMaterialSet mats)
        {
            int furnitureLayer = ResolveLayerIndex("Furniture");
            Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

            for (int i = 0; i < DefaultSpecs.Length; i++)
            {
                FurnitureSpec spec = DefaultSpecs[i];
                GameObject saved = BuildAndSaveFurniturePrefab(spec, mats, furnitureLayer);
                prefabs[spec.Id] = saved;
            }

            return prefabs;
        }

        private static GameObject BuildAndSaveFurniturePrefab(
            FurnitureSpec spec,
            FurnitureMaterialSet mats,
            int furnitureLayer)
        {
            GameObject root = new GameObject(spec.PrefabName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.layer = furnitureLayer;

            // BoxCollider utama pada root dengan alas tepat di Y = 0.
            BoxCollider rootCollider = root.AddComponent<BoxCollider>();
            rootCollider.isTrigger = false;
            rootCollider.size = spec.BoundsSize;
            rootCollider.center = new Vector3(0f, spec.BoundsSize.y * 0.5f, 0f);

            PlacedFurniture placedFurniture = root.AddComponent<PlacedFurniture>();
            SerializedObject pfSo = new SerializedObject(placedFurniture);
            pfSo.FindProperty("rootCollider").objectReferenceValue = rootCollider;
            pfSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject visualRoot = new GameObject("Visual");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            switch (spec.Id)
            {
                case "bed_single":
                    BuildBedVisual(visualRoot.transform, mats);
                    break;
                case "wardrobe":
                    BuildWardrobeVisual(visualRoot.transform, mats);
                    break;
                case "study_desk":
                    BuildStudyDeskVisual(visualRoot.transform, mats);
                    break;
                case "study_chair":
                    BuildStudyChairVisual(visualRoot.transform, mats);
                    break;
                case "nightstand":
                    BuildNightstandVisual(visualRoot.transform, mats);
                    break;
                case "bookshelf":
                    BuildBookshelfVisual(visualRoot.transform, mats);
                    break;
                default:
                    CreateVisualBox(visualRoot.transform, "Block", new Vector3(0f, spec.BoundsSize.y * 0.5f, 0f), spec.BoundsSize, mats.WoodWarm);
                    break;
            }

            SetLayerRecursively(root, furnitureLayer);

            string prefabPath = $"{FurniturePrefabFolder}/{spec.PrefabName}.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return savedPrefab;
        }

        private static void BuildBedVisual(Transform parent, FurnitureMaterialSet mats)
        {
            // Dimensi total: Lebar 1.00 m (X), Tinggi 0.55 m (Y), Panjang 2.00 m (Z)
            CreateVisualBox(parent, "BedFrame", new Vector3(0f, 0.11f, 0f), new Vector3(1.00f, 0.22f, 2.00f), mats.WoodWarm);
            CreateVisualBox(parent, "Headboard", new Vector3(0f, 0.275f, -0.96f), new Vector3(1.00f, 0.55f, 0.08f), mats.WoodDark);
            CreateVisualBox(parent, "Mattress", new Vector3(0f, 0.32f, 0.04f), new Vector3(0.94f, 0.20f, 1.88f), mats.Mattress);
            CreateVisualBox(parent, "Pillow", new Vector3(0f, 0.46f, -0.68f), new Vector3(0.64f, 0.09f, 0.36f), mats.Mattress);
            CreateVisualBox(parent, "Blanket", new Vector3(0f, 0.435f, 0.36f), new Vector3(0.96f, 0.05f, 1.24f), mats.Blanket);
        }

        private static void BuildWardrobeVisual(Transform parent, FurnitureMaterialSet mats)
        {
            // Dimensi total: Lebar 1.20 m (X), Tinggi 2.00 m (Y), Kedalaman 0.60 m (Z)
            CreateVisualBox(parent, "CabinetBody", new Vector3(0f, 1.00f, -0.02f), new Vector3(1.20f, 2.00f, 0.56f), mats.WoodWarm);
            CreateVisualBox(parent, "PlinthBase", new Vector3(0f, 0.05f, 0.265f), new Vector3(1.20f, 0.10f, 0.03f), mats.WoodDark);
            CreateVisualBox(parent, "Door_Left", new Vector3(-0.295f, 1.04f, 0.27f), new Vector3(0.57f, 1.86f, 0.025f), mats.WoodDark);
            CreateVisualBox(parent, "Door_Right", new Vector3(0.295f, 1.04f, 0.27f), new Vector3(0.57f, 1.86f, 0.025f), mats.WoodDark);
            CreateVisualBox(parent, "Handle_Left", new Vector3(-0.06f, 1.04f, 0.29f), new Vector3(0.02f, 0.24f, 0.02f), mats.Metal);
            CreateVisualBox(parent, "Handle_Right", new Vector3(0.06f, 1.04f, 0.29f), new Vector3(0.02f, 0.24f, 0.02f), mats.Metal);
        }

        private static void BuildStudyDeskVisual(Transform parent, FurnitureMaterialSet mats)
        {
            // Dimensi total: Lebar 1.20 m (X), Tinggi 0.75 m (Y), Kedalaman 0.60 m (Z)
            CreateVisualBox(parent, "Tabletop", new Vector3(0f, 0.73f, 0f), new Vector3(1.20f, 0.04f, 0.60f), mats.WoodWarm);
            CreateVisualBox(parent, "Leg_FrontLeft", new Vector3(-0.55f, 0.355f, 0.25f), new Vector3(0.05f, 0.71f, 0.05f), mats.WoodDark);
            CreateVisualBox(parent, "Leg_BackLeft", new Vector3(-0.55f, 0.355f, -0.25f), new Vector3(0.05f, 0.71f, 0.05f), mats.WoodDark);
            CreateVisualBox(parent, "BackPanel", new Vector3(-0.18f, 0.48f, -0.26f), new Vector3(0.74f, 0.42f, 0.03f), mats.WoodWarm);
            CreateVisualBox(parent, "DrawerCabinet", new Vector3(0.38f, 0.355f, -0.01f), new Vector3(0.40f, 0.71f, 0.54f), mats.WoodWarm);
            CreateVisualBox(parent, "Drawer_Top", new Vector3(0.38f, 0.58f, 0.27f), new Vector3(0.36f, 0.18f, 0.02f), mats.WoodDark);
            CreateVisualBox(parent, "Drawer_Mid", new Vector3(0.38f, 0.37f, 0.27f), new Vector3(0.36f, 0.18f, 0.02f), mats.WoodDark);
            CreateVisualBox(parent, "Drawer_Bot", new Vector3(0.38f, 0.16f, 0.27f), new Vector3(0.36f, 0.18f, 0.02f), mats.WoodDark);
            CreateVisualBox(parent, "Handle_Top", new Vector3(0.38f, 0.58f, 0.29f), new Vector3(0.11f, 0.02f, 0.015f), mats.Metal);
            CreateVisualBox(parent, "Handle_Mid", new Vector3(0.38f, 0.37f, 0.29f), new Vector3(0.11f, 0.02f, 0.015f), mats.Metal);
            CreateVisualBox(parent, "Handle_Bot", new Vector3(0.38f, 0.16f, 0.29f), new Vector3(0.11f, 0.02f, 0.015f), mats.Metal);
        }

        private static void BuildStudyChairVisual(Transform parent, FurnitureMaterialSet mats)
        {
            // Dimensi total: Lebar 0.50 m (X), Tinggi 0.90 m (Y), Kedalaman 0.50 m (Z)
            CreateVisualBox(parent, "Leg_FL", new Vector3(-0.20f, 0.22f, 0.20f), new Vector3(0.045f, 0.44f, 0.045f), mats.WoodDark);
            CreateVisualBox(parent, "Leg_FR", new Vector3(0.20f, 0.22f, 0.20f), new Vector3(0.045f, 0.44f, 0.045f), mats.WoodDark);
            CreateVisualBox(parent, "Leg_BL", new Vector3(-0.20f, 0.22f, -0.20f), new Vector3(0.045f, 0.44f, 0.045f), mats.WoodDark);
            CreateVisualBox(parent, "Leg_BR", new Vector3(0.20f, 0.22f, -0.20f), new Vector3(0.045f, 0.44f, 0.045f), mats.WoodDark);
            CreateVisualBox(parent, "SeatCushion", new Vector3(0f, 0.47f, 0f), new Vector3(0.48f, 0.06f, 0.48f), mats.Fabric);
            CreateVisualBox(parent, "BackPost_L", new Vector3(-0.20f, 0.70f, -0.21f), new Vector3(0.04f, 0.40f, 0.04f), mats.WoodDark);
            CreateVisualBox(parent, "BackPost_R", new Vector3(0.20f, 0.70f, -0.21f), new Vector3(0.04f, 0.40f, 0.04f), mats.WoodDark);
            CreateVisualBox(parent, "BackrestCushion", new Vector3(0f, 0.73f, -0.20f), new Vector3(0.46f, 0.32f, 0.06f), mats.Fabric);
        }

        private static void BuildNightstandVisual(Transform parent, FurnitureMaterialSet mats)
        {
            // Dimensi total: Lebar 0.45 m (X), Tinggi 0.55 m (Y), Kedalaman 0.45 m (Z)
            CreateVisualBox(parent, "Body", new Vector3(0f, 0.295f, -0.015f), new Vector3(0.45f, 0.51f, 0.42f), mats.WoodWarm);
            CreateVisualBox(parent, "Foot_FL", new Vector3(-0.19f, 0.02f, 0.16f), new Vector3(0.04f, 0.04f, 0.04f), mats.WoodDark);
            CreateVisualBox(parent, "Foot_FR", new Vector3(0.19f, 0.02f, 0.16f), new Vector3(0.04f, 0.04f, 0.04f), mats.WoodDark);
            CreateVisualBox(parent, "Foot_BL", new Vector3(-0.19f, 0.02f, -0.18f), new Vector3(0.04f, 0.04f, 0.04f), mats.WoodDark);
            CreateVisualBox(parent, "Foot_BR", new Vector3(0.19f, 0.02f, -0.18f), new Vector3(0.04f, 0.04f, 0.04f), mats.WoodDark);
            CreateVisualBox(parent, "Drawer_Top", new Vector3(0f, 0.40f, 0.205f), new Vector3(0.40f, 0.19f, 0.02f), mats.WoodDark);
            CreateVisualBox(parent, "Drawer_Bot", new Vector3(0f, 0.18f, 0.205f), new Vector3(0.40f, 0.19f, 0.02f), mats.WoodDark);
            CreateVisualBox(parent, "Handle_Top", new Vector3(0f, 0.40f, 0.22f), new Vector3(0.10f, 0.02f, 0.01f), mats.Metal);
            CreateVisualBox(parent, "Handle_Bot", new Vector3(0f, 0.18f, 0.22f), new Vector3(0.10f, 0.02f, 0.01f), mats.Metal);
        }

        private static void BuildBookshelfVisual(Transform parent, FurnitureMaterialSet mats)
        {
            // Dimensi total: Lebar 0.80 m (X), Tinggi 1.60 m (Y), Kedalaman 0.35 m (Z)
            CreateVisualBox(parent, "Side_Left", new Vector3(-0.385f, 0.80f, 0f), new Vector3(0.03f, 1.60f, 0.35f), mats.WoodWarm);
            CreateVisualBox(parent, "Side_Right", new Vector3(0.385f, 0.80f, 0f), new Vector3(0.03f, 1.60f, 0.35f), mats.WoodWarm);
            CreateVisualBox(parent, "BackPanel", new Vector3(0f, 0.80f, -0.16f), new Vector3(0.74f, 1.60f, 0.02f), mats.WoodDark);

            float[] shelfHeights = { 0.04f, 0.42f, 0.80f, 1.18f, 1.585f };
            for (int i = 0; i < shelfHeights.Length; i++)
            {
                CreateVisualBox(
                    parent,
                    $"Shelf_{i + 1}",
                    new Vector3(0f, shelfHeights[i], 0.01f),
                    new Vector3(0.74f, 0.03f, 0.33f),
                    mats.WoodWarm
                );
            }
        }

        private static FurnitureCatalog GenerateFurnitureDataAndCatalog(Dictionary<string, GameObject> prefabs)
        {
            List<FurnitureData> createdItems = new List<FurnitureData>();

            for (int i = 0; i < DefaultSpecs.Length; i++)
            {
                FurnitureSpec spec = DefaultSpecs[i];
                string dataPath = $"{CatalogDataFolder}/{spec.AssetFileName}.asset";

                FurnitureData data = AssetDatabase.LoadAssetAtPath<FurnitureData>(dataPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<FurnitureData>();
                    AssetDatabase.CreateAsset(data, dataPath);
                }

                prefabs.TryGetValue(spec.Id, out GameObject prefabAsset);

                SerializedObject so = new SerializedObject(data);
                so.FindProperty("id").stringValue = spec.Id;
                so.FindProperty("displayName").stringValue = spec.DisplayName;
                so.FindProperty("category").stringValue = spec.Category;
                so.FindProperty("sizeLabel").stringValue = spec.SizeLabel;
                so.FindProperty("description").stringValue = spec.Description;
                so.FindProperty("accentColor").colorValue = spec.AccentColor;
                so.FindProperty("prefab").objectReferenceValue = prefabAsset;
                so.FindProperty("boundsSize").vector3Value = spec.BoundsSize;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);

                // Tautkan balik PlacedFurniture pada prefab agar langsung mengenali FurnitureData-nya.
                if (prefabAsset != null)
                {
                    string prefabPath = AssetDatabase.GetAssetPath(prefabAsset);
                    if (!string.IsNullOrEmpty(prefabPath))
                    {
                        GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
                        PlacedFurniture pf = prefabContents.GetComponent<PlacedFurniture>();
                        if (pf != null)
                        {
                            SerializedObject pfSo = new SerializedObject(pf);
                            pfSo.FindProperty("furnitureData").objectReferenceValue = data;
                            pfSo.ApplyModifiedPropertiesWithoutUndo();
                            pf.SyncColliderFromData();
                        }

                        PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
                        PrefabUtility.UnloadPrefabContents(prefabContents);
                    }
                }

                createdItems.Add(data);
            }

            FurnitureCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
                AssetDatabase.CreateAsset(catalog, FurnitureCatalogAssetPath);
            }

            SerializedObject catalogSo = new SerializedObject(catalog);
            SerializedProperty itemsProp = catalogSo.FindProperty("items");
            itemsProp.arraySize = createdItems.Count;
            for (int i = 0; i < createdItems.Count; i++)
            {
                itemsProp.GetArrayElementAtIndex(i).objectReferenceValue = createdItems[i];
            }
            catalogSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);

            return catalog;
        }

        private static CatalogItemSlot BuildCatalogItemSlotPrefab()
        {
            Font uiFont = GetDefaultUIFont();
            int worldUILayer = ResolveLayerIndex("WorldUI");

            GameObject root = CreateUIElement("CatalogItemSlot", null, new Vector2(460f, 118f), Vector2.zero);
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.13f, 0.16f, 0.22f, 0.96f);
            bg.raycastTarget = false;

            // Strip aksen warna di sisi kiri kartu
            GameObject stripObj = CreateUIElement("AccentStrip", root.transform, new Vector2(10f, 118f), new Vector2(-225f, 0f));
            Image stripImg = stripObj.AddComponent<Image>();
            stripImg.color = new Color(0.84f, 0.45f, 0.18f, 1f);
            stripImg.raycastTarget = false;

            Text nameText = CreateUIText(
                "NameText",
                root.transform,
                uiFont,
                "Kasur Single",
                25,
                FontStyle.Bold,
                Color.white,
                new Vector2(264f, 32f),
                new Vector2(-72f, 30f),
                TextAnchor.MiddleLeft
            );

            Text sizeText = CreateUIText(
                "SizeText",
                root.transform,
                uiFont,
                "2.00 × 1.00 × 0.55 m",
                18,
                FontStyle.Normal,
                new Color(0.75f, 0.81f, 0.89f, 1f),
                new Vector2(264f, 24f),
                new Vector2(-72f, -1f),
                TextAnchor.MiddleLeft
            );

            Text ownedText = CreateUIText(
                "OwnedBadgeText",
                root.transform,
                uiFont,
                "Belum di Inventory",
                17,
                FontStyle.Bold,
                new Color(0.62f, 0.68f, 0.77f, 1f),
                new Vector2(264f, 24f),
                new Vector2(-72f, -31f),
                TextAnchor.MiddleLeft
            );

            WorldUIButton addBtn = CreateSimpleWorldButton(
                root.transform,
                uiFont,
                "Btn_Add",
                new Vector2(145f, 0f),
                new Vector2(142f, 58f),
                "+ TAMBAH",
                21,
                new Color(0.16f, 0.42f, 0.28f, 0.98f),
                new Color(0.22f, 0.64f, 0.39f, 1f),
                "[Klik Kiri] Tambahkan ke Inventory"
            );

            CatalogItemSlot slot = root.AddComponent<CatalogItemSlot>();
            SerializedObject so = new SerializedObject(slot);
            so.FindProperty("accentStrip").objectReferenceValue = stripImg;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("sizeText").objectReferenceValue = sizeText;
            so.FindProperty("ownedBadgeText").objectReferenceValue = ownedText;
            so.FindProperty("addButton").objectReferenceValue = addBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(root, worldUILayer);
            addBtn.SyncColliderToRect();

            string prefabPath = $"{UIPrefabFolder}/CatalogItemSlot.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return saved.GetComponent<CatalogItemSlot>();
        }

        private static InventoryItemSlot BuildInventoryItemSlotPrefab()
        {
            Font uiFont = GetDefaultUIFont();
            int worldUILayer = ResolveLayerIndex("WorldUI");

            GameObject root = CreateUIElement("InventoryItemSlot", null, new Vector2(460f, 118f), Vector2.zero);
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.13f, 0.16f, 0.22f, 0.96f);
            bg.raycastTarget = false;

            GameObject stripObj = CreateUIElement("AccentStrip", root.transform, new Vector2(10f, 118f), new Vector2(-225f, 0f));
            Image stripImg = stripObj.AddComponent<Image>();
            stripImg.color = new Color(0.84f, 0.45f, 0.18f, 1f);
            stripImg.raycastTarget = false;

            Text nameText = CreateUIText(
                "NameText",
                root.transform,
                uiFont,
                "Kasur Single",
                24,
                FontStyle.Bold,
                Color.white,
                new Vector2(316f, 30f),
                new Vector2(-46f, 34f),
                TextAnchor.MiddleLeft
            );

            Text sizeText = CreateUIText(
                "SizeText",
                root.transform,
                uiFont,
                "2.00 × 1.00 × 0.55 m",
                18,
                FontStyle.Normal,
                new Color(0.75f, 0.81f, 0.89f, 1f),
                new Vector2(316f, 24f),
                new Vector2(-46f, 6f),
                TextAnchor.MiddleLeft
            );

            // Badge jumlah (mis. ×2) di pojok kanan atas kartu
            GameObject qtyBadge = CreateUIElement("QuantityBadge", root.transform, new Vector2(78f, 36f), new Vector2(173f, 28f));
            Image qtyBg = qtyBadge.AddComponent<Image>();
            qtyBg.color = new Color(0.20f, 0.25f, 0.34f, 1f);
            qtyBg.raycastTarget = false;

            Text qtyText = CreateUIText(
                "QuantityText",
                qtyBadge.transform,
                uiFont,
                "×1",
                22,
                FontStyle.Bold,
                new Color(1f, 0.84f, 0.42f, 1f),
                new Vector2(72f, 30f),
                Vector2.zero,
                TextAnchor.MiddleCenter
            );

            // Dua tombol besar & terpisah jelas di baris bawah kartu
            WorldUIButton placeBtn = CreateSimpleWorldButton(
                root.transform,
                uiFont,
                "Btn_Place",
                new Vector2(-107f, -30f),
                new Vector2(194f, 42f),
                "TARUH",
                20,
                new Color(0.78f, 0.39f, 0.14f, 0.98f),
                new Color(0.94f, 0.52f, 0.20f, 1f),
                "[Klik Kiri] Pilih barang untuk ditaruh"
            );

            WorldUIButton removeBtn = CreateSimpleWorldButton(
                root.transform,
                uiFont,
                "Btn_Remove",
                new Vector2(115f, -30f),
                new Vector2(194f, 42f),
                "HAPUS",
                20,
                new Color(0.36f, 0.16f, 0.18f, 0.98f),
                new Color(0.76f, 0.22f, 0.22f, 1f),
                "[Klik Kiri] Hapus 1 barang dari Inventory"
            );

            InventoryItemSlot slot = root.AddComponent<InventoryItemSlot>();
            SerializedObject so = new SerializedObject(slot);
            so.FindProperty("accentStrip").objectReferenceValue = stripImg;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("quantityText").objectReferenceValue = qtyText;
            so.FindProperty("sizeText").objectReferenceValue = sizeText;
            so.FindProperty("placeButton").objectReferenceValue = placeBtn;
            so.FindProperty("removeButton").objectReferenceValue = removeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(root, worldUILayer);
            placeBtn.SyncColliderToRect();
            removeBtn.SyncColliderToRect();

            string prefabPath = $"{UIPrefabFolder}/InventoryItemSlot.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            return saved.GetComponent<InventoryItemSlot>();
        }

        private static void SetupMainSceneForStage3(
            FurnitureCatalog catalog,
            CatalogItemSlot catalogSlotPrefab,
            InventoryItemSlot inventorySlotPrefab)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            // 1. Pasang InventoryManager pada Managers
            GameObject managersObj = GameObject.Find("Managers");
            if (managersObj == null)
            {
                managersObj = new GameObject("Managers");
            }

            if (managersObj.GetComponent<InventoryManager>() == null)
            {
                managersObj.AddComponent<InventoryManager>();
            }

            // 2. Bangun ulang wadah WorldMenus (CatalogCanvas & InventoryCanvas)
            GameObject existingWorldMenus = GameObject.Find("WorldMenus");
            if (existingWorldMenus != null)
            {
                Object.DestroyImmediate(existingWorldMenus);
            }

            GameObject worldMenusObj = new GameObject("WorldMenus");
            worldMenusObj.transform.position = Vector3.zero;
            worldMenusObj.transform.rotation = Quaternion.identity;

            WorldSpaceMenuController menuController = worldMenusObj.AddComponent<WorldSpaceMenuController>();

            int worldUILayer = ResolveLayerIndex("WorldUI");
            int wallLayer = ResolveLayerIndex("Wall");

            GameObject catalogCanvasObj = BuildCatalogCanvas(worldMenusObj.transform, catalog, catalogSlotPrefab, worldUILayer);
            GameObject inventoryCanvasObj = BuildInventoryCanvas(worldMenusObj.transform, inventorySlotPrefab, worldUILayer);

            // Awalnya kedua panel disembunyikan hingga pemain menekan B/C atau Tab/I di dalam kamar.
            catalogCanvasObj.SetActive(false);
            inventoryCanvasObj.SetActive(false);

            Transform playerCamTransform = null;
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                Camera cam = playerObj.GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    playerCamTransform = cam.transform;
                }
            }

            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("catalogPanel").objectReferenceValue = catalogCanvasObj;
            menuSo.FindProperty("inventoryPanel").objectReferenceValue = inventoryCanvasObj;
            menuSo.FindProperty("playerCamera").objectReferenceValue = playerCamTransform;
            menuSo.FindProperty("menuDistance").floatValue = 1.32f;
            menuSo.FindProperty("minMenuDistance").floatValue = 0.72f;
            menuSo.FindProperty("wallClearance").floatValue = 0.16f;
            menuSo.FindProperty("verticalOffset").floatValue = -0.04f;
            menuSo.FindProperty("useOverlayCameraRendering").boolValue = true;
            menuSo.FindProperty("wallObstructionMask").intValue = wallLayer >= 0 ? (1 << wallLayer) : 0;
            menuSo.FindProperty("inventoryToggleKey").intValue = (int)KeyCode.E;
            menuSo.FindProperty("closeMenuKey").intValue = (int)KeyCode.Escape;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. Siapkan URP Overlay Camera (WorldUICamera) agar menu 3D tidak pernah terpotong dinding
            SetupWorldUIOverlayCamera();

            // 4. Pastikan tombol ganti kamar di RoomManager diset ke Q
            UpdateMainSceneKeybindsAndMenuSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Menyiapkan URP Camera Stacking:
        /// - Main Camera (Base) merender seluruh ruangan 3D KECUALI layer WorldUI.
        /// - WorldUICamera (Overlay) merender KHUSUS layer WorldUI di atas ruangan sehingga
        ///   menu 3D melayang tetap memiliki perspektif 3D namun tidak pernah tertelan dinding.
        /// </summary>
        private static void SetupWorldUIOverlayCamera()
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                Debug.LogWarning("[Stage3SetupTool] Objek 'Player' tidak ditemukan untuk setup WorldUICamera.");
                return;
            }

            Camera mainCam = null;
            Camera[] childCameras = playerObj.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < childCameras.Length; i++)
            {
                if (childCameras[i].name == "Main Camera" || childCameras[i].CompareTag("MainCamera"))
                {
                    mainCam = childCameras[i];
                    break;
                }
            }

            if (mainCam == null)
            {
                Debug.LogWarning("[Stage3SetupTool] Main Camera tidak ditemukan di dalam Player.");
                return;
            }

            int worldUILayer = ResolveLayerIndex("WorldUI");
            int worldUIMask = 1 << worldUILayer;

            // Main Camera merender semua layer KECUALI WorldUI.
            mainCam.cullingMask &= ~worldUIMask;

            // Cari atau buat child WorldUICamera tepat di posisi & rotasi yang sama dengan Main Camera.
            Transform existingOverlay = mainCam.transform.Find("WorldUICamera");
            GameObject overlayObj = existingOverlay != null
                ? existingOverlay.gameObject
                : new GameObject("WorldUICamera");

            overlayObj.transform.SetParent(mainCam.transform, false);
            overlayObj.transform.localPosition = Vector3.zero;
            overlayObj.transform.localRotation = Quaternion.identity;
            overlayObj.transform.localScale = Vector3.one;

            Camera overlayCam = overlayObj.GetComponent<Camera>();
            if (overlayCam == null)
            {
                overlayCam = overlayObj.AddComponent<Camera>();
            }

            overlayCam.fieldOfView = mainCam.fieldOfView;
            overlayCam.nearClipPlane = 0.05f;
            overlayCam.farClipPlane = 15f;
            overlayCam.cullingMask = worldUIMask;
            overlayCam.allowHDR = mainCam.allowHDR;
            overlayCam.allowMSAA = mainCam.allowMSAA;

            // Pastikan tidak ada AudioListener ganda pada WorldUICamera.
            AudioListener extraListener = overlayObj.GetComponent<AudioListener>();
            if (extraListener != null)
            {
                Object.DestroyImmediate(extraListener);
            }

            // Konfigurasi URP Camera Stacking (Base -> Overlay).
            UniversalAdditionalCameraData mainCamData = mainCam.GetUniversalAdditionalCameraData();
            mainCamData.renderType = CameraRenderType.Base;

            UniversalAdditionalCameraData overlayCamData = overlayCam.GetUniversalAdditionalCameraData();
            overlayCamData.renderType = CameraRenderType.Overlay;
            overlayCamData.renderShadows = false;
            overlayCamData.renderPostProcessing = false;

            // Bersihkan entri null jika ada, lalu tambahkan WorldUICamera ke Stack jika belum terdaftar.
            mainCamData.cameraStack.RemoveAll(c => c == null);
            if (!mainCamData.cameraStack.Contains(overlayCam))
            {
                mainCamData.cameraStack.Add(overlayCam);
            }

            EditorUtility.SetDirty(mainCam);
            EditorUtility.SetDirty(mainCamData);
            EditorUtility.SetDirty(overlayCam);
            EditorUtility.SetDirty(overlayCamData);
        }

        /// <summary>
        /// Memperbarui pengaturan keybind pada RoomManager (Q) dan WorldSpaceMenuController (E + Overlay) di scene aktif.
        /// </summary>
        private static void UpdateMainSceneKeybindsAndMenuSettings()
        {
            RoomManager roomManager = Object.FindObjectOfType<RoomManager>();
            if (roomManager != null)
            {
                SerializedObject roomSo = new SerializedObject(roomManager);
                SerializedProperty returnKeyProp = roomSo.FindProperty("returnToLobbyKey");
                if (returnKeyProp != null)
                {
                    returnKeyProp.intValue = (int)KeyCode.Q;
                    roomSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(roomManager);
                }
            }

            WorldSpaceMenuController menuController = Object.FindObjectOfType<WorldSpaceMenuController>();
            if (menuController != null)
            {
                SerializedObject menuSo = new SerializedObject(menuController);
                SerializedProperty overlayProp = menuSo.FindProperty("useOverlayCameraRendering");
                if (overlayProp != null)
                {
                    overlayProp.boolValue = true;
                }

                SerializedProperty invKeyProp = menuSo.FindProperty("inventoryToggleKey");
                if (invKeyProp != null)
                {
                    invKeyProp.intValue = (int)KeyCode.E;
                }

                SerializedProperty distProp = menuSo.FindProperty("menuDistance");
                if (distProp != null)
                {
                    distProp.floatValue = 1.32f;
                }

                menuSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menuController);
            }
        }

        /// <summary>
        /// Memperbaiki bayangan pada 3 prefab kamar (Room_3x3, Room_3x4, Room_4x4):
        /// - Plafon (Ceiling) melempar bayangan agar sinar matahari tidak menembus atap dan membuat garis diagonal.
        /// - Lampu plafon (CeilingLamp) tidak melempar kotak bayangan melayang di dinding.
        /// - Lampu ruangan (RoomLight) sedikit diterangkan agar kamar terang merata & nyaman.
        /// </summary>
        private static void FixRoomPrefabsShadowLighting()
        {
            string[] roomPaths =
            {
                "Assets/Project/Prefabs/Rooms/Room_3x3.prefab",
                "Assets/Project/Prefabs/Rooms/Room_3x4.prefab",
                "Assets/Project/Prefabs/Rooms/Room_4x4.prefab"
            };

            foreach (string path in roomPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    continue;
                }

                GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
                if (prefabRoot == null)
                {
                    continue;
                }

                Transform ceiling = prefabRoot.transform.Find("Ceiling");
                if (ceiling != null)
                {
                    Renderer r = ceiling.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.shadowCastingMode = ShadowCastingMode.On;
                    }
                }

                Transform lamp = prefabRoot.transform.Find("CeilingLamp");
                if (lamp != null)
                {
                    Renderer r = lamp.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }

                Transform roomLightTransform = prefabRoot.transform.Find("RoomLight");
                if (roomLightTransform != null)
                {
                    Light light = roomLightTransform.GetComponent<Light>();
                    if (light != null)
                    {
                        light.intensity = 4.8f;
                        light.range = Mathf.Max(light.range, 8.5f);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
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

            // Header kiri
            CreateUIText(
                "TitleText",
                panelObj.transform,
                uiFont,
                "KATALOG FURNITUR",
                40,
                FontStyle.Bold,
                Color.white,
                new Vector2(460f, 52f),
                new Vector2(-250f, 280f),
                TextAnchor.MiddleLeft
            );

            // Tombol pindah ke Inventory & Tutup di header kanan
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
                "[Klik Kiri] Tutup Katalog"
            );

            // Garis pemisah atas
            GameObject topDivider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, 236f));
            topDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            // Area Grid 2 kolom x hingga 4 baris (muat sampai 8 furnitur dengan rapi)
            GameObject gridObj = CreateUIElement("ItemsGrid", panelObj.transform, new Vector2(944f, 512f), new Vector2(0f, -28f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(460f, 118f);
            grid.spacing = new Vector2(24f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;

            // Garis pemisah bawah & status bar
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

            // Header kiri
            CreateUIText(
                "TitleText",
                panelObj.transform,
                uiFont,
                "INVENTORY",
                40,
                FontStyle.Bold,
                Color.white,
                new Vector2(280f, 52f),
                new Vector2(-340f, 280f),
                TextAnchor.MiddleLeft
            );

            Text countText = CreateUIText(
                "HeaderCountText",
                panelObj.transform,
                uiFont,
                "Total: 0 barang",
                22,
                FontStyle.Normal,
                new Color(0.75f, 0.82f, 0.90f, 1f),
                new Vector2(220f, 38f),
                new Vector2(-95f, 278f),
                TextAnchor.MiddleLeft
            );

            // Tombol pindah ke Katalog & Tutup di header kanan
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
                "[Klik Kiri] Buka Menu Katalog"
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
                "[Klik Kiri] Tutup Inventory"
            );

            GameObject topDivider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(960f, 2f), new Vector2(0f, 236f));
            topDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            // Wadah EmptyState saat Inventory masih kosong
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
                "[Klik Kiri] Buka Katalog Furnitur"
            );

            // Area Grid 2 kolom x hingga 4 baris untuk kartu barang dimiliki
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
            string hoverHint)
        {
            return CreateSimpleWorldButton(
                parent,
                font,
                name,
                anchoredPos,
                size,
                label,
                fontSize,
                normalColor,
                hoverColor,
                hoverHint,
                out _
            );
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

            labelText = CreateUIText(
                "Label",
                btnObj.transform,
                font,
                label,
                fontSize,
                FontStyle.Bold,
                Color.white,
                size - new Vector2(16f, 8f),
                Vector2.zero,
                TextAnchor.MiddleCenter
            );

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

        private static GameObject CreateVisualBox(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = localScale;

            Renderer renderer = cube.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            // Hapus collider bawaan primitif karena BoxCollider presisi sudah terpasang di root prefab.
            Collider col = cube.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            return cube;
        }

        private static GameObject CreateUIElement(string name, Transform parent, Vector2 size, Vector2 anchoredPos)
        {
            GameObject obj = new GameObject(name);
            if (parent != null)
            {
                obj.transform.SetParent(parent, false);
            }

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

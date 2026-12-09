using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Rofurly.Placement;
using Rofurly.Player;
using Rofurly.Room;
using Rofurly.UI;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor untuk Tahap 5 Rofurly (Edit Furnitur Terpasang, Menu Pause 3D, Reset Ruangan & Exit):
    /// 1. Membangun panel 3D melayang PauseCanvas di dalam WorldMenus pada MainScene.unity.
    /// 2. Menyambungkan seluruh referensi & LayerMask pada WorldSpaceMenuController, ReticleInteractor, dan RoomManager.
    /// 3. Menyediakan alat verifikasi otomatis (Checklist ✅/❌) untuk memastikan Tahap 5 siap diuji di Play Mode.
    /// </summary>
    public static class Stage5SetupTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";

        [MenuItem("Rofurly/Tahap 5/1. Auto-Setup Tahap 5 (Pause Menu, Edit Furnitur & Keybinds)", false, 80)]
        public static void RunStep1AutoSetupStage5()
        {
            Scene scene = EnsureMainSceneOpen();
            if (!scene.IsValid())
            {
                EditorUtility.DisplayDialog("Tahap 5 — Auto-Setup", "File MainScene.unity tidak ditemukan!", "OK");
                return;
            }

            int worldUILayer = ResolveLayerIndex("WorldUI");
            int furnitureLayer = ResolveLayerIndex("Furniture");
            int wallLayer = ResolveLayerIndex("Wall");

            // 1. Cari atau buat objek WorldMenus beserta WorldSpaceMenuController.
            GameObject worldMenusObj = GameObject.Find("WorldMenus");
            if (worldMenusObj == null)
            {
                worldMenusObj = new GameObject("WorldMenus");
            }

            WorldSpaceMenuController menuController = worldMenusObj.GetComponent<WorldSpaceMenuController>();
            if (menuController == null)
            {
                menuController = worldMenusObj.AddComponent<WorldSpaceMenuController>();
            }

            // 2. Hapus PauseCanvas lama jika ada, lalu bangun ulang agar selalu rapi dan konsisten.
            Transform existingPause = worldMenusObj.transform.Find("PauseCanvas");
            if (existingPause != null)
            {
                Object.DestroyImmediate(existingPause.gameObject);
            }

            GameObject pauseCanvasObj = BuildPauseCanvas(worldMenusObj.transform, worldUILayer);
            pauseCanvasObj.SetActive(false);

            // 3. Sambungkan PauseCanvas dan keybind Pause (Esc / Q) pada WorldSpaceMenuController.
            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("pausePanel").objectReferenceValue = pauseCanvasObj;
            menuSo.FindProperty("inventoryToggleKey").intValue = (int)KeyCode.E;
            menuSo.FindProperty("pauseKey").intValue = (int)KeyCode.Escape;
            menuSo.FindProperty("alternatePauseKey").intValue = (int)KeyCode.Q;
            menuSo.FindProperty("useOverlayCameraRendering").boolValue = true;
            menuSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menuController);

            // 4. Sambungkan LayerMask Furniture & Wall, HUDHintUI, serta PlacementController pada ReticleInteractor.
            PlacementController placementController = Object.FindObjectOfType<PlacementController>();
            ReticleInteractor reticle = Object.FindObjectOfType<ReticleInteractor>();
            if (reticle != null)
            {
                HUDHintUI hudHintUI = Object.FindObjectOfType<HUDHintUI>();

                SerializedObject reticleSo = new SerializedObject(reticle);
                if (worldUILayer >= 0)
                {
                    reticleSo.FindProperty("worldUILayerMask").intValue = 1 << worldUILayer;
                }
                if (furnitureLayer >= 0)
                {
                    reticleSo.FindProperty("furnitureLayerMask").intValue = 1 << furnitureLayer;
                }
                if (wallLayer >= 0)
                {
                    reticleSo.FindProperty("wallLayerMask").intValue = 1 << wallLayer;
                }

                reticleSo.FindProperty("furnitureInteractDistance").floatValue = 5.0f;

                if (hudHintUI != null)
                {
                    reticleSo.FindProperty("hudHintUI").objectReferenceValue = hudHintUI;
                }
                if (placementController != null)
                {
                    reticleSo.FindProperty("placementController").objectReferenceValue = placementController;
                }

                reticleSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(reticle);
            }
            else
            {
                Debug.LogWarning("[Stage5SetupTool] ReticleInteractor tidak ditemukan di MainScene.unity!");
            }

            // 5. Pastikan tombol edit di PlacementController (mode Ghost Preview) terpasang: R Putar, E Simpan ke Inventory.
            if (placementController != null)
            {
                SerializedObject placeSo = new SerializedObject(placementController);
                placeSo.FindProperty("rotateKey").intValue = (int)KeyCode.R;
                placeSo.FindProperty("returnToInventoryKey").intValue = (int)KeyCode.E;
                placeSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(placementController);
            }

            // 6. Nonaktifkan pintasan Q pada RoomManager agar Q di Explore khusus membuka Menu Pause.
            RoomManager roomManager = Object.FindObjectOfType<RoomManager>();
            if (roomManager != null)
            {
                SerializedObject roomSo = new SerializedObject(roomManager);
                SerializedProperty returnKeyProp = roomSo.FindProperty("returnToLobbyKey");
                if (returnKeyProp != null)
                {
                    returnKeyProp.intValue = (int)KeyCode.None;
                    roomSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(roomManager);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Rofurly] Auto-Setup Tahap 5 selesai! PauseCanvas (3 tombol, toggle Q/Esc) dan Edit Furnitur via Klik Kiri (R/E/Klik Kanan) tersimpan di MainScene.unity.");
            EditorUtility.DisplayDialog(
                "Tahap 5 — Auto-Setup Selesai!",
                "Seluruh komponen Tahap 5 berhasil disiapkan dan disimpan ke MainScene.unity:\n\n" +
                "1. PauseCanvas (Menu 3D Melayang — buka/tutup toggle dengan [Q] atau [Esc] saat Explore):\n" +
                "   • RESET RUANGAN  |  GANTI RUANGAN  |  KELUAR APLIKASI\n\n" +
                "2. Edit Furnitur Terpasang (Klik Kiri pada furnitur → masuk Ghost Preview):\n" +
                "   • [R] Putar 90°  |  [Klik Kiri] Taruh di posisi baru\n" +
                "   • [Klik Kanan] Batal (kembali ke posisi semula)\n" +
                "   • [E] Kembalikan ke Inventory (untuk hapus permanen, hapus dari Inventory)\n\n" +
                "3. Saat membawa barang BARU dari Inventory (Ghost Preview):\n" +
                "   • [R] Putar 90°  |  [Klik Kiri] Taruh  |  [Klik Kanan] Batal\n" +
                "   • Menu Inventory [E] & Pause [Q] otomatis terkunci selama membawa Ghost Preview.\n\n" +
                "Sekarang tekan Play (▶) untuk menguji!",
                "Siap!"
            );
        }

        [MenuItem("Rofurly/Tahap 5/2. Cek Hasil Setup Tahap 5 (Verifikasi)", false, 81)]
        public static void RunStep2VerifyStage5()
        {
            Scene scene = EnsureMainSceneOpen();
            if (!scene.IsValid())
            {
                EditorUtility.DisplayDialog("Tahap 5 — Verifikasi", "File MainScene.unity tidak ditemukan!", "OK");
                return;
            }

            StringBuilder report = new StringBuilder();
            bool allPassed = true;

            int worldUILayer = ResolveLayerIndex("WorldUI");
            int furnitureLayer = ResolveLayerIndex("Furniture");
            int wallLayer = ResolveLayerIndex("Wall");

            // 1. Cek WorldSpaceMenuController & PauseCanvas
            WorldSpaceMenuController menuController = Object.FindObjectOfType<WorldSpaceMenuController>();
            if (menuController == null)
            {
                allPassed = false;
                report.AppendLine("❌ WorldSpaceMenuController tidak ditemukan di scene.");
            }
            else
            {
                SerializedObject menuSo = new SerializedObject(menuController);
                GameObject pausePanel = menuSo.FindProperty("pausePanel").objectReferenceValue as GameObject;
                KeyCode pauseKey = (KeyCode)menuSo.FindProperty("pauseKey").intValue;
                KeyCode altPauseKey = (KeyCode)menuSo.FindProperty("alternatePauseKey").intValue;

                if (pausePanel == null)
                {
                    allPassed = false;
                    report.AppendLine("❌ Pause Panel belum terpasang di WorldSpaceMenuController.");
                }
                else
                {
                    PauseMenuUI pauseUI = pausePanel.GetComponent<PauseMenuUI>();
                    bool onWorldUILayer = worldUILayer >= 0 && pausePanel.layer == worldUILayer;
                    if (pauseUI != null && onWorldUILayer)
                    {
                        SerializedObject pauseSo = new SerializedObject(pauseUI);
                        bool buttonsOk =
                            pauseSo.FindProperty("buttonResetRoom").objectReferenceValue != null &&
                            pauseSo.FindProperty("buttonChangeRoom").objectReferenceValue != null &&
                            pauseSo.FindProperty("buttonExit").objectReferenceValue != null;

                        if (buttonsOk)
                        {
                            report.AppendLine("✅ PauseCanvas + PauseMenuUI + 3 tombol (Reset Ruangan, Ganti Ruangan, Keluar) lengkap di layer WorldUI.");
                        }
                        else
                        {
                            allPassed = false;
                            report.AppendLine("❌ Ada tombol di PauseMenuUI yang belum tersambung.");
                        }
                    }
                    else
                    {
                        allPassed = false;
                        report.AppendLine("❌ PauseCanvas belum memiliki PauseMenuUI atau belum berada di layer WorldUI.");
                    }
                }

                if (pauseKey == KeyCode.Escape && altPauseKey == KeyCode.Q)
                {
                    report.AppendLine("✅ Tombol Pause sudah dikonfigurasi (Q dan Esc).");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine($"❌ Tombol Pause belum sesuai (saat ini: {altPauseKey} / {pauseKey}, seharusnya: Q / Escape).");
                }
            }

            // 2. Cek ReticleInteractor
            ReticleInteractor reticle = Object.FindObjectOfType<ReticleInteractor>();
            if (reticle == null)
            {
                allPassed = false;
                report.AppendLine("❌ ReticleInteractor tidak ditemukan pada Main Camera.");
            }
            else
            {
                SerializedObject rSo = new SerializedObject(reticle);
                int furnMask = rSo.FindProperty("furnitureLayerMask").intValue;
                int wallMask = rSo.FindProperty("wallLayerMask").intValue;
                HUDHintUI hud = rSo.FindProperty("hudHintUI").objectReferenceValue as HUDHintUI;
                PlacementController placement = rSo.FindProperty("placementController").objectReferenceValue as PlacementController;

                bool furnMaskOk = furnitureLayer >= 0 && (furnMask & (1 << furnitureLayer)) != 0;
                bool wallMaskOk = wallLayer >= 0 && (wallMask & (1 << wallLayer)) != 0;

                if (furnMaskOk && wallMaskOk)
                {
                    report.AppendLine("✅ ReticleInteractor sudah terhubung ke layer Furniture & Wall.");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine("❌ Furniture Layer Mask atau Wall Layer Mask pada ReticleInteractor belum diatur.");
                }

                if (hud != null && placement != null)
                {
                    report.AppendLine("✅ ReticleInteractor terhubung ke HUDHintUI dan PlacementController.");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine("❌ Referensi HUDHintUI atau PlacementController pada ReticleInteractor masih kosong.");
                }
            }

            // 3. Cek PlacementController keybinds (R Putar, E Simpan ke Inventory)
            PlacementController placementCtrl = Object.FindObjectOfType<PlacementController>();
            if (placementCtrl == null)
            {
                allPassed = false;
                report.AppendLine("❌ PlacementController tidak ditemukan di scene.");
            }
            else
            {
                SerializedObject placeSo = new SerializedObject(placementCtrl);
                KeyCode rotKey = (KeyCode)placeSo.FindProperty("rotateKey").intValue;
                KeyCode retKey = (KeyCode)placeSo.FindProperty("returnToInventoryKey").intValue;
                if (rotKey == KeyCode.R && retKey == KeyCode.E)
                {
                    report.AppendLine("✅ Kontrol edit Ghost Preview di PlacementController lengkap ([R] Putar, [E] Simpan ke Inventory).");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine($"❌ Kontrol edit PlacementController belum sesuai (saat ini: R={rotKey}, Simpan={retKey}).");
                }
            }

            // 4. Cek RoomManager tidak bentrok tombol Q
            RoomManager roomManager = Object.FindObjectOfType<RoomManager>();
            if (roomManager != null)
            {
                SerializedObject roomSo = new SerializedObject(roomManager);
                KeyCode returnKey = (KeyCode)roomSo.FindProperty("returnToLobbyKey").intValue;
                if (returnKey == KeyCode.None)
                {
                    report.AppendLine("✅ RoomManager Return To Lobby Key dinonaktifkan (tidak bentrok dengan [Q] Pause).");
                }
                else
                {
                    allPassed = false;
                    report.AppendLine($"❌ RoomManager masih memakai tombol {returnKey} untuk kembali ke Lobby (ubah ke None).");
                }
            }

            report.AppendLine();
            report.AppendLine(allPassed
                ? "🎉 MANTAP! Semua setup Tahap 5 sudah benar. Tekan Play (▶) untuk uji coba lengkap!"
                : "💡 Jalankan menu 'Rofurly > Tahap 5 > 1. Auto-Setup Tahap 5' untuk melengkapi bagian bertanda ❌.");

            Debug.Log($"[Rofurly — Verifikasi Tahap 5]\n{report}");
            EditorUtility.DisplayDialog(
                allPassed ? "Tahap 5 — Verifikasi Berhasil!" : "Tahap 5 — Hasil Cek Setup",
                report.ToString(),
                "OK"
            );
        }

        private static GameObject BuildPauseCanvas(Transform parent, int worldUILayer)
        {
            Font uiFont = GetDefaultUIFont();

            Vector2 panelSize = new Vector2(680f, 540f);
            GameObject canvasObj = CreateWorldMenuCanvasRoot("PauseCanvas", parent, panelSize, 0.00142f);
            GameObject panelObj = CreateMenuPanelShell(canvasObj.transform, panelSize);

            // Judul & informasi kamar aktif
            CreateUIText(
                "TitleText",
                panelObj.transform,
                uiFont,
                "MENU PAUSE",
                42,
                FontStyle.Bold,
                Color.white,
                new Vector2(560f, 56f),
                new Vector2(0f, 204f),
                TextAnchor.MiddleCenter
            );

            Text roomInfoText = CreateUIText(
                "RoomInfoText",
                panelObj.transform,
                uiFont,
                "Kamar Aktif   •   0 furnitur terpasang",
                22,
                FontStyle.Normal,
                new Color(0.75f, 0.83f, 0.92f, 1f),
                new Vector2(560f, 34f),
                new Vector2(0f, 156f),
                TextAnchor.MiddleCenter
            );

            GameObject topDivider = CreateUIElement("HeaderDivider", panelObj.transform, new Vector2(580f, 2f), new Vector2(0f, 126f));
            topDivider.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            // 3 Tombol Utama Menu Pause (tutup Pause via toggle Q / Esc)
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

            // Garis pemisah bawah & status bar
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

            if (worldUILayer >= 0)
            {
                SetLayerRecursively(canvasObj, worldUILayer);
            }

            btnResetRoom.SyncColliderToRect();
            btnChangeRoom.SyncColliderToRect();
            btnExit.SyncColliderToRect();

            return canvasObj;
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

            // Garis aksen kiri tipis agar gaya visual selaras dengan kartu Katalog/Inventory.
            GameObject accentObj = CreateUIElement("AccentBar", btnObj.transform, new Vector2(6f, size.y), new Vector2(-size.x * 0.5f + 3f, 0f));
            Image accentImg = accentObj.AddComponent<Image>();
            accentImg.color = new Color(1f, 1f, 1f, 0.18f);
            accentImg.raycastTarget = false;

            Button button = btnObj.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            CreateUIText(
                "Label",
                btnObj.transform,
                font,
                label,
                26,
                FontStyle.Bold,
                Color.white,
                size - new Vector2(36f, 12f),
                Vector2.zero,
                TextAnchor.MiddleCenter
            );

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

        private static Scene EnsureMainSceneOpen()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path != MainScenePath && File.Exists(MainScenePath))
            {
                active = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }
            return active;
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

            return -1;
        }
    }
}

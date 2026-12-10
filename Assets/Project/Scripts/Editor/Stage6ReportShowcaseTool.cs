using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rofurly.Editor
{
    /// <summary>
    /// Alat bantu Editor khusus dokumentasi/laporan Tahap 6 Rofurly (Uji Coba Akhir & Build .exe).
    /// Membantu membuka jendela-jendela kunci yang dibutuhkan untuk bukti screenshot Tahap 6
    /// tanpa mengubah proyek utama atau mengulang build jika Rofurly.exe sudah tersedia:
    ///   1. MainScene + Jendela Build Settings (Windows x86_64)
    ///   2. Jendela Project Settings -> Player (Identitas Rofurly v1.0.0)
    ///   3. Audit Kesiapan Build Menyeluruh (Checklist ✅)
    ///   4. Folder Hasil Build Desktop Windows (Builds/Windows/Rofurly.exe)
    ///   5. Pembersih seluruh folder sementara Dokumentasi Tahap 1-5 setelah laporan selesai.
    /// </summary>
    public static class Stage6ReportShowcaseTool
    {
        private const string MainScenePath = "Assets/Project/Scenes/MainScene.unity";
        private const string BuildExeRelativePath = "Builds/Windows/Rofurly.exe";
        private const string BuildFolderRelativePath = "Builds/Windows";

        private static readonly string[] TempDocFolders =
        {
            "Assets/Project/Scenes/Dokumentasi_Tahap1",
            "Assets/Project/Scenes/Dokumentasi_Tahap2",
            "Assets/Project/Scenes/Dokumentasi_Tahap3",
            "Assets/Project/Scenes/Dokumentasi_Tahap4",
            "Assets/Project/Scenes/Dokumentasi_Tahap5"
        };

        [MenuItem("Rofurly/Dokumentasi Tahap 6/1. Buka MainScene & Build Settings", false, 300)]
        public static void OpenMainSceneAndBuildSettings()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            EnsureMainSceneOpen();
            EditorApplication.ExecuteMenuItem("File/Build Settings...");
            Debug.Log("[Dokumentasi Tahap 6] MainScene.unity dan jendela Build Settings dibuka (siap screenshot).");
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 6/2. Buka Player Settings (Rofurly v1.0.0)", false, 301)]
        public static void OpenPlayerSettingsWindow()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            EnsureMainSceneOpen();
            SettingsService.OpenProjectSettings("Project/Player");
            Debug.Log("[Dokumentasi Tahap 6] Project Settings > Player dibuka (siap screenshot identitas v1.0.0).");
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 6/3. Jalankan Audit Kesiapan Build (Checklist)", false, 302)]
        public static void RunBuildAuditForScreenshot()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            EnsureMainSceneOpen();
            Stage6BuildTool.RunStep2AuditBuildReadiness();
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 6/4. Buka Folder Hasil Build (Builds/Windows)", false, 303)]
        public static void RevealWindowsBuildFolder()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string exeFullPath = Path.Combine(projectRoot, BuildExeRelativePath);
            string folderFullPath = Path.Combine(projectRoot, BuildFolderRelativePath);

            if (File.Exists(exeFullPath))
            {
                EditorUtility.RevealInFinder(exeFullPath);
                Debug.Log($"[Dokumentasi Tahap 6] Membuka File Explorer ke: {exeFullPath}");
            }
            else if (Directory.Exists(folderFullPath))
            {
                EditorUtility.RevealInFinder(folderFullPath);
                Debug.LogWarning("[Dokumentasi Tahap 6] Folder Builds/Windows ditemukan, tetapi Rofurly.exe belum ada. Jalankan 'Rofurly > Tahap 6 > 3. Build Aplikasi Windows 64-bit (.exe)'.");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Hasil Build Belum Ditemukan",
                    "Folder Builds/Windows/Rofurly.exe belum tersedia.\n\n" +
                    "Silakan jalankan terlebih dahulu:\n" +
                    "Rofurly > Tahap 6 > 3. Build Aplikasi Windows 64-bit (.exe)",
                    "OK"
                );
            }
        }

        [MenuItem("Rofurly/Dokumentasi Tahap 6/5. Bersihkan Semua Folder Dokumentasi (Tahap 1–5)", false, 314)]
        public static void CleanupAllTempDocFolders()
        {
            if (RejectIfPlaying())
            {
                return;
            }

            int existingCount = 0;
            for (int i = 0; i < TempDocFolders.Length; i++)
            {
                if (AssetDatabase.IsValidFolder(TempDocFolders[i]))
                {
                    existingCount++;
                }
            }

            if (existingCount == 0)
            {
                EditorUtility.DisplayDialog(
                    "Sudah Bersih",
                    "Tidak ada folder Dokumentasi_Tahap1 s/d Dokumentasi_Tahap5 yang tersisa.",
                    "OK"
                );
                return;
            }

            bool confirm = EditorUtility.DisplayDialog(
                "Bersihkan Semua Folder Dokumentasi?",
                $"Ditemukan {existingCount} folder scene dokumentasi sementara (Tahap 1–5).\n\n" +
                "Semua folder sementara tersebut akan dihapus agar proyek rapi. MainScene.unity dan hasil build Rofurly.exe tetap aman.",
                "Hapus Semua",
                "Batal"
            );

            if (!confirm)
            {
                return;
            }

            EnsureMainSceneOpen();

            for (int i = 0; i < TempDocFolders.Length; i++)
            {
                if (AssetDatabase.IsValidFolder(TempDocFolders[i]))
                {
                    AssetDatabase.DeleteAsset(TempDocFolders[i]);
                }
            }

            AssetDatabase.Refresh();
            Debug.Log("[Dokumentasi Tahap 6] Seluruh folder dokumentasi sementara (Tahap 1–5) berhasil dibersihkan.");
        }

        private static bool RejectIfPlaying()
        {
            if (!EditorApplication.isPlaying)
            {
                return false;
            }

            EditorUtility.DisplayDialog(
                "Hentikan Play Mode Terlebih Dahulu",
                "Silakan tekan tombol Stop (■) untuk keluar dari Play Mode terlebih dahulu.",
                "OK"
            );
            return true;
        }

        private static void EnsureMainSceneOpen()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path != MainScenePath && File.Exists(MainScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                }
            }
        }
    }
}

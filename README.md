# Rofurly — Simulasi Penata Letak Ruangan (v1.0.0)

**Rofurly** adalah aplikasi simulasi penata letak ruangan 3D berbasis sudut pandang orang pertama (*First-Person / Non-Immersive Desktop VR*) dengan skala dunia nyata (`1 unit Unity = 1 meter`) untuk platform desktop Windows.

Pengguna dapat masuk ke beberapa pilihan ukuran kamar standar, memilih furnitur dari katalog ke dalam *Inventory*, lalu menata, memutar, memindahkan, dan merasakan langsung luas ruangan dari ketinggian mata manusia (`1.65 m`).

---

## Fitur Utama (Versi 1.0.0)

- **3 Preset Ukuran Kamar Skala Asli:** `3×3 m`, `3×4 m`, dan `4×4 m` (tinggi dinding `2.8 m`, lantai keramik `50×50 cm`, pintu, dan jendela).
- **Navigasi First-Person:** Berjalan dengan `WASD`, melihat sekitar dengan `Mouse`, serta collider tubuh (`CharacterController`) agar pengguna merasakan sempit/leganya celah antar furnitur.
- **Antarmuka 3D Melayang (*World Space UI*):** Layar Awal, Katalog Furnitur, Inventory, dan Menu Pause tampil melayang di depan pandangan dan dioperasikan memakai titik bidik (*reticle*) tengah layar.
- **6 Furnitur Dasar Skala Nyata:** Kasur Single, Lemari Pakaian, Meja Belajar, Kursi Belajar, Nakas, dan Rak Buku.
- **Penempatan dengan *Ghost Preview* (Hijau / Merah):** Validasi tabrakan real-time terhadap dinding, furnitur lain, dan tubuh pemain, lengkap dengan perapatan otomatis (*clamping*) ke dinding dan sisi furnitur.
- **Edit Furnitur, Reset & Keluar:** Angkat furnitur yang sudah terpasang untuk dipindahkan, diputar `90°`, dibatalkan, atau dikembalikan ke *Inventory*, serta tombol **Reset Ruangan**, **Ganti Ruangan**, dan **Keluar Aplikasi** di Menu Pause.

---

## Daftar Kontrol (Keyboard & Mouse)

| Tombol | Fungsi | Kondisi Aktif |
| --- | --- | --- |
| `W` `A` `S` `D` | Berjalan maju, kiri, mundur, kanan | Mode Explore & Placing |
| `Mouse` | Mengarahkan pandangan & titik bidik (*reticle*) | Semua mode |
| `Klik Kiri` | Klik tombol di menu 3D melayang | Layar Awal & Menu terbuka |
| `Klik Kiri` | Pasang furnitur (saat *Ghost Preview* **Hijau**) | Mode Placing |
| `Klik Kiri` | Angkat furnitur terpasang untuk diedit/dipindahkan | Mode Explore (membidik furnitur) |
| `R` | Putar furnitur sebesar `90°` | Mode Placing |
| `Klik Kanan` | Batalkan pemasangan / pemindahan (*kembali ke posisi semula*) | Mode Placing |
| `E` | Buka / tutup **Inventory** (tombol *Buka Katalog* ada di dalam Inventory) | Mode Explore / Menu Katalog & Inventory |
| `E` | Kembalikan furnitur yang sedang diangkat ke **Inventory** | Mode Placing (saat mengedit furnitur terpasang) |
| `Q` atau `Esc` | Buka / tutup **Menu Pause** (*Reset Ruangan, Ganti Ruangan, Keluar*) | Mode Explore / Menu Pause |
| `Esc` | Tutup menu Katalog / Inventory yang sedang terbuka | Mode Menu terbuka |
| `Alt + Enter` | Beralih antara layar penuh (*Fullscreen*) dan jendela (*Windowed*) | Aplikasi `.exe` Windows |

---

## Cara Menjalankan

### 1. Menjalankan Aplikasi Desktop Windows (`.exe`)
1. Buka folder hasil build: `Builds/Windows/`
2. Klik ganda **`Rofurly.exe`**.
3. Pastikan seluruh isi folder (`Rofurly.exe`, `Rofurly_Data/`, `UnityPlayer.dll`, `MonoBleedingEdge/`, dll.) tetap berada di dalam satu folder yang sama saat dipindahkan atau dibagikan.

### 2. Membuka & Membangun Ulang di Unity Editor
- **Versi Unity:** `2022.3.62f2` (LTS) dengan **Universal Render Pipeline (URP)**.
- Buka scene utama: `Assets/Project/Scenes/MainScene.unity`.
- Tekan tombol **Play (▶)** untuk mencoba langsung di Editor.
- Untuk membangun file `.exe` terbaru dari Unity Editor:
  1. Klik menu **`Rofurly > Tahap 6 > 1. Siapkan Pengaturan Build Windows (v1.0.0)`**
  2. Klik menu **`Rofurly > Tahap 6 > 2. Audit Kesiapan Build (Cek Menyeluruh)`**
  3. Klik menu **`Rofurly > Tahap 6 > 3. Build Aplikasi Windows 64-bit (.exe)`**
  4. Hasil build akan tersimpan di `Builds/Windows/Rofurly.exe`.

---

## Dokumentasi Proyek

- [Panduan Tahap Praktik](docs/PANDUAN_TAHAP.md)
- [Game Design Document (GDD)](docs/GDD.pdf)
- [Ruang Lingkup MVP (Scope)](docs/internal/SCOPE.md)
- [Arsitektur Proyek](docs/internal/ARCHITECTURE.md)
- [Daftar Tugas (Tasks)](docs/internal/TASKS.md)

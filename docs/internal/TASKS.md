# TASKS — Roadmap & Checklist Implementasi Rofurly

Daftar tugas bertahap untuk membangun MVP Rofurly. Setiap fase dirancang agar di akhir fase Anda bisa langsung menekan **Play** di Unity Editor dan melihat hasilnya bekerja.

---

## Fase 0: Persiapan Proyek & Layer Unity
**Target:** Fondasi project settings, material dasar, dan layer siap pakai.

- [ ] Buat 5 Layer baru di `Edit > Project Settings > Tags and Layers`:
  - `Floor`
  - `Wall`
  - `Furniture`
  - `DoorZone`
  - `WorldUI`
- [ ] Atur `Physics Layer Collision Matrix`: pastikan `DoorZone` tidak bertabrakan dengan layer pemain (*Default*) agar pemain tetap bisa berjalan melewati pintu.
- [ ] Buat folder sub-aset di `Assets/Project/Art/Materials/` dan buat material dasar URP:
  - Material lantai, dinding, pintu, jendela, dan beberapa warna pembeda furnitur.
  - `Mat_GhostValid` (URP Transparent — Hijau, alpha ~0.45).
  - `Mat_GhostInvalid` (URP Transparent — Merah, alpha ~0.45).
- [ ] Buat subfolder skrip di `Assets/Project/Scripts/`: `Core`, `Player`, `Room`, `Furniture`, `Inventory`, `Placement`, `UI`.

---

## Fase 1: Kontrol First-Person (FPS) & Skala Manusia
**Target Play Mode:** Pemain bisa berjalan di lantai uji dengan tinggi mata 1.65 m, menoleh dengan mouse, melihat reticle di tengah layar, dan tidak tembus tembok.

- [ ] Buat skrip `Core/AppState.cs` dan `Core/AppManager.cs` (kerangka awal state management + lock/unlock kursor).
- [ ] Buat skrip `Player/FirstPersonController.cs` (gerak `WASD` via `CharacterController`, gravitasi, rotasi kamera via `Mouse X/Y` dengan batas atas-bawah ±85°).
- [ ] Setup objek `Player` di `MainScene.unity`:
  - `CharacterController` (Height `1.8`, Radius `0.3`, Center Y `0.9`).
  - `Main Camera` sebagai child pada posisi lokal `(0, 1.65, 0)`.
- [ ] Buat `ScreenHUD` (Canvas Screen Space) berisi titik **Reticle** tepat di tengah layar.
- [ ] Uji coba di lantai sementara + 1 dinding uji: pastikan tinggi mata terasa natural dan *collider* tubuh menahan pemain agar tidak menembus dinding.

---

## Fase 2: Preset Ruangan & Layar Awal (*World Space UI*)
**Target Play Mode:** Saat Play, pemain langsung menghadap panel 3D melayang untuk memilih ukuran kamar (`3×3`, `3×4`, `4×4`). Setelah diklik, pemain langsung masuk ke kamar yang dipilih.

- [ ] Buat 3 prefab ruangan berskala 1 unit = 1 meter di `Assets/Project/Prefabs/Rooms/`:
  - `Room_3x3` (3×3 m, tinggi dinding 2.8 m)
  - `Room_3x4` (3×4 m, tinggi dinding 2.8 m)
  - `Room_4x4` (4×4 m, tinggi dinding 2.8 m)
- [ ] Pastikan tiap prefab ruangan memiliki:
  - Lantai dengan layer `Floor`.
  - Dinding, kusen jendela, dan daun pintu dengan layer `Wall`.
  - Objek `DoorClearanceZone` (BoxCollider `IsTrigger = true`, layer `DoorZone`, ukuran ~`1.0 × 2.0 × 1.0 m` di sisi dalam bukaan pintu).
  - Empty object `PlayerSpawnPoint` di dalam ruangan.
- [ ] Buat skrip `Room/RoomManager.cs` untuk men-spawn prefab ruangan pilihan dan memindahkan `Player` ke `PlayerSpawnPoint`.
- [ ] Buat sistem klik *World Space UI* menggunakan reticle tengah layar (integrasi `ReticleInteractor.cs` dengan `WorldUI`).
- [ ] Buat panel *World Space UI* Layar Awal (`RoomSelectUI.cs`) dengan gaya panel gelap/clean ala referensi GDD: tombol `3×3 m`, `3×4 m`, `4×4 m`, dan `Exit`.
- [ ] Uji coba di Play Mode: pilih masing-masing ukuran kamar dan rasakan perbedaan luasnya dari sudut pandang FPS.

---

## Fase 3: Data Furnitur, Katalog & Inventory (*World Space UI*)
**Target Play Mode:** Di dalam ruangan, pemain bisa tekan `B/C` untuk buka Katalog melayang, tambah furnitur ke Inventory, lalu tekan `Tab/I` untuk melihat & menghapus isi Inventory.

- [ ] Buat skrip `Furniture/FurnitureData.cs` (`ScriptableObject`), `Furniture/FurnitureCatalog.cs`, dan `Furniture/PlacedFurniture.cs`.
- [ ] Buat 6 prefab furnitur *blockout* rapi berskala asli (pivot tepat di tengah bawah `Y = 0`, layer `Furniture`, ada `BoxCollider` presisi):
  - Kasur Single (`2.0 × 1.0 × 0.55 m`)
  - Lemari Pakaian (`1.2 × 0.6 × 2.0 m`)
  - Meja Belajar (`1.2 × 0.6 × 0.75 m`)
  - Kursi Belajar (`0.5 × 0.5 × 0.9 m`)
  - Nakas (`0.45 × 0.45 × 0.55 m`)
  - Rak Buku (`0.8 × 0.35 × 1.6 m`)
- [ ] Buat 6 aset `FurnitureData` dan masukkan semuanya ke `FurnitureCatalog.asset`.
- [ ] Buat skrip `Inventory/InventoryManager.cs` (`AddItem`, `RemoveItem`, `GetItems`, event `OnInventoryChanged`).
- [ ] Buat `UI/WorldSpaceMenuController.cs` agar panel *World Space UI* selalu muncul melayang di depan pandangan pemain saat dibuka (jarak ~`1.5 m`).
- [ ] Buat panel `CatalogUI.cs` (daftar furnitur + ukuran + tombol `+ Tambah ke Inventory`) dan `InventoryUI.cs` (daftar barang dimiliki + tombol `Taruh` + tombol `Hapus`).
- [ ] Uji coba di Play Mode: buka Katalog, tambahkan beberapa barang, buka Inventory, pastikan daftar ter-update dan bisa dihapus.

---

## Fase 4: Raycast Placement, *Ghost Preview* & Rotasi
**Target Play Mode:** Pilih barang dari Inventory → muncul *Ghost Preview* mengikuti arah pandangan ke lantai, berubah Hijau/Merah sesuai validasi tabrakan, bisa diputar 90°, dan bisa dipasang ke ruangan.

- [ ] Buat skrip `Placement/PlacementController.cs`:
  - Mulai *placement* saat pemain klik `Taruh` di `InventoryUI`.
  - Buat objek *Ghost Preview* dari prefab furnitur (semua collider dimatikan, layer `Ignore Raycast`, material diganti ke `Mat_GhostValid` / `Mat_GhostInvalid`).
  - Lakukan *raycast* dari tengah kamera khusus ke layer `Floor` untuk memindahkan posisi preview.
  - Tekan `R` untuk memutar *Ghost Preview* sebesar 90° pada sumbu Y.
- [ ] Implementasikan validasi posisi menggunakan `Physics.OverlapBox` terhadap layer `Wall | Furniture | DoorZone`:
  - Tidak ada tabrakan → material **Hijau** (valid).
  - Ada tabrakan atau raycast tidak mengenai lantai → material **Merah** (tidak valid).
- [ ] Implementasikan konfirmasi & batal:
  - `Klik Kiri` saat Hijau → spawn prefab furnitur asli di posisi & rotasi tersebut, hapus 1 unit dari `InventoryManager`, kembali ke mode `Explore`.
  - `Klik Kanan` atau `Esc` → hapus *Ghost Preview*, barang tetap di Inventory, kembali ke mode `Explore`.
- [ ] Uji coba semua kasus batas (*edge cases*): coba taruh menembus dinding, menumpuk di atas kasur lain, dan di depan pintu — semua harus berwarna Merah dan tidak bisa diklik.

---

## Fase 5: Edit Furnitur Terpasang, Pause, Reset & Exit
**Target Play Mode:** Semua fitur MVP lengkap dan siap di-build menjadi `.exe`.

- [ ] Lengkapi `Player/ReticleInteractor.cs` untuk mendeteksi `PlacedFurniture` saat mode `Explore` dan menampilkan petunjuk tombol pada `HUDHintUI.cs` (`[E] Pindah  [R] Putar  [Q] Simpan ke Inventory  [X] Hapus`).
- [ ] Implementasikan aksi shortcut pada furnitur yang ditunjuk:
  - `E` (Pindah): masuk ke `PlacementController` membawa furnitur yang sudah ada; jika dibatalkan (`Klik Kanan`), furnitur kembali ke posisi & rotasi semula.
  - `R` (Putar di tempat): cek validasi `OverlapBox` pada rotasi `+90°`; terapkan jika valid, atau beri umpan balik singkat jika terhalang.
  - `Q` (Simpan ke Inventory): kembalikan `FurnitureData` ke `InventoryManager` dan hapus objek dari ruangan.
  - `X` (Hapus permanen): hapus objek furnitur dari ruangan.
- [ ] Buat panel `PauseMenuUI.cs` (dibuka dengan `Esc` saat `Explore`):
  - Tombol `Resume`
  - Tombol `Reset Ruangan` (hapus semua furnitur di ruangan)
  - Tombol `Ganti Ruangan` (kembali ke Layar Awal pemilihan ukuran kamar)
  - Tombol `Exit / Quit` (menutup aplikasi; di Editor memanggil `UnityEditor.EditorApplication.isPlaying = false`)
- [ ] Lakukan pengujian *end-to-end* seluruh alur pengguna (dari Layar Awal → Katalog → Inventory → Placement → Edit → Reset → Exit).
- [ ] Uji **Build Windows (`.exe`)** lewat `File > Build Settings` untuk memastikan tidak ada error saat build.
- [ ] (Opsional) Lengkapi `README.md` di root proyek dengan cara menjalankan dan daftar kontrol.

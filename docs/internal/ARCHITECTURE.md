# ARCHITECTURE — Rofurly

Dokumen ini menjadi peta kerja di Unity: struktur folder, pembagian *layer*, alur *state* aplikasi, serta daftar skrip dan di *GameObject* mana masing-masing skrip dipasang.

---

## 1. Keputusan Arsitektur Utama (Ramah Pemula)

1. **Satu Scene Utama (`MainScene.unity`)**
   - Tidak perlu bolak-balik antar Scene untuk Menu Awal dan Ruangan.
   - Saat aplikasi dimulai, pemain berdiri di area *Lobby* menghadap *World Space UI* pemilihan ukuran kamar. Setelah memilih preset (`3×3`, `3×4`, atau `4×4`), `RoomManager` mengaktifkan/men-spawn ruangan yang dipilih dan memindahkan posisi pemain ke dalam ruangan.
2. **Data Furnitur Berbasis `ScriptableObject`**
   - Setiap jenis furnitur (Kasur, Lemari, Meja, dll.) disimpan sebagai aset `FurnitureData` di `Assets/Project/ScriptableObjects/`.
   - Keuntungannya: menambah furnitur baru di masa depan cukup buat aset baru dan isi Prefab + ukurannya di Inspector, tanpa mengubah kode C#.
3. **Pemisahan *State* Aplikasi (`AppState`)**
   - Agar tombol keyboard dan mouse tidak saling bentrok (misalnya klik kiri saat buka menu tidak ikut menaruh barang), seluruh sistem membaca satu sumber status terpusat di `AppManager`.

---

## 2. Struktur Folder (`Assets/Project/`)

Mengikuti struktur yang sudah ada di proyek Unity saat ini:

```text
Assets/Project/
├── Art/
│   ├── Materials/         # Material ruangan, furnitur, GhostValid (Hijau), GhostInvalid (Merah)
│   ├── Models/            # Model 3D low-poly (.fbx/.obj) jika nanti ditambahkan
│   └── Icons/             # Thumbnail 2D untuk Katalog & Inventory UI
├── Prefabs/
│   ├── Rooms/             # Prefab Room_3x3, Room_3x4, Room_4x4
│   ├── Furniture/         # Prefab masing-masing furnitur (berisi Visual + Collider + PlacedFurniture)
│   └── UI/                # Prefab slot item Katalog & Inventory
├── Scenes/
│   └── MainScene.unity    # Scene utama aplikasi
├── ScriptableObjects/
│   ├── Catalog/           # Asset FurnitureData (Bed, Wardrobe, Desk, Chair, Nightstand, Bookshelf)
│   └── FurnitureCatalog.asset  # Daftar semua FurnitureData yang tersedia
└── Scripts/
    ├── Core/              # AppManager, AppState
    ├── Player/            # FirstPersonController, ReticleInteractor
    ├── Room/              # RoomManager, RoomPreset
    ├── Furniture/         # FurnitureData, FurnitureCatalog, PlacedFurniture
    ├── Inventory/         # InventoryManager
    ├── Placement/         # PlacementController, GhostPreview
    └── UI/                # WorldSpaceMenuController, RoomSelectUI, CatalogUI, InventoryUI, PauseMenuUI, HUDHintUI
```

---

## 3. Alur State Aplikasi (`AppState`)

```mermaid
stateDiagram-v2
    [*] --> RoomSelection: Buka Aplikasi
    RoomSelection --> Explore: Pilih Preset Ruangan
    Explore --> MenuOpen: Tekan B/C (Katalog), Tab/I (Inventory), Esc (Pause)
    MenuOpen --> Explore: Tutup Menu / Resume
    MenuOpen --> Placing: Pilih Barang dari Inventory
    MenuOpen --> RoomSelection: Ganti Ruangan (opsional dari Pause)
    Explore --> Placing: Tekan E pada Furnitur Terpasang
    Placing --> Explore: Klik Kiri (Valid) / Klik Kanan (Batal)
```

Ringkasan perilaku di tiap *state*:
- **`RoomSelection`:** Pemain tidak bisa berjalan (`WASD` mati), bisa menggerakkan kamera/reticle untuk klik panel Menu Awal (*World Space UI*).
- **`Explore`:** Pemain bebas jalan (`WASD`) & melihat sekitar (`Mouse`). Reticle mengecek apakah sedang menunjuk furnitur terpasang; jika ya, tampilkan petunjuk tombol `E / R / Q / X`.
- **`MenuOpen`:** Pemain berhenti berjalan (`WASD` mati), panel *World Space UI* muncul melayang di depan pemain. Pemain bisa menggerakkan mouse untuk mengklik tombol di panel tersebut.
- **`Placing`:** Pemain tetap bisa berjalan (`WASD`) & melihat sekitar (`Mouse`) sambil membawa *Ghost Preview* yang mengikuti titik *raycast* lantai. `R` memutar 90°, `Klik Kiri` memasang (jika hijau), `Klik Kanan` / `Esc` membatalkan.

---

## 4. Konvensi Layer Unity (Wajib Disetup di Project Settings)

Agar *raycast* dan validasi *Ghost Preview* rapi tanpa bug:

| Layer | Dipasang Pada | Kegunaan |
| --- | --- | --- |
| `Floor` | Objek Lantai tiap prefab ruangan | Target *raycast* untuk menentukan titik posisi *Ghost Preview* |
| `Wall` | Semua Dinding, Pintu, Jendela ruangan | Penghalang validasi *Ghost Preview* (membuat preview jadi Merah) |
| `Furniture` | Semua furnitur yang sudah terpasang di ruangan | Target *raycast* untuk Edit (`E/R/Q/X`) dan penghalang tabrakan antar furnitur |
| `DoorZone` | Collider trigger tidak terlihat di area bukaan pintu | Penghalang khusus *Ghost Preview* agar pintu tidak terhalang furnitur (tidak menghalangi pemain berjalan) |
| `WorldUI` | Canvas *World Space UI* & tombol-tombolnya | Target interaksi reticle pada menu 3D melayang |
| `Ignore Raycast` | *Ghost Preview* (objek pratinjau transparan) | Agar *Ghost Preview* tidak memblokir *raycast* kamera ke lantai |

---

## 5. Daftar Skrip Inti & Pemasangannya di Hierarchy

### Hierarchy Gambaran Besar (`MainScene.unity`)
```text
MainScene
├── Managers (Empty GameObject)
│   ├── AppManager
│   ├── RoomManager
│   ├── InventoryManager
│   └── PlacementController
├── Player (CharacterController, tinggi 1.8m, radius 0.3m)
│   └── Main Camera (Posisi lokal Y = 1.65m)
│       └── ReticleInteractor
├── LobbyArea (Lantai/pencahayaan awal + StartMenuCanvas World Space)
├── RoomContainer (Empty GameObject — tempat prefab ruangan di-instantiate)
├── WorldMenus (Container panel World Space UI: Catalog, Inventory, Pause)
└── ScreenHUD (Canvas Screen Space — hanya Reticle titik tengah & teks petunjuk tombol)
```

### Tanggung Jawab Masing-Masing Skrip

| Skrip | Dipasang Di | Tugas Utama |
| --- | --- | --- |
| `AppManager.cs` | `Managers` | Menyimpan `CurrentState` (`AppState`), mengunci/membuka kursor, memicu event perubahan state, menangani `ResetRoom()` dan `QuitApplication()`. |
| `FirstPersonController.cs` | `Player` | Menggerakkan `CharacterController` (`WASD` + gravitasi ringan) dan rotasi kamera (`Mouse X/Y`). Otomatis berhenti bergerak saat `MenuOpen` / `RoomSelection`. |
| `ReticleInteractor.cs` | `Main Camera` | Menembakkan *raycast* dari tengah layar. Mendeteksi tombol `WorldUI` (saat menu terbuka) atau `PlacedFurniture` (saat `Explore`), serta mengubah warna/bentuk reticle dan memicu shortcut `E/R/Q/X`. |
| `RoomManager.cs` | `Managers` | Memuat prefab ruangan sesuai preset (`3×3`, `3×4`, `4×4`), memindahkan `Player` ke titik *spawn* ruangan, menyimpan daftar furnitur yang terpasang di ruangan, dan menghapus semuanya saat `Reset`. |
| `FurnitureData.cs` | *(ScriptableObject Asset)* | Menyimpan metadata furnitur: `id`, `displayName`, `sizeLabel` (mis. `"2.0 × 1.0 m"`), `icon`, `prefab`, `boundsSize` (Vector3 untuk cek tabrakan). |
| `FurnitureCatalog.cs` | *(ScriptableObject Asset)* | Menyimpan `List<FurnitureData>` berisi seluruh barang di katalog. |
| `PlacedFurniture.cs` | Setiap Prefab Furnitur | Menempel di objek furnitur yang sudah dipasang; menyimpan referensi `FurnitureData` miliknya serta fungsi bantu untuk rotasi/sorotan (*highlight*). |
| `InventoryManager.cs` | `Managers` | Menyimpan daftar item milik pengguna (`List<FurnitureData>` atau dictionary jumlah per item). Menyediakan method `AddItem()`, `RemoveItem()`, dan event `OnInventoryChanged` agar UI otomatis ter-update. |
| `PlacementController.cs` | `Managers` | Mengelola mode *Placing* (baik dari barang baru di Inventory maupun saat memindahkan furnitur lama dengan `E`). Menggerakkan *Ghost Preview* di atas layer `Floor`, merotasi 90° (`R`), melakukan cek validitas via `Physics.OverlapBox` terhadap layer `Wall | Furniture | DoorZone`, lalu memasang atau membatalkan. |
| `WorldSpaceMenuController.cs` | `WorldMenus` | Membuka/menutup panel Katalog, Inventory, dan Pause, serta menempatkan panel melayang tepat di depan kamera (jarak ~`1.5 m` menghadap pemain) saat dibuka. |
| `RoomSelectUI.cs` / `CatalogUI.cs` / `InventoryUI.cs` / `PauseMenuUI.cs` | Masing-masing Panel Canvas | Menghubungkan tombol-tombol UI dengan `RoomManager`, `InventoryManager`, `PlacementController`, dan `AppManager`. |
| `HUDHintUI.cs` | `ScreenHUD` | Menampilkan reticle di tengah layar + teks bantuan singkat di bawah/samping (mis. `[E] Pindah  [R] Putar  [Q] Simpan  [X] Hapus` saat menunjuk furnitur). |

---

## 6. Alur Data Penempatan & Edit (Ringkas)

```text
[Katalog UI] --(Tambah)--> [InventoryManager] --(Pilih untuk ditaruh)--> [PlacementController]
                                  ^                                              |
                                  |                                    (Ghost Preview Valid +
                             (Tekan Q:                                   Klik Kiri)
                            Kembalikan)                                          v
                                  +------- [PlacedFurniture di Ruangan] <--------+
                                                |
                                  (Tekan E) ----+---> Kembali ke [PlacementController]
                                  (Tekan X) --------> Destroy objek dari ruangan
```

---

## 7. Catatan Teknis Khusus URP (Unity 2022.3)

- **Material *Ghost Preview*:** Gunakan shader `Universal Render Pipeline/Lit` (atau `Unlit`), ubah **Surface Type** menjadi **Transparent**, lalu atur warna:
  - `Mat_GhostValid`: Hijau transparan (alpha ~`0.45`).
  - `Mat_GhostInvalid`: Merah transparan (alpha ~`0.45`).
- **Pivot Prefab Furnitur:** Pastikan titik pivot (0, 0, 0) setiap prefab furnitur berada tepat di **bagian tengah bawah (menyentuh lantai, `Y = 0`)**. Ini membuat perhitungan penempatan di atas permukaan lantai jauh lebih sederhana dan akurat.
- **Validasi Rotasi di Tempat (`R` saat Explore):** Saat pemain menekan `R` langsung pada furnitur terpasang, sistem sementara mematikan collider furnitur itu sendiri, mengecek `Physics.OverlapBox` pada rotasi baru (`+90°`), lalu menerapkan rotasi hanya jika tidak menabrak `Wall`, `Furniture` lain, atau `DoorZone`.

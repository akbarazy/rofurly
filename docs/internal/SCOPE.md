# SCOPE — Rofurly (Simulasi Penata Letak Ruangan)

Dokumen ini mengunci batasan fitur **MVP (Minimum Viable Product)** berdasarkan [GDD.pdf](./GDD.pdf) agar pengembangan tetap fokus, realistis, dan selesai tepat waktu.

---

## 1. Informasi & Spesifikasi Teknis Proyek

| Item | Nilai |
| --- | --- |
| **Nama Proyek** | Rofurly — Simulasi Penata Letak Ruangan (Desktop VR / Non-Immersive VR) |
| **Platform** | Desktop Windows (Keyboard & Mouse) |
| **Engine** | Unity `2022.3.62f2` (LTS) |
| **Render Pipeline** | Universal Render Pipeline (URP `14.0.12`) |
| **UI System** | Unity uGUI (`Canvas` World Space & Screen Space) + TextMeshPro |
| **Input System** | Unity Input Manager bawaan (`UnityEngine.Input`) |
| **Standar Skala** | **1 unit Unity = 1 meter** (skala dunia nyata) |

---

## 2. Ruang Lingkup MVP (Wajib Selesai)

Fitur-fitur di bawah ini adalah prioritas utama dan **harus berfungsi stabil** sebelum menambah fitur lain:

### A. Lingkungan & Preset Ruangan
- 3 pilihan preset ukuran kamar standar: **3×3 m**, **3×4 m**, dan **4×4 m**.
- Setiap ruangan memiliki: lantai, dinding (tinggi standar `2.8 m`), jendela, dan pintu (tinggi `2.0 m`, lebar `0.9 m`).
- Area bukaan pintu memiliki zona larangan (*Door Clearance Zone*) tidak terlihat agar furnitur tidak bisa dipasang menghalangi pintu.

### B. Navigasi First-Person (100% FPS)
- Pergerakan bebas menggunakan `WASD` dan arah pandang menggunakan `Mouse`.
- Ketinggian kamera setara tinggi mata manusia (**1.65 m** dari lantai).
- Menggunakan *collider* tubuh (`CharacterController`, radius ~`0.3 m`) agar pengguna tidak menembus dinding/furnitur dan merasakan langsung sempit/leganya celah jalan.

### C. Antarmuka *World Space UI* & Reticle
- **Reticle** di tengah layar sebagai penunjuk interaksi (berubah tampilan saat mengarah ke tombol UI atau furnitur yang bisa diedit).
- **Menu Awal (*World Space UI*):** Saat aplikasi dibuka, pemain berada dalam sudut pandang FPS menghadap panel 3D melayang untuk memilih preset ruangan (`3×3 m`, `3×4 m`, `4×4 m`) atau keluar aplikasi.
- **Panel Menu Melayang (*World Space UI*):** Menu Katalog, Inventory, dan Pause muncul sebagai panel 3D melayang di depan pandangan pemain (mengacu pada referensi tampilan UI *World War Z VR* di GDD halaman 5).

### D. Katalog & Inventory
- **Katalog Furnitur:** Menampilkan daftar furnitur dasar berskala asli yang bisa ditambahkan ke *Inventory*.
- **Inventory:** Menyimpan furnitur pilihan pemain, memilih barang aktif untuk mulai ditaruh ke ruangan, menerima kembali barang yang disimpan dari ruangan, dan menghapus barang dari daftar *Inventory*.

### E. Penempatan (*Placement*) & *Ghost Preview*
- Menentukan posisi furnitur berdasarkan *raycast* dari tengah kamera (reticle) ke permukaan lantai.
- Menampilkan **Ghost Preview** transparan sebelum barang dipasang:
  - **Hijau:** Posisi valid dan bisa ditaruh.
  - **Merah:** Posisi tidak valid (menabrak dinding, bertumpukan dengan furnitur lain, atau masuk ke *Door Clearance Zone*).
- Mendukung rotasi furnitur per **90°** sebelum ditaruh.

### F. Edit Furnitur Terpasang, Reset & Exit
- Saat reticle diarahkan ke furnitur yang sudah terpasang di ruangan, pemain bisa memakai *shortcut keyboard*:
  - `E` — Pindahkan posisi furnitur (masuk kembali ke mode *Ghost Preview*).
  - `R` — Putar furnitur sebesar 90° (hanya berhasil jika rotasi baru tidak menabrak objek lain).
  - `Q` — Kembalikan furnitur ke *Inventory*.
  - `X` — Hapus furnitur secara permanen dari ruangan.
- **Reset Ruangan:** Menghapus seluruh furnitur di dalam ruangan sekaligus agar kembali kosong.
- **Exit / Quit:** Menutup aplikasi secara bersih dari Menu Awal atau Menu Pause.

---

## 3. Daftar Furnitur Awal (Skala Dunia Nyata)

Untuk **Versi 1**, semua furnitur menggunakan **bentuk sederhana bawaan Unity** (kombinasi `Cube`/primitif rapi dengan warna pembeda) berdimensi dan *collider* presisi. Penggantian ke aset model 3D detail dilakukan setelah Versi 1 selesai.

*(Catatan: Fitur pendukung/opsional pada Bagian 4 GDD serta tampilan Top-Down dikeluarkan dari Versi 1 dan hanya dibahas setelah Versi 1 selesai.)*

| No | Nama Furnitur | Perkiraan Ukuran (P × L × T) | Catatan |
| --- | --- | --- | --- |
| 1 | **Kasur Single** | `2.00 × 1.00 × 0.55 m` | Termasuk dipan + kasur |
| 2 | **Lemari Pakaian** | `1.20 × 0.60 × 2.00 m` | Lemari 2 pintu standar |
| 3 | **Meja Belajar** | `1.20 × 0.60 × 0.75 m` | Tinggi standar meja kerja |
| 4 | **Kursi Belajar** | `0.50 × 0.50 × 0.90 m` | Pas dengan meja belajar |
| 5 | **Nakas (Meja Samping)** | `0.45 × 0.45 × 0.55 m` | Meja kecil samping kasur |
| 6 | **Rak Buku** | `0.80 × 0.35 × 1.60 m` | Rak vertikal tipis |

*(Catatan: Dapat ditambah hingga 7–8 furnitur, misalnya **Meja Kecil / Coffee Table** atau **Sofa Single**, setelah 6 furnitur utama berjalan mulus.)*

---

## 4. Daftar Kontrol (Keybinds)

| Tombol | Fungsi | Kondisi Aktif |
| --- | --- | --- |
| `W` `A` `S` `D` | Berjalan maju, kiri, mundur, kanan | Mode Explore & Placing |
| `Mouse` | Mengarahkan pandangan / reticle | Semua mode |
| `Klik Kiri` | Klik tombol UI / Konfirmasi taruh furnitur | Menu / Mode Placing |
| `Klik Kanan` | Batalkan penempatan (*cancel placement*) | Mode Placing |
| `Tab` atau `I` | Buka / tutup panel **Inventory** | Mode Explore / Menu |
| `B` atau `C` | Buka / tutup panel **Katalog** | Mode Explore / Menu |
| `Esc` | Buka / tutup **Pause Menu** (atau tutup menu/batal *placement*) | Semua mode di dalam ruangan |
| `E` | Pindahkan furnitur yang sedang ditunjuk reticle | Mode Explore (menunjuk furnitur) |
| `R` | Putar furnitur 90° | Mode Placing & Mode Explore (menunjuk furnitur) |
| `Q` | Kembalikan furnitur ke Inventory | Mode Explore (menunjuk furnitur) |
| `X` | Hapus furnitur dari ruangan | Mode Explore (menunjuk furnitur) |

---

## 5. Kriteria Selesai Versi 1 (*Definition of Done*)

MVP dinyatakan selesai jika semua skenario berikut berjalan tanpa error di Unity Play Mode maupun hasil *Build Windows (.exe)*:
1. Aplikasi terbuka langsung ke *World Space UI* pemilihan ukuran kamar (`3×3`, `3×4`, `4×4`), dan pemain bisa masuk ke kamar yang dipilih.
2. Pemain bisa berjalan di kamar dengan tinggi mata 1.65 m tanpa menembus dinding atau furnitur.
3. Pemain bisa menambah furnitur dari Katalog ke Inventory, lalu menaruhnya ke ruangan dengan *Ghost Preview* Hijau/Merah yang akurat (termasuk tidak bisa menaruh di depan pintu atau menabrak dinding/barang lain).
4. Semua aksi edit (`E` pindah, `R` putar, `Q` simpan ke inventory, `X` hapus) serta hapus barang dari Inventory berfungsi dengan benar.
5. Tombol **Reset Ruangan** mengosongkan kamar dengan bersih, dan tombol **Exit/Quit** menutup aplikasi.

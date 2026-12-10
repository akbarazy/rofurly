# Daftar Tahap Praktik — Rofurly (Sampai Versi 1 Selesai)

File ini adalah panduan langkah demi langkah untuk Anda. Kita akan mengerjakan proyek ini **satu tahap demi satu tahap** sampai seluruh fitur utama di [GDD.pdf](./GDD.pdf) berjalan dengan baik.

> **Kondisi proyek saat ini:** Proyek Unity (`2022.3.62f2`) sudah dibuat dan folder dasarnya sudah rapi, tetapi isi aplikasi (karakter, kamar, menu, dan fitur) masih kosong.

---

## Tahap 1 — Karakter Bisa Jalan & Nengok (Sudut Pandang Orang Pertama)
- [✅] Membuat pemain yang bisa berjalan memakai tombol `W A S D` dan mengarahkan pandangan memakai `Mouse`.
- [✅] Mengatur tinggi kamera setara tinggi mata manusia (~165 cm) dan memberi pembatas tubuh supaya tidak bisa menembus dinding.
- [✅] Menambahkan titik bidik (**reticle**) di tengah layar.
- **Target selesai:** Saat tekan *Play*, Anda bisa berjalan di lantai uji coba, menengok ke segala arah, dan tertahan saat menabrak dinding.

## Tahap 2 — Pilihan Ukuran Kamar & Layar Awal (Menu 3D Melayang)
- [✅] Membuat 3 ukuran kamar sesuai GDD (`3×3 m`, `3×4 m`, dan `4×4 m`) lengkap dengan lantai, dinding, pintu, dan jendela berskala asli.
- [✅] Membuat **Layar Awal** berupa panel menu 3D melayang di depan pandangan Anda untuk memilih ukuran kamar sebelum masuk ke ruangan.
- [✅] Membuat titik bidik tengah layar bisa dipakai untuk mengklik tombol di menu melayang tersebut.
- **Target selesai:** Saat tekan *Play*, Anda langsung menghadap menu pilih ukuran kamar; begitu salah satu diklik, Anda langsung masuk ke kamar tersebut.

## Tahap 3 — Daftar Furnitur, Menu Katalog & Inventory
- [✅] Menyiapkan 6–8 furnitur dasar menggunakan bentuk sederhana bawaan Unity (balok/kotak berskala asli: kasur, lemari, meja belajar, kursi, nakas, rak buku) — aset 3D detail dibahas belakangan.
- [✅] Membuat **Menu Katalog** (panel 3D melayang) untuk melihat daftar furnitur dan memasukkannya ke dalam *Inventory*.
- [✅] Membuat **Menu Inventory** (panel 3D melayang) untuk melihat barang yang sudah dipilih, memilih barang yang mau ditaruh, atau menghapus barang dari *Inventory*.
- **Target selesai:** Di dalam kamar, Anda bisa buka Katalog, pilih beberapa furnitur, lalu melihat atau menghapus daftar barang tersebut di *Inventory*.

## Tahap 4 — Menaruh Furnitur & Bayangan Pratinjau (Hijau / Merah)
- [✅] Saat memilih barang dari *Inventory*, muncul bayangan transparan (**Ghost Preview**) yang mengikuti arah pandangan Anda di lantai.
- [✅] Menambahkan warna penanda otomatis:
  - **Hijau** = aman dan bisa ditaruh.
  - **Merah** = tidak bisa ditaruh (menabrak dinding, bertumpukan dengan barang lain, atau mengenai posisi pemain).
- [✅] Menambahkan tombol putar (`R`) dan klik untuk memasang atau membatalkan.
- **Target selesai:** Anda bisa memilih barang dari *Inventory*, memutarnya, melihat perubahan warna hijau/merah, dan menaruhnya ke kamar.

## Tahap 5 — Edit Barang di Kamar, Reset Ruangan & Keluar Aplikasi
- [✅] Menambahkan kontrol edit saat titik bidik diarahkan ke furnitur yang sudah terpasang (`Klik Kiri` untuk mengangkat kembali menjadi *Ghost Preview*):
  - `Klik Kiri` — Taruh di posisi baru (jika Hijau).
  - `R` — Putar arah barang `90°`.
  - `Klik Kanan` — Batalkan pemindahan (kembali ke posisi & rotasi semula).
  - `E` — Kembalikan barang ke *Inventory* (hapus permanen dilakukan dari *Inventory*).
- [✅] Membuat **Menu Pause** (panel 3D melayang, *toggle* dengan `Q` atau `Esc` saat tidak membawa *Ghost Preview*) yang berisi tombol **Reset Ruangan** (kosongkan semua barang sekaligus), **Ganti Ruangan**, dan **Keluar Aplikasi (Exit)**.
- **Target selesai:** Semua fitur utama Versi 1 berfungsi lengkap dari awal sampai akhir.

## Tahap 6 — Uji Coba Akhir & Build Aplikasi (.exe)
- [✅] Mencoba seluruh alur dari awal sampai akhir (pilih kamar → katalog → inventory → taruh → edit → reset → keluar) untuk memastikan tidak ada *bug*.
- [✅] Mengemas proyek menjadi aplikasi desktop Windows (`.exe`) yang bisa dijalankan langsung tanpa membuka Unity.

namespace Rofurly.Core
{
    /// <summary>
    /// Menyimpan seluruh kondisi (state) utama aplikasi Rofurly.
    /// Dengan memisahkan state seperti ini, kontrol keyboard dan mouse
    /// tidak akan saling bentrok antara mode jalan, buka menu, dan menaruh furnitur.
    /// </summary>
    public enum AppState
    {
        /// <summary>Layar awal pemilihan ukuran kamar (3x3, 3x4, atau 4x4).</summary>
        RoomSelection,

        /// <summary>Pemain bebas berjalan dan melihat sekitar di dalam kamar.</summary>
        Explore,

        /// <summary>Menu 3D melayang (Katalog, Inventory, atau Pause) sedang terbuka.</summary>
        MenuOpen,

        /// <summary>Pemain sedang membawa Ghost Preview untuk menaruh/memindahkan furnitur.</summary>
        Placing
    }
}

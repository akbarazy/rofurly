using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rofurly.Furniture
{
    /// <summary>
    /// Menyimpan daftar lengkap seluruh aset FurnitureData yang tersedia di Menu Katalog.
    /// Dibuat sekali sebagai aset FurnitureCatalog.asset di Assets/Project/ScriptableObjects/.
    /// </summary>
    [CreateAssetMenu(fileName = "FurnitureCatalog", menuName = "Rofurly/Furniture Catalog", order = 2)]
    public class FurnitureCatalog : ScriptableObject
    {
        [Header("Daftar Furnitur Katalog")]
        [Tooltip("Tarik (drag & drop) seluruh aset FurnitureData ke dalam daftar ini.")]
        [SerializeField] private List<FurnitureData> items = new List<FurnitureData>();

        /// <summary>Daftar baca-saja seluruh furnitur di katalog.</summary>
        public IReadOnlyList<FurnitureData> Items => items;

        /// <summary>Jumlah total jenis furnitur yang terdaftar di katalog.</summary>
        public int Count => items != null ? items.Count : 0;

        /// <summary>Mencari data furnitur berdasarkan kode id uniknya.</summary>
        public FurnitureData GetById(string id)
        {
            if (items == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                FurnitureData data = items[i];
                if (data != null && string.Equals(data.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return data;
                }
            }

            return null;
        }
    }
}

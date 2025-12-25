using Microsoft.AspNetCore.Identity;
using ÖğrenciBilgiSistemi.Models;

namespace ÖğrenciBilgiSistemi.Models
{
    public class AppUser : IdentityUser
    {
        public string Ad { get; set; }
        public string Soyad { get; set; }

        // --- YENİ EKLENENLER ---
        public string OgrenciNo { get; set; } // Giriş için kullanılacak (Örn: 20250001)
        public int Sinif { get; set; }        // 1, 2, 3 veya 4
    }
}
using System.ComponentModel.DataAnnotations;

namespace ÖğrenciBilgiSistemi.Models
{
    public class Notlar
    {
        [Key]
        public int NotId { get; set; }

        public string OgrenciId { get; set; } // Öğrencinin Guid ID'si
        public int DersId { get; set; }       // Hangi ders?

        public int Vize { get; set; }
        public int Final { get; set; }

        public double Ortalama { get; set; }  // Örn: 75.5
        public string HarfNotu { get; set; }  // AA, BB, FF...
        public bool GectiMi { get; set; }     // True (Geçti) / False (Kaldı)
    }
}
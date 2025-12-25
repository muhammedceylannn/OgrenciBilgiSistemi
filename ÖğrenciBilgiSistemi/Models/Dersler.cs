using System.ComponentModel.DataAnnotations;

namespace ÖğrenciBilgiSistemi.Models
{
    public class Dersler
    {
        [Key]
        public int DersId { get; set; }
        public string DersAdi { get; set; }
        public string OgretmenAdi { get; set; }
        public int Sinif { get; set; }

      
        public string Gun { get; set; }
        public string Saat { get; set; }
    }
}
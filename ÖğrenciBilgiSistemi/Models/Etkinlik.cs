using System;
using System.ComponentModel.DataAnnotations;

namespace ÖğrenciBilgiSistemi.Models
{
    public class Etkinlik
    {
        [Key]
        public int EtkinlikId { get; set; }
        public string Baslik { get; set; }     // Örn: Web Sınavı
        public string Aciklama { get; set; }   // Örn: 3. Kat Amfi 1
        public DateTime Tarih { get; set; }
        public string OgretmenAdi { get; set; } // Bu etkinlik hangi hocanın?
    }
}
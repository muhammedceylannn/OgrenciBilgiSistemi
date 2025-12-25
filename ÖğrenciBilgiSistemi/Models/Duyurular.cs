using System;
using System.ComponentModel.DataAnnotations;

namespace ÖğrenciBilgiSistemi.Models
{
    public class Duyurular
    {
        [Key]
        public int DuyuruId { get; set; }
        public string Baslik { get; set; }
        public string Icerik { get; set; }
        public DateTime Tarih { get; set; }
    }
}
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace ÖğrenciBilgiSistemi.Models
{
    [Table("Mesajlar")]
    public class Mesajlar
    {
        [Key]
        public int MesajId { get; set; }
        public string Gonderen { get; set; }
        public string Alici { get; set; }
        public string Baslik { get; set; }
        public string Icerik { get; set; }
        public DateTime Tarih { get; set; }
        public bool OkunduMu { get; set; }
    }
}
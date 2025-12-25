namespace ÖğrenciBilgiSistemi.Models
{
    public class OgrenciNotModel
    {
        public string DersAdi { get; set; }
        public int Vize { get; set; }
        public int Final { get; set; }
        public double Ortalama { get; set; }
        public string Harf { get; set; }
        public string Durum { get; set; } // Geçti / Kaldı
        public bool GectiMi { get; internal set; }
    }
}
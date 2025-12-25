namespace ÖğrenciBilgiSistemi.Models 
{
    public class NotGirisModel
    {
        public int NotId { get; set; }
        public string OgrenciId { get; set; }
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public int Vize { get; set; }
        public int Final { get; set; }
        public double Ortalama { get; set; }
        public string HarfNotu { get; set; }
    }
}
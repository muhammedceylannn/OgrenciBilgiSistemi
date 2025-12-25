namespace ÖğrenciBilgiSistemi.Models
{
    public class DersIstatistikModel
    {
        public string DersAdi { get; set; }
        public int ToplamOgrenci { get; set; }
        public int GecenSayisi { get; set; }
        public int KalanSayisi { get; set; }

        // Harf Notu Sayıları
        public int SayiAA { get; set; }
        public int SayiBB { get; set; }
        public int SayiCC { get; set; }
        public int SayiDD { get; set; }
        public int SayiFF { get; set; }
    }
}
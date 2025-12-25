using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ÖğrenciBilgiSistemi.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using ÖğrenciBilgiSistemi.Data;

[Authorize(Roles = "Ogrenci")]
public class OgrenciController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext AppDb_context;

    public OgrenciController(UserManager<AppUser> userManager, AppDbContext context)
    {
        _userManager = userManager;
        AppDb_context = context;
    }

    // 1. ANA SAYFA (MODERN DASHBOARD)
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);

        // A) Temel İstatistikler
        ViewBag.DersSayisi = AppDb_context.Dersler.Count(x => x.Sinif == user.Sinif);
        ViewBag.MesajSayisi = AppDb_context.Mesajlar.Count(x => x.Alici == user.UserName && !x.OkunduMu);

        // B) Not Verileri
        var notVerileri = (from n in AppDb_context.Notlar
                           join d in AppDb_context.Dersler on n.DersId equals d.DersId
                           where n.OgrenciId == user.Id
                           select new { d.DersAdi, n.Ortalama }).ToList();

        // Verileri Grafik için View'a taşıyoruz
        ViewBag.GrafikDersler = notVerileri.Select(x => x.DersAdi).ToList();
        ViewBag.GrafikNotlar = notVerileri.Select(x => x.Ortalama).ToList();

        // -------------------------------------------------------------
        // C) GANO HESAPLAMA (4'lük Sistem) 
        // -------------------------------------------------------------
        double toplamKatsayi = 0;
        int notGirilenDersSayisi = 0;

        foreach (var ders in notVerileri)
        {
            // Eğer ortalama 0 ise henüz not girilmemiş demektir, hesaplamaya katmıyoruz.
            if (ders.Ortalama > 0)
            {
                double katsayi = 0;

                // ÖğretmenController'daki harf mantığına göre katsayı veriyoruz:
                if (ders.Ortalama >= 90) katsayi = 4.0;      // AA
                if (ders.Ortalama >= 80) katsayi = 3.5; // AB
                else if (ders.Ortalama >= 70) katsayi = 3.0; // BB
                else if (ders.Ortalama >= 60) katsayi = 2.5; // CA
                else if (ders.Ortalama >= 50) katsayi = 2.0; // CC
                else if (ders.Ortalama >= 45) katsayi = 1.8; // DC
                else if (ders.Ortalama >= 35) katsayi = 1.0; // DD
                else katsayi = 0.0;                          // FF

                toplamKatsayi += katsayi;
                notGirilenDersSayisi++;
            }
        }

        if (notGirilenDersSayisi > 0)
        {
            double gano = toplamKatsayi / notGirilenDersSayisi;
            ViewBag.Ortalama = Math.Round(gano, 2); // Örn: 3.50, 2.85 gibi çıkar
        }
        else
        {
            ViewBag.Ortalama = "0.00";
        }
        // -------------------------------------------------------------

        return View(user);
    }

    // 2. BİLGİLERİM
    public async Task<IActionResult> Bilgilerim()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);
        return View(user);
    }

    // 3. DERS PROGRAMI
    public async Task<IActionResult> DersProgrami()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);
        var dersler = AppDb_context.Dersler.Where(x => x.Sinif == user.Sinif).ToList();
        return View(dersler);
    }

    // 4. MÜFREDAT
    public IActionResult Mufredat()
    {
        var tumDersler = AppDb_context.Dersler.OrderBy(x => x.Sinif).ToList();
        return View(tumDersler);
    }

    // 5. NOT GÖRÜNTÜLEME (TRANSKRİPT)
    public async Task<IActionResult> NotGoruntuleme()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);

        // Veritabanından ham veriyi çekiyoruz
        var notVerileri = (from notDb in AppDb_context.Notlar
                           join dersDb in AppDb_context.Dersler on notDb.DersId equals dersDb.DersId
                           where notDb.OgrenciId == user.Id
                           select new
                           {
                               dersDb.DersAdi,
                               notDb.Vize,
                               notDb.Final,
                               notDb.Ortalama,
                               notDb.HarfNotu,
                               notDb.GectiMi
                           }).ToList();

        
        var modelListesi = new List<OgrenciNotModel>();

        foreach (var item in notVerileri)
        {
            OgrenciNotModel model = new OgrenciNotModel();
            model.DersAdi = item.DersAdi;
            model.Vize = item.Vize;
            model.Final = item.Final;
            model.Ortalama = item.Ortalama;

          

            // Eğer Vize ve Final ikisi de 0 ise -> "Not Girilmedi"
            if (item.Vize == 0 && item.Final == 0)
            {
                model.Harf = "-";
                model.Durum = "Not Girilmedi";
            }
            // Eğer Vize girilmiş ama Final 0 ise -> "Final Bekleniyor" (Henüz kalmadı)
            else if (item.Final == 0)
            {
                model.Harf = "-";
                model.Durum = "Devam Ediyor"; // veya "Final Bekleniyor"
            }
            // Diğer durumlarda normal sonucu göster
            else
            {
                model.Harf = item.HarfNotu;
                model.Durum = item.GectiMi ? "Geçti" : "Kaldı";
            }

            modelListesi.Add(model);
        }

        return View(modelListesi);
    }

    // 6. AKADEMİK TAKVİM
    public IActionResult AkademikTakvim() => View();

    // 7. MESAJ GÖNDER
    public IActionResult MesajGonder() => RedirectToAction("YeniMesaj", "Mesaj");

    // 8. SENARYO
    [HttpGet] public IActionResult Senaryo() => View();

    [HttpPost]
    public IActionResult Senaryo(int vize, int hedefOrtalama)
    {
        double gerekenFinal = (hedefOrtalama - (vize * 0.4)) / 0.6;
        if (gerekenFinal < 50) gerekenFinal = 50;

        string mesaj = "";
        if (gerekenFinal > 100) mesaj = $"Vizeniz ({vize}) çok düşük. 100 bile alsanız {hedefOrtalama} ortalamayı tutturamıyorsunuz.";
        else mesaj = $"Vizeniz: {vize}, Hedef: {hedefOrtalama}. \nGeçmek için Finalden en az **{Math.Ceiling(gerekenFinal)}** almanız gerekiyor.";

        ViewBag.Sonuc = mesaj;
        return View();
    }

    // 9. BAŞARI DURUMU
    public IActionResult BasariDurumu()
    {
        var istatistikler = (from notDb in AppDb_context.Notlar
                             join dersDb in AppDb_context.Dersler on notDb.DersId equals dersDb.DersId
                             select new { dersDb.DersAdi, notDb.GectiMi, notDb.HarfNotu })
                             .ToList()
                             .GroupBy(x => x.DersAdi)
                             .Select(g => new DersIstatistikModel
                             {
                                 DersAdi = g.Key,
                                 ToplamOgrenci = g.Count(),
                                 GecenSayisi = g.Count(x => x.GectiMi == true),
                                 KalanSayisi = g.Count(x => x.GectiMi == false),
                                 SayiAA = g.Count(x => x.HarfNotu == "AA"),
                                 SayiBB = g.Count(x => x.HarfNotu == "BB"),
                                 SayiCC = g.Count(x => x.HarfNotu == "CC"),
                                 SayiDD = g.Count(x => x.HarfNotu == "DD"),
                                 SayiFF = g.Count(x => x.HarfNotu == "FF")
                             }).ToList();
        return View(istatistikler);
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity; // BU MUTLAKA OLMALI
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // Include kullanırsan lazım olur
using ÖğrenciBilgiSistemi.Data;
using ÖğrenciBilgiSistemi.Models;
using System;
using System.Collections.Generic;
using System.Linq;

[Authorize(Roles = "Ogretmen")]
public class OgretmenController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager; 
    private readonly AppDbContext AppDb_context;

    public OgretmenController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, AppDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager; 
        AppDb_context = context;
    }

    // ============================================================
    // ÖĞRETMEN DASHBOARD 
    // ============================================================
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);

       
        string tamAd = user.Ad + " " + user.Soyad; 

        // 1. DERS SAYISI (Tam Ada göre say)
        ViewBag.DersSayisi = AppDb_context.Dersler.Count(x => x.OgretmenAdi == tamAd);

        // 2. MESAJ SAYISI (Mesajlar Kullanıcı Adına göre gelir
        ViewBag.MesajSayisi = AppDb_context.Mesajlar.Count(x => x.Alici == user.UserName && !x.OkunduMu);

        // 3. ÖĞRENCİ SAYISI
        // Hocanın isminin geçtiği dersleri bul
        var hocaDersleri = AppDb_context.Dersler
                            .Where(x => x.OgretmenAdi == tamAd)
                            .Select(x => x.DersId)
                            .ToList();

        // Bu dersleri alan öğrencileri say
        ViewBag.OgrenciSayisi = AppDb_context.Notlar
                                .Where(x => hocaDersleri.Contains(x.DersId))
                                .Select(x => x.OgrenciId)
                                .Distinct()
                                .Count();

        // 4. GRAFİK VERİLERİ (İsim Soyisim ile)
        var dersOrtalamalari = (from n in AppDb_context.Notlar
                                join d in AppDb_context.Dersler on n.DersId equals d.DersId
                                where d.OgretmenAdi == tamAd && n.Ortalama > 0
                                group n by d.DersAdi into g
                                select new
                                {
                                    DersAdi = g.Key,
                                    Ortalama = Math.Round(g.Average(x => x.Ortalama), 2)
                                }).ToList();

        ViewBag.GrafikDersler = dersOrtalamalari.Select(x => x.DersAdi).ToList();
        ViewBag.GrafikOrtalamalar = dersOrtalamalari.Select(x => x.Ortalama).ToList();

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
        string tamAd = user.Ad + " " + user.Soyad;

        // Hocanın adına göre dersleri getir
        var dersler = AppDb_context.Dersler.Where(x => x.OgretmenAdi == tamAd).ToList();
        return View(dersler);
    }

    // 4. ÖĞRENCİ LİSTESİ
    public async Task<IActionResult> OgrenciListesi(int dersId = 0)
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);
        string tamAd = user.Ad + " " + user.Soyad;

        // Dropdown için hocanın dersleri
        ViewBag.Dersler = AppDb_context.Dersler.Where(x => x.OgretmenAdi == tamAd).ToList();

        if (dersId > 0)
        {
            var secilenDers = AppDb_context.Dersler.Find(dersId);
            // Güvenlik: Dersin hocası bu kişi mi? (İsim kontrolü)
            if (secilenDers != null && secilenDers.OgretmenAdi == tamAd)
            {
                var ogrenciler = (from n in AppDb_context.Notlar
                                  join u in AppDb_context.Users on n.OgrenciId equals u.Id
                                  where n.DersId == dersId
                                  orderby u.OgrenciNo
                                  select u).ToList();

                ViewBag.SecilenDers = secilenDers.DersAdi;
                return View(ogrenciler);
            }
        }
        return View(new List<AppUser>());
    }

    // 5. TAKVİM
    [HttpGet]
    public IActionResult Takvimim()
    {
        var hocaAdi = User.Identity.Name; 
        var etkinlikler = AppDb_context.Etkinlikler
                                     .Where(x => x.OgretmenAdi == hocaAdi)
                                     .OrderBy(x => x.Tarih)
                                     .ToList();
        return View(etkinlikler);
    }

    [HttpPost]
    public IActionResult EtkinlikEkle(string baslik, string aciklama, DateTime tarih)
    {
        Etkinlik yeni = new Etkinlik();
        yeni.Baslik = baslik;
        yeni.Aciklama = aciklama;
        yeni.Tarih = tarih;
        yeni.OgretmenAdi = User.Identity.Name;

        AppDb_context.Etkinlikler.Add(yeni);
        AppDb_context.SaveChanges();

        TempData["Mesaj"] = "Etkinlik takvime eklendi.";
        return RedirectToAction("Takvimim");
    }

    [HttpPost]
    public IActionResult EtkinlikSil(int id)
    {
        var etkinlik = AppDb_context.Etkinlikler.Find(id);
        if (etkinlik != null && etkinlik.OgretmenAdi == User.Identity.Name)
        {
            AppDb_context.Etkinlikler.Remove(etkinlik);
            AppDb_context.SaveChanges();
        }
        return RedirectToAction("Takvimim");
    }

    // 6. SINAV SONUÇLARI
    public async Task<IActionResult> SinavSonuclari()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);
        string tamAd = user.Ad + " " + user.Soyad;

        var sonuclar = (from notDb in AppDb_context.Notlar
                        join dersDb in AppDb_context.Dersler on notDb.DersId equals dersDb.DersId
                        join ogrDb in AppDb_context.Users on notDb.OgrenciId equals ogrDb.Id
                        where dersDb.OgretmenAdi == tamAd // İsim Soyisim Eşleşmesi
                        orderby dersDb.DersAdi
                        select new SinavAnalizModel
                        {
                            OgrenciAd = ogrDb.Ad + " " + ogrDb.Soyad,
                            DersAdi = dersDb.DersAdi,
                            Vize = notDb.Vize,
                            Final = notDb.Final,
                            Ortalama = notDb.Ortalama,
                            Harf = notDb.HarfNotu
                        }).ToList();

        return View(sonuclar);
    }

    // 7. TOPLU MESAJ SİSTEMİ
    [HttpGet]
    public IActionResult TopluMesaj()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> TopluMesaj(string baslik, string icerik)
    {
        var ogrenciler = await _userManager.GetUsersInRoleAsync("Ogrenci");
        if (ogrenciler.Count == 0)
        {
            ViewBag.Hata = "Sistemde kayıtlı hiç öğrenci bulunamadı.";
            return View();
        }

        foreach (var ogrenci in ogrenciler)
        {
            Mesajlar yeniMesaj = new Mesajlar();
            yeniMesaj.Gonderen = User.Identity.Name;
            yeniMesaj.Alici = ogrenci.UserName;
            yeniMesaj.Baslik = baslik;
            yeniMesaj.Icerik = icerik;
            yeniMesaj.Tarih = DateTime.Now;
            yeniMesaj.OkunduMu = false;

            AppDb_context.Mesajlar.Add(yeniMesaj);
        }
        await AppDb_context.SaveChangesAsync();
        TempData["Bilgi"] = $"Mesaj başarıyla {ogrenciler.Count} öğrenciye gönderildi.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> NotGiris(int dersId = 0)
    {
        try
        {
            // 1. KULLANICI KONTROLÜ 
            if (User.Identity.Name == null)
            {
                // Oturum düşmüş
                return RedirectToAction("Login", "Account");
            }

            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            if (user == null)
            {
                // Tarayıcıda oturum var ama veritabanında kullanıcı silinmiş!
                // Çıkış yaptırıp login'e atalım.
                await _signInManager.SignOutAsync();
                return RedirectToAction("Login", "Account");
            }

            // 2. MODEL HAZIRLIĞI
            string tamAd = user.Ad + " " + user.Soyad;

            // ViewBag null gelirse hata vermesin diye kontrol ediyoruz
            var dersListesi = AppDb_context.Dersler
                              .Where(x => x.OgretmenAdi == user.UserName || x.OgretmenAdi == tamAd)
                              .ToList();

            ViewBag.Dersler = dersListesi;
            ViewBag.SecilenDersId = dersId;

            var modelListesi = new List<NotGirisModel>();

            // 3. DERS VE ÖĞRENCİ LİSTELEME
            if (dersId > 0)
            {
                // Sınıfı bulmak için dersi çekiyoruz
                var secilenDers = AppDb_context.Dersler.Find(dersId);

                if (secilenDers != null)
                {
                    // O sınıftaki öğrencileri getir
                    var ogrenciler = _userManager.Users
                                     .Where(x => x.Sinif == secilenDers.Sinif)
                                     .OrderBy(x => x.OgrenciNo)
                                     .ToList();

                    // Notları getir
                    var mevcutNotlar = AppDb_context.Notlar.Where(x => x.DersId == dersId).ToList();

                    foreach (var ogr in ogrenciler)
                    {
                        var notKaydi = mevcutNotlar.FirstOrDefault(x => x.OgrenciId == ogr.Id);

                        modelListesi.Add(new NotGirisModel
                        {
                            NotId = notKaydi != null ? notKaydi.NotId : 0,
                            OgrenciId = ogr.Id,
                            OgrenciNo = ogr.OgrenciNo,
                            AdSoyad = ogr.Ad + " " + ogr.Soyad,
                            Vize = notKaydi != null ? notKaydi.Vize : 0,
                            Final = notKaydi != null ? notKaydi.Final : 0,
                            Ortalama = notKaydi != null ? notKaydi.Ortalama : 0,
                            HarfNotu = notKaydi != null ? notKaydi.HarfNotu : ""
                        });
                    }
                }
            }

            return View(modelListesi);
        }
        catch (Exception ex)
        {
            return Content($"BİR HATA OLUŞTU: {ex.Message} \n\n {ex.StackTrace}");
        }
    }

    [HttpPost]
    public IActionResult NotKaydet(string ogrenciId, int dersId, int vize, int final)
    {
        double ortalama = (vize * 0.4) + (final * 0.6);
        string harf = "";
        bool gecti = false;

        if (final < 50) { harf = "FF"; gecti = false; }
        else
        {
            if (ortalama >= 90) { harf = "AA"; gecti = true; }
            else if (ortalama >= 80) { harf = "BA"; gecti = true; }
            else if (ortalama >= 70) { harf = "BB"; gecti = true; }
            else if (ortalama >= 50) { harf = "CC"; gecti = true; }
            else if (ortalama >= 45) { harf = "CB"; gecti = true; }
            else if (ortalama >= 35) { harf = "DD"; gecti = true; }
            else { harf = "FF"; gecti = false; }
        }

        var mevcutNot = AppDb_context.Notlar.FirstOrDefault(x => x.OgrenciId == ogrenciId && x.DersId == dersId);

        if (mevcutNot != null)
        {
            mevcutNot.Vize = vize;
            mevcutNot.Final = final;
            mevcutNot.Ortalama = ortalama;
            mevcutNot.HarfNotu = harf;
            mevcutNot.GectiMi = gecti;
        }
        else 
        {
            Notlar yeniNot = new Notlar();
            yeniNot.OgrenciId = ogrenciId;
            yeniNot.DersId = dersId;
            yeniNot.Vize = vize;
            yeniNot.Final = final;
            yeniNot.Ortalama = ortalama;
            yeniNot.HarfNotu = harf;
            yeniNot.GectiMi = gecti;
            AppDb_context.Notlar.Add(yeniNot);
        }

        AppDb_context.SaveChanges();
        var ogrenci = AppDb_context.Users.Find(ogrenciId);
        string ogrenciIsmi = ogrenci != null ? $"{ogrenci.Ad} {ogrenci.Soyad}" : "Öğrenci";

        TempData["Mesaj"] = $"{ogrenciIsmi} için not başarıyla kaydedildi.";
        return RedirectToAction("NotGiris", new { dersId = dersId });
    }
}

public class SinavAnalizModel
{
    public string OgrenciAd { get; set; }
    public string DersAdi { get; set; }
    public int? Vize { get; set; }
    public int? Final { get; set; }
    public double? Ortalama { get; set; }
    public string Harf { get; set; }
}


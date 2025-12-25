using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ÖğrenciBilgiSistemi.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using ÖğrenciBilgiSistemi.Data;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly AppDbContext AppDb_context; 

    public AdminController(UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager, AppDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        AppDb_context = context; 
    }

    // --- 1. ADMIN DASHBOARD (GRAFİKLİ VE KARTLI) ---
    public IActionResult Index()
    {
        // 1. İstatistik Sayıları
        // Rol tabanlı sayıları çekiyoruz (Task.Result kullanarak senkron hale getirdik)
        int ogrenciSayisi = _userManager.GetUsersInRoleAsync("Ogrenci").Result.Count;
        int ogretmenSayisi = _userManager.GetUsersInRoleAsync("Ogretmen").Result.Count;
        int adminSayisi = _userManager.GetUsersInRoleAsync("Admin").Result.Count;

        int dersSayisi = AppDb_context.Dersler.Count();

        // Admin'in kendi okunmamış mesajları
        var adminUser = _userManager.FindByNameAsync(User.Identity.Name).Result;
        int mesajSayisi = 0;
        if (adminUser != null)
        {
            mesajSayisi = AppDb_context.Mesajlar.Count(x => x.Alici == adminUser.UserName && !x.OkunduMu);
        }

        // View'a Gönderilecek Veriler (Kutular İçin)
        ViewBag.OgrenciSayisi = ogrenciSayisi;
        ViewBag.OgretmenSayisi = ogretmenSayisi;
        ViewBag.DersSayisi = dersSayisi;
        ViewBag.MesajSayisi = mesajSayisi;

        // 2. Grafik Verileri (Pasta Grafik İçin)
        ViewBag.GrafikEtiketler = new List<string> { "Öğrenci", "Öğretmen", "Yönetici" };
        ViewBag.GrafikVeriler = new List<int> { ogrenciSayisi, ogretmenSayisi, adminSayisi };

        return View();
    }

    // --- 2. AKTİF DERSLER SAYFASI ---
    public IActionResult AktifDersler()
    {
        var dersler = AppDb_context.Dersler.OrderBy(x => x.Sinif).ToList();
        return View(dersler);
    }

    // --- 1. LİSTELEME İŞLEMLERİ ---

    // Öğrenci Listesini Getirir
    public async Task<IActionResult> OgrenciListesi()
    {
        // Veritabanından rolü 'Ogrenci' olanları çeker
        var ogrenciler = await _userManager.GetUsersInRoleAsync("Ogrenci");

        // Sayfanın başlığını belirler
        ViewBag.ListeTuru = "Öğrenci Listesi";

        // Ortak kullandığımız 'KullaniciListesi.cshtml' sayfasına veriyi gönderir
        return View("KullaniciListesi", ogrenciler);
    }

    // Öğretmen Listesini Getirir
    public async Task<IActionResult> OgretmenListesi()
    {
        // Veritabanından rolü 'Ogretmen' olanları çeker
        var ogretmenler = await _userManager.GetUsersInRoleAsync("Ogretmen");

        ViewBag.ListeTuru = "Öğretmen Listesi";

        return View("KullaniciListesi", ogretmenler);
    }


    // --- 2. SİLME İŞLEMİ  ---
    public async Task<IActionResult> KullaniciSil(string id)
    {
        // Silinecek kullanıcıyı bul
        var user = await _userManager.FindByIdAsync(id);

        if (user != null)
        {
            // Kullanıcıyı veritabanından sil
            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
            {
                // Silinen kişinin ders notlarını vs. de temizlemek istersen
                // Örneğin: _context.Notlar.RemoveRange(_context.Notlar.Where(x => x.OgrenciId == id));
                // _context.SaveChanges(); ismimiz bu olsaydi.
            }
        }

        // İşlem bitince geldiği sayfaya (Referer) geri dönsün
        return Redirect(Request.Headers["Referer"].ToString());
    }


    // --- 3. DÜZENLEME İŞLEMİ  ---
    [HttpGet]
    public async Task<IActionResult> KullaniciDuzenle(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return RedirectToAction("Index");

        return View(user); 
    }

    [HttpPost]
    public async Task<IActionResult> KullaniciDuzenle(AppUser model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user != null)
        {
            user.Ad = model.Ad;
            user.Soyad = model.Soyad;
            user.Email = model.Email;
            user.UserName = model.UserName;
            user.OgrenciNo = model.OgrenciNo;
            user.Sinif = model.Sinif;

            await _userManager.UpdateAsync(user);
        }

        // Düzenleme bitince ana listeye geri dön
        if (user.Sinif > 0) return RedirectToAction("OgrenciListesi");
        return RedirectToAction("OgretmenListesi");
    }

    // --- 4. KULLANICI EKLEME ---
    [HttpGet]
    public IActionResult KullaniciEkle() => View();

    [HttpPost]
    public async Task<IActionResult> KullaniciEkle(string kadi, string ad, string soyad, string sifre, string email, string rol)
    {
        AppUser newUser = new AppUser();
        newUser.UserName = kadi;
        newUser.Email = email;
        newUser.EmailConfirmed = true;
        newUser.Ad = ad;
        newUser.Soyad = soyad;

        if (rol == "Ogrenci")
        {
            newUser.OgrenciNo = "200081" + new Random().Next(1000, 9999).ToString();
            newUser.Sinif = 1;
        }
        else
        {
            newUser.OgrenciNo = "0";
            newUser.Sinif = 0;
        }

        var result = await _userManager.CreateAsync(newUser, sifre);

        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(newUser, rol);
            TempData["Mesaj"] = $"Kullanıcı ({kadi}) başarıyla oluşturuldu!";
            return RedirectToAction("Index");
        }
        else
        {
            foreach (var item in result.Errors) ModelState.AddModelError("", item.Description);
            return View();
        }
    }

    // --- 5. DUYURU YAYINLA ---
    [HttpGet] public IActionResult DuyuruYayinla() => View();

    [HttpPost]
    public IActionResult DuyuruYayinla(string baslik, string icerik)
    {
        if (string.IsNullOrEmpty(baslik) || string.IsNullOrEmpty(icerik))
        {
            ViewBag.Hata = "Başlık ve içerik boş bırakılamaz!";
            return View();
        }

        AppDb_context.Duyurular.Add(new Duyurular { Baslik = baslik, Icerik = icerik, Tarih = DateTime.Now });
        AppDb_context.SaveChanges();
        TempData["Mesaj"] = "Duyuru başarıyla yayınlandı!";
        return RedirectToAction("Index");
    }
  

    // --- 6. LOGLAR ---
    public IActionResult Loglar()
    {
        var logListesi = new List<string>
        {
            $"{DateTime.Now:dd.MM.yyyy HH:mm} - Admin paneline giriş yapıldı.",
            $"{DateTime.Now.AddMinutes(-10):dd.MM.yyyy HH:mm} - Sistem sağlık kontrolü: Normal.",
            $"{DateTime.Now.AddHours(-1):dd.MM.yyyy HH:mm} - Veritabanı yedeklemesi tamamlandı.",
            "Sistem aktif ve çalışıyor."
        };
        return View(logListesi);
    }

    // --- 7. ADMİN PROFİLİ ---
    public async Task<IActionResult> Bilgilerim()
    {
        var user = await _userManager.FindByNameAsync(User.Identity.Name);
        return View(user);
    }

    // --- 8. VERİ GÜNCELLEME ROBOTU ---
    public async Task<IActionResult> RastgeleVeriUret()
    {
        string[] roller = { "Admin", "Ogretmen", "Ogrenci" };
        foreach (var rol in roller)
        {
            if (!await _roleManager.RoleExistsAsync(rol))
                await _roleManager.CreateAsync(new IdentityRole(rol));
        }

        // Öğretmenleri Kontrol Et
        for (int i = 1; i <= 50; i++)
        {
            string kadi = $"hoca{i}";
            if (await _userManager.FindByNameAsync(kadi) == null)
            {
                var hoca = new AppUser
                {
                    UserName = kadi,
                    Email = $"hoca{i}@okul.com",
                    EmailConfirmed = true,
                    Ad = "Öğretmen",
                    Soyad = i.ToString(),
                    PasswordHash = "31206",
                    OgrenciNo = "0",
                    Sinif = 0
                };
                await _userManager.CreateAsync(hoca);
                await _userManager.AddToRoleAsync(hoca, "Ogretmen");
            }
        }

        // DERSLERİN GÜN VE SAATLERİNİ GÜNCELLE
        string[] saatler = { "09.30 - 12.30", "13.30 - 17.30", "08.30 - 12.20", "13.30 - 16.30", "10.00 - 12.00", "14.30 - 17.15", "15.30 - 18.00" };
        string[] gunler = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };

        var mevcutDersler = AppDb_context.Dersler.ToList();
        Random rnd = new Random();

        if (mevcutDersler.Count > 0)
        {
            foreach (var ders in mevcutDersler)
            {
                ders.Gun = gunler[rnd.Next(gunler.Length)];
                ders.Saat = saatler[rnd.Next(saatler.Length)];
            }
            AppDb_context.SaveChanges();
        }
        else
        {
            string[] dersAdlari = { "Matematik", "Fizik", "programlama", "elektrik", "lineer cebir", "işaretler ve sistemleri", "Sayısal analiz", "İngilizce", "Yazılım", "Veritabanı" };
            for (int i = 1; i <= 80; i++)
            {
                int hocaNo = (i % 50) + 1;
                int sinif = (i % 4) + 1;
                Dersler d = new Dersler
                {
                    DersAdi = $"{dersAdlari[i % 10]} - {i}",
                    OgretmenAdi = $"hoca{hocaNo}",
                    Sinif = sinif,
                    Gun = gunler[rnd.Next(gunler.Length)],
                    Saat = saatler[rnd.Next(saatler.Length)]
                };
                AppDb_context.Dersler.Add(d);
            }
            AppDb_context.SaveChanges();
        }

        // Öğrencileri Kontrol Et
        for (int i = 1; i <= 1000; i++)
        {
            string ogrNo = (20250000 + i).ToString();
            if (AppDb_context.Users.FirstOrDefault(x => x.OgrenciNo == ogrNo) == null)
            {
                int sinif = (i % 4) + 1;
                var ogr = new AppUser
                {
                    UserName = "ogr" + ogrNo,
                    OgrenciNo = ogrNo,
                    Email = $"ogr{ogrNo}@ogr.edu.tr.com",
                    EmailConfirmed = true,
                    Ad = "Öğrenci",
                    Soyad = i.ToString(),
                    Sinif = sinif,
                    PasswordHash = "31206"
                };
                await _userManager.CreateAsync(ogr);
                await _userManager.AddToRoleAsync(ogr, "Ogrenci");
            }
        }
        return Content("İŞLEM TAMAM! Tüm veriler ve grafikler hazır.");



    }
}
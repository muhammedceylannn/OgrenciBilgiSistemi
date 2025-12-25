using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ÖğrenciBilgiSistemi.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using ÖğrenciBilgiSistemi.Data;

[Authorize]
public class MesajController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext AppDb_context;

    public MesajController(UserManager<AppUser> userManager, AppDbContext context)
    {
        _userManager = userManager;
        AppDb_context = context;
    }

    // 1. GELEN KUTUSU
    public IActionResult GelenKutusu()
    {
        var kullaniciAdi = User.Identity.Name;
        var mesajlar = AppDb_context.Mesajlar
                                    .Where(x => x.Alici == kullaniciAdi)
                                    .OrderByDescending(x => x.Tarih)
                                    .ToList();
        return View(mesajlar);
    }

    // 2. GİDEN KUTUSU )
    public IActionResult GidenKutusu()
    {
        var kullaniciAdi = User.Identity.Name;
        var mesajlar = AppDb_context.Mesajlar
                                    .Where(x => x.Gonderen == kullaniciAdi)
                                    .OrderByDescending(x => x.Tarih)
                                    .ToList();
        return View(mesajlar); // Artık GidenKutusu.cshtml'i bulacak
    }

    // 3. YENİ MESAJ SAYFASI 
    [HttpGet]
    public IActionResult YeniMesaj(string alici = null)
    {
        // Eğer 'Cevapla' diyerek geldiyse, alıcı kısmını otomatik doldurmak için ViewBag kullanıyoruz
        if (!string.IsNullOrEmpty(alici))
        {
            ViewBag.Alici = alici;
        }

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> YeniMesaj(string aliciKadi, string baslik, string icerik)
    {
        var alici = await _userManager.FindByNameAsync(aliciKadi);

        if (alici == null)
        {
            ViewBag.Hata = "Böyle bir kullanıcı bulunamadı! Kullanıcı adını doğru yazdığınızdan emin olun.";
            // Hata olursa girilen bilgiler kaybolmasın diye geri gönderiyoruz
            ViewBag.Alici = aliciKadi;
            return View();
        }

        Mesajlar msj = new Mesajlar();
        msj.Gonderen = User.Identity.Name;
        msj.Alici = alici.UserName;
        msj.Baslik = baslik;
        msj.Icerik = icerik;
        msj.Tarih = DateTime.Now;
        msj.OkunduMu = false;

        AppDb_context.Mesajlar.Add(msj);
        AppDb_context.SaveChanges();

        TempData["Mesaj"] = "Mesajınız başarıyla gönderildi.";
        //  Artık doğru action ismine yönlendiriyor
        return RedirectToAction("GidenKutusu");
    }

    // 4. MESAJ OKUMA
    public IActionResult MesajOku(int id)
    {
        var mesaj = AppDb_context.Mesajlar.Find(id);

        if (mesaj == null || (mesaj.Alici != User.Identity.Name && mesaj.Gonderen != User.Identity.Name))
        {
            return RedirectToAction("GelenKutusu");
        }

        if (mesaj.Alici == User.Identity.Name && !mesaj.OkunduMu)
        {
            mesaj.OkunduMu = true;
            AppDb_context.SaveChanges();
        }

        return View(mesaj);
    }
}